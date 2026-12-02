using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ConstructorFantasia
{
    const string D = "Assets/Fantasia";
    static Terrain T;
    static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
    static Color C(float r, float g, float b) { return new Color(r / 255f, g / 255f, b / 255f); }
    static float R(float a, float b) { return Random.Range(a, b); }

    static Mesh Guardar(Mesh m, string n) { m.name = n; m.RecalculateBounds(); AssetDatabase.CreateAsset(m, D + "/" + n + ".asset"); return m; }

    static Mesh LoftY(string nom, float[][] s, int seg, bool orientar = true)
    {
        var vs = new List<Vector3>(); var uv = new List<Vector2>(); var ts = new List<int>(); int n = s.Length;
        for (int j = 0; j < n; j++)
            for (int i = 0; i <= seg; i++)
            {
                float f = (float)i / seg, ph = f * Mathf.PI * 2f;
                vs.Add(new Vector3(s[j][1] * Mathf.Sin(ph), s[j][0], s[j][2] * Mathf.Cos(ph)));
                uv.Add(new Vector2(f, (float)j / (n - 1)));
            }
        for (int j = 0; j < n - 1; j++)
            for (int i = 0; i < seg; i++) { int a = j * (seg + 1) + i, b = a + 1, c = a + seg + 1, d = c + 1; ts.Add(a); ts.Add(c); ts.Add(b); ts.Add(b); ts.Add(c); ts.Add(d); }
        int jm = n / 2; int ti = (jm * seg) * 6;
        Vector3 v0 = vs[ts[ti]], v1 = vs[ts[ti + 1]], v2 = vs[ts[ti + 2]];
        if (Vector3.Dot(Vector3.Cross(v1 - v0, v2 - v0), new Vector3(v0.x, 0, v0.z)) < 0) for (int k = 0; k < ts.Count; k += 3) { int t = ts[k]; ts[k] = ts[k + 1]; ts[k + 1] = t; }
        var m = new Mesh(); m.SetVertices(vs); m.SetUVs(0, uv); m.SetTriangles(ts, 0); m.RecalculateNormals();
        return Guardar(m, nom);
    }
    static float[] S(float y, float rx, float rz) { return new[] { y, rx, rz }; }

    static Mesh Tubo(string nom, Vector3[] p, float[] r, int seg)
    {
        int n = p.Length; var vs = new List<Vector3>(); var uv = new List<Vector2>(); var ts = new List<int>();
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

    static Mesh Primitiva(PrimitiveType pt, string nom)
    {
        var g = GameObject.CreatePrimitive(pt); var src = g.GetComponent<MeshFilter>().sharedMesh; Object.DestroyImmediate(g);
        var m = Object.Instantiate(src); return Guardar(m, nom);
    }

    static Material Mat(string nom, Color c, float suav, float emisMax, bool transp, float alfa, bool doble, string shader = "Universal Render Pipeline/Lit")
    {
        var m = new Material(Shader.Find(shader)); m.name = nom;
        c.a = alfa; m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", suav); m.SetFloat("_Metallic", 0f);
        if (emisMax > 0f)
        {
            float mx = Mathf.Max(c.r, Mathf.Max(c.g, c.b)); Color e = new Color(c.r / mx, c.g / mx, c.b / mx) * emisMax;
            m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", e);
        }
        if (transp)
        {
            m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetFloat("_SrcBlend", 5); m.SetFloat("_DstBlend", 10); m.SetFloat("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = 3000;
        }
        if (doble) m.SetFloat("_Cull", 0f);
        AssetDatabase.CreateAsset(m, D + "/" + nom + ".mat"); return m;
    }

    static float Alt(float x, float z) { return T.SampleHeight(new Vector3(x, 0, z)) + T.transform.position.y; }
    static float Pend(float x, float z) { var p = T.transform.position; var s = T.terrainData.size; return T.terrainData.GetSteepness((x - p.x) / s.x, (z - p.z) / s.z); }

    static bool ZonaProhibida(float x, float z, float margen)
    {
        if ((x + 56f) * (x + 56f) + (z - 26f) * (z - 26f) < (24f + margen) * (24f + margen)) return true;
        if (Mathf.Abs(x + 24f) < 26f + margen && Mathf.Abs(z - 48f) < 40f + margen) return true;
        if ((x - 36f) * (x - 36f) + (z + 17f) * (z + 17f) < 64f) return true;
        return false;
    }

    static bool Libre(Vector3 p, float r)
    {
        foreach (var c in Physics.OverlapSphere(p + Vector3.up * (r + 0.3f), r, ~0, QueryTriggerInteraction.Ignore)) { if (c is TerrainCollider) continue; return false; }
        return true;
    }

    static bool EsOrilla(float x, float z)
    {
        for (int a = 0; a < 8; a++) { float an = a * 45f * Mathf.Deg2Rad; if (Alt(x + Mathf.Sin(an) * 7f, z + Mathf.Cos(an) * 7f) < 2.2f) return true; }
        return false;
    }

    public static string Construir()
    {
        if (Application.isPlaying) return "Play activo";
        T = Terrain.activeTerrain; if (T == null) return "sin terreno";
        foreach (var n in new[] { "Hongos", "MedusasFlotantes", "RocasFlotantes", "AuroraCielo" }) { var g = GameObject.Find(n); if (g != null) Object.DestroyImmediate(g); }
        if (AssetDatabase.IsValidFolder(D)) AssetDatabase.DeleteAsset(D);
        AssetDatabase.CreateFolder("Assets", "Fantasia");
        Random.InitState(2026);
        var log = new System.Text.StringBuilder();
        var esfera = Primitiva(PrimitiveType.Sphere, "Esfera"); var cubo = Primitiva(PrimitiveType.Cube, "Cubo");

        // ================= HONGOS =================
        var hongos = new GameObject("Hongos").transform;
        Color[] cols = { C(150, 70, 200), C(50, 200, 210), C(220, 50, 140) };
        string[] cn = { "Violeta", "Cian", "Magenta" };
        var matSombrero = new Material[3]; var matTallo = new Material[3]; Color[] emis = new Color[3];
        for (int i = 0; i < 3; i++)
        {
            matSombrero[i] = Mat("Sombrero_" + cn[i], cols[i], 0.45f, 0.8f, false, 1f, false);
            Color tl = Color.Lerp(cols[i], C(235, 228, 245), 0.55f); matTallo[i] = Mat("Tallo_" + cn[i], tl, 0.3f, 0f, false, 1f, false);
            float mx = Mathf.Max(cols[i].r, Mathf.Max(cols[i].g, cols[i].b)); emis[i] = new Color(cols[i].r / mx, cols[i].g / mx, cols[i].b / mx) * 0.8f;
        }
        var matMancha = Mat("Mancha", C(240, 235, 250), 0.35f, 0f, false, 1f, false);
        var matEspora = Mat("Espora", C(255, 255, 255), 0f, 0f, true, 1f, true, "Universal Render Pipeline/Particles/Unlit");
        int creados = 0, intentos = 0;
        while (creados < 25 && intentos < 4000)
        {
            intentos++;
            bool orilla = creados < 14;
            float x = R(-88f, 88f), z = R(-88f, 88f);
            float h = Alt(x, z);
            if (h < 2.7f || ZonaProhibida(x, z, 4f)) continue;
            if (Pend(x, z) > 18f) continue;
            if (orilla) { if (!EsOrilla(x, z) || h > 6f) continue; }
            else { if (x * x + z * z < 55f * 55f || h > 14f) continue; }
            float u = R(0f, 1f);
            float alto = Mathf.Lerp(1f, 3f, u), diam = Mathf.Lerp(1.5f, 4f, Mathf.Clamp01(u * 0.6f + R(0f, 0.5f)));
            if (!Libre(new Vector3(x, h, z), diam * 0.5f + 0.2f)) continue;
            int ci = creados % 3;
            var root = new GameObject("Hongo_" + (creados + 1)); root.transform.SetParent(hongos, false);
            root.transform.position = new Vector3(x, h - 0.05f, z); root.transform.rotation = Quaternion.Euler(0, R(0, 360), 0);
            float curva = R(-0.35f, 0.35f) * alto;
            var tallo = new GameObject("Tallo"); tallo.transform.SetParent(root.transform, false);
            float rb = 0.16f + 0.05f * alto, rt = 0.11f + 0.03f * alto;
            var tm = Tubo("Tallo_" + (creados + 1), new[] { V(0, -0.1f, 0), V(curva * 0.25f, alto * 0.3f, 0), V(curva * 0.75f, alto * 0.65f, 0), V(curva, alto, 0) }, new[] { rb * 1.3f, rb, (rb + rt) * 0.5f, rt }, 8);
            tallo.AddComponent<MeshFilter>().sharedMesh = tm; tallo.AddComponent<MeshRenderer>().sharedMaterial = matTallo[ci];
            var somb = new GameObject("Sombrero"); somb.transform.SetParent(root.transform, false);
            somb.transform.localPosition = new Vector3(curva, alto + diam * 0.08f, 0); somb.transform.localScale = new Vector3(diam, diam * 0.45f, diam);
            somb.AddComponent<MeshFilter>().sharedMesh = esfera; var rs = somb.AddComponent<MeshRenderer>(); rs.sharedMaterial = matSombrero[ci];
            int nm = Random.Range(6, 10);
            for (int k = 0; k < nm; k++)
            {
                float az = R(0, 6.28f), el = R(0.35f, 1.25f); // elevación desde horizonte
                Vector3 dir = new Vector3(Mathf.Cos(az) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Sin(az) * Mathf.Cos(el));
                var mn = new GameObject("Mancha"); mn.transform.SetParent(somb.transform, false);
                mn.transform.localPosition = dir * 0.5f * 0.97f;
                float md = R(0.08f, 0.17f);
                mn.transform.localScale = new Vector3(md, md * 0.5f, md);
                mn.transform.localRotation = Quaternion.FromToRotation(Vector3.up, dir);
                mn.AddComponent<MeshFilter>().sharedMesh = esfera; mn.AddComponent<MeshRenderer>().sharedMaterial = matMancha;
            }
            var es = new GameObject("Esporas"); es.transform.SetParent(somb.transform, false); es.transform.localPosition = new Vector3(0, 0.4f, 0); es.transform.localScale = new Vector3(1f / diam, 1f / (diam * 0.45f), 1f / diam);
            var ps = es.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = true; main.playOnAwake = false; main.maxParticles = 15; main.startLifetime = 3f; main.startSpeed = 0.35f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.15f); main.simulationSpace = ParticleSystemSimulationSpace.World; main.gravityModifier = -0.02f;
            Color ec = Color.Lerp(cols[ci], Color.white, 0.5f); ec.a = 0.4f; main.startColor = ec;
            var em = ps.emission; em.rateOverTime = 6f; em.enabled = false;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 28f; sh.radius = diam * 0.25f; sh.rotation = new Vector3(-90, 0, 0);
            var col = ps.colorOverLifetime; col.enabled = true; var gr = new Gradient();
            gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(0.4f, 0.25f), new GradientAlphaKey(0, 1) });
            col.color = gr;
            var pr = es.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = matEspora; pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var hg = root.AddComponent<Hongo>(); hg.sombrero = somb.transform; hg.rendSombrero = rs; hg.esporas = ps; hg.emision = emis[ci]; hg.radioEsporas = 6f;
            creados++;
        }
        log.Append("hongos=" + creados + " (intentos " + intentos + "); ");

        // ================= MEDUSAS =================
        var medusas = new GameObject("MedusasFlotantes").transform;
        var domoM = LoftY("DomoMedusa", new[] { S(0f, 0.5f, 0.5f), S(0.12f, 0.47f, 0.47f), S(0.26f, 0.38f, 0.38f), S(0.36f, 0.24f, 0.24f), S(0.41f, 0.1f, 0.1f), S(0.42f, 0.01f, 0.01f) }, 14);
        var tentM = Tubo("Tentaculo", new[] { V(0, 0, 0), V(0.02f, -0.35f, 0), V(-0.02f, -0.7f, 0.01f), V(0.02f, -1.05f, 0), V(0f, -1.4f, 0) }, new[] { 0.03f, 0.024f, 0.018f, 0.012f, 0.004f }, 6);
        var matDomo = Mat("DomoMedusa", C(150, 80, 230), 0.8f, 0.6f, true, 0.45f, true);
        var matTent = Mat("TentaculoMedusa", C(50, 200, 210), 0.5f, 0.6f, false, 1f, false);
        int nmed = 0, it = 0;
        while (nmed < 10 && it < 2000)
        {
            it++;
            float x = R(-85f, 85f), z = R(-85f, 85f);
            if ((x + 56f) * (x + 56f) + (z - 26f) * (z - 26f) < 20f * 20f) continue;
            float suelo = Mathf.Max(Alt(x, z), 2.3f);
            var root = new GameObject("MedusaFlotante_" + (nmed + 1)); root.transform.SetParent(medusas, false);
            float alt = suelo + R(3.6f, 7.4f);
            root.transform.position = new Vector3(x, alt, z);
            float sc = R(1.0f, 2.0f);
            var domo = new GameObject("Domo"); domo.transform.SetParent(root.transform, false); domo.transform.localScale = Vector3.one * sc;
            domo.AddComponent<MeshFilter>().sharedMesh = domoM; domo.AddComponent<MeshRenderer>().sharedMaterial = matDomo;
            var tents = new Transform[4];
            for (int k = 0; k < 4; k++)
            {
                float a = k * 90f * Mathf.Deg2Rad + 0.4f;
                var tg = new GameObject("Tentaculo" + k); tg.transform.SetParent(root.transform, false);
                tg.transform.localPosition = new Vector3(Mathf.Sin(a) * 0.3f * sc, 0.02f, Mathf.Cos(a) * 0.3f * sc); tg.transform.localScale = Vector3.one * sc;
                tg.AddComponent<MeshFilter>().sharedMesh = tentM; tg.AddComponent<MeshRenderer>().sharedMaterial = matTent; tents[k] = tg.transform;
            }
            var mf = root.AddComponent<MedusaFlotante>(); mf.domo = domo.transform; mf.tentaculos = tents;
            mf.radio = R(3f, 6f); mf.velAng = R(0.12f, 0.28f) * (Random.value < 0.5f ? -1f : 1f); mf.altura = alt; mf.amp = 0.5f; mf.freq = R(0.6f, 1.1f);
            // el centro de la órbita queda en la posición inicial; ajustar para que la medusa arranque sobre el círculo
            root.transform.position = new Vector3(x, alt, z);
            nmed++;
        }
        log.Append("medusas=" + nmed + "; ");

        // ================= ROCAS FLOTANTES =================
        var rocas = new GameObject("RocasFlotantes").transform;
        var cono = LoftY("ConoRoca", new[] { S(-0.5f, 0.5f, 0.5f), S(-0.499f, 0.5f, 0.5f), S(0.5f, 0.001f, 0.001f) }, 5);
        var cristalM = LoftY("CristalRoca", new[] { S(-0.5f, 0.001f, 0.001f), S(-0.1f, 0.3f, 0.3f), S(0.5f, 0.001f, 0.001f) }, 5);
        var matRoca = Mat("RocaOscura", C(34, 30, 44), 0.25f, 0f, false, 1f, false);
        var matCris = Mat("CristalRoca", C(50, 200, 210), 0.8f, 0.8f, false, 1f, false);
        int nr = 0; it = 0;
        while (nr < 6 && it < 2000)
        {
            it++;
            float x = R(-85f, 85f), z = R(-85f, 85f);
            if (ZonaProhibida(x, z, 14f)) continue;
            bool lejos = true; foreach (Transform o in rocas) if ((o.position.x - x) * (o.position.x - x) + (o.position.z - z) * (o.position.z - z) < 20f * 20f) lejos = false;
            if (!lejos) continue;
            float suelo = Mathf.Max(Alt(x, z), 2.3f);
            float tam = R(2f, 5f);
            var root = new GameObject("RocaFlotante_" + (nr + 1)); root.transform.SetParent(rocas, false);
            root.transform.position = new Vector3(x, suelo + R(6f, 14f), z); root.transform.rotation = Quaternion.Euler(R(-10, 10), R(0, 360), R(-10, 10));
            bool esCono = nr % 2 == 1;
            var cuerpo = new GameObject("Cuerpo"); cuerpo.transform.SetParent(root.transform, false);
            cuerpo.AddComponent<MeshFilter>().sharedMesh = esCono ? cono : cubo; cuerpo.AddComponent<MeshRenderer>().sharedMaterial = matRoca;
            cuerpo.transform.localScale = esCono ? new Vector3(tam * 0.8f, tam, tam * 0.8f) : new Vector3(tam * R(0.7f, 1f), tam * R(0.6f, 0.9f), tam * R(0.7f, 1f));
            // cristal incrustado en una cara lateral
            var cr = new GameObject("Cristal"); cr.transform.SetParent(root.transform, false);
            Vector3 dir = new Vector3(R(-1f, 1f), R(-0.2f, 0.5f), R(-1f, 1f)).normalized;
            float cs = tam * R(0.25f, 0.35f);
            cr.transform.localPosition = dir * tam * (esCono ? 0.2f : 0.38f);
            cr.transform.localRotation = Quaternion.FromToRotation(Vector3.up, dir); cr.transform.localScale = new Vector3(cs * 0.6f, cs * 1.4f, cs * 0.6f);
            cr.AddComponent<MeshFilter>().sharedMesh = cristalM; cr.AddComponent<MeshRenderer>().sharedMaterial = matCris;
            var rf = root.AddComponent<RocaFlotante>(); rf.amp = R(0.3f, 0.5f); rf.freq = R(0.2f, 0.4f); rf.giro = R(3f, 8f) * (Random.value < 0.5f ? -1f : 1f);
            nr++;
        }
        log.Append("rocas=" + nr + "; ");

        // ================= AURORA =================
        var au = new GameObject("AuroraCielo"); var comp = au.AddComponent<AuroraCielo>();
        var matAur = Mat("Aurora", Color.white, 0f, 0f, true, 1f, true, "Universal Render Pipeline/Particles/Unlit");
        var matMet = Mat("EstrellaFugaz", Color.white, 0f, 0f, true, 1f, true, "Universal Render Pipeline/Particles/Unlit");
        Vector3[] pos = { V(0, 62, 115), V(-115, 72, -5), V(55, 58, -115) }; float[] rot = { 180f, 90f, 0f };
        Color[] ac = { C(60, 230, 160), C(150, 90, 230), C(60, 220, 200) };
        var bandas = new MeshRenderer[3];
        for (int k = 0; k < 3; k++)
        {
            var b = new GameObject("Banda_" + (k + 1)); b.transform.SetParent(au.transform, false); b.transform.position = pos[k]; b.transform.rotation = Quaternion.Euler(0, rot[k], 0);
            b.AddComponent<MeshFilter>(); var mr = b.AddComponent<MeshRenderer>(); mr.sharedMaterial = matAur; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.enabled = false; bandas[k] = mr;
        }
        comp.bandas = bandas; comp.colores = ac; comp.matMeteoro = matMet; comp.alfaMax = 0.25f;
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        return log.ToString();
    }
}
