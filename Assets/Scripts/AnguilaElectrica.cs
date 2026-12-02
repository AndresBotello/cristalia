using UnityEngine;

// Anguila eléctrica: patrulla el lago; si el Jugador está cerca se carga 1 s y descarga un arco de 10 m de radio.
public class AnguilaElectrica : CriaturaLago
{
    public Transform[] segmentos;              // 0 = cabeza
    public float espaciado = 0.29f;
    public float velocidad = 2.2f;
    public float alcanceAviso = 8f;
    public float radioDescarga = 10f;
    public float carga = 1f;
    public float danio = 18f;
    public float aturdimiento = 0.6f;
    public float cooldown = 6f;
    public ParticleSystem chispas;             // máx 15 partículas
    public Light luz;                          // máx 1.2 / rango 6
    public LineRenderer[] rayos;
    public Mesh mallaAro; public Material matAro;

    Vector3[] pos;
    Vector3 heading = Vector3.forward, destino, home;
    float tCarga = -1f, tDescarga = -1f, sigDescarga, sigChispa, sigDestino, sigAgua, sigJitter;
    Transform aro; Renderer aroR; MaterialPropertyBlock mpb;
    Vector3 objetivoJ;

    protected override void Awake()
    {
        base.Awake();
        mpb = new MaterialPropertyBlock();
    }

    void Start()
    {
        home = transform.position;
        var c = transform.position;
        pos = new Vector3[segmentos.Length];
        heading = transform.forward; heading.y = 0; if (heading.sqrMagnitude < 0.01f) heading = Vector3.forward; heading.Normalize();
        for (int i = 0; i < pos.Length; i++) pos[i] = c - heading * espaciado * i;
        destino = c;
        if (mallaAro != null && matAro != null)
        {
            var g = new GameObject("AroElectrico");
            g.AddComponent<MeshFilter>().sharedMesh = mallaAro;
            aroR = g.AddComponent<MeshRenderer>(); aroR.sharedMaterial = matAro; aroR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; aroR.receiveShadows = false;
            g.SetActive(false); aro = g.transform;
        }
        if (chispas != null) { var m = chispas.main; m.maxParticles = 15; m.simulationSpace = ParticleSystemSimulationSpace.World; var em = chispas.emission; em.enabled = false; }
        if (luz != null) { luz.intensity = 0f; luz.range = 6f; luz.enabled = false; }
        foreach (var r in rayos) if (r != null) r.enabled = false;
    }

    protected override void OnDisable() { if (aro != null) aro.gameObject.SetActive(false); base.OnDisable(); }
    void OnDestroy() { if (aro != null) Destroy(aro.gameObject); }

    protected override void AlReaparecer()
    {
        Vector3 p;
        if (ZonaLago.AguaAleatoria(home, 26f, 1.0f, out p)) { p.y = Mathf.Clamp(ZonaLago.Nivel - 0.55f, ZonaLago.Suelo(p) + 0.3f, ZonaLago.Nivel - 0.2f); transform.position = p; }
        if (pos != null) for (int i = 0; i < pos.Length; i++) pos[i] = transform.position - heading * espaciado * i;
        tCarga = -1f; tDescarga = -1f; sigDescarga = Time.time + 2f;
    }

    protected override Vector3 DondeSoltar() { return segmentos[0].position; }

    void Update()
    {
        if (muriendo || pos == null) return;
        BuscarJugador();
        float dt = Time.deltaTime;
        Vector3 cab = pos[0];
        bool reac = Reacciona;
        float dJ = jug != null ? Vector3.Distance(new Vector3(jug.position.x, 0, jug.position.z), new Vector3(cab.x, 0, cab.z)) : 999f;

        // ---- carga y descarga ----
        if (tCarga >= 0f)
        {
            tCarga += dt;
            float k = Mathf.Clamp01(tCarga / carga);
            if (aro != null)
            {
                aro.gameObject.SetActive(true);
                float r = Mathf.Lerp(radioDescarga, 2f, k);
                aro.position = new Vector3(cab.x, ZonaLago.Nivel + 0.05f, cab.z); aro.localScale = new Vector3(r, 1f, r);
                aroR.GetPropertyBlock(mpb); mpb.SetColor("_BaseColor", new Color(0.2f, 0.9f, 1f, 0.25f + 0.35f * k)); aroR.SetPropertyBlock(mpb);
            }
            if (chispas != null && Time.time >= sigChispa) { sigChispa = Time.time + 0.12f; chispas.transform.position = cab + Vector3.up * 0.3f; chispas.Emit(3); }
            if (luz != null) { luz.enabled = true; luz.intensity = Mathf.Min(1.2f, 0.9f * k); }
            if (tCarga >= carga) { tCarga = -1f; Descargar(cab, dJ); }
        }
        else if (tDescarga >= 0f)
        {
            tDescarga += dt;
            float k = tDescarga / 0.3f;
            if (aro != null)
            {
                float r = radioDescarga * Mathf.Lerp(0.5f, 1f, k);
                aro.localScale = new Vector3(r, 1f, r);
                aroR.GetPropertyBlock(mpb); mpb.SetColor("_BaseColor", new Color(0.6f, 1f, 1f, 0.7f * (1f - k))); aroR.SetPropertyBlock(mpb);
            }
            if (luz != null) luz.intensity = Mathf.Min(1.2f, 1.2f * (1f - k));
            if (Time.time >= sigJitter) { sigJitter = Time.time + 0.05f; Rayos(cab, true); }
            if (tDescarga >= 0.3f)
            {
                tDescarga = -1f;
                if (aro != null) aro.gameObject.SetActive(false);
                if (luz != null) { luz.intensity = 0f; luz.enabled = false; }
                foreach (var r in rayos) if (r != null) r.enabled = false;
            }
        }
        else if (reac && dJ < alcanceAviso && Time.time >= sigDescarga)
        {
            tCarga = 0f;
        }

        // ---- movimiento ----
        float vel = tCarga >= 0f ? 0.4f : (tDescarga >= 0f ? 0.8f : velocidad);
        if (reac && dJ < 22f && tCarga < 0f)
        {
            if (Time.time >= sigAgua)
            {
                sigAgua = Time.time + 0.5f;
                Vector3 p; if (ZonaLago.AguaCercana(jug.position, 0.8f, out p)) objetivoJ = p; else objetivoJ = home;
            }
            destino = objetivoJ;
            if (dJ < 4f) vel = velocidad * 0.5f;
        }
        else if (Time.time >= sigDestino || (destino - cab).sqrMagnitude < 2.25f)
        {
            sigDestino = Time.time + Random.Range(5f, 9f);
            Vector3 p; if (ZonaLago.AguaAleatoria(home, 26f, 0.9f, out p)) destino = p;
        }
        Vector3 hacia = destino - cab; hacia.y = 0;
        if (hacia.sqrMagnitude > 0.01f) heading = Vector3.RotateTowards(heading, hacia.normalized, 1.7f * dt, 0f);
        heading.y = 0; heading.Normalize();
        Vector3 sig = cab + heading * vel * dt;
        if (ZonaLago.Profundidad(sig) < 0.6f)
        {
            Vector3 c = home - cab; c.y = 0;
            heading = Vector3.RotateTowards(heading, c.normalized, 3f * dt, 0f); heading.y = 0; heading.Normalize();
            sigDestino = 0f;
        }
        else cab = sig;
        cab.y = Mathf.Clamp(ZonaLago.Nivel - 0.55f + Mathf.Sin(Time.time * 0.8f) * 0.1f, ZonaLago.Suelo(cab) + 0.3f, ZonaLago.Nivel - 0.2f);
        pos[0] = cab;

        // ---- cuerpo segmentado ----
        transform.position = cab;
        for (int i = 1; i < pos.Length; i++)
        {
            Vector3 d = pos[i] - pos[i - 1];
            if (d.sqrMagnitude < 1e-6f) d = -heading;
            pos[i] = pos[i - 1] + d.normalized * espaciado;
            pos[i].y = Mathf.Lerp(pos[i].y, pos[i - 1].y, 0.2f);
        }
        for (int i = 0; i < pos.Length; i++)
        {
            Vector3 dir = i == 0 ? heading : (pos[i - 1] - pos[i]).normalized;
            Vector3 lado = Vector3.Cross(Vector3.up, dir);
            Vector3 vis = pos[i] + lado * Mathf.Sin(Time.time * 4f - i * 0.6f) * 0.07f * Mathf.Min(i, 5) / 5f;
            segmentos[i].position = vis;
            if (dir.sqrMagnitude > 1e-6f) segmentos[i].rotation = Quaternion.LookRotation(dir);
        }
    }

    void Descargar(Vector3 cab, float dJ)
    {
        sigDescarga = Time.time + cooldown;
        tDescarga = 0f; sigJitter = 0f;
        if (jug != null && vj != null && !vj.Muerto && dJ < radioDescarga)
        {
            vj.RecibirDanio(danio);
            var jc = jug.GetComponent<JugadorControl>(); if (jc != null) jc.Aturdir(aturdimiento);
            TemblorCamara.Temblar(0.4f, 0.05f);
            if (InventarioArmas.Instancia != null) InventarioArmas.Instancia.Mensaje("¡Descarga eléctrica! -" + Mathf.RoundToInt(danio), 1.5f);
            objetivoRayo = jug.position + Vector3.up * 1f; hayObjetivo = true;
        }
        else hayObjetivo = false;
        if (chispas != null) { chispas.transform.position = cab + Vector3.up * 0.3f; chispas.Emit(10); }
        Rayos(cab, true);
    }

    Vector3 objetivoRayo; bool hayObjetivo;

    // arcos de rayo en zig-zag desde la cabeza (un rayo va al Jugador si fue alcanzado)
    void Rayos(Vector3 cab, bool on)
    {
        for (int r = 0; r < rayos.Length; r++)
        {
            var lr = rayos[r]; if (lr == null) continue;
            lr.enabled = on; lr.positionCount = 9;
            Vector3 ini = cab + Vector3.up * 0.2f, fin;
            if (r == 0 && hayObjetivo) fin = objetivoRayo;
            else
            {
                float a = Random.Range(0f, 360f) * Mathf.Deg2Rad, rad = Random.Range(0.6f, 1f) * radioDescarga;
                fin = cab + new Vector3(Mathf.Sin(a) * rad, 0, Mathf.Cos(a) * rad); fin.y = ZonaLago.Nivel + 0.2f;
            }
            for (int i = 0; i < 9; i++)
            {
                float k = i / 8f;
                Vector3 p = Vector3.Lerp(ini, fin, k) + (i == 0 || i == 8 ? Vector3.zero : Random.insideUnitSphere * 0.35f);
                lr.SetPosition(i, p);
            }
        }
    }
}
