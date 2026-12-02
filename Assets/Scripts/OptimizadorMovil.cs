using UnityEngine;
using UnityEngine.SceneManagement;

// Ajustes de rendimiento/memoria solo para celular (no afecta a PC).
public class OptimizadorMovil : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Iniciar()
    {
        if (!Application.isMobilePlatform) return;
        var g = new GameObject("OptimizadorMovil");
        DontDestroyOnLoad(g);
        g.AddComponent<OptimizadorMovil>();
    }

    void Awake()
    {
        Application.targetFrameRate = 60;
        QualitySettings.vSyncCount = 0;
        QualitySettings.particleRaycastBudget = 16;
        QualitySettings.skinWeights = SkinWeights.TwoBones;
        SceneManager.sceneLoaded += AlCargar;
        Application.lowMemory += () => Resources.UnloadUnusedAssets();
        Ajustar();
    }

    void OnDestroy() { SceneManager.sceneLoaded -= AlCargar; }

    void AlCargar(Scene s, LoadSceneMode m) { Ajustar(); System.GC.Collect(); }

    void Ajustar()
    {
        // terreno: menos detalle y arboles lejanos
        foreach (var t in Terrain.activeTerrains)
        {
            if (t == null) continue;
            t.heightmapPixelError = Mathf.Max(t.heightmapPixelError, 30f);
            t.detailObjectDistance = Mathf.Min(t.detailObjectDistance, 20f);
            t.detailObjectDensity = Mathf.Min(t.detailObjectDensity, 0.5f);
            t.treeDistance = Mathf.Min(t.treeDistance, 70f);
            t.treeBillboardDistance = Mathf.Min(t.treeBillboardDistance, 35f);
            t.basemapDistance = Mathf.Min(t.basemapDistance, 60f);
        }
        // lago: menos criaturas simultaneas (cada una anima mallas y particulas)
        var z = Object.FindFirstObjectByType<ZonaLago>();
        if (z != null)
        {
            z.topeCriaturas = Mathf.Min(z.topeCriaturas, 10);
            int otros = 0;
            foreach (var c in Object.FindObjectsByType<CriaturaLago>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (!(c is PiranaPez)) otros++;
            ZonaLago.CupoPeces = Mathf.Max(0, z.topeCriaturas - otros);
        }
        // camara: distancia de dibujo razonable
        var cam = Camera.main;
        if (cam != null) cam.farClipPlane = Mathf.Min(cam.farClipPlane, 160f);
    }
}
