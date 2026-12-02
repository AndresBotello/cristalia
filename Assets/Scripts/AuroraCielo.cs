using UnityEngine;

// Aurora boreal ondulante y estrellas fugaces; solo de noche (según CicloDiaNoche).
public class AuroraCielo : MonoBehaviour
{
    public MeshRenderer[] bandas;
    public Color[] colores;
    public Material matMeteoro;
    public float alfaMax = 0.25f;
    public float factorMin;   // la tormenta de cristales la hace visible
    public Vector2 intervalo = new Vector2(20f, 40f);

    const int NC = 48, NR = 6;
    Mesh[] mallas; Vector3[][] baseV; Color[][] cols; float[] fases;
    CicloDiaNoche ciclo; float factor, tMeteoro;
    Transform meteoro; TrailRenderer rastro; Vector3 vMet; float vidaMet;

    void Start()
    {
        ciclo = FindObjectOfType<CicloDiaNoche>();
        mallas = new Mesh[bandas.Length]; baseV = new Vector3[bandas.Length][]; cols = new Color[bandas.Length][]; fases = new float[bandas.Length];
        for (int b = 0; b < bandas.Length; b++)
        {
            float L = 190f, H = 38f;
            var vs = new Vector3[(NC + 1) * (NR + 1)]; var ts = new int[NC * NR * 6]; var uv = new Vector2[vs.Length];
            for (int j = 0; j <= NR; j++)
                for (int i = 0; i <= NC; i++)
                {
                    float u = (float)i / NC, v = (float)j / NR;
                    vs[j * (NC + 1) + i] = new Vector3((u - 0.5f) * L, v * H, -Mathf.Sin(u * Mathf.PI) * 14f);
                    uv[j * (NC + 1) + i] = new Vector2(u, v);
                }
            int k = 0;
            for (int j = 0; j < NR; j++)
                for (int i = 0; i < NC; i++)
                {
                    int a = j * (NC + 1) + i, bb = a + 1, c = a + NC + 1, d = c + 1;
                    ts[k++] = a; ts[k++] = c; ts[k++] = bb; ts[k++] = bb; ts[k++] = c; ts[k++] = d;
                }
            var m = new Mesh(); m.vertices = vs; m.triangles = ts; m.uv = uv; m.RecalculateNormals(); m.MarkDynamic();
            mallas[b] = m; baseV[b] = vs; cols[b] = new Color[vs.Length]; fases[b] = Random.Range(0f, 6.28f);
            bandas[b].GetComponent<MeshFilter>().sharedMesh = m;
        }
        tMeteoro = Random.Range(intervalo.x, intervalo.y);
        var g = new GameObject("EstrellaFugaz"); g.transform.SetParent(transform, false);
        rastro = g.AddComponent<TrailRenderer>(); rastro.time = 0.6f; rastro.startWidth = 0.9f; rastro.endWidth = 0f; rastro.material = matMeteoro;
        rastro.startColor = new Color(0.85f, 0.92f, 1f, 0.9f); rastro.endColor = new Color(0.5f, 0.7f, 1f, 0f);
        rastro.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; rastro.emitting = false;
        meteoro = g.transform;
    }

    void Update()
    {
        float f = 0f;
        if (ciclo != null) f = Mathf.Clamp01(ciclo.factorNoche.Evaluate(Mathf.Repeat(0.25f + EstadoMundo.Hora, 1f)));
        f = Mathf.Max(f, factorMin);
        factor = f;
        float t = Time.time;
        for (int b = 0; b < bandas.Length; b++)
        {
            bool on = f > 0.03f;
            if (bandas[b].enabled != on) bandas[b].enabled = on;
            if (!on) continue;
            var vs = new Vector3[baseV[b].Length]; var cs = cols[b];
            for (int j = 0; j <= NR; j++)
                for (int i = 0; i <= NC; i++)
                {
                    int id = j * (NC + 1) + i; float v = (float)j / NR, u = (float)i / NC;
                    Vector3 p = baseV[b][id];
                    p.z += Mathf.Sin(i * 0.25f + t * 0.3f + fases[b]) * 9f * v;
                    p.y += Mathf.Sin(i * 0.4f + t * 0.5f + fases[b]) * 2f * v;
                    vs[id] = p;
                    float vert = Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp01(v * 0.92f + 0.04f)), 1.3f);
                    float borde = Mathf.Sin(Mathf.PI * u);
                    float onda = 0.65f + 0.35f * Mathf.Sin(i * 0.35f + t * 0.6f + fases[b]);
                    var c = colores[b]; c.a = alfaMax * vert * borde * onda * f; cs[id] = c;
                }
            mallas[b].vertices = vs; mallas[b].colors = cs; mallas[b].RecalculateBounds();
        }
        // estrella fugaz
        if (vidaMet > 0f)
        {
            vidaMet -= Time.deltaTime; meteoro.position += vMet * Time.deltaTime;
            if (vidaMet <= 0f) rastro.emitting = false;
        }
        else if (f > 0.6f)
        {
            tMeteoro -= Time.deltaTime;
            if (tMeteoro <= 0f)
            {
                tMeteoro = Random.Range(intervalo.x, intervalo.y);
                Vector3 ini = new Vector3(Random.Range(-90f, 90f), Random.Range(75f, 100f), Random.Range(-90f, 90f));
                Vector3 dir = new Vector3(Random.Range(-1f, 1f), -0.35f, Random.Range(-1f, 1f)).normalized;
                rastro.Clear(); meteoro.position = ini; vMet = dir * 110f; vidaMet = 1.1f; rastro.emitting = true;
            }
        }
    }
}
