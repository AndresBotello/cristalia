using System.Collections.Generic;
using UnityEngine;

// Recompensa de los 3 obeliscos: mejora el dron y lanza una tormenta de cristales (una sola vez).
public class RecompensaObeliscos : MonoBehaviour
{
    static bool lanzada;
    bool pendiente; float tTormenta;

    void Awake() { lanzada = false; pendiente = false; }
    void OnEnable() { ObeliscoMundo.Completo += Lanzar; }
    void OnDisable() { ObeliscoMundo.Completo -= Lanzar; }

    void Lanzar()
    {
        if (lanzada) return;
        lanzada = true;
        var d = FindObjectOfType<DronCompanero>();
        if (d != null) d.Mejorar();
        pendiente = true; tTormenta = Time.time + 3f;   // deja leer "El planeta ha respondido"
    }

    void Update()
    {
        if (pendiente && Time.time >= tTormenta)
        {
            pendiente = false;
            if (TormentaCristales.Instancia != null) TormentaCristales.Instancia.Iniciar();
        }
    }
}

public class TormentaCristales : MonoBehaviour
{
    public static TormentaCristales Instancia;

    public GameObject plantilla;
    public Material matEfecto;
    public float duracion = 60f, intervalo = 1.5f, alturaCaida = 40f, vidaCristal = 90f;
    public int maxCristales = 40;
    public float oscurecer = 0.3f;

    bool activa, terminada, avisoFin;
    float t, sig, k;
    int generados;
    AuroraCielo aurora; CicloDiaNoche ciclo; float alfaOriginal;
    Terrain terr;
    readonly List<Vector3> caidos = new List<Vector3>();

    void Awake() { Instancia = this; activa = false; terminada = false; if (plantilla != null) plantilla.SetActive(false); }

    public void Iniciar()
    {
        if (activa || terminada) return;
        activa = true; t = 0f; sig = 0f; generados = 0; avisoFin = false;
        terr = Terrain.activeTerrain;
        aurora = FindObjectOfType<AuroraCielo>(); ciclo = FindObjectOfType<CicloDiaNoche>();
        if (aurora != null) alfaOriginal = aurora.alfaMax;
        if (InventarioArmas.Instancia != null) InventarioArmas.Instancia.Mensaje("¡Cuidado! Una tormenta de cristales se acerca: busca refugio", 4f);
    }

    void Update()
    {
        if (!activa) return;
        float dt = Time.deltaTime;
        t += dt;
        k = Mathf.Clamp01(t / 3f) * Mathf.Clamp01((duracion + 3f - t) / 3f);

        if (aurora != null) { aurora.alfaMax = Mathf.Lerp(alfaOriginal, 0.35f, k); aurora.factorMin = 0.55f * k; }

        if (t < duracion && generados < maxCristales)
        {
            sig -= dt;
            if (sig <= 0f)
            {
                if (Lanzar()) { generados++; sig += intervalo; } else sig = 0.2f;
            }
        }
        if (!avisoFin && t >= duracion)
        {
            avisoFin = true;
            if (InventarioArmas.Instancia != null) InventarioArmas.Instancia.Mensaje("La tormenta de cristales ha pasado", 3f);
        }
        if (t >= duracion + 3f)
        {
            activa = false; terminada = true; k = 0f;
            if (aurora != null) { aurora.alfaMax = alfaOriginal; aurora.factorMin = 0f; }
        }
    }

    // cielo un poco más oscuro (se aplica después de CicloDiaNoche, que fija los valores cada frame)
    void LateUpdate()
    {
        if (!activa || k <= 0.001f) return;
        float f = 1f - oscurecer * k;
        var a = RenderSettings.ambientLight; RenderSettings.ambientLight = new Color(a.r * f, a.g * f, a.b * f, a.a);
        var fc = RenderSettings.fogColor; RenderSettings.fogColor = new Color(fc.r * f, fc.g * f, fc.b * f, fc.a);
        if (ciclo != null)
        {
            if (ciclo.luzSol != null) ciclo.luzSol.intensity *= f;
            if (ciclo.skybox != null && ciclo.skybox.HasProperty("_Exposure")) ciclo.skybox.SetFloat("_Exposure", ciclo.skybox.GetFloat("_Exposure") * f);
        }
    }

    // ---- caída de un cristal ----
    bool Lanzar()
    {
        Vector3 p;
        if (!Punto(out p) || plantilla == null) return false;
        var go = Instantiate(plantilla, new Vector3(p.x, p.y + alturaCaida, p.z), Quaternion.Euler(0, Random.Range(0f, 360f), 0));
        go.name = "CristalTormenta"; go.SetActive(true);
        var c = go.GetComponent<CristalTormenta>();
        if (c != null) { c.destinoY = p.y; c.vida = vidaCristal; c.matEfecto = matEfecto; }
        caidos.Add(p);
        return true;
    }

    float Suelo(float x, float z) { return terr.SampleHeight(new Vector3(x, 0, z)) + terr.transform.position.y; }

    bool Punto(out Vector3 pos)
    {
        pos = Vector3.zero;
        if (terr == null) return false;
        var td = terr.terrainData; var tp = terr.transform.position;
        var enemigos = new List<Transform>();
        foreach (var a in FindObjectsOfType<Acechador>()) enemigos.Add(a.transform);
        foreach (var g in FindObjectsOfType<Guardian>()) enemigos.Add(g.transform);
        for (int i = 0; i < 80; i++)
        {
            float x = Random.Range(-88f, 88f), z = Random.Range(-88f, 88f);
            float h = Suelo(x, z);
            if (h < 2.9f) continue;                                                              // lago
            if (td.GetSteepness((x - tp.x) / td.size.x, (z - tp.z) / td.size.z) > 35f) continue;
            if (Mathf.Abs(x + 24f) < 30f && Mathf.Abs(z - 48f) < 44f) continue;                  // nave
            if ((x + 56f) * (x + 56f) + (z - 26f) * (z - 26f) < 26f * 26f) continue;             // portal
            if (Charco.Cerca(new Vector3(x, 0, z), 1.2f)) continue;
            var p = new Vector3(x, h, z);
            bool ok = true;
            foreach (var e in enemigos) { Vector3 d = e.position - p; d.y = 0; if (d.magnitude < 3.5f) { ok = false; break; } }
            if (!ok) continue;
            foreach (var q in caidos) { Vector3 d = q - p; d.y = 0; if (d.magnitude < 2.5f) { ok = false; break; } }
            if (!ok) continue;
            foreach (var c in Physics.OverlapSphere(p + Vector3.up * 1.3f, 1.0f, ~0, QueryTriggerInteraction.Ignore))
            { if (c is TerrainCollider) continue; ok = false; break; }
            if (!ok) continue;
            pos = p; return true;
        }
        return false;
    }
}

// Cristal de la tormenta: cae, brilla (emisión 1.0), se recoge con el Jugador y desaparece a los 90 s.
public class CristalTormenta : MonoBehaviour
{
    public float destinoY, vida = 90f;
    public bool sinLuz;                 // drops de criaturas: sin destello de luz
    public Material matEfecto;
    public Collider disparador;
    public TrailRenderer estela;

    float v = 15f, tLand;
    bool cayendo = true, activo, recogido;
    Vector3 escalaBase;

    void Start() { escalaBase = transform.localScale; }

    void Update()
    {
        float dt = Time.deltaTime;
        if (cayendo)
        {
            v = Mathf.Min(v + 25f * dt, 45f);
            var p = transform.position; p.y -= v * dt;
            if (p.y <= destinoY)
            {
                p.y = destinoY; cayendo = false; activo = true;
                transform.position = p;
                if (disparador != null) disparador.enabled = true;
                if (estela != null) estela.emitting = false;
                Impacto(p);
            }
            else transform.position = p;
            return;
        }
        tLand += dt;
        transform.Rotate(0, 40f * dt, 0, Space.World);
        float resta = vida - tLand;
        if (resta <= 3f) transform.localScale = escalaBase * Mathf.Clamp01(resta / 3f);
        if (resta <= 0f) Destroy(gameObject);
    }

    void OnTriggerEnter(Collider otro)
    {
        if (!activo || recogido || !otro.CompareTag("Player")) return;
        recogido = true;
        if (CristalRecogible.AlRecoger != null) CristalRecogible.AlRecoger();      // +3 cargas a la pistola
        if (ContadorCristales.Instancia != null) ContadorCristales.Instancia.SumarExtra();
        Rafaga(transform.position + Vector3.up * 0.6f, 14, 3.5f);
        Destroy(gameObject);
    }

    void Impacto(Vector3 pos)
    {
        Rafaga(pos + Vector3.up * 0.3f, sinLuz ? 6 : 16, 4f);
        if (sinLuz) return;
        var l = new GameObject("DestelloImpacto"); l.transform.position = pos + Vector3.up * 0.8f;
        var luz = l.AddComponent<Light>(); luz.type = LightType.Point; luz.color = new Color(0.4f, 1f, 1f); luz.intensity = 1.2f; luz.range = 5f; luz.shadows = LightShadows.None;
        Destroy(l, 0.2f);
    }

    void Rafaga(Vector3 pos, int n, float vel)
    {
        var go = new GameObject("EfectoCristalTormenta"); go.transform.position = pos;
        var ps = go.AddComponent<ParticleSystem>(); ps.Stop();
        var m = ps.main; m.duration = 1f; m.loop = false; m.startLifetime = 0.7f; m.startSpeed = vel; m.startSize = 0.16f;
        m.startColor = new Color(0.4f, 1f, 1f, 1f); m.gravityModifier = 0.3f; m.maxParticles = 20;
        var em = ps.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Mathf.Min(n, 20)) });
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.25f;
        var col = ps.colorOverLifetime; col.enabled = true; var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var r = go.GetComponent<ParticleSystemRenderer>();
        if (matEfecto != null) r.sharedMaterial = matEfecto;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ps.Play(); Destroy(go, 1.5f);
    }
}
