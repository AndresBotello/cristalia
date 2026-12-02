using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class ConstructorCompanero
{
    const string D = "Assets/Companero";
    static Terrain T;
    static Mesh cubo, esfera;
    static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
    static Color C(float r, float g, float b) { return new Color(r / 255f, g / 255f, b / 255f); }
    static float R(float a, float b) { return Random.Range(a, b); }

    static Mesh Guardar(Mesh m, string n) { m.name = n; m.RecalculateBounds(); AssetDatabase.CreateAsset(m, D + "/" + n + ".asset"); return m; }
    static Mesh Primitiva(PrimitiveType pt, string nom) { var g = GameObject.CreatePrimitive(pt); var src = g.GetComponent<MeshFilter>().sharedMesh; Object.DestroyImmediate(g); return Guardar(Object.Instantiate(src), nom); }

    static Material Mat(string nom, Color c, float suav, float metal, float emisMax, string shader = "Universal Render Pipeline/Lit", bool transp = false, bool doble = false)
    {
        var m = new Material(Shader.Find(shader)); m.name = nom; m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", suav); m.SetFloat("_Metallic", metal);
        if (emisMax > 0f) { float mx = Mathf.Max(c.r, Mathf.Max(c.g, c.b)); m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(c.r / mx, c.g / mx, c.b / mx) * emisMax); }
        if (transp) { m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetFloat("_SrcBlend", 5); m.SetFloat("_DstBlend", 10); m.SetFloat("_ZWrite", 0); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = 3000; }
        if (doble) m.SetFloat("_Cull", 0f);
        AssetDatabase.CreateAsset(m, D + "/" + nom + ".mat"); return m;
    }

    static Mesh Tubo(string nom, Vector3[] p, float[] r, int seg)
    {
        int n = p.Length; var vs = new List<Vector3>(); var ts = new List<int>(); var uv = new List<Vector2>();
        Vector3 t0 = (p[1] - p[0]).normalized; Vector3 nrm = Vector3.Cross(t0, Vector3.right); if (nrm.sqrMagnitude < 0.01f) nrm = Vector3.Cross(t0, Vector3.forward); nrm.Normalize();
        for (int j = 0; j < n; j++)
        {
            Vector3 t = (j == 0 ? p[1] - p[0] : (j == n - 1 ? p[n - 1] - p[n - 2] : p[j + 1] - p[j - 1])).normalized;
            nrm = (nrm - t * Vector3.Dot(nrm, t)).normalized; Vector3 b = Vector3.Cross(t, nrm);
            for (int i = 0; i <= seg; i++) { float f = (float)i / seg, ph = f * Mathf.PI * 2f; vs.Add(p[j] + (nrm * Mathf.Cos(ph) + b * Mathf.Sin(ph)) * r[j]); uv.Add(new Vector2(f, (float)j / (n - 1))); }
        }
        for (int j = 0; j < n - 1; j++) for (int i = 0; i < seg; i++) { int a = j * (seg + 1) + i, b2 = a + 1, c = a + seg + 1, d = c + 1; ts.Add(a); ts.Add(c); ts.Add(b2); ts.Add(b2); ts.Add(c); ts.Add(d); }
        var m = new Mesh(); m.SetVertices(vs); m.SetUVs(0, uv); m.SetTriangles(ts, 0);
        var v = m.vertices; var tr = m.triangles; float vol = 0;
        for (int i = 0; i < tr.Length; i += 3) vol += Vector3.Dot(v[tr[i]], Vector3.Cross(v[tr[i + 1]], v[tr[i + 2]]));
        if (vol < 0) { for (int i = 0; i < tr.Length; i += 3) { int a = tr[i]; tr[i] = tr[i + 1]; tr[i + 1] = a; } m.triangles = tr; }
        m.RecalculateNormals(); return Guardar(m, nom);
    }

    static float Alt(float x, float z) { return T.SampleHeight(new Vector3(x, 0, z)) + T.transform.position.y; }
    static float Pend(float x, float z) { var p = T.transform.position; var s = T.terrainData.size; return T.terrainData.GetSteepness((x - p.x) / s.x, (z - p.z) / s.z); }
    static bool EnNave(float x, float z, float m) { return Mathf.Abs(x + 24f) < 26f + m && Mathf.Abs(z - 48f) < 40f + m; }
    static bool EnPortal(float x, float z, float m) { return (x + 56f) * (x + 56f) + (z - 26f) * (z - 26f) < (24f + m) * (24f + m); }

    static GameObject Cubito(Transform p, string n, Vector3 pos, Vector3 esc, Material m)
    {
        var g = new GameObject(n); g.transform.SetParent(p, false); g.transform.localPosition = pos; g.transform.localScale = esc;
        g.AddComponent<MeshFilter>().sharedMesh = cubo; g.AddComponent<MeshRenderer>().sharedMaterial = m; return g;
    }
    static GameObject Bola(Transform p, string n, Vector3 pos, Vector3 esc, Material m)
    {
        var g = Cubito(p, n, pos, esc, m); g.GetComponent<MeshFilter>().sharedMesh = esfera; return g;
    }

    // malla de charco irregular pegada al terreno
    static Mesh MallaCharco(string nom, Vector3 centro, float radio, float escala, float dy, int semilla)
    {
        int seg = 28, anillos = 4;
        var vs = new List<Vector3>(); var ts = new List<int>(); var uv = new List<Vector2>();
        vs.Add(V(0, Alt(centro.x, centro.z) + dy - centro.y, 0)); uv.Add(new Vector2(0.5f, 0.5f));
        for (int a = 1; a <= anillos; a++)
        {
            float f = (float)a / anillos;
            for (int s = 0; s < seg; s++)
            {
                float ang = s * Mathf.PI * 2f / seg;
                float var = 1f + 0.12f * Mathf.Sin(ang * 3f + semilla) + 0.07f * Mathf.Sin(ang * 5f + semilla * 2f);
                float rr = radio * escala * f * var;
                float x = centro.x + Mathf.Sin(ang) * rr, z = centro.z + Mathf.Cos(ang) * rr;
                vs.Add(V(x - centro.x, Alt(x, z) + dy - centro.y, z - centro.z)); uv.Add(new Vector2(0.5f + Mathf.Sin(ang) * f * 0.5f, 0.5f + Mathf.Cos(ang) * f * 0.5f));
            }
        }
        System.Action<int, int, int> tri = (a, b, c) =>
        {
            Vector3 n = Vector3.Cross(vs[b] - vs[a], vs[c] - vs[a]);
            if (n.y < 0) { int t = b; b = c; c = t; }
            ts.Add(a); ts.Add(b); ts.Add(c);
        };
        for (int s = 0; s < seg; s++) tri(0, 1 + s, 1 + (s + 1) % seg);
        for (int a = 1; a < anillos; a++)
            for (int s = 0; s < seg; s++)
            {
                int i0 = 1 + (a - 1) * seg + s, i1 = 1 + (a - 1) * seg + (s + 1) % seg, o0 = 1 + a * seg + s, o1 = 1 + a * seg + (s + 1) % seg;
                tri(i0, o0, i1); tri(i1, o0, o1);
            }
        var m = new Mesh(); m.SetVertices(vs); m.SetUVs(0, uv); m.SetTriangles(ts, 0); m.RecalculateNormals();
        return Guardar(m, nom);
    }

    static bool Libre(Vector3 p, float r)
    {
        foreach (var c in Physics.OverlapSphere(p + Vector3.up * (r + 0.3f), r, ~0, QueryTriggerInteraction.Ignore)) { if (c is TerrainCollider) continue; return false; }
        return true;
    }

    public static string Construir()
    {
        if (Application.isPlaying) return "Play activo";
        T = Terrain.activeTerrain; if (T == null) return "sin terreno";
        foreach (var n in new[] { "TerminalDiario", "CanvasDiario", "DronCompanero", "CharcosAcido", "BrilloNocturnoCharcos" }) { GameObject g; while ((g = GameObject.Find(n)) != null) Object.DestroyImmediate(g); }
        if (AssetDatabase.IsValidFolder(D)) AssetDatabase.DeleteAsset(D);
        AssetDatabase.CreateFolder("Assets", "Companero");
        Random.InitState(777);
        cubo = Primitiva(PrimitiveType.Cube, "Cubo"); esfera = Primitiva(PrimitiveType.Sphere, "Esfera");
        var log = new System.Text.StringBuilder();
        Physics.SyncTransforms();

        // ================= TERMINAL EN LA CABINA =================
        var matMetal = Mat("TermMetal", C(55, 60, 68), 0.45f, 0.7f, 0f);
        var matPantalla = Mat("TermPantalla", C(70, 235, 210), 0.6f, 0f, 0.6f);
        var matTexto = Mat("TermTexto", C(8, 40, 38), 0.2f, 0f, 0f);
        var matCursor = Mat("TermCursor", C(8, 40, 38), 0.2f, 0f, 0f);
        Vector3 centroCab = V(-14.78f, 3.35f, 32.41f), pos = V(-16.2f, 3.35f, 33.8f);
        var term = new GameObject("TerminalDiario"); term.transform.position = pos;
        term.transform.rotation = Quaternion.LookRotation(new Vector3(centroCab.x - pos.x, 0, centroCab.z - pos.z).normalized, Vector3.up);
        Cubito(term.transform, "Base", V(0, 0.06f, 0), V(0.8f, 0.12f, 0.6f), matMetal);
        Cubito(term.transform, "Pedestal", V(0, 0.55f, 0), V(0.5f, 0.9f, 0.35f), matMetal);
        var incl = new GameObject("Inclinada"); incl.transform.SetParent(term.transform, false); incl.transform.localPosition = V(0, 1.15f, 0.02f); incl.transform.localRotation = Quaternion.Euler(-22f, 0, 0);
        Cubito(incl.transform, "Marco", V(0, 0, -0.02f), V(0.95f, 0.62f, 0.08f), matMetal);
        var pan = Cubito(incl.transform, "Pantalla", V(0, 0, 0.025f), V(0.82f, 0.49f, 0.01f), matPantalla);
        float[] anchos = { 0.6f, 0.45f, 0.55f, 0.3f, 0.5f };
        for (int i = 0; i < anchos.Length; i++) Cubito(incl.transform, "Linea", V(-0.36f + anchos[i] * 0.5f, 0.17f - i * 0.075f, 0.032f), V(anchos[i], 0.03f, 0.005f), matTexto);
        var cur = Cubito(incl.transform, "Cursor", V(-0.3f, 0.17f - 5 * 0.075f, 0.032f), V(0.08f, 0.035f, 0.005f), matCursor);
        var tc = term.AddComponent<BoxCollider>(); tc.center = V(0, 0.75f, 0); tc.size = V(0.95f, 1.5f, 0.65f);

        // Canvas del diario
        var cv = new GameObject("CanvasDiario"); var canvas = cv.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 30;
        var sc = cv.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080);
        var panel = new GameObject("Panel"); panel.transform.SetParent(cv.transform, false);
        var pimg = panel.AddComponent<Image>(); pimg.color = new Color(0.03f, 0.06f, 0.08f, 0.93f);
        var prt = panel.GetComponent<RectTransform>(); prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0.5f); prt.sizeDelta = new Vector2(1000, 520);
        var po = panel.AddComponent<Outline>(); po.effectColor = new Color(0.27f, 0.92f, 0.82f, 0.9f); po.effectDistance = new Vector2(3, -3);
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        System.Func<string, int, Color, TextAnchor, Vector2, Vector2, Text> txt = (n, size, col, anc, apos, sd) =>
        {
            var g = new GameObject(n); g.transform.SetParent(panel.transform, false); var t = g.AddComponent<Text>(); t.font = font; t.fontSize = size; t.color = col; t.alignment = anc; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            var rt = t.rectTransform; rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.anchoredPosition = apos; rt.sizeDelta = sd; return t;
        };
        var tit = txt("Titulo", 32, new Color(0.45f, 0.95f, 0.88f), TextAnchor.MiddleLeft, new Vector2(0, 205), new Vector2(920, 60));
        var cue = txt("Cuerpo", 34, new Color(0.92f, 0.96f, 0.96f), TextAnchor.UpperLeft, new Vector2(0, 20), new Vector2(920, 330));
        var pie = txt("Pie", 26, new Color(0.6f, 0.75f, 0.78f), TextAnchor.MiddleCenter, new Vector2(0, -225), new Vector2(920, 50));
        var td = term.AddComponent<TerminalDiario>(); td.pantalla = pan.GetComponent<Renderer>(); td.cursor = cur.transform; td.panel = panel; td.titulo = tit; td.cuerpo = cue; td.pie = pie; td.distancia = 2.6f; td.emisionMax = 0.6f;
        panel.SetActive(false);
        log.Append("terminal ok; ");

        // ================= DRON =================
        var matCasco = Mat("DronCasco", C(70, 76, 88), 0.55f, 0.6f, 0f);
        var matOjo = Mat("DronOjo", C(60, 230, 255), 0.7f, 0f, 0.6f);
        var matAro = Mat("DronAro", C(40, 200, 240), 0.6f, 0f, 0.4f);
        var matBisel = Mat("DronBisel", C(18, 20, 26), 0.8f, 0.3f, 0f);
        var circ = new Vector3[33]; var rad = new float[33];
        for (int i = 0; i <= 32; i++) { float a = i * Mathf.PI * 2f / 32f; circ[i] = V(Mathf.Cos(a) * 0.3f, 0, Mathf.Sin(a) * 0.3f); rad[i] = 0.022f; }
        var mallaAro = Tubo("AroDron", circ, rad, 8);
        var dron = new GameObject("DronCompanero");
        var jug = GameObject.FindGameObjectWithTag("Player");
        dron.transform.position = (jug != null ? jug.transform.position : V(36, 3, -17)) + V(2, 2, -2);
        var cuerpo = new GameObject("Cuerpo"); cuerpo.transform.SetParent(dron.transform, false);
        Bola(cuerpo.transform, "Esfera", Vector3.zero, V(0.4f, 0.4f, 0.4f), matCasco);
        var aroGo = new GameObject("Aro"); aroGo.transform.SetParent(cuerpo.transform, false); aroGo.AddComponent<MeshFilter>().sharedMesh = mallaAro; var rAro = aroGo.AddComponent<MeshRenderer>(); rAro.sharedMaterial = matAro;
        Bola(cuerpo.transform, "Bisel", V(0, 0.02f, 0.17f), V(0.15f, 0.15f, 0.08f), matBisel);
        var ojo = Bola(cuerpo.transform, "Ojo", V(0, 0.02f, 0.2f), V(0.09f, 0.09f, 0.05f), matOjo);
        Cubito(cuerpo.transform, "Antena", V(0, 0.24f, -0.03f), V(0.015f, 0.1f, 0.015f), matBisel);
        Bola(cuerpo.transform, "PuntaAntena", V(0, 0.3f, -0.03f), V(0.04f, 0.04f, 0.04f), matAro);
        foreach (var rr in cuerpo.GetComponentsInChildren<Renderer>()) rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var lg = new GameObject("Foco"); lg.transform.SetParent(dron.transform, false); lg.transform.localPosition = V(0, -0.05f, 0.18f);
        var luz = lg.AddComponent<Light>(); luz.type = LightType.Spot; luz.spotAngle = 60f; luz.innerSpotAngle = 30f; luz.range = 12f; luz.intensity = 0f; luz.color = new Color(0.85f, 0.96f, 1f); luz.shadows = LightShadows.None; luz.enabled = false;
        var sphere = dron.AddComponent<SphereCollider>(); sphere.isTrigger = true; sphere.radius = 0.25f;
        var ds = dron.AddComponent<DronCompanero>(); ds.cuerpo = cuerpo.transform; ds.foco = luz; ds.ojo = ojo.GetComponent<Renderer>(); ds.aro = rAro; ds.intensidadMax = 1.2f; ds.emisionOjoMax = 0.6f; ds.emisionAroMax = 0.4f; ds.altura = 2f; ds.distancia = 3f;
        log.Append("dron ok; ");

        // ================= CHARCOS DE ÁCIDO =================
        var raiz = new GameObject("CharcosAcido").transform;
        var matAcido = Mat("Acido", C(70, 230, 90), 0.9f, 0f, 0.4f);
        var matBorde = Mat("AcidoBorde", C(35, 85, 40), 0.6f, 0f, 0f);
        var matBurb = Mat("AcidoBurbuja", Color.white, 0f, 0f, 0f, "Universal Render Pipeline/Particles/Unlit", true, true);
        var ocupados = new List<Vector3>();
        foreach (var n in new[] { "Hongos", "Geiseres", "Portal", "Obeliscos", "Botiquines", "CajasSuministros", "HongosRebote", "CofreDorado", "Cristales" })
        { var g = GameObject.Find(n); if (g == null) continue; ocupados.Add(g.transform.position); foreach (Transform c in g.transform) ocupados.Add(c.position); }
        foreach (var o in Object.FindObjectsOfType<CajaMunicion>()) ocupados.Add(o.transform.position);
        var renders = new List<Renderer>();
        int np = 0;
        for (int i = 0; i < 6; i++)
        {
            float diam = R(3f, 5f), radio = diam * 0.5f; bool ok = false; Vector3 p = Vector3.zero;
            for (int t = 0; t < 4000 && !ok; t++)
            {
                float a = (i * 60f + R(5f, 55f)) * Mathf.Deg2Rad, r = R(12f, 82f);
                float x = Mathf.Sin(a) * r, z = Mathf.Cos(a) * r;
                if (Mathf.Abs(x) > 88f || Mathf.Abs(z) > 88f || EnNave(x, z, 6f) || EnPortal(x, z, 6f)) continue;
                if ((x - 36f) * (x - 36f) + (z + 17f) * (z + 17f) < 144f) continue;
                float h = Alt(x, z); if (h < 2.9f || Pend(x, z) > 10f) continue;
                bool plano = true; float hmin = h, hmax = h;
                for (int k = 0; k < 8 && plano; k++)
                {
                    float ang = k * 45f * Mathf.Deg2Rad; float xx = x + Mathf.Sin(ang) * radio * 1.2f, zz = z + Mathf.Cos(ang) * radio * 1.2f; float hh = Alt(xx, zz);
                    if (hh < 2.75f) plano = false; hmin = Mathf.Min(hmin, hh); hmax = Mathf.Max(hmax, hh);
                }
                if (!plano || hmax - hmin > 0.7f) continue;
                p = V(x, h, z);
                bool lejos = true; foreach (var o in ocupados) { if ((o.x - x) * (o.x - x) + (o.z - z) * (o.z - z) < (radio + 3.5f) * (radio + 3.5f)) { lejos = false; break; } }
                if (!lejos || !Libre(p, radio * 0.9f)) continue;
                ok = true;
            }
            if (!ok) continue;
            ocupados.Add(p);
            var root = new GameObject("Charco_" + (i + 1)); root.transform.SetParent(raiz, false); root.transform.position = p;
            var sup = new GameObject("Acido"); sup.transform.SetParent(root.transform, false); sup.AddComponent<MeshFilter>().sharedMesh = MallaCharco("Charco" + i, p, radio, 1f, 0.05f, i * 3 + 1);
            var rs = sup.AddComponent<MeshRenderer>(); rs.sharedMaterial = matAcido; rs.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; renders.Add(rs);
            var bor = new GameObject("Borde"); bor.transform.SetParent(root.transform, false); bor.AddComponent<MeshFilter>().sharedMesh = MallaCharco("Borde" + i, p, radio, 1.14f, 0.03f, i * 3 + 1);
            var rb = bor.AddComponent<MeshRenderer>(); rb.sharedMaterial = matBorde; rb.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // burbujas
            var bgo = new GameObject("Burbujas"); bgo.transform.SetParent(root.transform, false); bgo.transform.localPosition = V(0, 0.08f, 0); bgo.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            var ps = bgo.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var mm = ps.main; mm.loop = true; mm.duration = 3f; mm.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.4f); mm.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.3f); mm.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.25f);
            mm.startColor = new Color(0.55f, 1f, 0.6f, 0.55f); mm.maxParticles = 12; mm.gravityModifier = 0f;
            var em = ps.emission; em.rateOverTime = 6f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = radio * 0.75f; sh.radiusThickness = 1f;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0.2f), new Keyframe(0.7f, 1f), new Keyframe(1f, 1.3f)));
            var col = ps.colorOverLifetime; col.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0f, 0), new GradientAlphaKey(0.6f, 0.2f), new GradientAlphaKey(0f, 1) }); col.color = gr;
            var pr = bgo.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = matBurb; pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
            var ch = root.AddComponent<Charco>(); ch.radio = radio * 0.92f; ch.danioPorSegundo = 5f;
            np++;
        }
        log.Append("charcos=" + np + "; ");
        var bn = new GameObject("BrilloNocturnoCharcos").AddComponent<BrilloNocturno>(); bn.renderers = renders.ToArray(); bn.fraccionDia = 0.5f;

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        return log.ToString();
    }
}
