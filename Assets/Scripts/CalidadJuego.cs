using UnityEngine;
using UnityEngine.SceneManagement;

// Calidad grafica ligera: 0 Baja / 1 Media / 2 Alta. Se guarda en PlayerPrefs y se aplica al cargar cada escena.
public static class CalidadJuego
{
    const string Clave = "CalidadJuego";
    public static readonly string[] Nombres = { "Baja", "Media", "Alta" };

    public static int Nivel
    {
        get { return Mathf.Clamp(PlayerPrefs.GetInt(Clave, 2), 0, 2); }
        set { PlayerPrefs.SetInt(Clave, Mathf.Clamp(value, 0, 2)); PlayerPrefs.Save(); }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Iniciar()
    {
        SceneManager.sceneLoaded -= AlCargar; SceneManager.sceneLoaded += AlCargar;
        Aplicar();
    }
    static void AlCargar(Scene s, LoadSceneMode m) { Aplicar(); }

    public static void Aplicar()
    {
        int n = Nivel;
        var amb = GameObject.Find("AmbienteLigero");
        if (amb != null)
        {
            amb.SetActive(n >= 1);
            if (n >= 1)
                foreach (var ps in amb.GetComponentsInChildren<ParticleSystem>(true))
                {
                    var main = ps.main;
                    if (!bases.ContainsKey(ps)) bases[ps] = main.maxParticles;
                    main.maxParticles = Mathf.Max(1, Mathf.RoundToInt(bases[ps] * (n == 1 ? 0.5f : 1f)));
                }
        }
        var poi = GameObject.Find("PuntosDeInteres");
        if (poi != null)
            foreach (var l in poi.GetComponentsInChildren<Light>(true)) l.enabled = n >= 1;
        foreach (var t in Terrain.activeTerrains)
        {
            if (!distBase.ContainsKey(t)) distBase[t] = new Vector2(t.detailObjectDistance, t.heightmapPixelError);
            var b = distBase[t];
            t.detailObjectDistance = n == 0 ? 0f : (n == 1 ? Mathf.Min(b.x, 35f) : b.x);
            t.heightmapPixelError = n == 0 ? Mathf.Max(b.y, 12f) : b.y;
        }
    }

    static readonly System.Collections.Generic.Dictionary<ParticleSystem, int> bases = new System.Collections.Generic.Dictionary<ParticleSystem, int>();
    static readonly System.Collections.Generic.Dictionary<Terrain, Vector2> distBase = new System.Collections.Generic.Dictionary<Terrain, Vector2>();
}
