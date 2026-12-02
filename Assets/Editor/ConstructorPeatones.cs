using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ConstructorPeatones
{
    const string D = "Assets/Gente";
    static Dictionary<string, Mesh> M = new Dictionary<string, Mesh>();
    static Dictionary<string, Material> Mt = new Dictionary<string, Material>();
    static int triMax;

    static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
    static Color C(float r, float g, float b) { return new Color(r / 255f, g / 255f, b / 255f); }

    // secciones: {y, rx, rz, cz}
    static Mesh LoftY(string nom, float[][] s, int seg)
    {
        var vs = new List<Vector3>(); var uv = new List<Vector2>(); var ts = new List<int>(); int n = s.Length;
        for (int j = 0; j < n; j++)
            for (int i = 0; i <= seg; i++)
            {
                float f = (float)i / seg, ph = f * Mathf.PI * 2f;
                vs.Add(new Vector3(s[j][1] * Mathf.Sin(ph), s[j][0], s[j][3] + s[j][2] * Mathf.Cos(ph)));
                uv.Add(new Vector2(f, (float)j / (n - 1)));
            }
        for (int j = 0; j < n - 1; j++)
            for (int i = 0; i < seg; i++)
            {
                int a = j * (seg + 1) + i, b = a + 1, c = a + seg + 1, d = c + 1;
                ts.Add(a); ts.Add(c); ts.Add(b); ts.Add(b); ts.Add(c); ts.Add(d);
            }
        // orientar: normal geométrica de un triángulo medio debe apuntar hacia fuera
        int jm = n / 2; int ti = (jm * seg) * 6;
        Vector3 v0 = vs[ts[ti]], v1 = vs[ts[ti + 1]], v2 = vs[ts[ti + 2]];
        Vector3 nrm = Vector3.Cross(v1 - v0, v2 - v0); Vector3 outw = new Vector3(v0.x, 0, v0.z - s[jm][3]);
        if (Vector3.Dot(nrm, outw) < 0) for (int k = 0; k < ts.Count; k += 3) { int t = ts[k]; ts[k] = ts[k + 1]; ts[k + 1] = t; }
        var m = new Mesh(); m.SetVertices(vs); m.SetUVs(0, uv); m.SetTriangles(ts, 0); m.RecalculateNormals();
        var nor = m.normals; int ring = seg + 1;
        for (int j = 0; j < n; j++) { int a = j * ring, b = a + ring - 1; var sn = (nor[a] + nor[b]).normalized; nor[a] = sn; nor[b] = sn; }
        m.normals = nor; m.name = nom; m.RecalculateBounds();
        AssetDatabase.CreateAsset(m, D + "/" + nom + ".asset"); M[nom] = m; return m;
    }

    static float[] S(float y, float rx, float rz, float cz) { return new[] { y, rx, rz, cz }; }

    static Mesh Cilindro(string nom, float largo, float r0, float r1, int seg)
    {
        return LoftY(nom, new[] { S(0.001f, 0.001f, 0.001f, 0), S(0f, r0, r0, 0), S(-largo * 0.5f, (r0 + r1) * 0.5f, (r0 + r1) * 0.5f, 0), S(-largo, r1, r1, 0), S(-largo - 0.001f, 0.001f, 0.001f, 0) }, seg);
    }

    static Mesh Esfera(string nom, int seg, int R)
    {
        var s = new List<float[]>();
        for (int k = 0; k <= R; k++) { float th = Mathf.PI * k / R; float r = Mathf.Max(0.001f, Mathf.Sin(th) * 0.5f); s.Add(S(-Mathf.Cos(th) * 0.5f, r, r, 0)); }
        return LoftY(nom, s.ToArray(), seg);
    }

    static Mesh Zapato(string nom)
    {
        // a lo largo de z, copiado de un loft simple
        float[][] sc = { new[] { -0.07f, 0.03f, 0.02f, 0.02f }, new[] { -0.05f, 0.025f, 0.042f, 0.036f }, new[] { 0.02f, 0.025f, 0.046f, 0.04f }, new[] { 0.1f, 0.02f, 0.045f, 0.028f }, new[] { 0.17f, 0.015f, 0.035f, 0.02f }, new[] { 0.19f, 0.015f, 0.01f, 0.01f } };
        int seg = 8; var vs = new List<Vector3>(); var uv = new List<Vector2>(); var ts = new List<int>(); int n = sc.Length;
        for (int j = 0; j < n; j++) for (int i = 0; i <= seg; i++) { float f = (float)i / seg, ph = f * Mathf.PI * 2f; vs.Add(new Vector3(sc[j][2] * Mathf.Sin(ph), sc[j][1] - sc[j][3] * Mathf.Cos(ph) - 0.0f, sc[j][0])); uv.Add(new Vector2(f, (float)j / (n - 1))); }
        for (int j = 0; j < n - 1; j++) for (int i = 0; i < seg; i++) { int a = j * (seg + 1) + i, b = a + 1, c = a + seg + 1, d = c + 1; ts.Add(a); ts.Add(c); ts.Add(b); ts.Add(b); ts.Add(c); ts.Add(d); }
        var m = new Mesh(); m.SetVertices(vs); m.SetUVs(0, uv); m.SetTriangles(ts, 0);
        var v = m.vertices; var t = m.triangles; float vol = 0;
        for (int i = 0; i < t.Length; i += 3) vol += Vector3.Dot(v[t[i]], Vector3.Cross(v[t[i + 1]], v[t[i + 2]]));
        if (vol < 0) { for (int i = 0; i < t.Length; i += 3) { int a = t[i]; t[i] = t[i + 1]; t[i + 1] = a; } m.triangles = t; }
        m.RecalculateNormals(); m.name = nom; AssetDatabase.CreateAsset(m, D + "/" + nom + ".asset"); M[nom] = m; return m;
    }

    static Mesh Cubo(string nom)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube); var src = g.GetComponent<MeshFilter>().sharedMesh; Object.DestroyImmediate(g);
        var m = Object.Instantiate(src); m.name = nom; AssetDatabase.CreateAsset(m, D + "/" + nom + ".asset"); M[nom] = m; return m;
    }

    static void CrearMallas()
    {
        M.Clear();
        LoftY("torso", new[] { S(0, .15f, .095f, 0), S(.12f, .145f, .09f, 0), S(.3f, .165f, .10f, 0), S(.43f, .19f, .105f, 0), S(.5f, .15f, .09f, 0), S(.54f, .07f, .06f, 0), S(.58f, .05f, .05f, 0), S(.62f, .048f, .05f, 0), S(.625f, .01f, .01f, 0) }, 10);
        LoftY("cadera", new[] { S(-.1f, .15f, .095f, 0), S(-.03f, .17f, .10f, 0), S(.04f, .16f, .098f, 0), S(.07f, .15f, .095f, 0), S(.075f, .01f, .01f, 0) }, 10);
        LoftY("cabeza", new[] { S(-.02f, .035f, .04f, 0), S(.02f, .06f, .07f, 0), S(.08f, .082f, .095f, 0), S(.13f, .088f, .10f, 0), S(.18f, .082f, .095f, 0), S(.22f, .05f, .06f, 0), S(.245f, .015f, .02f, 0) }, 10);
        LoftY("peloCorto", new[] { S(.08f, .088f, .10f, -.07f), S(.12f, .098f, .105f, -.04f), S(.16f, .097f, .105f, -.015f), S(.19f, .09f, .10f, -.005f), S(.225f, .06f, .07f, 0), S(.245f, .02f, .03f, 0), S(.252f, .004f, .004f, 0) }, 10);
        LoftY("peloLargo", new[] { S(-.28f, .05f, .03f, -.085f), S(-.2f, .075f, .045f, -.09f), S(-.1f, .09f, .05f, -.09f), S(0f, .095f, .055f, -.088f), S(.1f, .095f, .05f, -.07f), S(.16f, .09f, .04f, -.05f) }, 8);
        LoftY("vestido", new[] { S(-.5f, .27f, .2f, 0), S(-.3f, .22f, .16f, 0), S(-.1f, .17f, .12f, 0), S(.1f, .15f, .10f, 0), S(.12f, .01f, .01f, 0) }, 10);
        Cilindro("brazoSup", .27f, .045f, .04f, 8); Cilindro("antebrazo", .26f, .037f, .03f, 8);
        Cilindro("muslo", .44f, .078f, .058f, 8); Cilindro("pantorrilla", .39f, .055f, .04f, 8);
        Cilindro("taza", .09f, .035f, .03f, 8);
        Esfera("esferaBaja", 6, 4); Esfera("esferaMin", 6, 4);
        Zapato("zapato"); Cubo("cubo");
    }

    static Material Mat(Color c, float suav)
    {
        string k = ((int)(c.r * 255)) + "_" + ((int)(c.g * 255)) + "_" + ((int)(c.b * 255)) + "_" + ((int)(suav * 100));
        if (Mt.ContainsKey(k)) return Mt[k];
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit")); m.name = "M_" + k; m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", suav); m.SetFloat("_Metallic", 0f);
        AssetDatabase.CreateAsset(m, D + "/M_" + k + ".mat"); Mt[k] = m; return m;
    }

    static Transform Hijo(Transform p, string n, Vector3 pos) { var g = new GameObject(n); g.transform.SetParent(p, false); g.transform.localPosition = pos; return g.transform; }
    static Transform Pieza(Transform p, string n, string mesh, Material mat, Vector3 pos)
    {
        var t = Hijo(p, n, pos); t.gameObject.AddComponent<MeshFilter>().sharedMesh = M[mesh]; t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = mat; triMax += M[mesh].triangles.Length / 3; return t;
    }

    static bool Libre(Vector3 p)
    {
        return !Physics.CheckCapsule(p + Vector3.up * 0.5f, p + Vector3.up * 1.4f, 0.3f, ~0, QueryTriggerInteraction.Ignore);
    }

    static Vector3 BuscarLibre(Vector3 p, bool evitarPortal)
    {
        for (float r = 0; r <= 9f; r += 0.75f)
            for (int a = 0; a < (r == 0 ? 1 : 12); a++)
            {
                float an = a * 30f * Mathf.Deg2Rad; Vector3 q = p + new Vector3(Mathf.Sin(an), 0, Mathf.Cos(an)) * r; q.y = 0;
                if (Mathf.Abs(q.x) > 93f || Mathf.Abs(q.z) > 93f) continue;
                if (evitarPortal && q.sqrMagnitude < 9.5f * 9.5f) continue;
                if (Libre(q)) return q;
            }
        return p;
    }

    static Transform Punto(Transform padre, string nom, Vector3 p, bool evitarPortal)
    {
        var q = BuscarLibre(p, evitarPortal); var t = Hijo(padre, nom, q); return t;
    }

    public static string Construir()
    {
        if (Application.isPlaying) return "Play activo";
        var viejo = GameObject.Find("Gente"); if (viejo != null) Object.DestroyImmediate(viejo);
        var viejoP = GameObject.Find("PuntosPeatones"); if (viejoP != null) Object.DestroyImmediate(viejoP);
        if (AssetDatabase.IsValidFolder(D)) AssetDatabase.DeleteAsset(D);
        AssetDatabase.CreateFolder("Assets", "Gente"); Mt.Clear(); triMax = 0;
        CrearMallas();
        var rnd = new System.Random(77);
        var log = new System.Text.StringBuilder();

        // ---------- puntos ----------
        var pp = new GameObject("PuntosPeatones").transform;
        var puntos = new List<Transform>(); var puertas = new List<Transform>(); var bancas = new List<Transform>(); var grupos = new List<Transform>(); var most = new List<Transform>();
        for (int k = 0; k < 8; k++) { float a = k * 45f * Mathf.Deg2Rad; puntos.Add(Punto(pp, "Plaza_" + k, V(Mathf.Sin(a) * 17f, 0, Mathf.Cos(a) * 17f), true)); }
        for (int k = 0; k < 8; k++) { float a = (k * 45f + 22f) * Mathf.Deg2Rad; puntos.Add(Punto(pp, "Plaza_B" + k, V(Mathf.Sin(a) * 32f, 0, Mathf.Cos(a) * 32f), true)); }
        foreach (var v in new[] { V(0, 0, -45), V(0, 0, -58), V(0, 0, -72), V(0, 0, -84) }) puntos.Add(Punto(pp, "Camino_" + puntos.Count, v, true));
        puntos[puntos.Count - 1].name = "Entrada_Sur";
        string[] dn = { "N1", "N2", "E1", "E2", "O1", "O2", "S1", "S2", "S3", "S4" };
        Vector3[] dp = { V(-36, 0, 77), V(38, 0, 77), V(77, 0, 36), V(77, 0, -33), V(-77, 0, -37), V(-77, 0, 36), V(31, 0, -83), V(-32, 0, -83), V(49, 0, -83), V(-52, 0, -83) };
        for (int k = 0; k < dp.Length; k++) puertas.Add(Punto(pp, "Puerta_" + dn[k], dp[k], true));
        var bg = GameObject.Find("Bancas");
        foreach (Transform b in bg.transform) { bancas.Add(b); }
        foreach (var b in bancas) { Vector3 dir = -b.position; dir.y = 0; dir.Normalize(); puntos.Add(Punto(pp, "FrenteBanca_" + b.name, b.position + dir * 2.3f, true)); }
        for (int k = 0; k < 4; k++) { float a = (45f + 90f * k) * Mathf.Deg2Rad; grupos.Add(Punto(pp, "Grupo_" + k, V(Mathf.Sin(a) * 14f, 0, Mathf.Cos(a) * 14f), true)); }
        foreach (Transform c in GameObject.Find("Cafeterias").transform) { var m = c.Find("Mostrador"); if (m != null) most.Add(m); }

        // ---------- gestor ----------
        var gg = GameObject.Find("GestorPeatones"); if (gg != null) Object.DestroyImmediate(gg);
        gg = new GameObject("GestorPeatones"); var G = gg.AddComponent<GestorPeatones>();
        G.puntos = puntos.ToArray(); G.puertas = puertas.ToArray(); G.bancas = bancas.ToArray(); G.grupos = grupos.ToArray(); G.mostradores = most.ToArray();

        // ---------- personas ----------
        var gente = new GameObject("Gente").transform;
        Color[] piel = { C(240, 205, 175), C(200, 150, 110), C(140, 95, 65), C(95, 60, 40) };
        Color[] pelo = { C(25, 20, 18), C(80, 50, 30), C(205, 170, 95), C(170, 170, 172) };
        Color[] camisa = { C(70, 150, 110), C(70, 150, 110), C(235, 235, 235), C(190, 45, 50), C(125, 125, 130), C(70, 150, 110), C(40, 40, 45), C(60, 90, 160), C(70, 150, 110), C(235, 235, 235), C(125, 125, 130), C(190, 45, 50), C(70, 150, 110), C(225, 190, 70) };
        Color[] vest = { C(70, 150, 110), C(190, 50, 60), C(235, 235, 235), C(130, 130, 140), C(120, 80, 150), C(220, 170, 60) };
        Color[] pant = { C(50, 70, 110), C(50, 70, 110), C(50, 70, 110), C(50, 70, 110), C(50, 70, 110), C(150, 130, 95), C(35, 35, 40), C(80, 80, 85) };
        Color[] zap = { C(30, 30, 33), C(235, 235, 235), C(90, 60, 40), C(40, 50, 90) };
        Color[] mochila = { C(40, 60, 100), C(30, 30, 33), C(170, 60, 50), C(70, 110, 70), C(220, 150, 50) };
        Color[] libro = { C(180, 60, 55), C(60, 90, 160), C(235, 235, 235), C(70, 140, 90) };
        var perm = new List<int>(); for (int i = 0; i < 28; i++) perm.Add(i);
        for (int i = perm.Count - 1; i > 0; i--) { int j = rnd.Next(i + 1); int t = perm[i]; perm[i] = perm[j]; perm[j] = t; }
        var conMochila = new HashSet<int>(); var conLibro = new HashSet<int>();
        for (int k = 0; k < 12; k++) conMochila.Add(perm[k]); for (int k = 12; k < 16; k++) conLibro.Add(perm[k]);
        // roles: 0-11 grupo, 12-17 sentador, 18-27 caminante
        var rolIdx = new List<int>(); for (int i = 0; i < 28; i++) rolIdx.Add(i);
        for (int i = rolIdx.Count - 1; i > 0; i--) { int j = rnd.Next(i + 1); int t = rolIdx[i]; rolIdx[i] = rolIdx[j]; rolIdx[j] = t; }

        for (int i = 0; i < 28; i++)
        {
            bool mujer = (i % 5 == 1 || i % 5 == 3); bool vestido = mujer && (i % 2 == 0 || i % 7 == 1);
            Color cp = piel[i % 4]; Color ch = pelo[(i * 3 + i / 4) % 4]; if (i % 6 == 0) ch = pelo[3];
            float alto = mujer ? Mathf.Lerp(1.65f, 1.76f, (float)rnd.NextDouble()) : Mathf.Lerp(1.72f, 1.85f, (float)rnd.NextDouble());
            float anch = Mathf.Lerp(0.94f, 1.08f, (float)rnd.NextDouble()); if (mujer) anch *= 0.95f;
            Color cam = camisa[i % camisa.Length]; Color cpa = pant[(i * 5 + 1) % pant.Length]; if (i % 3 != 2) cpa = pant[0];
            Color cve = vest[i % vest.Length];
            Color ctop = vestido ? cve : cam;
            float sm = 0.12f;
            var matP = Mat(cp, 0.25f); var matH = Mat(ch, 0.3f); var matTop = Mat(ctop, sm); var matPa = Mat(vestido ? cp : cpa, sm);
            var matZ = Mat(zap[i % zap.Length], 0.3f); var matOjo = Mat(C(25, 20, 18), 0.6f);

            var root = new GameObject("Persona_" + (i + 1)); root.transform.SetParent(gente, false);
            var cap = root.AddComponent<CapsuleCollider>(); cap.radius = 0.26f; cap.height = 1.75f; cap.center = new Vector3(0, 0.88f, 0);
            var rb = root.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
            var modelo = Hijo(root.transform, "Modelo", Vector3.zero); float esc = alto / 1.845f; modelo.localScale = new Vector3(esc * anch, esc, esc * anch);
            var cuerpo = Hijo(modelo, "Cuerpo", V(0, 0.93f, 0));
            Pieza(cuerpo, "Cadera", "cadera", vestido ? matTop : matPa, Vector3.zero);
            if (vestido) Pieza(cuerpo, "Vestido", "vestido", matTop, Vector3.zero);
            var musloI = Hijo(cuerpo, "MusloI", V(-0.09f, -0.06f, 0)); var musloD = Hijo(cuerpo, "MusloD", V(0.09f, -0.06f, 0));
            Transform[] rod = new Transform[2];
            for (int s = 0; s < 2; s++)
            {
                var mu = s == 0 ? musloI : musloD; Pieza(mu, "Muslo", "muslo", matPa, Vector3.zero);
                rod[s] = Hijo(mu, "Rodilla", V(0, -0.44f, 0)); Pieza(rod[s], "Pantorrilla", "pantorrilla", matPa, Vector3.zero);
                Pieza(rod[s], "Zapato", "zapato", matZ, V(0, -0.39f, 0));
            }
            var torso = Hijo(cuerpo, "Torso", V(0, 0.05f, 0)); if (mujer) torso.localScale = new Vector3(0.92f, 1f, 0.96f);
            Pieza(torso, "Camiseta", "torso", matTop, Vector3.zero);
            var cab = Hijo(torso, "Cabeza", V(0, 0.62f, 0)); Pieza(cab, "Craneo", "cabeza", matP, Vector3.zero);
            for (int s = -1; s <= 1; s += 2) { var o = Pieza(cab, "Ojo", "esferaMin", matOjo, V(s * 0.032f, 0.14f, 0.088f)); o.localScale = new Vector3(0.018f, 0.014f, 0.012f); }
            var nz = Pieza(cab, "Nariz", "esferaMin", matP, V(0, 0.115f, 0.1f)); nz.localScale = new Vector3(0.026f, 0.034f, 0.03f);
            bool largo = mujer && (i % 3 != 0);
            Pieza(cab, "Pelo", "peloCorto", matH, Vector3.zero);
            if (largo) Pieza(cab, "PeloLargo", "peloLargo", matH, Vector3.zero);
            Transform[] hom = new Transform[2]; Transform[] cod = new Transform[2]; Transform manoD = null;
            for (int s = 0; s < 2; s++)
            {
                float sx = s == 0 ? -1f : 1f;
                hom[s] = Hijo(torso, s == 0 ? "HombroI" : "HombroD", V(sx * 0.205f, 0.47f, 0)); Pieza(hom[s], "Brazo", "brazoSup", vestido ? matTop : matTop, Vector3.zero);
                cod[s] = Hijo(hom[s], "Codo", V(0, -0.27f, 0)); Pieza(cod[s], "Antebrazo", "antebrazo", matP, Vector3.zero);
                var mano = Pieza(cod[s], "Mano", "esferaBaja", matP, V(0, -0.285f, 0)); mano.localScale = new Vector3(0.065f, 0.085f, 0.04f);
                if (s == 1) manoD = mano;
            }
            if (conMochila.Contains(i)) { var mc = Pieza(torso, "Mochila", "cubo", Mat(mochila[i % mochila.Length], 0.2f), V(0, 0.27f, -0.145f)); mc.localScale = new Vector3(0.3f, 0.38f, 0.16f); }
            if (conLibro.Contains(i)) { var lb = Pieza(cod[0], "Libros", "cubo", Mat(libro[i % libro.Length], 0.2f), V(0, -0.34f, 0.07f)); lb.localScale = new Vector3(0.2f, 0.05f, 0.28f); }
            var taza = Pieza(cod[1], "Taza", "taza", Mat(C(235, 235, 235), 0.4f), V(0, -0.34f, 0.04f)); taza.gameObject.SetActive(false);

            var p = root.AddComponent<Peaton>();
            p.modelo = modelo; p.cuerpo = cuerpo; p.torso = torso; p.cabeza = cab; p.hombroI = hom[0]; p.hombroD = hom[1]; p.codoI = cod[0]; p.codoD = cod[1];
            p.musloI = musloI; p.musloD = musloD; p.rodI = rod[0]; p.rodD = rod[1]; p.taza = taza.gameObject;
            int ri = rolIdx.IndexOf(i);
            if (ri < 12) { p.rol = Peaton.Rol.Grupo; p.grupoId = ri / 3; p.grupoSlot = ri % 3; }
            else if (ri < 18) p.rol = Peaton.Rol.Sentador; else { p.rol = Peaton.Rol.Caminante; p.nocheQuedar = true; }
            p.saluda = (i % 2 == 0) || (i % 5 == 0);
            p.velMin = 1.2f; p.velMax = 1.6f;
            // posición inicial
            Vector3 q = Vector3.zero; bool ok = false;
            for (int t = 0; t < 60 && !ok; t++)
            {
                q = V(Mathf.Lerp(-70, 70, (float)rnd.NextDouble()), 0, Mathf.Lerp(-70, 70, (float)rnd.NextDouble()));
                if (q.sqrMagnitude < 12f * 12f) continue; if ((q - V(0, 0, 5)).sqrMagnitude < 36f) continue;
                if (Libre(q)) ok = true;
            }
            root.transform.position = q; root.transform.rotation = Quaternion.Euler(0, (float)rnd.NextDouble() * 360f, 0);
            if (i == 0) log.Append("tris/persona=" + triMax + "; ");
        }
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        log.Append("puntos=" + puntos.Count + " puertas=" + puertas.Count + " bancas=" + bancas.Count + " cafes=" + most.Count);
        return log.ToString();
    }
}
