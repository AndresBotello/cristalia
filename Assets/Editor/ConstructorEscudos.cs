using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class ConstructorEscudos
{
    const string D = "Assets/Escudos";
    static Terrain T;
    static Mesh cubo, esfera;
    static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
    static Color C(float r, float g, float b) { return new Color(r / 255f, g / 255f, b / 255f); }
    static float R(float a, float b) { return Random.Range(a, b); }

    static Mesh Prim(PrimitiveType pt, string nom) { var g = GameObject.CreatePrimitive(pt); var m = Object.Instantiate(g.GetComponent<MeshFilter>().sharedMesh); Object.DestroyImmediate(g); m.name = nom; AssetDatabase.CreateAsset(m, D + "/" + nom + ".asset"); return m; }
    static Material Mat(string nom, Color c, float suav, float metal, float emisMax, bool transp = false)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit")); m.name = nom; m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", suav); m.SetFloat("_Metallic", metal);
        if (emisMax > 0f) { float mx = Mathf.Max(c.r, Mathf.Max(c.g, c.b)); m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(c.r / mx, c.g / mx, c.b / mx) * emisMax); }
        if (transp) { m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetFloat("_SrcBlend", 5); m.SetFloat("_DstBlend", 10); m.SetFloat("_ZWrite", 0); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = 3000; }
        AssetDatabase.CreateAsset(m, D + "/" + nom + ".mat"); return m;
    }
    static GameObject Pieza(Transform p, Mesh me, string n, Vector3 pos, Vector3 esc, Material m)
    {
        var g = new GameObject(n); g.transform.SetParent(p, false); g.transform.localPosition = pos; g.transform.localScale = esc;
        g.AddComponent<MeshFilter>().sharedMesh = me; g.AddComponent<MeshRenderer>().sharedMaterial = m; return g;
    }

    static float Alt(float x, float z) { return T.SampleHeight(new Vector3(x, 0, z)) + T.transform.position.y; }
    static float Pend(float x, float z) { var p = T.transform.position; var s = T.terrainData.size; return T.terrainData.GetSteepness((x - p.x) / s.x, (z - p.z) / s.z); }
    static bool EnNave(float x, float z, float m) { return Mathf.Abs(x + 24f) < 26f + m && Mathf.Abs(z - 48f) < 40f + m; }
    static bool EnPortal(float x, float z, float m) { return (x + 56f) * (x + 56f) + (z - 26f) * (z - 26f) < (24f + m) * (24f + m); }
    static bool Libre(Vector3 p, float r)
    {
        foreach (var c in Physics.OverlapSphere(p + Vector3.up * (r + 0.3f), r, ~0, QueryTriggerInteraction.Ignore)) { if (c is TerrainCollider) continue; return false; }
        return true;
    }

    public static string Construir()
    {
        if (Application.isPlaying) return "Play activo";
        T = Terrain.activeTerrain; if (T == null) return "sin terreno";
        foreach (var n in new[] { "Escudos", "CanvasEscudo", "BrilloNocturnoEscudos" }) { GameObject g; while ((g = GameObject.Find(n)) != null) Object.DestroyImmediate(g); }
        if (AssetDatabase.IsValidFolder(D)) AssetDatabase.DeleteAsset(D);
        AssetDatabase.CreateFolder("Assets", "Escudos");
        Random.InitState(909);
        cubo = Prim(PrimitiveType.Cube, "Cubo"); esfera = Prim(PrimitiveType.Sphere, "Esfera");
        Physics.SyncTransforms();
        var log = new System.Text.StringBuilder();

        // ---- rayos de los Acechadores ----
        int nz = 0;
        foreach (var a in Object.FindObjectsOfType<Acechador>(true))
        {
            var z = a.GetComponent<AcechadorRayo>(); if (z == null) z = a.gameObject.AddComponent<AcechadorRayo>();
            z.alcanceMin = 4f; z.alcanceMax = 16f; z.intervaloMin = 4f; z.intervaloMax = 7f; z.aviso = 0.6f; z.danio = 8f; nz++;
        }
        log.Append("acechadores con rayo=" + nz + "; ");

        // ---- escudos recogibles ----
        var matBurbuja = Mat("EscudoBurbuja", C(70, 150, 255), 0.9f, 0f, 0.3f, true); matBurbuja.SetColor("_BaseColor", new Color(70 / 255f, 150 / 255f, 1f, 0.3f));
        var matNucleo = Mat("EscudoNucleo", C(60, 160, 255), 0.7f, 0f, 0.5f);
        var matAro = Mat("EscudoAro", C(190, 220, 255), 0.6f, 0.6f, 0f);
        var raiz = new GameObject("Escudos").transform;
        var ocupados = new List<Vector3>();
        foreach (var n in new[] { "Hongos", "Geiseres", "Obeliscos", "Botiquines", "CajasSuministros", "HongosRebote", "CharcosAcido", "CofreDorado" })
        { var g = GameObject.Find(n); if (g == null) continue; ocupados.Add(g.transform.position); foreach (Transform c in g.transform) ocupados.Add(c.position); }
        var brill = new List<Renderer>();
        int ne = 0;
        for (int i = 0; i < 8; i++)
        {
            bool nave = i < 3; bool ok = false; Vector3 p = Vector3.zero;
            for (int t = 0; t < 3000 && !ok; t++)
            {
                float x, z;
                if (nave) { x = R(-24f - 34f, -24f + 34f); z = R(48f - 46f, 48f + 46f); if (!EnNave(x, z, 8f) || EnNave(x, z, -2f) && false) continue; }
                else { float a = R(0f, 360f) * Mathf.Deg2Rad, r = R(14f, 85f); x = Mathf.Sin(a) * r; z = Mathf.Cos(a) * r; if (Mathf.Abs(x) > 88f || Mathf.Abs(z) > 88f || EnNave(x, z, 6f)) continue; }
                if (EnPortal(x, z, 4f)) continue;
                if ((x - 36f) * (x - 36f) + (z + 17f) * (z + 17f) < 36f) continue;
                float h = Alt(x, z); if (h < 2.8f || Pend(x, z) > 20f) continue;
                p = V(x, h, z);
                bool lejos = true; foreach (var o in ocupados) if ((o.x - x) * (o.x - x) + (o.z - z) * (o.z - z) < 36f) { lejos = false; break; }
                if (!lejos || !Libre(p, 0.6f)) continue;
                ok = true;
            }
            if (!ok) continue;
            ocupados.Add(p);
            var root = new GameObject("Escudo_" + (i + 1)); root.transform.SetParent(raiz, false); root.transform.position = p + Vector3.up * 0.75f;
            var vis = new GameObject("Visual"); vis.transform.SetParent(root.transform, false);
            var bur = Pieza(vis.transform, esfera, "Burbuja", Vector3.zero, V(0.8f, 0.8f, 0.8f), matBurbuja); bur.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; brill.Add(bur.GetComponent<Renderer>());
            var nuc = Pieza(vis.transform, cubo, "Nucleo", Vector3.zero, V(0.3f, 0.42f, 0.1f), matNucleo); nuc.transform.localRotation = Quaternion.Euler(0, 0, 0); brill.Add(nuc.GetComponent<Renderer>());
            var top = Pieza(vis.transform, cubo, "Hombro", V(0, 0.14f, 0), V(0.42f, 0.1f, 0.12f), matAro);
            var pun = Pieza(vis.transform, cubo, "Punta", V(0, -0.2f, 0), V(0.18f, 0.18f, 0.1f), matNucleo); pun.transform.localRotation = Quaternion.Euler(0, 0, 45f); brill.Add(pun.GetComponent<Renderer>());
            var es = root.AddComponent<EscudoRecogible>(); es.visual = vis.transform; es.valor = 50f; es.distancia = 3f; ne++;
        }
        log.Append("escudos=" + ne + "; ");
        var bn = new GameObject("BrilloNocturnoEscudos").AddComponent<BrilloNocturno>(); bn.renderers = brill.ToArray(); bn.fraccionDia = 0.5f;

        // ---- HUD de escudo ----
        var cv = new GameObject("CanvasEscudo"); var canvas = cv.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 5;
        var sc = cv.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080);
        var tg = new GameObject("TextoEscudo"); tg.transform.SetParent(cv.transform, false);
        var tx = tg.AddComponent<Text>(); tx.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); tx.fontSize = 28; tx.color = new Color(0.45f, 0.75f, 1f); tx.alignment = TextAnchor.UpperLeft; tx.text = "Escudo: 0";
        var ol = tg.AddComponent<Outline>(); ol.effectColor = new Color(0, 0, 0, 0.8f); ol.effectDistance = new Vector2(1.5f, -1.5f);
        var rt = tx.rectTransform; rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 1); rt.anchoredPosition = new Vector2(30, -170); rt.sizeDelta = new Vector2(500, 40);
        cv.AddComponent<EscudoHUD>().texto = tx;
        tg.SetActive(false);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        return log.ToString();
    }
}
