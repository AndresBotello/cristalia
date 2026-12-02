using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

// Tutorial de objetivos para el movil: diapositivas con un mapa ilustrado (nave, cristales, armas, jefes...)
// y un boton para saltarlo. Se abre solo la primera vez y despues con el boton '?'.
public class TutorialMision : MonoBehaviour
{
    public static bool Abierto;
    static TutorialMision inst;
    public const string PrefVisto = "Cristalia_TutorialVisto";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar() { Abierto = false; inst = null; }

    // lanzador persistente: abre el tutorial solo la primera vez (movil y PC) y con la tecla H en PC
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CrearLanzador()
    {
        if (FindFirstObjectByType<LanzadorTutorial>() != null) return;
        var go = new GameObject("LanzadorTutorial"); DontDestroyOnLoad(go); go.AddComponent<LanzadorTutorial>();
    }

    public static void Abrir() { if (inst != null) return; var go = new GameObject("TutorialMision"); inst = go.AddComponent<TutorialMision>(); }

    enum T { Nave, Cristal, Arma, Guardian, Obelisco, Altar, Jefe, Nucleo }
    static readonly Color[] col = { Color.white, new Color(0.35f, 0.95f, 1f), new Color(1f, 0.6f, 0.15f), new Color(1f, 0.25f, 0.25f), new Color(0.75f, 0.45f, 1f), new Color(0.65f, 0.5f, 1f), new Color(1f, 0.1f, 0.1f), new Color(0.4f, 1f, 0.4f) };
    static readonly string[] nom = { "TU NAVE", "Cristales", "Armas", "GUARDIÁN", "Obeliscos", "ALTAR", "SERPIENTE", "NÚCLEO" };

    class Diap { public string titulo, texto; public T[] ver; }
    readonly List<Diap> diaps = new List<Diap>();
    readonly Dictionary<T, List<Vector3>> pos = new Dictionary<T, List<Vector3>>();

    const float MAPA = 640f;
    float mitad = 100f; int actual;
    Sprite disco, triangulo;
    RectTransform marcas, flecha; Transform jugador;
    readonly List<RectTransform> pulsos = new List<RectTransform>();
    TextMeshProUGUI tTitulo, tTexto, tPuntos; GameObject bAnterior; TextMeshProUGUI tSiguiente;
    bool puseInterfaz;

    void Awake()
    {
        Abierto = true; Time.timeScale = 0f;
        if (!EntradaTactil.Activa) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
        if (!Pausa.InterfazAbierta) { Pausa.InterfazAbierta = true; puseInterfaz = true; }
        var p = GameObject.FindGameObjectWithTag("Player"); if (p != null) jugador = p.transform;
        var g = FindFirstObjectByType<GuiaJugador>(); if (g != null) mitad = Mathf.Max(10f, g.mitadMundo);
        Reunir();
        Textos();
        disco = CrearDisco(); triangulo = CrearTriangulo();
        Construir();
        Mostrar(0);
    }

    void OnDestroy()
    {
        if (inst == this) inst = null;
        if (Abierto) { Abierto = false; if (Time.timeScale == 0f && !Pausa.EnPausa) Time.timeScale = 1f; }
        if (puseInterfaz) Pausa.InterfazAbierta = false;
    }

    void Cerrar()
    {
        PlayerPrefs.SetInt(PrefVisto, 1); PlayerPrefs.Save();
        Abierto = false; Time.timeScale = 1f;
        if (!EntradaTactil.Activa && !Pausa.EnPausa) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        if (puseInterfaz) { Pausa.InterfazAbierta = false; puseInterfaz = false; }
        Destroy(gameObject);
    }

    // ---------- datos ----------
    void Anadir(T t, Vector3 v) { List<Vector3> l; if (!pos.TryGetValue(t, out l)) { l = new List<Vector3>(); pos[t] = l; } l.Add(v); }

    void Reunir()
    {
        var inc = FindObjectsInactive.Include; var so = FindObjectsSortMode.None;
        foreach (var o in FindObjectsByType<SalidaNivel>(inc, so)) Anadir(T.Nave, o.transform.position);
        foreach (var o in FindObjectsByType<CristalRecogible>(inc, so)) Anadir(T.Cristal, o.transform.position);
        foreach (var o in FindObjectsByType<RecogerArma>(inc, so)) if (!o.name.Contains("Canon")) Anadir(T.Arma, o.transform.position);
        foreach (var o in FindObjectsByType<Guardian>(inc, so)) Anadir(T.Guardian, o.transform.position);
        foreach (var o in FindObjectsByType<Obelisco>(inc, so)) Anadir(T.Obelisco, o.transform.position);
        foreach (var o in FindObjectsByType<AltarOfrenda>(inc, so)) Anadir(T.Altar, o.transform.position);
        foreach (var o in FindObjectsByType<NucleoReparacion>(inc, so)) Anadir(T.Nucleo, o.transform.position);
        if (JefeSerpiente.Actual != null) Anadir(T.Jefe, JefeSerpiente.Actual.transform.position);
    }

    void Textos()
    {
        bool tac = EntradaTactil.Activa;
        diaps.Add(new Diap { titulo = "Bienvenido a Cristalia", texto = "Tu nave se estrelló y quedó dañada. Está marcada en blanco en el mapa.\n\nPara despegar tienes que reunir lo necesario y repararla. Te explico los pasos.", ver = new[] { T.Nave } });
        diaps.Add(new Diap { titulo = "1 · Recoge 10 cristales", texto = "Los cristales brillan en celeste por todo el planeta. Acércate para recogerlos.\n\nAl juntar 10 despierta el Guardián.", ver = new[] { T.Cristal } });
        diaps.Add(new Diap { titulo = "2 · Consigue las 4 armas", texto = "Las armas están repartidas por el mapa (naranja). Recógelas y cambia entre ellas " + (tac ? "con el botón Cambiar arma." : "con la rueda del ratón o las teclas 1 a 4."), ver = new[] { T.Arma } });
        diaps.Add(new Diap { titulo = "3 · Derrota al Guardián", texto = "Es el primer jefe. Dispara, esquiva " + (tac ? "con el botón Esquivar" : "con Ctrl") + " y no te quedes quieto.\n\nAl vencerlo suelta una llave de cristal.", ver = new[] { T.Guardian } });
        diaps.Add(new Diap { titulo = "4 · Obeliscos y altar", texto = "Activa los obeliscos (morado) acercándote y pulsando E. Luego coloca la llave en el altar para ofrecerla.", ver = new[] { T.Obelisco, T.Altar } });
        diaps.Add(new Diap { titulo = "5 · La Serpiente de Cristal", texto = "La ofrenda despierta al segundo jefe. Derrótala y recoge el núcleo de reparación (verde) que deja caer.", ver = new[] { T.Altar, T.Jefe, T.Nucleo } });
        diaps.Add(new Diap { titulo = "6 · Repara la nave", texto = "Con todo listo, vuelve a tu nave y pulsa E para repararla y despegar.", ver = new[] { T.Nave } });
        diaps.Add(new Diap { titulo = "Tu dron te guía", texto = "El dron te dirá hacia dónde ir cada pocos segundos.\n\nAbre el mapa con " + (tac ? "el botón M" : "la tecla M") + ". Puedes volver a ver esta guía " + (tac ? "con el botón ? de arriba." : "pulsando H."), ver = new[] { T.Nave, T.Cristal, T.Arma, T.Guardian, T.Altar } });
    }

    // ---------- interfaz ----------
    void Construir()
    {
        var cg = new GameObject("Canvas", typeof(RectTransform)); cg.transform.SetParent(transform, false);
        var canvas = cg.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 70;
        var sc = cg.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
        cg.AddComponent<GraphicRaycaster>();

        var fondo = Panel(cg.transform, "Fondo", Vector2.zero, Vector2.zero, new Color(0.02f, 0.04f, 0.08f, 0.9f), false);
        var fr = fondo.rectTransform; fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one; fr.offsetMin = fr.offsetMax = Vector2.zero;

        // mapa
        var marco = Panel(cg.transform, "MapaMarco", new Vector2(-470, -10), new Vector2(MAPA + 24, MAPA + 24), new Color(0.35f, 0.95f, 1f, 0.5f), false);
        var area = Panel(marco.transform, "Area", Vector2.zero, new Vector2(MAPA, MAPA), new Color(0.1f, 0.2f, 0.18f, 1f), false);
        var lago = Panel(area.transform, "Lago", Vector2.zero, Vector2.one * (MAPA * 0.34f), new Color(0.1f, 0.35f, 0.6f, 0.8f), false); lago.sprite = disco;
        for (int i = 1; i < 4; i++)
        {
            float f = i / 4f * MAPA - MAPA / 2f;
            Panel(area.transform, "Lv" + i, new Vector2(f, 0), new Vector2(1.5f, MAPA), new Color(1, 1, 1, 0.08f), false);
            Panel(area.transform, "Lh" + i, new Vector2(0, f), new Vector2(MAPA, 1.5f), new Color(1, 1, 1, 0.08f), false);
        }
        var norte = Texto(area.transform, "N", "N ↑", 30, new Vector2(0, MAPA / 2f - 24), new Vector2(120, 40), new Color(1, 1, 1, 0.6f), TextAlignmentOptions.Center);
        var mc = new GameObject("Marcas", typeof(RectTransform)); mc.transform.SetParent(area.transform, false);
        marcas = mc.GetComponent<RectTransform>(); marcas.sizeDelta = new Vector2(MAPA, MAPA);
        var fl = Panel(area.transform, "Tu", Vector2.zero, new Vector2(30, 36), Color.white, false); fl.sprite = triangulo; flecha = fl.rectTransform;
        Texto(area.transform, "TuTxt", "", 1, Vector2.zero, Vector2.one, Color.white, TextAlignmentOptions.Center);

        // texto
        tTitulo = Texto(cg.transform, "Titulo", "", 58, new Vector2(380, 270), new Vector2(820, 150), new Color(0.55f, 0.95f, 1f), TextAlignmentOptions.TopLeft); tTitulo.fontStyle = FontStyles.Bold;
        tTexto = Texto(cg.transform, "Texto", "", 38, new Vector2(380, 40), new Vector2(820, 420), Color.white, TextAlignmentOptions.TopLeft);
        tPuntos = Texto(cg.transform, "Puntos", "", 40, new Vector2(380, -290), new Vector2(820, 50), new Color(1, 1, 1, 0.8f), TextAlignmentOptions.Center);

        // botones
        var ba = Boton(cg.transform, "Anterior", "‹ Anterior", new Vector2(150, -400), new Vector2(330, 100), new Color(0.75f, 0.8f, 0.9f, 0.95f), () => Mostrar(actual - 1)); bAnterior = ba.gameObject;
        var bs = Boton(cg.transform, "Siguiente", "Siguiente ›", new Vector2(560, -400), new Vector2(380, 100), new Color(0.4f, 0.9f, 0.55f, 1f), () => { if (actual >= diaps.Count - 1) Cerrar(); else Mostrar(actual + 1); });
        tSiguiente = bs.GetComponentInChildren<TextMeshProUGUI>();
        if (!EntradaTactil.Activa) Texto(cg.transform, "Teclas", "Enter / →  siguiente     ←  anterior     H  saltar tutorial", 28, new Vector2(380, -480), new Vector2(900, 40), new Color(1, 1, 1, 0.6f), TextAlignmentOptions.Center);
        Boton(cg.transform, "Saltar", "Saltar tutorial", new Vector2(640, 480), new Vector2(430, 84), new Color(1f, 0.55f, 0.45f, 0.95f), Cerrar);
    }

    Image Panel(Transform p, string n, Vector2 pos, Vector2 tam, Color c, bool rc)
    {
        var g = new GameObject(n, typeof(RectTransform), typeof(Image)); g.transform.SetParent(p, false);
        var r = g.GetComponent<RectTransform>(); r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f); r.anchoredPosition = pos; r.sizeDelta = tam;
        var im = g.GetComponent<Image>(); im.color = c; im.raycastTarget = rc; return im;
    }

    TextMeshProUGUI Texto(Transform p, string n, string t, float fs, Vector2 pos, Vector2 tam, Color c, TextAlignmentOptions al)
    {
        var g = new GameObject(n, typeof(RectTransform)); g.transform.SetParent(p, false);
        var r = g.GetComponent<RectTransform>(); r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f); r.anchoredPosition = pos; r.sizeDelta = tam;
        var tx = g.AddComponent<TextMeshProUGUI>(); tx.text = t; tx.fontSize = fs; tx.color = c; tx.alignment = al; tx.raycastTarget = false; tx.richText = true;
        return tx;
    }

    Image Boton(Transform p, string n, string txt, Vector2 pos, Vector2 tam, Color c, UnityEngine.Events.UnityAction accion)
    {
        var im = Panel(p, n, pos, tam, c, true);
        var b = im.gameObject.AddComponent<Button>(); b.targetGraphic = im; b.onClick.AddListener(accion);
        var t = Texto(im.transform, "T", txt, 44, Vector2.zero, tam, new Color(0.05f, 0.07f, 0.12f), TextAlignmentOptions.Center); t.fontStyle = FontStyles.Bold;
        return im;
    }

    // ---------- diapositivas ----------
    void Mostrar(int i)
    {
        actual = Mathf.Clamp(i, 0, diaps.Count - 1);
        var d = diaps[actual];
        tTitulo.text = d.titulo; tTexto.text = d.texto;
        var sb = new System.Text.StringBuilder();
        for (int k = 0; k < diaps.Count; k++) sb.Append(k == actual ? "<color=#8CF5FF>●</color> " : "<color=#66707A>●</color> ");
        tPuntos.text = sb.ToString();
        bAnterior.SetActive(actual > 0);
        tSiguiente.text = actual >= diaps.Count - 1 ? "¡Entendido!" : "Siguiente ›";

        for (int k = marcas.childCount - 1; k >= 0; k--) Destroy(marcas.GetChild(k).gameObject);
        pulsos.Clear();
        // la nave siempre aparece de referencia
        bool resaltaNave = System.Array.IndexOf(d.ver, T.Nave) >= 0;
        if (!resaltaNave) Marcas(T.Nave, false);
        foreach (var t in d.ver) Marcas(t, true);
        Flecha();
    }

    Vector2 AMapa(Vector3 w)
    {
        float h = MAPA / 2f - 14f;
        return new Vector2(Mathf.Clamp(w.x / mitad * (MAPA / 2f), -h, h), Mathf.Clamp(w.z / mitad * (MAPA / 2f), -h, h));
    }

    void Marcas(T t, bool resaltar)
    {
        List<Vector3> l; if (!pos.TryGetValue(t, out l)) return;
        var c = col[(int)t]; bool grande = t == T.Nave || t == T.Guardian || t == T.Altar || t == T.Jefe || t == T.Nucleo;
        bool muchos = l.Count > 4;
        float tam = resaltar ? (grande ? 34f : (muchos ? 15f : 24f)) : 20f; if (!resaltar) c.a = 0.55f;
        bool primero = true;
        foreach (var w in l)
        {
            var pm = AMapa(w);
            if (resaltar && !muchos)
            {
                var anillo = Panel(marcas, "Pulso", pm, Vector2.one * (tam * 2.2f), new Color(c.r, c.g, c.b, 0.3f), false); anillo.sprite = disco; pulsos.Add(anillo.rectTransform);
            }
            var m = Panel(marcas, "Marca", pm, Vector2.one * tam, c, false); m.sprite = disco;
            if (resaltar && primero && !muchos && (grande || l.Count > 1))
            {
                var tx = Texto(marcas, "Nom", nom[(int)t], 26, pm + new Vector2(0, tam + 22), new Vector2(240, 36), c, TextAlignmentOptions.Center); tx.fontStyle = FontStyles.Bold;
            }
            primero = false;
        }
    }

    void Flecha()
    {
        if (flecha == null) return;
        if (jugador == null) { flecha.gameObject.SetActive(false); return; }
        flecha.gameObject.SetActive(true); flecha.anchoredPosition = AMapa(jugador.position);
        flecha.localRotation = Quaternion.Euler(0, 0, -jugador.eulerAngles.y); flecha.SetAsLastSibling();
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb != null && !EntradaTactil.Activa)
        {
            if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) { if (actual >= diaps.Count - 1) { Cerrar(); return; } Mostrar(actual + 1); }
            else if (kb.leftArrowKey.wasPressedThisFrame) Mostrar(actual - 1);
            else if (kb.hKey.wasPressedThisFrame) { Cerrar(); return; }
        }
        float s = 1f + 0.3f * Mathf.Sin(Time.unscaledTime * 4f);
        foreach (var r in pulsos) if (r != null) r.localScale = Vector3.one * s;
        Flecha();
    }

    // ---------- sprites ----------
    static Sprite CrearDisco()
    {
        int n = 64; var t = new Texture2D(n, n, TextureFormat.RGBA32, false); t.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
        {
            float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f; float r = Mathf.Sqrt(dx * dx + dy * dy);
            t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01((1f - r) * 14f)));
        }
        t.Apply(); return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
    }

    static Sprite CrearTriangulo()
    {
        int n = 64; var t = new Texture2D(n, n, TextureFormat.RGBA32, false); t.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
        {
            float fy = (y + 0.5f) / n; float ancho = (1f - fy) * 0.5f;   // punta arriba
            float dx = Mathf.Abs((x + 0.5f) / n - 0.5f);
            float a = Mathf.Clamp01((ancho - dx) * 40f) * (fy > 0.02f ? 1f : 0f);
            t.SetPixel(x, y, new Color(1, 1, 1, a));
        }
        t.Apply(); return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
    }
}

public class LanzadorTutorial : MonoBehaviour
{
    float t; bool lanzado;
    void Awake() { SceneManager.sceneLoaded += (a, b) => { t = 0f; lanzado = false; }; }
    void Update()
    {
        if (TutorialMision.Abierto) return;
        bool juego = SceneManager.GetActiveScene().name == "SampleScene" && EstadoJuego.misionAceptada && !Pausa.InterfazAbierta && !Pausa.EnPausa;
        var kb = Keyboard.current;
        if (juego && !EntradaTactil.Activa && kb != null && kb.hKey.wasPressedThisFrame) { TutorialMision.Abrir(); return; }
        if (lanzado || !juego || PlayerPrefs.GetInt(TutorialMision.PrefVisto, 0) != 0) return;
        t += Time.unscaledDeltaTime;
        if (t > 2f && GameObject.FindGameObjectWithTag("Player") != null) { lanzado = true; TutorialMision.Abrir(); }
    }
}
