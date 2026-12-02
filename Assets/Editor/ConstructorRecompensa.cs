using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class ConstructorRecompensa
{
    const string D = "Assets/Recompensa";
    static Mesh cubo;
    static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
    static Color C(float r, float g, float b) { return new Color(r / 255f, g / 255f, b / 255f); }

    static Material Mat(string nom, Color c, float suav, float metal, float emisMax, string shader = "Universal Render Pipeline/Lit", bool transp = false, bool doble = false)
    {
        var m = new Material(Shader.Find(shader)); m.name = nom; m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", suav); m.SetFloat("_Metallic", metal);
        if (emisMax > 0f) { float mx = Mathf.Max(c.r, Mathf.Max(c.g, c.b)); m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(c.r / mx, c.g / mx, c.b / mx) * emisMax); }
        if (transp) { m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetFloat("_SrcBlend", 5); m.SetFloat("_DstBlend", 10); m.SetFloat("_ZWrite", 0); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = 3000; }
        if (doble) m.SetFloat("_Cull", 0f);
        AssetDatabase.CreateAsset(m, D + "/" + nom + ".mat"); return m;
    }

    static GameObject Cubito(Transform p, string n, Vector3 pos, Vector3 esc, Material m)
    {
        var g = new GameObject(n); g.transform.SetParent(p, false); g.transform.localPosition = pos; g.transform.localScale = esc;
        g.AddComponent<MeshFilter>().sharedMesh = cubo; g.AddComponent<MeshRenderer>().sharedMaterial = m; return g;
    }

    public static string Construir()
    {
        if (Application.isPlaying) return "Play activo";
        var dron = Object.FindObjectOfType<DronCompanero>(); if (dron == null) return "sin dron";
        var cr = Object.FindObjectOfType<CristalRecogible>(); if (cr == null) return "sin cristal base";
        foreach (var n in new[] { "TormentaCristales", "RecompensaObeliscos", "CanvasDron" }) { GameObject g; while ((g = GameObject.Find(n)) != null) Object.DestroyImmediate(g); }
        foreach (var n in new[] { "Alas", "DestelloMejora", "ChispasMejora", "Rayo" }) { Transform t; while ((t = dron.transform.Find(n)) != null) Object.DestroyImmediate(t.gameObject); }
        if (AssetDatabase.IsValidFolder(D)) AssetDatabase.DeleteAsset(D);
        AssetDatabase.CreateFolder("Assets", "Recompensa");
        var gtmp = GameObject.CreatePrimitive(PrimitiveType.Cube); cubo = Object.Instantiate(gtmp.GetComponent<MeshFilter>().sharedMesh); cubo.name = "Cubo"; Object.DestroyImmediate(gtmp);
        AssetDatabase.CreateAsset(cubo, D + "/Cubo.asset");

        // ---------- DRON ----------
        var matAla = Mat("AlaDron", C(40, 46, 58), 0.6f, 0.5f, 0f);
        var matBorde = Mat("AlaBorde", C(0, 255, 255), 0.5f, 0f, 1.0f);
        var cuerpo = dron.cuerpo;
        var alas = new GameObject("Alas"); alas.transform.SetParent(cuerpo, false);
        for (int i = 0; i < 2; i++)
        {
            float s = i == 0 ? 1f : -1f;
            var pivote = new GameObject(i == 0 ? "AlaDer" : "AlaIzq"); pivote.transform.SetParent(alas.transform, false); pivote.transform.localPosition = V(s * 0.17f, 0.04f, -0.03f);
            Cubito(pivote.transform, "Pala", V(s * 0.14f, 0, 0), V(0.28f, 0.012f, 0.12f), matAla);
            Cubito(pivote.transform, "Filo", V(s * 0.14f, 0, -0.06f), V(0.28f, 0.014f, 0.012f), matBorde);
            Cubito(pivote.transform, "Punta", V(s * 0.27f, 0, 0), V(0.02f, 0.014f, 0.12f), matBorde);
        }
        foreach (var r in alas.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        alas.SetActive(false);

        var dg = new GameObject("DestelloMejora"); dg.transform.SetParent(dron.transform, false);
        var dl = dg.AddComponent<Light>(); dl.type = LightType.Point; dl.color = new Color(0.4f, 1f, 1f); dl.intensity = 1.5f; dl.range = 6f; dl.shadows = LightShadows.None; dl.enabled = false;

        var matChispa = Mat("ChispaDron", new Color(0.4f, 1f, 1f, 1f), 0f, 0f, 0f, "Universal Render Pipeline/Particles/Unlit", true, true);
        var cg = new GameObject("ChispasMejora"); cg.transform.SetParent(dron.transform, false);
        var ps = cg.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var mm = ps.main; mm.loop = false; mm.playOnAwake = false; mm.duration = 1f; mm.startLifetime = 0.7f; mm.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3.5f); mm.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f); mm.startColor = new Color(0.4f, 1f, 1f, 1f); mm.maxParticles = 20;
        var em = ps.emission; em.rateOverTime = 0; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 18) });
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.2f;
        var col = ps.colorOverLifetime; col.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1f, 0), new GradientAlphaKey(0f, 1) }); col.color = gr;
        var pr = cg.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = matChispa; pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        var matRayo = Mat("RayoDron", new Color(0.25f, 1f, 1f, 1f), 0f, 0f, 0f, "Universal Render Pipeline/Particles/Unlit");
        var rg = new GameObject("Rayo"); rg.transform.SetParent(dron.transform, false);
        var lr = rg.AddComponent<LineRenderer>(); lr.positionCount = 2; lr.useWorldSpace = true; lr.startWidth = 0.05f; lr.endWidth = 0.03f; lr.sharedMaterial = matRayo;
        lr.startColor = lr.endColor = new Color(0.25f, 1f, 1f, 1f); lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; lr.enabled = false;

        // HUD pequeño del modo
        var cv = new GameObject("CanvasDron"); var canvas = cv.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 5;
        var sc = cv.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080);
        var tg = new GameObject("TextoModoDron"); tg.transform.SetParent(cv.transform, false);
        var tx = tg.AddComponent<Text>(); tx.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); tx.fontSize = 24; tx.color = new Color(0.6f, 0.95f, 1f); tx.alignment = TextAnchor.UpperLeft; tx.text = "Dron: modo luz  [T]";
        var o = tg.AddComponent<Outline>(); o.effectColor = new Color(0, 0, 0, 0.8f); o.effectDistance = new Vector2(1.5f, -1.5f);
        var rt = tx.rectTransform; rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 1); rt.anchoredPosition = new Vector2(30, -130); rt.sizeDelta = new Vector2(600, 36);

        dron.alas = alas.transform; dron.destello = dl; dron.chispas = ps; dron.rayo = lr; dron.hud = tx; dron.rangoDisparo = 25f; dron.cadencia = 0.8f; dron.danio = 10f;
        EditorUtility.SetDirty(dron);

        // ---------- TORMENTA ----------
        var raiz = new GameObject("TormentaCristales");
        var matCristal = Object.Instantiate(cr.GetComponentInParent<Transform>().root == null ? null : (cr.raiz != null ? cr.raiz : cr.transform.parent.gameObject).GetComponentInChildren<Renderer>().sharedMaterial);
        matCristal.name = "CristalTormenta"; matCristal.EnableKeyword("_EMISSION"); matCristal.SetColor("_EmissionColor", new Color(0.2f, 1f, 1f, 1f) * 1.0f);
        AssetDatabase.CreateAsset(matCristal, D + "/CristalTormenta.mat");
        var matEfecto = Mat("EfectoTormenta", new Color(0.4f, 1f, 1f, 1f), 0f, 0f, 0f, "Universal Render Pipeline/Particles/Unlit", true, true);
        var matEstela = Mat("EstelaTormenta", new Color(0.3f, 1f, 1f, 0.8f), 0f, 0f, 0f, "Universal Render Pipeline/Particles/Unlit", true, true);

        var origen = cr.raiz != null ? cr.raiz : cr.transform.parent.gameObject;
        var pl = Object.Instantiate(origen); pl.name = "Plantilla"; pl.transform.SetParent(raiz.transform, false);
        pl.transform.position = Vector3.zero; pl.transform.rotation = Quaternion.identity; pl.transform.localScale = Vector3.one * 1.3f;
        foreach (var c in pl.GetComponentsInChildren<CristalRecogible>(true)) Object.DestroyImmediate(c);
        foreach (var r in pl.GetComponentsInChildren<Renderer>(true)) { r.sharedMaterial = matCristal; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
        var disp = pl.GetComponentInChildren<SphereCollider>(true); disp.isTrigger = true; disp.radius = 1.1f; disp.enabled = false;
        var eg = new GameObject("Estela"); eg.transform.SetParent(pl.transform, false); eg.transform.localPosition = V(0, 0.7f, 0);
        var tr = eg.AddComponent<TrailRenderer>(); tr.time = 0.5f; tr.startWidth = 0.45f; tr.endWidth = 0f; tr.minVertexDistance = 0.3f; tr.sharedMaterial = matEstela;
        tr.startColor = new Color(0.4f, 1f, 1f, 0.9f); tr.endColor = new Color(0.1f, 0.8f, 1f, 0f); tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; tr.emitting = true;
        var cs = pl.AddComponent<CristalTormenta>(); cs.disparador = disp; cs.estela = tr; cs.matEfecto = matEfecto;
        pl.SetActive(false);

        var tc = raiz.AddComponent<TormentaCristales>(); tc.plantilla = pl; tc.matEfecto = matEfecto; tc.duracion = 60f; tc.intervalo = 1.5f; tc.alturaCaida = 40f; tc.vidaCristal = 90f; tc.maxCristales = 40; tc.oscurecer = 0.3f;
        new GameObject("RecompensaObeliscos").AddComponent<RecompensaObeliscos>();

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        return "ok; plantilla=" + origen.name;
    }
}
