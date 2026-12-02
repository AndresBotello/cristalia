using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class CorazonMesh : MonoBehaviour
{
    [Header("Forma")]
    public float alto = 3f;
    public float grosor = 1.2f;
    [Range(16, 256)] public int puntos = 64;
    public float bisel = 0.15f;
    [Range(1, 8)] public int pasosBisel = 4;
    [Header("Latido")]
    public float escalaMax = 1.08f;
    public float periodo = 1.2f;

    Vector3 escalaBase = Vector3.one;
    bool baseGuardada;

    void OnEnable()
    {
        var mf = GetComponent<MeshFilter>();
        if (mf.sharedMesh == null) Generar();
    }

    void Start() { escalaBase = transform.localScale; baseGuardada = true; }

    void Update()
    {
        if (!Application.isPlaying) return;
        if (!baseGuardada) { escalaBase = transform.localScale; baseGuardada = true; }
        float f = 0.5f - 0.5f * Mathf.Cos(Time.time * Mathf.PI * 2f / Mathf.Max(0.1f, periodo)); // 0..1 suave
        transform.localScale = escalaBase * Mathf.Lerp(1f, escalaMax, f);
    }

    [ContextMenu("Generar malla")]
    public Mesh Generar()
    {
        var mesh = GenerarMalla(alto, grosor, puntos, bisel, pasosBisel);
        GetComponent<MeshFilter>().sharedMesh = mesh;
        return mesh;
    }

    public static Mesh GenerarMalla(float alto, float grosor, int n, float bisel, int nb)
    {
        // contorno: x = 16 sin^3 t ; y = 13 cos t - 5 cos 2t - 2 cos 3t - cos 4t
        var raw = new Vector2[n];
        for (int i = 0; i < n; i++)
        {
            float t = i * Mathf.PI * 2f / n;
            float s = Mathf.Sin(t);
            raw[i] = new Vector2(16f * s * s * s, 13f * Mathf.Cos(t) - 5f * Mathf.Cos(2f * t) - 2f * Mathf.Cos(3f * t) - Mathf.Cos(4f * t));
        }
        // centrar en su caja y escalar al alto pedido
        Vector2 mn = raw[0], mx = raw[0];
        foreach (var p in raw) { mn = Vector2.Min(mn, p); mx = Vector2.Max(mx, p); }
        Vector2 c0 = (mn + mx) / 2f; float k = alto / (mx.y - mn.y);
        var P = new Vector2[n];
        for (int i = 0; i < n; i++) P[i] = (raw[i] - c0) * k;
        // orientacion antihoraria (area con signo > 0)
        float area = 0; for (int i = 0; i < n; i++) { var a = P[i]; var b = P[(i + 1) % n]; area += a.x * b.y - b.x * a.y; }
        if (area < 0) System.Array.Reverse(P);

        float half = grosor / 2f; bisel = Mathf.Min(bisel, half * 0.9f);
        float razon = bisel / 1.5f; // reduccion radial del contorno en el bisel
        var V = new List<Vector3>(); var N = new List<Vector3>(); var UV = new List<Vector2>(); var T = new List<int>();

        // anillos: de la cara frontal (-z) a la trasera (+z)
        var zs = new List<float>(); var fs = new List<float>();
        for (int j = nb; j >= 0; j--) { float ph = j / (float)nb * Mathf.PI * 0.5f; fs.Add(1f - razon * (1f - Mathf.Cos(ph))); zs.Add(-(half - bisel) - bisel * Mathf.Sin(ph)); }
        for (int j = 0; j <= nb; j++) { float ph = j / (float)nb * Mathf.PI * 0.5f; fs.Add(1f - razon * (1f - Mathf.Cos(ph))); zs.Add((half - bisel) + bisel * Mathf.Sin(ph)); }
        int R = zs.Count; var ring = new int[R, n];
        for (int r = 0; r < R; r++) for (int i = 0; i < n; i++)
        { ring[r, i] = V.Count; V.Add(new Vector3(P[i].x * fs[r], P[i].y * fs[r], zs[r])); N.Add(Vector3.zero); UV.Add(new Vector2(i / (float)n, r / (float)(R - 1))); }
        // lados + bisel (vertices compartidos => normales suavizadas)
        for (int r = 0; r < R - 1; r++)
        {
            float zdir = r < nb ? -1f : (r >= nb + 1 ? 1f : 0f);
            for (int i = 0; i < n; i++)
            {
                int i2 = (i + 1) % n;
                int a = ring[r, i], b = ring[r, i2], c = ring[r + 1, i2], d = ring[r + 1, i];
                Vector2 e = P[i2] - P[i]; Vector3 esperado = new Vector3(e.y, -e.x, zdir * 0.6f * e.magnitude);
                AddTri(V, T, a, b, c, esperado); AddTri(V, T, a, c, d, esperado);
            }
        }
        // normales suavizadas de lados/bisel
        var nl = new Vector3[V.Count];
        for (int t = 0; t < T.Count; t += 3)
        { var a = V[T[t]]; var b = V[T[t + 1]]; var c = V[T[t + 2]]; var fn = Vector3.Cross(b - a, c - a); nl[T[t]] += fn; nl[T[t + 1]] += fn; nl[T[t + 2]] += fn; }
        for (int i = 0; i < nl.Length; i++) N[i] = nl[i].normalized;
        // tapas planas (vertices propios): abanico desde el centro
        for (int cara = 0; cara < 2; cara++)
        {
            int rr = cara == 0 ? 0 : R - 1; float z = zs[rr]; float f = fs[rr]; Vector3 nrm = cara == 0 ? Vector3.back : Vector3.forward;
            int centro = V.Count; V.Add(new Vector3(0, 0, z)); N.Add(nrm); UV.Add(new Vector2(0.5f, 0.5f));
            int ini = V.Count;
            for (int i = 0; i < n; i++) { V.Add(new Vector3(P[i].x * f, P[i].y * f, z)); N.Add(nrm); UV.Add(new Vector2(0.5f + P[i].x / (alto * 1.2f), 0.5f + P[i].y / (alto * 1.2f))); }
            for (int i = 0; i < n; i++) AddTri(V, T, centro, ini + i, ini + (i + 1) % n, nrm);
        }
        var m = new Mesh(); m.name = "CorazonMesh";
        m.SetVertices(V); m.SetNormals(N); m.SetUVs(0, UV); m.SetTriangles(T, 0); m.RecalculateBounds();
        return m;
    }

    // agrega el triangulo orientado para que su normal mire hacia 'esperado'
    static void AddTri(List<Vector3> V, List<int> T, int a, int b, int c, Vector3 esperado)
    {
        var fn = Vector3.Cross(V[b] - V[a], V[c] - V[a]);
        if (Vector3.Dot(fn, esperado) >= 0f) { T.Add(a); T.Add(b); T.Add(c); } else { T.Add(a); T.Add(c); T.Add(b); }
    }
}
