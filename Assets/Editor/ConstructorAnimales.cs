using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ConstructorAnimales
{
    const string D = "Assets/Animales";
    static System.Random rnd = new System.Random(11);
    static Mesh sph;
    static Dictionary<string, Mesh> M = new Dictionary<string, Mesh>();
    static float Rf(float a, float b) { return a + (b - a) * (float)rnd.NextDouble(); }
    static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
    static Color C(float r, float g, float b) { return new Color(r / 255f, g / 255f, b / 255f); }

    struct Sec { public float z, cy, rx, ry; public Sec(float z, float cy, float rx, float ry) { this.z = z; this.cy = cy; this.rx = rx; this.ry = ry; } }
    class Var { public string nombre; public bool gato; public Color baseC, luz, oscuro, muzzle, ojo, blotch; public bool tabby, blancoGris; public float blotchThr = 2f; public int seed; }
    class Mats { public Material cuerpo, cabeza, limb, tail, fleco, oreja, uni, nariz, ojo, brillo, pad, pata, muzzle, narizRosa, orejaInt, bigote, pupila; }
    class Str { public Vector3 p, d, g; public float L, w; }

    // ---------- ruido y texturas ----------
    static float Hash(int x, int y, int seed)
    {
        unchecked { int h = x * 374761393 + y * 668265263 + seed * 1442695041; h = (h ^ (h >> 13)) * 1274126177; h ^= h >> 16; return (h & 0xffff) / 65535f; }
    }
    static int Mod(int a, int b) { return ((a % b) + b) % b; }
    static float VN(float x, float y, int px, int seed)
    {
        int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
        float fx = x - x0, fy = y - y0; fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        float a = Hash(Mod(x0, px), y0, seed), b = Hash(Mod(x0 + 1, px), y0, seed), c = Hash(Mod(x0, px), y0 + 1, seed), d = Hash(Mod(x0 + 1, px), y0 + 1, seed);
        return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
    }
    static float FBM(float u, float v, int per, int seed)
    {
        float s = 0, a = 0.5f; int f = 1;
        for (int o = 0; o < 4; o++) { s += a * VN(u * per * f, v * per * f, per * f, seed + o); f *= 2; a *= 0.5f; }
        return s / 0.9375f;
    }
    static float Sm(float a, float b, float x) { return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x)); }

    // kind: 0 cuerpo, 1 extremidad, 2 cola, 3 fleco, 4 cabeza, 5 uniforme
    static Texture2D Tex(string nom, Var v, int kind)
    {
        int N = 128; var t = new Texture2D(N, N, TextureFormat.RGB24, true);
        var px = new Color[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float u = (x + 0.5f) / N, vv = (y + 0.5f) / N;
                float n = FBM(u, vv, 4, v.seed + kind * 7);
                float n2 = VN(u * 48f, vv * 16f, 48, v.seed + 99);
                float edge = Mathf.Min(u, 1f - u);
                float g = 0f;
                switch (kind)
                {
                    case 0: g = Mathf.Max(1f - Sm(0.05f, 0.28f, edge), Sm(v.blancoGris ? 0.72f : 0.62f, v.blancoGris ? 0.82f : 0.95f, vv)); break;
                    case 1: g = Sm(0.4f, 0.92f, vv); break;
                    case 2: g = v.blancoGris ? 0f : Sm(0.15f, 1f, vv); break;
                    case 3: g = vv * 0.8f; break;
                    case 4: g = Sm(0.5f, 1f, vv) * 0.4f; break;
                }
                if (v.blancoGris) g = Sm(0.35f, 0.55f, g);
                Color c = Color.Lerp(v.baseC, v.luz, g);
                if (v.tabby && kind != 3)
                {
                    float s;
                    if (kind == 4) s = Mathf.Sin(u * Mathf.PI * 2f * 9f) * 0.5f + 0.5f; else s = Mathf.Sin((vv * (kind == 2 ? 10f : 13f) + (n - 0.5f) * 1.4f) * Mathf.PI * 2f) * 0.5f + 0.5f;
                    float m = Sm(0.55f, 0.8f, s) * (1f - g * 0.85f);
                    if (kind == 4) m *= Sm(0.4f, 0.7f, vv);
                    c = Color.Lerp(c, v.oscuro, m * 0.9f);
                }
                if (v.blotchThr < 1f && kind != 3)
                {
                    float m = FBM(u, vv * 0.8f, 3, v.seed + 500);
                    c = Color.Lerp(c, v.blotch, Sm(v.blotchThr, v.blotchThr + 0.06f, m));
                }
                float br = (0.88f + 0.24f * n) * (0.94f + 0.12f * n2);
                c = new Color(Mathf.Clamp01(c.r * br), Mathf.Clamp01(c.g * br), Mathf.Clamp01(c.b * br));
                px[y * N + x] = c;
            }
        t.SetPixels(px); t.Apply();
        AssetDatabase.CreateAsset(t, D + "/" + nom + ".asset");
        return t;
    }

    static Material Mat(string nom, Color c, Texture2D tex, float suav, bool doble)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit")); m.name = nom;
        m.SetColor("_BaseColor", c); if (tex != null) m.SetTexture("_BaseMap", tex);
        m.SetFloat("_Smoothness", suav); m.SetFloat("_Metallic", 0f);
        if (doble) m.SetFloat("_Cull", 0f);
        AssetDatabase.CreateAsset(m, D + "/" + nom + ".mat");
        return m;
    }

    // ---------- mallas ----------
    static Mesh Guardar(Mesh m, string nom) { m.name = nom; m.RecalculateBounds(); AssetDatabase.CreateAsset(m, D + "/" + nom + ".asset"); M[nom] = m; return m; }

    static void FixWinding(Mesh m)
    {
        var v = m.vertices; var t = m.triangles; float vol = 0;
        for (int i = 0; i < t.Length; i += 3) vol += Vector3.Dot(v[t[i]], Vector3.Cross(v[t[i + 1]], v[t[i + 2]]));
        if (vol < 0) { for (int i = 0; i < t.Length; i += 3) { int a = t[i]; t[i] = t[i + 1]; t[i + 1] = a; } m.triangles = t; }
    }

    static void Cerrar(Mesh m, int ring, int n)
    {
        FixWinding(m); m.RecalculateNormals();
        var nor = m.normals;
        for (int j = 0; j < n; j++) { int a = j * ring, b = a + ring - 1; Vector3 s = (nor[a] + nor[b]).normalized; nor[a] = s; nor[b] = s; }
        m.normals = nor;
    }

    static Mesh Loft(string nom, Sec[] s, int seg, float cyRef)
    {
        var vs = new List<Vector3>(); var uv = new List<Vector2>(); var ts = new List<int>(); int n = s.Length;
        for (int j = 0; j < n; j++)
            for (int i = 0; i <= seg; i++)
            {
                float f = (float)i / seg, ph = f * Mathf.PI * 2f;
                vs.Add(new Vector3(s[j].rx * Mathf.Sin(ph), s[j].cy - cyRef - s[j].ry * Mathf.Cos(ph), s[j].z));
                uv.Add(new Vector2(f, (float)j / (n - 1)));
            }
        for (int j = 0; j < n - 1; j++)
            for (int i = 0; i < seg; i++)
            {
                int a = j * (seg + 1) + i, b = a + 1, c = a + seg + 1, d = c + 1;
                ts.Add(a); ts.Add(c); ts.Add(b); ts.Add(b); ts.Add(c); ts.Add(d);
            }
        var m = new Mesh(); m.SetVertices(vs); m.SetUVs(0, uv); m.SetTriangles(ts, 0);
        Cerrar(m, seg + 1, n); return Guardar(m, nom);
    }

    static Mesh Tubo(string nom, Vector3[] p, float[] r, int seg, float v0, float v1)
    {
        int n = p.Length; var vs = new List<Vector3>(); var uv = new List<Vector2>(); var ts = new List<int>();
        Vector3 t0 = (p[1] - p[0]).normalized; Vector3 nrm = Vector3.Cross(t0, Vector3.right);
        if (nrm.sqrMagnitude < 0.01f) nrm = Vector3.Cross(t0, Vector3.forward);
        nrm.Normalize();
        for (int j = 0; j < n; j++)
        {
            Vector3 t = (j == 0 ? p[1] - p[0] : (j == n - 1 ? p[n - 1] - p[n - 2] : p[j + 1] - p[j - 1])).normalized;
            nrm = (nrm - t * Vector3.Dot(nrm, t)).normalized; Vector3 b = Vector3.Cross(t, nrm);
            for (int i = 0; i <= seg; i++)
            {
                float f = (float)i / seg, ph = f * Mathf.PI * 2f;
                vs.Add(p[j] + (nrm * Mathf.Cos(ph) + b * Mathf.Sin(ph)) * r[j]);
                uv.Add(new Vector2(f, Mathf.Lerp(v0, v1, (float)j / (n - 1))));
            }
        }
        for (int j = 0; j < n - 1; j++)
            for (int i = 0; i < seg; i++)
            {
                int a = j * (seg + 1) + i, b2 = a + 1, c = a + seg + 1, d = c + 1;
                ts.Add(a); ts.Add(c); ts.Add(b2); ts.Add(b2); ts.Add(c); ts.Add(d);
            }
        var m = new Mesh(); m.SetVertices(vs); m.SetUVs(0, uv); m.SetTriangles(ts, 0);
        Cerrar(m, seg + 1, n); return Guardar(m, nom);
    }

    static Mesh Tiras(string nom, List<Str> ss, float tipF, int n)
    {
        var vs = new List<Vector3>(); var uv = new List<Vector2>(); var ts = new List<int>();
        foreach (var s in ss)
        {
            Vector3 d = s.d.normalized;
            Vector3 side = Vector3.Cross(d, Mathf.Abs(d.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            Vector3 side2 = Vector3.Cross(d, side).normalized;
            for (int r = 0; r < 2; r++)
            {
                Vector3 sd = r == 0 ? side : side2; int b0 = vs.Count;
                for (int k = 0; k <= n; k++)
                {
                    float t = (float)k / n; Vector3 pt = s.p + d * s.L * t + s.g * t * t; float w = s.w * Mathf.Lerp(1f, tipF, t);
                    vs.Add(pt - sd * w); vs.Add(pt + sd * w); uv.Add(new Vector2(0, t)); uv.Add(new Vector2(1, t));
                }
                for (int k = 0; k < n; k++)
                {
                    int a = b0 + k * 2; ts.Add(a); ts.Add(a + 2); ts.Add(a + 1); ts.Add(a + 1); ts.Add(a + 2); ts.Add(a + 3);
                }
            }
        }
        var m = new Mesh(); m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; m.SetVertices(vs); m.SetUVs(0, uv); m.SetTriangles(ts, 0); m.RecalculateNormals();
        return Guardar(m, nom);
    }

    static Mesh OrejaP(string nom, float side)
    {
        int R = 8, Cn = 5; var vs = new List<Vector3>(); var uv = new List<Vector2>(); var ts = new List<int>();
        for (int j = 0; j < R; j++)
        {
            float t = (float)j / (R - 1);
            float w = 0.05f * Mathf.Sqrt(Mathf.Clamp01(1f - 0.9f * t * t * t)) * (0.65f + 0.35f * Mathf.Min(1f, t * 4f));
            for (int i = 0; i < Cn; i++)
            {
                float c = (float)i / (Cn - 1) * 2f - 1f;
                vs.Add(new Vector3(side * (0.03f + 0.045f * t * t + 0.008f * c * c), -0.17f * t, c * w + 0.01f * t));
                uv.Add(new Vector2((c + 1f) * 0.5f, t));
            }
        }
        for (int j = 0; j < R - 1; j++)
            for (int i = 0; i < Cn - 1; i++)
            {
                int a = j * Cn + i, b = a + 1, c2 = a + Cn, d = c2 + 1;
                ts.Add(a); ts.Add(c2); ts.Add(b); ts.Add(b); ts.Add(c2); ts.Add(d);
            }
        var m = new Mesh(); m.SetVertices(vs); m.SetUVs(0, uv); m.SetTriangles(ts, 0); m.RecalculateNormals();
        return Guardar(m, nom);
    }

    static Mesh OrejaG(string nom, bool interior)
    {
        var vs = new List<Vector3>(); var ts = new List<int>(); var uv = new List<Vector2>();
        if (!interior)
        {
            Vector3 a = V(-0.026f, 0, -0.008f), b = V(0.026f, 0, -0.008f), c = V(0, 0.056f, -0.004f), a2 = V(-0.026f, 0, 0.008f), b2 = V(0.026f, 0, 0.008f), c2 = V(0, 0.056f, 0.004f);
            vs.AddRange(new[] { a, b, c, a2, b2, c2 });
            int[] tri = { 0, 1, 2, 3, 5, 4, 0, 3, 4, 0, 4, 1, 1, 4, 5, 1, 5, 2, 2, 5, 3, 2, 3, 0 };
            ts.AddRange(tri);
            for (int i = 0; i < 6; i++) uv.Add(new Vector2(vs[i].x * 10f + 0.5f, vs[i].y * 10f));
            var m = new Mesh(); m.SetVertices(vs); m.SetUVs(0, uv); m.SetTriangles(ts, 0); FixWinding(m); m.RecalculateNormals(); return Guardar(m, nom);
        }
        else
        {
            vs.Add(V(-0.017f, 0.004f, 0.0092f)); vs.Add(V(0.017f, 0.004f, 0.0092f)); vs.Add(V(0, 0.046f, 0.0052f));
            ts.AddRange(new[] { 0, 2, 1 });
            uv.Add(Vector2.zero); uv.Add(Vector2.right); uv.Add(Vector2.up);
            var m = new Mesh(); m.SetVertices(vs); m.SetUVs(0, uv); m.SetTriangles(ts, 0); m.RecalculateNormals(); return Guardar(m, nom);
        }
    }

    static Mesh Sph()
    {
        if (sph != null) return sph;
        var g = GameObject.CreatePrimitive(PrimitiveType.Sphere); var src = g.GetComponent<MeshFilter>().sharedMesh; Object.DestroyImmediate(g); sph = Object.Instantiate(src); sph.name = "Esfera"; AssetDatabase.CreateAsset(sph, D + "/Esfera.asset"); return sph;
    }

    // ---------- helpers de escena ----------
    static Transform Hijo(Transform p, string n, Vector3 pos) { var g = new GameObject(n); g.transform.SetParent(p, false); g.transform.localPosition = pos; return g.transform; }
    static void Malla(Transform t, Mesh m, Material mat)
    {
        t.gameObject.AddComponent<MeshFilter>().sharedMesh = m;
        var r = t.gameObject.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
    }
    static Transform Esfera(Transform p, string n, Vector3 pos, Vector3 esc, Material mat)
    {
        var t = Hijo(p, n, pos); t.localScale = esc; Malla(t, Sph(), mat); return t;
    }

    static Vector3 Eval(Vector3[] p, float t, out Vector3 tan)
    {
        float f = Mathf.Clamp01(t) * (p.Length - 1); int i = Mathf.Min(Mathf.FloorToInt(f), p.Length - 2); float k = f - i;
        tan = (p[i + 1] - p[i]).normalized; return Vector3.Lerp(p[i], p[i + 1], k);
    }
    static float EvalR(float[] r, float t) { float f = Mathf.Clamp01(t) * (r.Length - 1); int i = Mathf.Min(Mathf.FloorToInt(f), r.Length - 2); return Mathf.Lerp(r[i], r[i + 1], f - i); }

    static void FlecosTubo(List<Str> l, Vector3[] p, float[] r, int cuantos, float t0, float t1, float L0, float L1, Vector3 dirExtra, float bias)
    {
        for (int i = 0; i < cuantos; i++)
        {
            float t = Rf(t0, t1); Vector3 tan; Vector3 c = Eval(p, t, out tan); float rad = EvalR(r, t);
            Vector3 perp = Vector3.Cross(tan, Vector3.right); if (perp.sqrMagnitude < 0.01f) perp = Vector3.Cross(tan, Vector3.forward);
            perp.Normalize(); Vector3 b = Vector3.Cross(tan, perp);
            float a = Rf(0, 6.283f);
            Vector3 ring = perp * Mathf.Cos(a) + b * Mathf.Sin(a);
            var s = new Str(); s.p = c + ring * rad * 0.9f;
            s.d = (tan * 0.8f + ring * 0.45f + dirExtra + new Vector3(0, -0.2f * bias, 0)).normalized;
            s.L = Rf(L0, L1) * (0.7f + 0.6f * t); s.w = Rf(0.009f, 0.014f); s.g = new Vector3(0, -0.05f, 0); l.Add(s);
        }
    }

    // ---------- construcción de mallas compartidas ----------
    static Sec[] secPerro = {
        new Sec(-0.43f,0.40f,0.02f,0.02f), new Sec(-0.40f,0.41f,0.10f,0.11f), new Sec(-0.33f,0.44f,0.145f,0.155f), new Sec(-0.24f,0.44f,0.15f,0.16f),
        new Sec(-0.14f,0.42f,0.11f,0.13f), new Sec(-0.02f,0.42f,0.15f,0.17f), new Sec(0.10f,0.41f,0.165f,0.20f), new Sec(0.22f,0.41f,0.17f,0.205f),
        new Sec(0.31f,0.45f,0.15f,0.19f), new Sec(0.38f,0.49f,0.12f,0.16f), new Sec(0.44f,0.51f,0.10f,0.135f), new Sec(0.47f,0.52f,0.03f,0.05f) };
    static Sec[] secCabezaP = {
        new Sec(-0.075f,0,0.02f,0.02f), new Sec(-0.06f,0,0.07f,0.075f), new Sec(-0.02f,0.005f,0.092f,0.098f), new Sec(0.03f,0,0.092f,0.095f),
        new Sec(0.08f,-0.012f,0.075f,0.075f), new Sec(0.12f,-0.03f,0.056f,0.056f), new Sec(0.19f,-0.04f,0.05f,0.046f), new Sec(0.25f,-0.042f,0.048f,0.043f),
        new Sec(0.285f,-0.043f,0.04f,0.036f), new Sec(0.30f,-0.043f,0.02f,0.018f), new Sec(0.305f,-0.043f,0.005f,0.005f) };
    static Sec[] secGato = {
        new Sec(-0.215f,0.13f,0.015f,0.015f), new Sec(-0.195f,0.13f,0.07f,0.075f), new Sec(-0.15f,0.125f,0.095f,0.10f), new Sec(-0.05f,0.125f,0.105f,0.108f),
        new Sec(0.05f,0.125f,0.105f,0.112f), new Sec(0.12f,0.13f,0.10f,0.115f), new Sec(0.16f,0.14f,0.07f,0.08f), new Sec(0.185f,0.15f,0.045f,0.055f), new Sec(0.20f,0.155f,0.02f,0.02f) };

    static Vector3[] Esc(Vector3[] p, float k) { var r = new Vector3[p.Length]; for (int i = 0; i < p.Length; i++) r[i] = p[i] * k; return r; }
    static float[] EscF(float[] p, float k) { var r = new float[p.Length]; for (int i = 0; i < p.Length; i++) r[i] = p[i] * k; return r; }

    static Vector3[] colaPerroPts;
    static float[] colaPerroRad;

    static void Mallas()
    {
        rnd = new System.Random(11);
        M["cuerpoP"] = Loft("cuerpoP", secPerro, 20, 0.42f);
        M["cabezaP"] = Loft("cabezaP", secCabezaP, 18, 0f);
        M["orejaPL"] = OrejaP("orejaPL", -1f); M["orejaPR"] = OrejaP("orejaPR", 1f);
        // patas perro
        M["upF"] = Tubo("upF", new[] { V(0, 0, 0), V(0, -0.09f, 0), V(0, -0.18f, 0) }, new[] { 0.06f, 0.055f, 0.045f }, 12, 0f, 0.5f);
        M["loF"] = Tubo("loF", new[] { V(0, 0, 0), V(0, -0.09f, 0), V(0, -0.175f, 0) }, new[] { 0.042f, 0.036f, 0.034f }, 12, 0.5f, 1f);
        M["upH"] = Tubo("upH", new[] { V(0, 0, 0), V(0, -0.09f, 0.035f), V(0, -0.18f, 0.07f) }, new[] { 0.08f, 0.068f, 0.05f }, 12, 0f, 0.5f);
        M["loH"] = Tubo("loH", new[] { V(0, 0, 0), V(0, -0.09f, -0.04f), V(0, -0.175f, -0.07f) }, new[] { 0.045f, 0.036f, 0.032f }, 12, 0.5f, 1f);
        // flecos patas
        var l = new List<Str>();
        for (int i = 0; i < 6; i++) { var s = new Str(); float y = Rf(-0.17f, -0.03f); s.p = V(Rf(-0.015f, 0.015f), y, -0.05f); s.d = V(0, -0.9f, -0.35f).normalized; s.L = Rf(0.05f, 0.085f); s.w = 0.012f; s.g = V(0, -0.03f, 0); l.Add(s); }
        M["flF"] = Tiras("flF", l, 0.25f, 3);
        l = new List<Str>();
        for (int i = 0; i < 10; i++) { var s = new Str(); float t = Rf(0.05f, 0.95f); s.p = V(Rf(-0.02f, 0.02f), -0.18f * t, 0.07f * t - 0.065f); s.d = V(0, -0.85f, -0.5f).normalized; s.L = Rf(0.06f, 0.115f); s.w = 0.013f; s.g = V(0, -0.04f, 0); l.Add(s); }
        M["flH"] = Tiras("flH", l, 0.25f, 3);
        l = new List<Str>();
        for (int i = 0; i < 6; i++) { var s = new Str(); float t = Rf(0.05f, 0.75f); s.p = V(Rf(-0.012f, 0.012f), -0.175f * t, -0.07f * t - 0.04f); s.d = V(0, -0.9f, -0.4f).normalized; s.L = Rf(0.04f, 0.07f); s.w = 0.01f; s.g = V(0, -0.02f, 0); l.Add(s); }
        M["flLoH"] = Tiras("flLoH", l, 0.25f, 3);
        // flecos pecho
        l = new List<Str>();
        for (int i = 0; i < 30; i++)
        {
            float z = Rf(0.06f, 0.33f); float ph = Rf(-1.4f, 1.4f);
            Sec s0 = SecAt(secPerro, z);
            var s = new Str(); s.p = V(s0.rx * Mathf.Sin(ph), s0.cy - 0.42f - s0.ry * Mathf.Cos(ph), z);
            Vector3 nrm = V(Mathf.Sin(ph), -Mathf.Cos(ph), 0);
            s.d = (nrm * 0.35f + V(0, -0.8f, -0.15f)).normalized; s.L = Rf(0.09f, 0.17f) * (1f - Mathf.Abs(ph) * 0.2f); s.w = Rf(0.008f, 0.014f); s.g = V(0, -0.06f, -0.03f); l.Add(s);
        }
        M["flPecho"] = Tiras("flPecho", l, 0.2f, 3);
        // cola perro (3 segmentos)
        var all = new[] { V(0,0,0), V(0,-0.04f,-0.08f), V(0,-0.09f,-0.15f), V(0,-0.15f,-0.21f), V(0,-0.21f,-0.27f), V(0,-0.27f,-0.31f), V(0,-0.33f,-0.34f), V(0,-0.38f,-0.36f), V(0,-0.42f,-0.35f), V(0,-0.45f,-0.32f) };
        var allR = new[] { 0.045f, 0.045f, 0.042f, 0.04f, 0.037f, 0.033f, 0.03f, 0.022f, 0.014f, 0.004f };
        all = Esc(all, 0.85f); allR = EscF(allR, 0.9f);
        colaPerroPts = all; colaPerroRad = allR;
        int[][] cortes = { new[] { 0, 3 }, new[] { 3, 6 }, new[] { 6, 9 } };
        for (int k = 0; k < 3; k++)
        {
            int a = cortes[k][0], b = cortes[k][1]; var pts = new Vector3[b - a + 1]; var rd = new float[b - a + 1];
            for (int i = 0; i <= b - a; i++) { pts[i] = all[a + i] - all[a]; rd[i] = allR[a + i]; }
            M["colaP" + k] = Tubo("colaP" + k, pts, rd, 10, k / 3f, (k + 1) / 3f);
            var fl = new List<Str>(); FlecosTubo(fl, pts, rd, 16, 0.05f, 1f, 0.07f, 0.12f, V(0, 0, -0.1f), 1f);
            M["flColaP" + k] = Tiras("flColaP" + k, fl, 0.2f, 3);
        }
        // gato
        M["cuerpoG"] = Loft("cuerpoG", secGato, 18, 0.125f);
        M["upGF"] = Tubo("upGF", new[] { V(0, 0, 0), V(0, -0.027f, 0), V(0, -0.054f, 0) }, new[] { 0.03f, 0.027f, 0.022f }, 10, 0f, 0.5f);
        M["loGF"] = Tubo("loGF", new[] { V(0, 0, 0), V(0, -0.025f, 0), V(0, -0.048f, 0) }, new[] { 0.021f, 0.019f, 0.019f }, 10, 0.5f, 1f);
        M["upGH"] = Tubo("upGH", new[] { V(0, 0, 0), V(0, -0.027f, 0.01f), V(0, -0.054f, 0.02f) }, new[] { 0.04f, 0.034f, 0.024f }, 10, 0f, 0.5f);
        M["loGH"] = Tubo("loGH", new[] { V(0, 0, 0), V(0, -0.025f, -0.012f), V(0, -0.048f, -0.022f) }, new[] { 0.022f, 0.02f, 0.019f }, 10, 0.5f, 1f);
        M["orejaG"] = OrejaG("orejaG", false); M["orejaGI"] = OrejaG("orejaGI", true);
        var cg1 = new[] { V(0, 0, 0), V(0, -0.01f, -0.05f), V(0, -0.02f, -0.10f), V(0, -0.015f, -0.15f) };
        var cg2 = new[] { V(0, 0, 0), V(0, 0.02f, -0.04f), V(0, 0.06f, -0.06f), V(0, 0.11f, -0.07f), V(0, 0.155f, -0.06f), V(0, 0.185f, -0.035f) };
        M["colaG0"] = Tubo("colaG0", Esc(cg1, 0.9f), new[] { 0.028f, 0.027f, 0.026f, 0.025f }, 10, 0f, 0.5f);
        M["colaG1"] = Tubo("colaG1", Esc(cg2, 0.9f), new[] { 0.025f, 0.023f, 0.021f, 0.019f, 0.017f, 0.006f }, 10, 0.5f, 1f);
        // bigotes
        l = new List<Str>();
        for (int side = -1; side <= 1; side += 2)
            for (int k = 0; k < 6; k++)
            {
                var s = new Str(); int row = k / 3, col = k % 3;
                s.p = V(side * 0.022f, -0.022f - row * 0.008f, 0.0f);
                float ang = (col - 1) * 14f; float pit = (row == 0 ? 8f : -6f);
                s.d = (Quaternion.Euler(-pit, side * (70f + ang * 0.5f), 0) * V(0, 0, 1)).normalized;
                s.d = V(side * 0.85f, pit * 0.01f + (col - 1) * 0.12f, 0.25f - (col - 1) * 0.1f).normalized;
                s.L = 0.1f; s.w = 0.0012f; s.g = V(0, -0.012f, 0); l.Add(s);
            }
        M["bigotes"] = Tiras("bigotes", l, 0.5f, 3);
    }

    static Sec SecAt(Sec[] s, float z)
    {
        for (int i = 0; i < s.Length - 1; i++)
            if (z >= s[i].z && z <= s[i + 1].z)
            {
                float k = Mathf.InverseLerp(s[i].z, s[i + 1].z, z);
                return new Sec(z, Mathf.Lerp(s[i].cy, s[i + 1].cy, k), Mathf.Lerp(s[i].rx, s[i + 1].rx, k), Mathf.Lerp(s[i].ry, s[i + 1].ry, k));
            }
        return s[s.Length - 1];
    }

    // ---------- materiales por variante ----------
    static Mats Materiales(Var v, Material pad, Material nariz, Material brillo, Material ojoOscuro, Material pupila, Material rosa, Material interior, Material bigote)
    {
        var m = new Mats(); string n = v.nombre;
        var tC = Tex(n + "_cuerpo", v, 0); var tL = Tex(n + "_limb", v, 1); var tT = Tex(n + "_cola", v, 2); var tF = Tex(n + "_fleco", v, 3); var tH = Tex(n + "_cabeza", v, 4); var tU = Tex(n + "_uni", v, 5);
        float sm = v.gato ? 0.18f : 0.1f;
        m.cuerpo = Mat(n + "_mCuerpo", Color.white, tC, sm, false);
        m.cabeza = Mat(n + "_mCabeza", Color.white, tH, sm, false);
        m.limb = Mat(n + "_mLimb", Color.white, tL, sm, false);
        m.tail = Mat(n + "_mCola", Color.white, tT, sm, false);
        m.fleco = Mat(n + "_mFleco", Color.white, tF, sm, true);
        m.oreja = Mat(n + "_mOreja", Color.white, tH, sm, true);
        m.uni = Mat(n + "_mUni", Color.white, tU, sm, false);
        m.pata = Mat(n + "_mPata", v.blancoGris ? C(240, 240, 240) : (v.gato ? v.baseC : v.luz), null, sm, false);
        m.muzzle = Mat(n + "_mHocico", v.muzzle, null, 0.15f, false);
        m.ojo = Mat(n + "_mOjo", v.ojo, null, 0.95f, false);
        m.nariz = nariz; m.brillo = brillo; m.pad = pad; m.pupila = pupila; m.narizRosa = rosa; m.orejaInt = interior; m.bigote = bigote;
        return m;
    }

    static Transform Pata(Transform vis, string nom, Vector3 pos, Mesh up, Mesh lo, Mesh fl, Mesh flLo, Vector3 knee, Vector3 foot, Mats mt, Vector3 pawEsc, Vector3 pawOff, out Transform rod)
    {
        var p = Hijo(vis, nom, pos); Malla(p, up, mt.limb);
        if (fl != null) Malla(Hijo(p, "Flecos", Vector3.zero), fl, mt.fleco);
        rod = Hijo(p, "Rodilla", knee); Malla(rod, lo, mt.limb);
        if (flLo != null) Malla(Hijo(rod, "Flecos", Vector3.zero), flLo, mt.fleco);
        Esfera(rod, "Articulacion", Vector3.zero, V(pawEsc.x * 1.25f, pawEsc.x * 1.25f, pawEsc.x * 1.25f), mt.uni);
        Vector3 pc = foot + pawOff;
        Esfera(rod, "Pie", pc, pawEsc, mt.pata);
        Esfera(rod, "Almohadilla", pc + V(0, -pawEsc.y * 0.42f, pawEsc.z * 0.02f), V(pawEsc.x * 0.55f, pawEsc.y * 0.3f, pawEsc.z * 0.45f), mt.pad);
        for (int i = -1; i <= 1; i++)
            Esfera(rod, "Dedo" + i, pc + V(i * pawEsc.x * 0.27f, -pawEsc.y * 0.4f, pawEsc.z * (i == 0 ? 0.36f : 0.3f)), V(pawEsc.x * 0.2f, pawEsc.y * 0.22f, pawEsc.z * 0.2f), mt.pad);
        return p;
    }

    static Transform[] ColaSegs(Transform vis, Vector3 pos, string[] mallas, string[] flecos, Vector3[] offsets, Material[] mats, Material mFl, out Transform colaBase)
    {
        colaBase = Hijo(vis, "ColaBase", pos);
        var lista = new List<Transform>(); Transform padre = colaBase;
        for (int k = 0; k < mallas.Length; k++)
        {
            var s = Hijo(padre, k == 0 ? "Cola" : "Cola" + (k + 1), k == 0 ? Vector3.zero : offsets[k]);
            Malla(s, M[mallas[k]], mats[k]);
            if (flecos != null && flecos[k] != null) Malla(Hijo(s, "Flecos", Vector3.zero), M[flecos[k]], mFl);
            lista.Add(s); padre = s;
        }
        return lista.ToArray();
    }

    static GameObject ArmarPerro(Animal a, Var v, Mats mt)
    {
        var vis = Hijo(a.transform, "Visual", Vector3.zero); vis.localScale = Vector3.one * 0.93f;
        var torso = Hijo(vis, "Torso", V(0, 0.42f, 0)); Malla(torso, M["cuerpoP"], mt.cuerpo);
        Malla(Hijo(torso, "FlecosPecho", Vector3.zero), M["flPecho"], mt.fleco);
        for (int s = -1; s <= 1; s += 2)
        {
            Esfera(torso, "Cadera" + s, V(s * 0.10f, -0.04f, -0.29f), V(0.14f, 0.2f, 0.24f), mt.uni);
            Esfera(torso, "Hombro" + s, V(s * 0.115f, -0.05f, 0.20f), V(0.13f, 0.2f, 0.2f), mt.uni);
        }
        // cabeza
        var cab = Hijo(vis, "Cabeza", V(0, 0.52f, 0.38f)); cab.localScale = Vector3.one * 1.28f; Malla(Hijo(cab, "Craneo", Vector3.zero), M["cabezaP"], mt.cabeza);
        Esfera(cab, "Nariz", V(0, -0.043f, 0.298f), V(0.05f, 0.038f, 0.04f), mt.nariz);
        var ojos = new Transform[2];
        for (int s = -1, i = 0; s <= 1; s += 2, i++)
        {
            ojos[i] = Esfera(cab, "Ojo" + (s < 0 ? "_L" : "_R"), V(s * 0.073f, 0.03f, 0.07f), V(0.04f, 0.04f, 0.04f), mt.ojo);
            Esfera(ojos[i], "Brillo", V(s * 0.17f, 0.2f, 0.4f), V(0.22f, 0.22f, 0.22f), mt.brillo);
        }
        var orejas = new Transform[2];
        for (int s = -1, i = 0; s <= 1; s += 2, i++)
        {
            orejas[i] = Hijo(cab, "Oreja" + (s < 0 ? "_L" : "_R"), V(s * 0.065f, 0.07f, -0.03f));
            Malla(orejas[i], M[s < 0 ? "orejaPL" : "orejaPR"], mt.oreja);
        }
        // patas
        var rod = new Transform[4]; var pt = new Transform[4];
        Vector3[] pos = { V(-0.095f, 0.38f, 0.19f), V(0.095f, 0.38f, 0.19f), V(-0.10f, 0.38f, -0.30f), V(0.10f, 0.38f, -0.30f) };
        string[] nom = { "Pata0", "Pata1", "Pata2", "Pata3" };
        for (int i = 0; i < 4; i++)
        {
            bool del = i < 2;
            pt[i] = Pata(vis, nom[i], pos[i], M[del ? "upF" : "upH"], M[del ? "loF" : "loH"], M[del ? "flF" : "flH"], del ? null : M["flLoH"],
                del ? V(0, -0.18f, 0) : V(0, -0.18f, 0.07f), del ? V(0, -0.175f, 0) : V(0, -0.175f, -0.07f), mt, V(0.075f, 0.05f, 0.105f), V(0, 0.0f, 0.03f), out rod[i]);
        }
        Transform cb;
        var segs = ColaSegs(vis, V(0, 0.43f, -0.40f), new[] { "colaP0", "colaP1", "colaP2" }, new[] { "flColaP0", "flColaP1", "flColaP2" },
            new[] { Vector3.zero, colaPerroPts[3] - colaPerroPts[0], colaPerroPts[6] - colaPerroPts[3] }, new[] { mt.tail, mt.tail, mt.tail }, mt.fleco, out cb);
        return Finalizar(a, v, vis, torso, cab, cb, segs, ojos, orejas, pt, rod, false);
    }

    static GameObject ArmarGato(Animal a, Var v, Mats mt)
    {
        var vis = Hijo(a.transform, "Visual", Vector3.zero);
        var torso = Hijo(vis, "Torso", V(0, 0.125f, 0)); Malla(torso, M["cuerpoG"], mt.cuerpo);
        var cab = Hijo(vis, "Cabeza", V(0, 0.185f, 0.15f));
        Esfera(cab, "Craneo", Vector3.zero, V(0.17f, 0.145f, 0.14f), mt.uni);
        for (int s = -1; s <= 1; s += 2) Esfera(cab, "Mejilla" + s, V(s * 0.05f, -0.027f, 0.035f), V(0.085f, 0.075f, 0.08f), mt.uni);
        Esfera(cab, "Hocico", V(0, -0.03f, 0.06f), V(0.06f, 0.045f, 0.05f), mt.muzzle);
        Esfera(cab, "Nariz", V(0, -0.012f, 0.085f), V(0.02f, 0.013f, 0.012f), mt.narizRosa);
        var ojos = new Transform[2];
        for (int s = -1, i = 0; s <= 1; s += 2, i++)
        {
            ojos[i] = Esfera(cab, "Ojo" + (s < 0 ? "_L" : "_R"), V(s * 0.04f, 0.02f, 0.055f), V(0.028f, 0.028f, 0.028f), mt.ojo);
            Esfera(ojos[i], "Pupila", V(0, 0, 0.42f), V(0.28f, 0.85f, 0.2f), mt.pupila);
            Esfera(ojos[i], "Brillo", V(s * 0.12f, 0.2f, 0.4f), V(0.18f, 0.18f, 0.18f), mt.brillo);
        }
        var orejas = new Transform[2];
        for (int s = -1, i = 0; s <= 1; s += 2, i++)
        {
            orejas[i] = Hijo(cab, "Oreja" + (s < 0 ? "_L" : "_R"), V(s * 0.048f, 0.058f, 0.0f));
            orejas[i].localRotation = Quaternion.Euler(-6f, 0, -s * 14f);
            Malla(orejas[i], M["orejaG"], mt.uni);
            Malla(Hijo(orejas[i], "Interior", Vector3.zero), M["orejaGI"], mt.orejaInt);
        }
        Malla(Hijo(cab, "Bigotes", V(0, 0, 0.07f)), M["bigotes"], mt.bigote);
        var rod = new Transform[4]; var pt = new Transform[4];
        Vector3[] pos = { V(-0.055f, 0.115f, 0.09f), V(0.055f, 0.115f, 0.09f), V(-0.06f, 0.115f, -0.12f), V(0.06f, 0.115f, -0.12f) };
        string[] nom = { "Pata0", "Pata1", "Pata2", "Pata3" };
        for (int i = 0; i < 4; i++)
        {
            bool del = i < 2;
            pt[i] = Pata(vis, nom[i], pos[i], M[del ? "upGF" : "upGH"], M[del ? "loGF" : "loGH"], null, null,
                del ? V(0, -0.054f, 0) : V(0, -0.054f, 0.02f), del ? V(0, -0.045f, 0) : V(0, -0.045f, -0.02f), mt, V(0.04f, 0.03f, 0.056f), V(0, 0.0f, 0.012f), out rod[i]);
        }
        Transform cb;
        var segs = ColaSegs(vis, V(0, 0.13f, -0.19f), new[] { "colaG0", "colaG1" }, null,
            new[] { Vector3.zero, V(0, -0.015f, -0.15f) * 0.9f }, new[] { mt.tail, mt.tail }, mt.fleco, out cb);
        return Finalizar(a, v, vis, torso, cab, cb, segs, ojos, orejas, pt, rod, true);
    }

    static GameObject Finalizar(Animal a, Var v, Transform vis, Transform torso, Transform cab, Transform cb, Transform[] segs, Transform[] ojos, Transform[] orejas, Transform[] pt, Transform[] rod, bool gato)
    {
        a.visual = vis; a.cabeza = cab; a.cola = segs[0]; a.patas = pt;
        var av = a.GetComponent<AnimalVisual>(); if (av == null) av = a.gameObject.AddComponent<AnimalVisual>();
        av.animal = a; av.gato = gato; av.torso = torso; av.cabeza = cab; av.colaBase = cb;
        var rest = new List<Transform>(segs); rest.RemoveAt(0);
        av.colaSeg = rest.ToArray(); av.ojos = ojos; av.orejas = orejas; av.rodillas = rod;
        EditorUtility.SetDirty(a); EditorUtility.SetDirty(av);
        return vis.gameObject;
    }

    public static string Construir()
    {
        if (Application.isPlaying) return "Salir de Play";
        if (AssetDatabase.IsValidFolder(D)) AssetDatabase.DeleteAsset(D);
        AssetDatabase.CreateFolder("Assets", "Animales");
        M.Clear(); sph = null;
        Mallas();
        var pad = Mat("Almohadilla", C(35, 28, 30), null, 0.3f, false);
        var nariz = Mat("NarizNegra", C(20, 20, 22), null, 0.8f, false);
        var brillo = Mat("BrilloOjo", Color.white, null, 0.95f, false); brillo.EnableKeyword("_EMISSION"); brillo.SetColor("_EmissionColor", Color.white * 0.3f);
        var ojoO = Mat("OjoOscuro", C(55, 32, 16), null, 0.95f, false);
        var pupila = Mat("Pupila", C(8, 8, 8), null, 0.9f, false);
        var rosa = Mat("NarizRosa", C(230, 150, 165), null, 0.5f, false);
        var inte = Mat("OrejaInterior", C(235, 160, 170), null, 0.3f, true);
        var big = Mat("Bigote", C(240, 240, 240), null, 0.4f, true);

        var vars = new Dictionary<string, Var>();
        Var D1(string nombre, Color b, Color l, float thr, int seed) { var x = new Var(); x.nombre = nombre; x.baseC = b; x.luz = l; x.blotch = C(240, 240, 240); x.blotchThr = thr; x.seed = seed; x.ojo = C(55, 32, 16); x.muzzle = b; return x; }
        vars["Perro_Dorado"] = D1("Dorado", C(190, 105, 35), C(220, 150, 70), 2f, 1);
        vars["Perro_Negro"] = D1("LabNegro", C(25, 22, 20), C(48, 43, 40), 2f, 2);
        vars["Perro_Cafe"] = D1("LabChocolate", C(90, 55, 35), C(125, 85, 55), 2f, 3);
        vars["Perro_Crema"] = D1("MestizoCrema", C(225, 200, 160), C(240, 224, 192), 0.62f, 4);
        vars["Perro_Manchado"] = D1("MestizoManchado", C(225, 200, 160), C(240, 224, 192), 0.5f, 9);
        Var G1(string nombre, Color b, Color l, Color mz, Color ojo, int seed) { var x = new Var(); x.nombre = nombre; x.gato = true; x.baseC = b; x.luz = l; x.muzzle = mz; x.ojo = ojo; x.seed = seed; x.oscuro = b; return x; }
        var gris = G1("GatoGris", C(110, 115, 125), C(240, 240, 240), C(240, 240, 240), C(200, 130, 30), 21); gris.blancoGris = true;
        var nar = G1("GatoAtigrado", C(215, 130, 50), C(238, 185, 120), C(240, 218, 190), C(200, 130, 30), 22); nar.tabby = true; nar.oscuro = C(150, 78, 26);
        var neg = G1("GatoNegro", C(22, 22, 24), C(34, 33, 38), C(70, 66, 66), C(195, 170, 40), 23);
        var bla = G1("GatoBlanco", C(240, 240, 240), C(248, 246, 244), C(250, 232, 232), C(110, 160, 200), 24);
        vars["Gato_Gris"] = gris; vars["Gato_Naranja"] = nar; vars["Gato_Negro"] = neg; vars["Gato_Blanco"] = bla;

        var log = new System.Text.StringBuilder();
        foreach (var a in Object.FindObjectsOfType<Animal>(true))
        {
            Var v; if (!vars.TryGetValue(a.name, out v)) { log.Append("sin variante " + a.name + "; "); continue; }
            var viejo = a.transform.Find("Visual"); if (viejo != null) Object.DestroyImmediate(viejo.gameObject);
            var mt = Materiales(v, pad, nariz, brillo, ojoO, pupila, rosa, inte, big);
            if (v.gato) ArmarGato(a, v, mt); else ArmarPerro(a, v, mt);
            log.Append(a.name + " ok; ");
        }
        AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        return log.ToString();
    }
}
