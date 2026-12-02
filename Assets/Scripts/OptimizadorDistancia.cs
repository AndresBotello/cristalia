using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Apaga renderizadores y luces lejanas de los grupos con muchos objetos pequeños (criaturas, escombros, cristales de orilla...).
// La distancia se ajusta con el nivel de calidad (Baja y Móvil la acortan).
public class OptimizadorDistancia : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Iniciar() { SceneManager.sceneLoaded -= AlCargar; SceneManager.sceneLoaded += AlCargar; Crear(SceneManager.GetActiveScene()); }
    static void AlCargar(Scene s, LoadSceneMode m) { Crear(s); }
    static void Crear(Scene s)
    {
        if (s.name != "SampleScene") return;
        if (FindFirstObjectByType<OptimizadorDistancia>() != null) return;
        new GameObject("OptimizadorDistancia").AddComponent<OptimizadorDistancia>();
    }

    struct Entrada { public Renderer r; public Light l; public Transform t; public float dist; public bool visible; }
    static readonly string[] grupos = { "Criaturas", "EscombrosNave", "CristalesOrilla", "Hongos", "HongosRebote", "PlantasAlien", "Medusas", "MedusasFlotantes", "CharcosAcido", "RocasFlotantes" };
    static readonly float[] distancias = { 70f, 55f, 80f, 85f, 80f, 75f, 90f, 90f, 85f, 100f };

    static readonly string[] gruposLuz = { "Cristales", "CristalesOrilla", "CharcosAcido", "Geiseres", "NaveEstrellada", "CajasMunicion", "LuzNave", "Lago_Peligros" };
    static readonly float[] distLuz = { 45f, 45f, 45f, 70f, 80f, 35f, 80f, 80f };

    public static bool Pausado;   // la introduccion lo detiene para que la caida de la nave no pierda fuego ni humo
    readonly List<Entrada> lista = new List<Entrada>();
    Camera cam; int cursor; bool segunda;

    static float Factor()
    {
        string q = QualitySettings.names[QualitySettings.GetQualityLevel()];
        if (q == "Movil") return 0.6f; if (q == "Baja") return 0.75f; if (q == "Alta") return 1.3f; return 1f;
    }

    IEnumerator Start()
    {
        for (int i = 0; i < 6; i++) yield return null;
        Reunir();
        float t = 0f;
        while (true)
        {
            // reparte el trabajo: ~150 entradas por pasada
            yield return null;
            if (Pausado) continue;
            if (cam == null) cam = Camera.main;
            if (cam == null || lista.Count == 0) continue;
            t += Time.deltaTime; if (t > 20f && !segunda) { segunda = true; Reunir(); }
            Vector3 cp = cam.transform.position; float f = Factor();
            int n = Mathf.Min(150, lista.Count);
            for (int k = 0; k < n; k++)
            {
                cursor = (cursor + 1) % lista.Count;
                var e = lista[cursor];
                if (e.t == null) continue;
                float lim = e.dist * f * (e.visible ? 1.08f : 1f);
                bool ver = (e.t.position - cp).sqrMagnitude < lim * lim;
                if (ver == e.visible) continue;
                if (e.r != null) e.r.enabled = ver;
                if (e.l != null) e.l.enabled = ver;
                e.visible = ver; lista[cursor] = e;
            }
        }
    }

    void Reunir()
    {
        // restaura lo apagado y vuelve a reunir
        foreach (var e in lista) { if (e.visible) continue; if (e.r != null) e.r.enabled = true; if (e.l != null) e.l.enabled = true; }
        lista.Clear();
        for (int i = 0; i < grupos.Length; i++)
        {
            var g = GameObject.Find(grupos[i]); if (g == null) continue;
            foreach (var r in g.GetComponentsInChildren<Renderer>(false))
            {
                if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer || !r.enabled) continue;
                lista.Add(new Entrada { r = r, t = r.transform, dist = distancias[i], visible = true });
            }
        }
        for (int i = 0; i < gruposLuz.Length; i++)
        {
            var g = GameObject.Find(gruposLuz[i]); if (g == null) continue;
            foreach (var l in g.GetComponentsInChildren<Light>(false)) if (l.enabled && l.type != LightType.Directional) lista.Add(new Entrada { l = l, t = l.transform, dist = distLuz[i], visible = true });
            foreach (var r in g.GetComponentsInChildren<ParticleSystemRenderer>(false)) if (r.enabled) lista.Add(new Entrada { r = r, t = r.transform, dist = distLuz[i] + 15f, visible = true });
        }
        var mv = FindFirstObjectByType<MundoVivo>();
        if (mv != null)
            foreach (var l in mv.GetComponentsInChildren<Light>(false)) if (l.enabled) lista.Add(new Entrada { l = l, t = l.transform, dist = 55f, visible = true });
        foreach (var nido in FindObjectsOfType<NidoEnemigos>())
            foreach (var l in nido.GetComponentsInChildren<Light>(false)) lista.Add(new Entrada { l = l, t = l.transform, dist = 60f, visible = true });
    }
}
