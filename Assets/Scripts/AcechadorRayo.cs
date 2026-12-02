using UnityEngine;

// Los Acechadores, mientras persiguen al Jugador, cargan y lanzan un rayo cada pocos segundos.
[RequireComponent(typeof(Acechador))]
public class AcechadorRayo : MonoBehaviour
{
    public float alcanceMin = 4f, alcanceMax = 16f;
    public float intervaloMin = 4f, intervaloMax = 7f;
    public float aviso = 0.6f;          // tiempo de carga (línea fina) antes del rayo
    public float danio = 8f;

    static Material mat;
    static AudioClip zap;

    Acechador ac; Vida vida; Transform jug; Vida vj; LineRenderer lr; AudioSource fuente;
    float sig, tDisparo, tFin;
    bool apuntando;
    readonly Vector3[] pts = new Vector3[7];

    void Awake()
    {
        ac = GetComponent<Acechador>(); vida = GetComponent<Vida>();
        if (mat == null)
        {
            var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit"); if (sh == null) sh = Shader.Find("Sprites/Default");
            mat = new Material(sh); mat.SetColor("_BaseColor", new Color(1f, 0.3f, 0.45f, 1f)); mat.color = new Color(1f, 0.3f, 0.45f, 1f);
        }
        var g = new GameObject("RayoEnemigo"); g.transform.SetParent(transform, false);
        lr = g.AddComponent<LineRenderer>(); lr.useWorldSpace = true; lr.positionCount = pts.Length; lr.sharedMaterial = mat;
        lr.startColor = lr.endColor = new Color(1f, 0.3f, 0.45f, 1f); lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; lr.enabled = false;
        fuente = gameObject.AddComponent<AudioSource>(); fuente.playOnAwake = false; fuente.spatialBlend = 1f; fuente.minDistance = 6f; fuente.volume = 0.6f;
        if (zap == null) zap = CrearZap();
    }

    void Start() { sig = Time.time + Random.Range(intervaloMin, intervaloMax); }

    Vector3 Origen() { return (ac.cabeza != null ? ac.cabeza.position : transform.position + Vector3.up * 1f) + Vector3.up * 0.1f; }

    bool Vision(Vector3 o, Vector3 a)
    {
        Vector3 d = a - o; float dist = d.magnitude;
        if (Physics.Raycast(o, d / dist, out RaycastHit h, dist, ~0, QueryTriggerInteraction.Ignore))
        {
            if (h.collider.transform.IsChildOf(transform)) return true;
            if (jug != null && h.collider.transform.IsChildOf(jug)) return true;
            return false;
        }
        return true;
    }

    void Update()
    {
        if (vida == null || vida.Muerto) { Cancelar(); return; }
        if (jug == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player"); if (p == null) return;
            jug = p.transform; vj = p.GetComponent<Vida>();
        }
        if (vj != null && vj.Muerto) { Cancelar(); return; }

        // rayo ya lanzado: se muestra un instante
        if (tFin > 0f)
        {
            if (Time.time >= tFin) { tFin = 0f; lr.enabled = false; }
            else Zigzag(Origen(), jug.position + Vector3.up * 1f, 0.25f, 0.14f);
            return;
        }

        if (!ac.Persiguiendo) { Cancelar(); return; }

        Vector3 o = Origen(), a = jug.position + Vector3.up * 1f;
        Vector3 hz = jug.position - transform.position; hz.y = 0;
        float dist = hz.magnitude;

        if (!apuntando)
        {
            if (Time.time >= sig && dist >= alcanceMin && dist <= alcanceMax && Vision(o, a)) { apuntando = true; tDisparo = Time.time + aviso; }
            return;
        }
        if (dist > alcanceMax + 3f || !Vision(o, a)) { Cancelar(); sig = Time.time + 1.5f; return; }

        if (Time.time < tDisparo)
        {
            // carga: línea fina que parpadea
            lr.enabled = Mathf.Repeat(Time.time * 14f, 1f) < 0.7f;
            lr.widthMultiplier = 0.02f;
            Zigzag(o, a, 0f, 0.02f);
            return;
        }
        // disparo
        apuntando = false; sig = Time.time + Random.Range(intervaloMin, intervaloMax); tFin = Time.time + 0.15f;
        lr.enabled = true; lr.widthMultiplier = 0.12f;
        if (vj != null) vj.RecibirDanio(danio);
        if (fuente != null && zap != null) fuente.PlayOneShot(zap, 0.8f);
        var l = new GameObject("DestelloRayo"); l.transform.position = a;
        var luz = l.AddComponent<Light>(); luz.type = LightType.Point; luz.color = new Color(1f, 0.35f, 0.5f); luz.intensity = 1.2f; luz.range = 5f; luz.shadows = LightShadows.None;
        Destroy(l, 0.15f);
    }

    void Zigzag(Vector3 o, Vector3 a, float jitter, float ancho)
    {
        for (int i = 0; i < pts.Length; i++)
        {
            float f = (float)i / (pts.Length - 1);
            Vector3 p = Vector3.Lerp(o, a, f);
            if (i > 0 && i < pts.Length - 1) p += Random.insideUnitSphere * jitter;
            pts[i] = p;
        }
        lr.SetPositions(pts);
    }

    void Cancelar() { apuntando = false; if (tFin <= 0f && lr != null) lr.enabled = false; }

    static AudioClip CrearZap()
    {
        int sr = 22050, n = (int)(sr * 0.28f); var d = new float[n]; var rnd = new System.Random(11); float ph = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n; float f = Mathf.Lerp(1800f, 300f, t); ph += f / sr;
            float ruido = (float)(rnd.NextDouble() * 2 - 1);
            d[i] = (Mathf.Sign(Mathf.Sin(ph * 6.2832f)) * 0.35f + ruido * 0.5f) * Mathf.Pow(1f - t, 1.5f) * 0.6f;
        }
        var c = AudioClip.Create("ZapEnemigo", n, 1, sr, false); c.SetData(d, 0); return c;
    }
}
