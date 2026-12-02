using UnityEngine;

// Enemigo a distancia: mantiene la distancia y escupe bolas de ácido que envenenan.
public class EscupidorAcido : MonoBehaviour
{
    public Vector3 hogar;
    public float rangoDeteccion = 30f, distMin = 9f, distMax = 16f, velocidad = 3.2f;
    public float cadencia = 2.4f, danio = 8f, radioGuarida = 22f;

    Transform jugador; Vida vJug, vida; Material matSaco;
    float sigDisparo, cargando, cambioLado, lado = 1f, espera, fase;
    Vector3 destino; bool tieneDestino;
    Transform cuerpoVis; Transform[] patas;
    static readonly float[] angulosMov = { 0f, 35f, -35f, 70f, -70f, 110f, -110f };
    Terrain terreno;
    static readonly Color verde = new Color(0.5f, 1f, 0.2f);

    public static GameObject Crear(Vector3 pos, Vector3 hogar)
    {
        var g = new GameObject("Escupidor");
        g.transform.position = pos;
        var piel = EnemigosUtil.Mat(new Color(0.22f, 0.3f, 0.12f));
        var oscuro = EnemigosUtil.Mat(new Color(0.1f, 0.14f, 0.07f));
        var saco = EnemigosUtil.MatUnico(verde, 2f);
        var vis = new GameObject("Vis").transform; vis.SetParent(g.transform, false);
        EnemigosUtil.Prim(PrimitiveType.Sphere, vis, new Vector3(0, 0.7f, 0), new Vector3(0.95f, 0.75f, 1.3f), piel);
        EnemigosUtil.Prim(PrimitiveType.Sphere, vis, new Vector3(0, 1.0f, -0.45f), new Vector3(0.7f, 0.7f, 0.7f), saco);
        EnemigosUtil.Prim(PrimitiveType.Sphere, vis, new Vector3(0, 0.85f, 0.75f), new Vector3(0.55f, 0.45f, 0.55f), piel);
        EnemigosUtil.Prim(PrimitiveType.Sphere, vis, new Vector3(0.17f, 1.0f, 0.98f), Vector3.one * 0.12f, EnemigosUtil.Mat(Color.yellow, 2f));
        EnemigosUtil.Prim(PrimitiveType.Sphere, vis, new Vector3(-0.17f, 1.0f, 0.98f), Vector3.one * 0.12f, EnemigosUtil.Mat(Color.yellow, 2f));
        var patas = new Transform[4];
        for (int i = 0; i < 4; i++)
        {
            var pv = new GameObject("Pata" + i).transform; pv.SetParent(vis, false);
            pv.localPosition = new Vector3((i % 2 == 0 ? -1 : 1) * 0.45f, 0.5f, (i < 2 ? 0.4f : -0.4f));
            EnemigosUtil.Prim(PrimitiveType.Cube, pv, new Vector3(0, -0.25f, 0), new Vector3(0.14f, 0.55f, 0.14f), oscuro);
            patas[i] = pv;
        }
        var cc = g.AddComponent<CapsuleCollider>(); cc.center = new Vector3(0, 0.7f, 0); cc.radius = 0.6f; cc.height = 1.5f;
        var v = g.AddComponent<Vida>(); v.vidaMax = v.vida = 70f; v.regeneracionPorSegundo = 0f;
        var e = g.AddComponent<EscupidorAcido>();
        e.hogar = hogar; e.vida = v; e.matSaco = saco; e.cuerpoVis = vis; e.patas = patas;
        e.fase = Random.value * 6f; e.cadencia += Random.Range(-0.3f, 0.3f);
        e.terreno = Terrain.activeTerrain;
        v.AlMorir += e.AlMorir;
        return g;
    }

    void AlMorir(Vida v)
    {
        EfectosRuntime.Rafaga(transform.position + Vector3.up * 0.8f, verde, new Color(0.2f, 0.4f, 0.1f, 0f), 30, 0.3f, 4f, 0.9f, false, 1f, 0.5f);
        EnemigosUtil.Sonido(EfectosRuntime.Siseo(), transform.position, 0.7f);
    }

    bool Valido(Vector3 p)
    {
        if (Mathf.Abs(p.x) > 94f || Mathf.Abs(p.z) > 94f) return false;
        if (EnemigosUtil.Suelo(p) < 2.7f) return false;
        if (Charco.Cerca(p, 1.2f)) return false;
        if (terreno != null)
        {
            var td = terreno.terrainData; var tp = terreno.transform.position;
            if (td.GetSteepness((p.x - tp.x) / td.size.x, (p.z - tp.z) / td.size.z) > 32f) return false;
        }
        float h = EnemigosUtil.Suelo(p);
        int n = Physics.OverlapSphereNonAlloc(new Vector3(p.x, h + 1f, p.z), 0.6f, buf, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var c = buf[i];
            if (c is TerrainCollider) continue;
            if (c.transform.IsChildOf(transform)) continue;
            return false;
        }
        return true;
    }
    static readonly Collider[] buf = new Collider[8];
    Vector3 dirCache, dirBase; float tDir;

    // Avanza en la dirección deseada probando ángulos alternativos
    bool Mover(Vector3 dir, float vel, float dt)
    {
        dir.y = 0; if (dir.sqrMagnitude < 0.0001f) return false; dir.Normalize();
        if (Time.time < tDir && Vector3.Dot(dir, dirBase) > 0.7f)
        {
            Vector3 q = transform.position + dirCache * vel * dt; q.y = EnemigosUtil.Suelo(q);
            transform.position = q;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dirCache), 1f - Mathf.Exp(-8f * dt));
            return true;
        }
        foreach (float a in angulosMov)
        {
            Vector3 d = Quaternion.Euler(0, a, 0) * dir;
            Vector3 p = transform.position + d * (vel * dt + 0.5f);
            if (!Valido(p)) continue;
            Vector3 np = transform.position + d * vel * dt; np.y = EnemigosUtil.Suelo(np);
            transform.position = np; dirCache = d; dirBase = dir; tDir = Time.time + 0.2f;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), 1f - Mathf.Exp(-8f * dt));
            return true;
        }
        return false;
    }

    void Update()
    {
        float dt = Time.deltaTime; if (dt <= 0f) return;
        if (vida != null && vida.Muerto) return;
        if (jugador == null) jugador = EnemigosUtil.BuscarJugador(out vJug);
        bool vivoJ = jugador != null && (vJug == null || !vJug.Muerto);
        bool hostil = EstadoJuego.misionAceptada && vivoJ;
        Vector3 aj = vivoJ ? jugador.position - transform.position : Vector3.zero; aj.y = 0;
        float dist = aj.magnitude;
        bool combate = hostil && dist < rangoDeteccion && Vector3.Distance(jugador.position, hogar) < radioGuarida + 30f;
        bool mueve = false;

        if (combate)
        {
            Vector3 mirar = aj.normalized;
            cambioLado -= dt; if (cambioLado <= 0f) { cambioLado = Random.Range(2f, 4f); lado = Random.value < 0.5f ? -1f : 1f; }
            Vector3 dir;
            if (dist < distMin) dir = -mirar + Vector3.Cross(Vector3.up, mirar) * lado * 0.4f;
            else if (dist > distMax) dir = mirar;
            else dir = Vector3.Cross(Vector3.up, mirar) * lado;
            if (Vector3.Distance(transform.position, hogar) > radioGuarida && dist > distMin) dir = (hogar - transform.position);
            mueve = Mover(dir, velocidad, dt);
            if (!mueve) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(mirar), 1f - Mathf.Exp(-8f * dt));
            else if (dist < distMax + 3f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(mirar), 1f - Mathf.Exp(-6f * dt));

            // disparo con aviso
            if (cargando > 0f)
            {
                cargando -= dt;
                if (matSaco != null) matSaco.SetColor("_EmissionColor", verde * (2f + 3f * (1f - cargando / 0.6f)));
                if (cargando <= 0f) Disparar();
            }
            else if (Time.time >= sigDisparo && dist < 26f && ConLinea()) { cargando = 0.6f; sigDisparo = Time.time + cadencia; }
        }
        else
        {
            cargando = 0f;
            espera -= dt;
            if (tieneDestino)
            {
                Vector3 d = destino - transform.position; d.y = 0;
                if (d.magnitude < 1f || !Mover(d, velocidad * 0.5f, dt)) { tieneDestino = false; espera = Random.Range(2f, 5f); }
                else mueve = true;
            }
            else if (espera <= 0f)
            {
                for (int i = 0; i < 10; i++)
                {
                    float a = Random.value * 6.283f; float r = Random.Range(4f, radioGuarida * 0.8f);
                    Vector3 p = hogar + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * r;
                    if (Valido(p)) { destino = p; tieneDestino = true; break; }
                }
                if (!tieneDestino) espera = 3f;
            }
        }
        Animar(mueve);
    }

    bool ConLinea()
    {
        Vector3 o = transform.position + Vector3.up * 1.1f;
        Vector3 d = jugador.position + Vector3.up * 1f - o; float L = d.magnitude;
        if (Physics.Raycast(o, d / L, out RaycastHit h, L, ~0, QueryTriggerInteraction.Ignore))
            return h.collider.transform.IsChildOf(jugador) || h.collider.transform.IsChildOf(transform);
        return true;
    }

    void Disparar()
    {
        if (matSaco != null) matSaco.SetColor("_EmissionColor", verde * 2f);
        Vector3 o = transform.position + transform.forward * 0.8f + Vector3.up * 1.2f;
        Vector3 objetivo = jugador.position + Vector3.up * 1f;
        ProyectilAcido.Lanzar(o, (objetivo - o).normalized * 15f, danio, jugador, transform);
        EnemigosUtil.Sonido(EfectosRuntime.Siseo(), o, 0.5f);
    }

    void Animar(bool mueve)
    {
        float t = Time.time * 7f + fase;
        for (int i = 0; i < patas.Length; i++)
            patas[i].localRotation = mueve ? Quaternion.Euler(Mathf.Sin(t + (i % 3 == 0 ? 0f : Mathf.PI)) * 28f, 0, 0) : Quaternion.identity;
        cuerpoVis.localPosition = new Vector3(0, mueve ? Mathf.Abs(Mathf.Sin(t)) * 0.06f : Mathf.Sin(Time.time * 1.5f + fase) * 0.02f, 0);
    }
}

public class ProyectilAcido : MonoBehaviour
{
    Vector3 vel; float danio, vida = 3.2f; Transform jugador, dueno;

    public static void Lanzar(Vector3 pos, Vector3 vel, float danio, Transform jugador, Transform dueno)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.Destroy(g.GetComponent<Collider>());
        g.name = "ProyectilAcido";
        g.transform.position = pos; g.transform.localScale = Vector3.one * 0.38f;
        g.GetComponent<Renderer>().sharedMaterial = EnemigosUtil.Mat(new Color(0.5f, 1f, 0.2f), 3f);
        var l = new GameObject("Luz"); l.transform.SetParent(g.transform, false);
        var li = l.AddComponent<Light>(); li.color = new Color(0.5f, 1f, 0.2f); li.range = 5f; li.intensity = 1.5f;
        EfectosRuntime.Continuo(g.transform, Vector3.zero, new Color(0.5f, 1f, 0.2f, 0.8f), new Color(0.3f, 0.6f, 0.1f, 0f), 30f, 0.2f, 0.2f, 0.4f, true, 0.5f);
        var p = g.AddComponent<ProyectilAcido>(); p.vel = vel; p.danio = danio; p.jugador = jugador; p.dueno = dueno;
    }

    void Update()
    {
        float dt = Time.deltaTime; if (dt <= 0f) return;
        vida -= dt; if (vida <= 0f) { Destroy(gameObject); return; }
        Vector3 paso = vel * dt; float L = paso.magnitude;
        if (Physics.SphereCast(transform.position, 0.2f, paso / L, out RaycastHit h, L, ~0, QueryTriggerInteraction.Ignore))
        {
            if (h.collider.transform.IsChildOf(dueno)) { transform.position += paso; return; }
            if (h.collider.GetComponentInParent<Vida>() is Vida otro && !otro.esJugador) { transform.position += paso; return; }
            Impacto(h.point, jugador != null && h.collider.transform.IsChildOf(jugador));
            return;
        }
        transform.position += paso;
        if (transform.position.y < EnemigosUtil.Suelo(transform.position)) Impacto(transform.position, false);
    }

    void Impacto(Vector3 p, bool directo)
    {
        var v = jugador != null ? jugador.GetComponent<Vida>() : null;
        if (v != null && !v.Muerto && (directo || Vector3.Distance(p, jugador.position + Vector3.up) < 1.6f))
        {
            v.RecibirDanio(danio);
            Envenenado.Aplicar(jugador, 3f, 3f);
        }
        EfectosRuntime.Rafaga(p, new Color(0.5f, 1f, 0.2f), new Color(0.2f, 0.4f, 0.1f, 0f), 16, 0.2f, 3.5f, 0.6f, true, 1f, 0.3f);
        EnemigosUtil.Sonido(EfectosRuntime.Siseo(), p, 0.4f);
        Destroy(gameObject);
    }
}
