using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class ConstructorAventura
{
    const string D = "Assets/Aventura";
    static Terrain T;
    static Mesh cubo, esfera;
    static List<Vector3> usados = new List<Vector3>();
    static List<Renderer> brillantes = new List<Renderer>();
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

    // obelisco con caras planas: tronco de pirámide + punta
    static Mesh MallaObelisco(string nom, float h, float b, float t, float tip)
    {
        var vs = new List<Vector3>(); var ts = new List<int>();
        Vector3[] bs = { V(-b, 0, -b), V(b, 0, -b), V(b, 0, b), V(-b, 0, b) };
        Vector3[] tp = { V(-t, h, -t), V(t, h, -t), V(t, h, t), V(-t, h, t) };
        Vector3 apex = V(0, h + tip, 0);
        System.Action<Vector3, Vector3, Vector3> tri = (a, c, d) =>
        {
            Vector3 cen = (a + c + d) / 3f; Vector3 n = Vector3.Cross(c - a, d - a);
            if (Vector3.Dot(n, new Vector3(cen.x, 0, cen.z)) < 0) { var x = c; c = d; d = x; }
            int i0 = vs.Count; vs.Add(a); vs.Add(c); vs.Add(d); ts.Add(i0); ts.Add(i0 + 1); ts.Add(i0 + 2);
        };
        for (int i = 0; i < 4; i++)
        {
            int j = (i + 1) % 4;
            tri(bs[i], bs[j], tp[j]); tri(bs[i], tp[j], tp[i]);
            tri(tp[i], tp[j], apex);
        }
        var m = new Mesh(); m.SetVertices(vs); m.SetTriangles(ts, 0); m.RecalculateNormals();
        var uv = new Vector2[vs.Count]; for (int i = 0; i < uv.Length; i++) uv[i] = new Vector2(vs[i].x, vs[i].y); m.uv = uv;
        return Guardar(m, nom);
    }

    static float Alt(float x, float z) { return T.SampleHeight(new Vector3(x, 0, z)) + T.transform.position.y; }
    static float Pend(float x, float z) { var p = T.transform.position; var s = T.terrainData.size; return T.terrainData.GetSteepness((x - p.x) / s.x, (z - p.z) / s.z); }
    static bool EnNave(float x, float z, float margen) { return Mathf.Abs(x + 24f) < 26f + margen && Mathf.Abs(z - 48f) < 40f + margen; }
    static bool EnPortal(float x, float z, float margen) { return (x + 56f) * (x + 56f) + (z - 26f) * (z - 26f) < (24f + margen) * (24f + margen); }
    static bool Libre(Vector3 p, float r)
    {
        foreach (var c in Physics.OverlapSphere(p + Vector3.up * (r + 0.3f), r, ~0, QueryTriggerInteraction.Ignore)) { if (c is TerrainCollider) continue; return false; }
        return true;
    }
    static bool Lejos(Vector3 p, float d) { foreach (var u in usados) if ((u.x - p.x) * (u.x - p.x) + (u.z - p.z) * (u.z - p.z) < d * d) return false; return true; }

    // devuelve posición válida
    static bool Buscar(out Vector3 pos, bool nave, float radio, float sep, float pendMax, float dMin = 0, float dMax = 90, float ang0 = 0, float ang1 = 360)
    {
        for (int i = 0; i < 3000; i++)
        {
            float x, z;
            if (nave) { x = R(-24f - 34f, -24f + 34f); z = R(48f - 46f, 48f + 46f); }
            else
            {
                float a = R(ang0, ang1) * Mathf.Deg2Rad, r = R(dMin, dMax); x = Mathf.Sin(a) * r; z = Mathf.Cos(a) * r;
                if (Mathf.Abs(x) > 90f || Mathf.Abs(z) > 90f) continue;
            }
            if (nave) { if (!EnNave(x, z, 8f)) continue; }
            else { if (EnPortal(x, z, 4f) || EnNave(x, z, 6f)) continue; }
            if (EnPortal(x, z, 3f)) continue;
            float h = Alt(x, z); if (h < 2.8f) continue;
            if (Pend(x, z) > pendMax) continue;
            var p = new Vector3(x, h, z);
            if (!Lejos(p, sep) || !Libre(p, radio)) continue;
            if ((x - 36f) * (x - 36f) + (z + 17f) * (z + 17f) < 36f) continue;
            pos = p; usados.Add(p); return true;
        }
        pos = Vector3.zero; return false;
    }

    static GameObject Cubito(Transform p, string n, Vector3 pos, Vector3 esc, Material m)
    {
        var g = new GameObject(n); g.transform.SetParent(p, false); g.transform.localPosition = pos; g.transform.localScale = esc;
        g.AddComponent<MeshFilter>().sharedMesh = cubo; g.AddComponent<MeshRenderer>().sharedMaterial = m; return g;
    }

    public static string Construir()
    {
        if (Application.isPlaying) return "Play activo";
        T = Terrain.activeTerrain; if (T == null) return "sin terreno";
        foreach (var n in new[] { "HongosRebote", "Botiquines", "CajasSuministros", "Obeliscos", "CofreDorado", "CanvasObeliscos", "BrilloNocturnoObjetos" }) { var g = GameObject.Find(n); if (g != null) Object.DestroyImmediate(g); }
        if (AssetDatabase.IsValidFolder(D)) AssetDatabase.DeleteAsset(D);
        AssetDatabase.CreateFolder("Assets", "Aventura");
        Random.InitState(4242); usados.Clear(); brillantes.Clear();
        cubo = Primitiva(PrimitiveType.Cube, "Cubo"); esfera = Primitiva(PrimitiveType.Sphere, "Esfera");
        var log = new System.Text.StringBuilder();
        // posiciones ya ocupadas por otros elementos del planeta
        foreach (var n in new[] { "Hongos", "Geiseres", "Portal" }) { var g = GameObject.Find(n); if (g == null) continue; foreach (Transform c in g.transform) usados.Add(c.position); }
        foreach (var o in Object.FindObjectsOfType<CajaMunicion>()) usados.Add(o.transform.position);

        // ---- géiseres: tope de partículas ----
        var gei = GameObject.Find("Geiseres");
        if (gei != null) foreach (Transform g in gei.transform) { var ps = g.GetComponentInChildren<ParticleSystem>(); if (ps != null) { var m = ps.main; m.maxParticles = 25; } var gs = g.GetComponent<Geiser>(); if (gs != null) { gs.alturaChorro = 10f; gs.impulso = 12f; gs.duracionChorro = 2f; gs.intervaloMin = 6f; gs.intervaloMax = 10f; EditorUtility.SetDirty(gs); } }

        // ---- hongos trampolín ----
        var hr = new GameObject("HongosRebote").transform;
        var matCap = Mat("CapRebote", C(90, 100, 235), 0.5f, 0f, 0.5f); var matTallo = Mat("TalloRebote", C(200, 205, 245), 0.3f, 0f, 0f);
        var matPunto = Mat("PuntoRebote", C(190, 210, 255), 0.4f, 0f, 0f);
        var matPart = Mat("PartRebote", Color.white, 0f, 0f, 0f, "Universal Render Pipeline/Particles/Unlit", true, true);
        int nh = 0;
        for (int i = 0; i < 8; i++)
        {
            Vector3 pos; if (!Buscar(out pos, false, 2.2f, 14f, 10f, 12f, 88f)) continue;
            float d = R(3.2f, 4.2f), hc = d * 0.42f, hs = R(1.1f, 1.5f);
            var root = new GameObject("HongoRebote_" + (i + 1)); root.transform.SetParent(hr, false); root.transform.position = pos - Vector3.up * 0.05f; root.transform.rotation = Quaternion.Euler(0, R(0, 360), 0);
            var tallo = new GameObject("Tallo"); tallo.transform.SetParent(root.transform, false);
            tallo.AddComponent<MeshFilter>().sharedMesh = Tubo("TalloR" + i, new[] { V(0, -0.1f, 0), V(0, hs * 0.3f, 0), V(0.05f, hs * 0.7f, 0), V(0, hs + 0.1f, 0) }, new[] { 0.5f, 0.38f, 0.34f, 0.36f }, 10);
            tallo.AddComponent<MeshRenderer>().sharedMaterial = matTallo;
            var cap = new GameObject("Sombrero"); cap.transform.SetParent(root.transform, false); cap.transform.localPosition = V(0, hs + hc * 0.05f, 0); cap.transform.localScale = V(d, hc, d);
            cap.AddComponent<MeshFilter>().sharedMesh = esfera; var rc = cap.AddComponent<MeshRenderer>(); rc.sharedMaterial = matCap; brillantes.Add(rc);
            for (int k = 0; k < 9; k++)
            {
                float az = R(0, 6.28f), el = R(0.45f, 1.3f); Vector3 dir = V(Mathf.Cos(az) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Sin(az) * Mathf.Cos(el));
                var mn = Cubito(cap.transform, "Mancha", dir * 0.49f, V(0.12f, 0.06f, 0.12f) * R(0.8f, 1.4f), matPunto); mn.GetComponent<MeshFilter>().sharedMesh = esfera; mn.transform.localRotation = Quaternion.FromToRotation(Vector3.up, dir);
            }
            float top = hs + hc * 0.05f + hc * 0.5f;
            var sol = new GameObject("Superficie"); sol.transform.SetParent(root.transform, false);
            var bc = sol.AddComponent<BoxCollider>(); bc.center = V(0, top - 0.25f, 0); bc.size = V(d * 0.72f, 0.5f, d * 0.72f);
            var pis = new GameObject("Pisada"); pis.transform.SetParent(root.transform, false);
            var tc = pis.AddComponent<BoxCollider>(); tc.isTrigger = true; tc.center = V(0, top + 0.2f, 0); tc.size = V(d * 0.72f, 0.6f, d * 0.72f);
            var rb = pis.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
            var efx = new GameObject("Rebote"); efx.transform.SetParent(root.transform, false); efx.transform.localPosition = V(0, top, 0);
            var ps = efx.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var mm = ps.main; mm.loop = false; mm.playOnAwake = false; mm.duration = 0.5f; mm.startLifetime = 0.6f; mm.startSpeed = new ParticleSystem.MinMaxCurve(2f, 4f); mm.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.25f);
            mm.startColor = new Color(0.65f, 0.75f, 1f, 0.6f); mm.maxParticles = 20; mm.gravityModifier = 0.3f;
            var em = ps.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 14) });
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = d * 0.3f; sh.rotation = V(-90, 0, 0); sh.radiusThickness = 0.3f;
            var col = ps.colorOverLifetime; col.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0.6f, 0), new GradientAlphaKey(0, 1) }); col.color = gr;
            var pr = efx.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = matPart; pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var hs2 = pis.AddComponent<HongoRebote>(); hs2.sombrero = cap.transform; hs2.efecto = ps; hs2.impulso = 14f;
            nh++;
        }
        log.Append("rebote=" + nh + "; ");

        // ---- botiquines ----
        var bq = new GameObject("Botiquines").transform;
        var matBlanco = Mat("BotiquinBlanco", C(240, 240, 240), 0.5f, 0f, 0f); var matCruz = Mat("CruzVerde", C(40, 200, 90), 0.4f, 0f, 0.5f);
        int nb = 0;
        for (int i = 0; i < 10; i++)
        {
            bool nave = i >= 6; Vector3 pos; if (!Buscar(out pos, nave, 0.6f, 9f, 25f, 10f, 88f)) continue;
            var root = new GameObject("Botiquin_" + (i + 1)); root.transform.SetParent(bq, false); root.transform.position = pos + Vector3.up * 0.55f;
            var vis = new GameObject("Visual"); vis.transform.SetParent(root.transform, false);
            Cubito(vis.transform, "Caja", Vector3.zero, V(0.55f, 0.42f, 0.4f), matBlanco);
            Cubito(vis.transform, "Asa", V(0, 0.25f, 0), V(0.2f, 0.05f, 0.06f), matBlanco);
            for (int f = 0; f < 4; f++)
            {
                Quaternion q = Quaternion.Euler(0, f * 90f, 0); float hz = (f % 2 == 0) ? 0.2f : 0.275f;
                var h1 = Cubito(vis.transform, "CruzH", q * V(0, 0, hz + 0.004f), V(0.2f, 0.06f, 0.012f), matCruz); h1.transform.localRotation = q; brillantes.Add(h1.GetComponent<Renderer>());
                var v1 = Cubito(vis.transform, "CruzV", q * V(0, 0, hz + 0.004f), V(0.06f, 0.2f, 0.012f), matCruz); v1.transform.localRotation = q; brillantes.Add(v1.GetComponent<Renderer>());
            }
            var bs = root.AddComponent<Botiquin>(); bs.visual = vis.transform; bs.cura = 40f; nb++;
        }
        log.Append("botiquines=" + nb + "; ");

        // ---- cajas de suministros ----
        var cs = new GameObject("CajasSuministros").transform;
        var matMetal = Mat("MetalCaja", C(130, 138, 145), 0.55f, 0.85f, 0f); var matOscuro = Mat("MetalOscuro", C(60, 64, 70), 0.4f, 0.8f, 0f); var matAmarillo = Mat("Pestillo", C(220, 170, 40), 0.4f, 0.5f, 0f);
        int nc = 0;
        for (int i = 0; i < 8; i++)
        {
            bool nave = i >= 4; Vector3 pos; if (!Buscar(out pos, nave, 0.7f, 9f, 25f, 10f, 88f)) continue;
            var root = new GameObject("CajaSuministros_" + (i + 1)); root.transform.SetParent(cs, false); root.transform.position = pos + Vector3.up * 0.27f; root.transform.rotation = Quaternion.Euler(0, R(0, 360), 0);
            Cubito(root.transform, "Cuerpo", Vector3.zero, V(0.8f, 0.5f, 0.55f), matMetal);
            Cubito(root.transform, "Tapa", V(0, 0.26f, 0), V(0.84f, 0.05f, 0.59f), matOscuro);
            for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2) Cubito(root.transform, "Esquina", V(sx * 0.4f, 0, sz * 0.275f), V(0.06f, 0.54f, 0.06f), matOscuro);
            Cubito(root.transform, "Pestillo", V(0, 0.15f, 0.28f), V(0.14f, 0.1f, 0.03f), matAmarillo);
            Cubito(root.transform, "Franja", V(0, 0, 0.278f), V(0.7f, 0.04f, 0.01f), matOscuro);
            var bc = root.AddComponent<BoxCollider>(); bc.size = V(0.8f, 0.54f, 0.55f);
            var cm = root.AddComponent<CajaMunicion>(); cm.pistola = 24; cm.rifle = 60; cm.distancia = 3f; nc++;
        }
        log.Append("cajas=" + nc + "; ");

        // ---- obeliscos ----
        var ob = new GameObject("Obeliscos").transform;
        var matPiedra = Mat("PiedraObelisco", C(26, 24, 32), 0.3f, 0f, 0f);
        var mesh = MallaObelisco("Obelisco", 4.4f, 0.62f, 0.4f, 0.8f);
        int no = 0; var guardados = new List<Vector3>(usados); usados.Clear();
        for (int i = 0; i < 3; i++)
        {
            Vector3 pos; if (!Buscar(out pos, false, 1.0f, 45f, 18f, 30f, 88f, i * 120f, i * 120f + 120f)) continue;
            var root = new GameObject("Obelisco_" + (i + 1)); root.transform.SetParent(ob, false); root.transform.position = pos - Vector3.up * 0.1f; root.transform.rotation = Quaternion.Euler(0, R(0, 90), 0);
            var cuerpo = new GameObject("Piedra"); cuerpo.transform.SetParent(root.transform, false); cuerpo.AddComponent<MeshFilter>().sharedMesh = mesh; cuerpo.AddComponent<MeshRenderer>().sharedMaterial = matPiedra;
            var bc = root.AddComponent<BoxCollider>(); bc.center = V(0, 2.6f, 0); bc.size = V(1.1f, 5.2f, 1.1f);
            Cubito(root.transform, "Base", V(0, 0.15f, 0), V(1.7f, 0.3f, 1.7f), matPiedra);
            var matRuna = Mat("Runa" + i, C(50, 200, 210), 0.5f, 0f, 0.8f);
            var runas = new List<Renderer>();
            for (int f = 0; f < 4; f++)
            {
                Quaternion q = Quaternion.Euler(0, f * 90f, 0);
                for (int g = 0; g < 4; g++)
                {
                    float y = 1.0f + g * 0.85f; float zf = Mathf.Lerp(0.62f, 0.4f, y / 4.4f) + 0.012f; int tipo = Random.Range(0, 4);
                    var gp = new GameObject("Runa"); gp.transform.SetParent(root.transform, false); gp.transform.localRotation = q; gp.transform.localPosition = q * V(0, y, zf);
                    System.Action<float, float, float, float, float> barra = (cx, cy, sx, sy, rz) => { var c = Cubito(gp.transform, "r", V(cx, cy, 0), V(sx, sy, 0.02f), matRuna); c.transform.localRotation = Quaternion.Euler(0, 0, rz); runas.Add(c.GetComponent<Renderer>()); };
                    if (tipo == 0) { barra(0, 0, 0.05f, 0.34f, 0); barra(0, 0.06f, 0.2f, 0.05f, 0); }
                    else if (tipo == 1) { barra(-0.08f, 0, 0.05f, 0.34f, 0); barra(0.02f, -0.15f, 0.2f, 0.05f, 0); }
                    else if (tipo == 2) { barra(0, 0.15f, 0.22f, 0.05f, 0); barra(0, -0.15f, 0.22f, 0.05f, 0); barra(0, 0, 0.05f, 0.4f, 45f); }
                    else { barra(0, 0.14f, 0.22f, 0.05f, 0); barra(0, -0.14f, 0.22f, 0.05f, 0); barra(-0.1f, 0, 0.05f, 0.3f, 0); barra(0.1f, 0, 0.05f, 0.3f, 0); }
                }
            }
            var os = root.AddComponent<Obelisco>(); os.runas = runas.ToArray(); os.emisionMax = 0.8f; os.colorRuna = C(50, 200, 210); os.distancia = 3.5f; no++;
        }
        usados.AddRange(guardados); log.Append("obeliscos=" + no + "; ");

        // ---- cofre dorado ----
        Vector3 pc; bool okC = false; pc = Vector3.zero;
        for (int i = 0; i < 3000 && !okC; i++)
        {
            float a = R(0, 360) * Mathf.Deg2Rad, r = R(24f, 34f); float x = -24f + Mathf.Sin(a) * r, z = 48f + Mathf.Cos(a) * r;
            if (Mathf.Abs(x) > 88f || Mathf.Abs(z) > 88f || EnPortal(x, z, 6f)) continue;
            float h = Alt(x, z); if (h < 2.8f || Pend(x, z) > 10f) continue;
            var p = new Vector3(x, h, z); if (!Libre(p, 1.4f) || !Lejos(p, 5f)) continue; pc = p; okC = true;
        }
        var cofre = new GameObject("CofreDorado"); cofre.transform.position = pc;
        var oro = Mat("Oro", C(255, 200, 60), 0.6f, 0.85f, 0.5f); var cuero = Mat("CueroCofre", C(90, 55, 30), 0.3f, 0f, 0f);
        var dor = new List<Renderer>();
        var cb = Cubito(cofre.transform, "Cuerpo", V(0, 0.3f, 0), V(1.2f, 0.6f, 0.8f), oro); dor.Add(cb.GetComponent<Renderer>());
        var bisagra = new GameObject("Tapa"); bisagra.transform.SetParent(cofre.transform, false); bisagra.transform.localPosition = V(0, 0.6f, -0.4f);
        var tp = Cubito(bisagra.transform, "TapaPieza", V(0, 0.09f, 0.4f), V(1.24f, 0.18f, 0.84f), oro); dor.Add(tp.GetComponent<Renderer>());
        Cubito(bisagra.transform, "Cerrojo", V(0, 0.0f, 0.82f), V(0.14f, 0.16f, 0.04f), cuero);
        for (int s = -1; s <= 1; s += 2) { Cubito(cofre.transform, "Banda", V(s * 0.4f, 0.3f, 0), V(0.1f, 0.62f, 0.82f), cuero); var tb = Cubito(bisagra.transform, "BandaTapa", V(s * 0.4f, 0.1f, 0.4f), V(0.1f, 0.2f, 0.86f), cuero); }
        var cbc = cofre.AddComponent<BoxCollider>(); cbc.center = V(0, 0.3f, 0); cbc.size = V(1.2f, 0.6f, 0.8f);
        var cd = cofre.AddComponent<CofreDorado>(); cd.tapa = bisagra.transform; cd.dorados = dor.ToArray(); cd.rifle = 90; cd.curaGrande = 80f; cd.emisionMax = 0.5f;
        Vector3 haciaNave = new Vector3(-24f - pc.x, 0, 48f - pc.z); if (haciaNave.sqrMagnitude > 0.1f) cofre.transform.rotation = Quaternion.LookRotation(-haciaNave.normalized * 0 + new Vector3(pc.x + 24f, 0, pc.z - 48f).normalized, Vector3.up);
        log.Append("cofre=" + okC + "; ");

        // ---- contador UI ----
        var orig = GameObject.Find("CanvasContador");
        if (orig != null)
        {
            var cl = Object.Instantiate(orig); cl.name = "CanvasObeliscos";
            var cc = cl.GetComponent<ContadorCristales>(); if (cc != null) Object.DestroyImmediate(cc);
            var txt = cl.GetComponentInChildren<Text>(true); var rt = txt.rectTransform; rt.anchoredPosition = new Vector2(30f, -85f); txt.text = "Obeliscos: 0/3"; txt.name = "TextoObeliscos";
            var cs2 = cl.AddComponent<ContadorObeliscos>(); cs2.texto = txt;
            var canvas = cl.GetComponent<Canvas>(); canvas.sortingOrder = canvas.sortingOrder;
        }

        // ---- brillo nocturno ----
        var bn = new GameObject("BrilloNocturnoObjetos").AddComponent<BrilloNocturno>(); bn.renderers = brillantes.ToArray(); bn.fraccionDia = 0.35f;

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        return log.ToString();
    }
}
