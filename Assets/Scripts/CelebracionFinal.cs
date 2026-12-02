using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

// Final del juego en Escena2: si EstadoJuego.juegoTerminado es true al cargar, muestra la pantalla de
// victoria (una vez por partida), celebra 60 s y sella el portal (con opción de rejugar).
public class CelebracionFinal : MonoBehaviour
{
    public float duracionCelebracion = 60f;
    public int maxPersonas = 24;
    public int miranAlJugador = 10;
    public float horaAtardecer = 0.25f;
    public string escenaMenu = "MenuPrincipal";
    public float distanciaTextoPortal = 14f;

    // ---- portal ----
    Transform portal;
    PortalEscena portalScript;
    Renderer[] rendsPortal;
    Color[] baseOrig, emisOrig;
    Light luzPortal; float luzOrig;
    MaterialPropertyBlock mpb;
    bool sellado;

    // ---- celebración ----
    CicloDiaNoche ciclo; bool cicloPausaPrev;
    ParticleSystem confeti;
    readonly List<AplaudirPersona> aplaudidores = new List<AplaudirPersona>();
    readonly List<Peaton> peatonesUsados = new List<Peaton>();
    float finCelebracion; bool celebrando;

    // ---- UI ----
    Canvas canvas;
    GameObject panelVictoria;
    TMP_Text txtPortal, txtRejugar;
    Transform jugador;

    void Start()
    {
        if (!EstadoJuego.juegoTerminado) { enabled = false; return; }   // escena normal
        var pj = GameObject.FindGameObjectWithTag("Player"); if (pj != null) jugador = pj.transform;
        mpb = new MaterialPropertyBlock();
        BuscarPortal();
        CrearUI();
        SellarPortal();
        if (!EstadoJuego.victoriaMostrada)
        {
            StartCoroutine(TrasLlegada());
        }
    }

    System.Collections.IEnumerator TrasLlegada()
    {
        yield return null;
        while (NaveLlegada.EnCurso) yield return null;
        EstadoJuego.victoriaMostrada = true;
        MostrarVictoria();
        IniciarCelebracion();
    }

    void Update()
    {
        if (jugador == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) jugador = p.transform;
        }
        // otros scripts (JugadorControl.Start) bloquean el cursor: mientras la victoria esté abierta se mantiene libre
        if (panelVictoria != null && panelVictoria.activeSelf && (Cursor.lockState != CursorLockMode.None || (!Cursor.visible && !Entrada.UsaMando))) { Cursor.lockState = CursorLockMode.None; Cursor.visible = !Entrada.UsaMando; }
        if (celebrando && Time.time >= finCelebracion) TerminarCelebracion();

        // texto del portal sellado y opción de rejugar
        bool mostrar = false;
        if (sellado && jugador != null && portal != null && !Pausa.InterfazAbierta)
        {
            Vector3 d = jugador.position - portal.position; d.y = 0f;
            mostrar = d.magnitude < distanciaTextoPortal;
        }
        if (txtPortal != null && txtPortal.gameObject.activeSelf != mostrar) { txtPortal.gameObject.SetActive(mostrar); txtRejugar.gameObject.SetActive(mostrar); }
        if (mostrar && Entrada.Interactuar) Rejugar();
    }

    // ================= Portal =================
    void BuscarPortal()
    {
        var go = GameObject.Find("Portal");
        if (go == null) return;
        portal = go.transform;
        portalScript = go.GetComponentInChildren<PortalEscena>(true);
        var lista = new List<Renderer>();
        foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
            if (r.name == "Disco" || r.name == "Anillo") lista.Add(r);
        rendsPortal = lista.ToArray();
        baseOrig = new Color[rendsPortal.Length]; emisOrig = new Color[rendsPortal.Length];
        for (int i = 0; i < rendsPortal.Length; i++)
        {
            var m = rendsPortal[i].sharedMaterial;
            baseOrig[i] = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white;
            emisOrig[i] = m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor") : Color.black;
        }
        var l = go.GetComponentInChildren<Light>(true);
        if (l != null) { luzPortal = l; luzOrig = l.intensity; }
    }

    void SellarPortal()
    {
        sellado = true;
        if (portalScript != null) portalScript.enabled = false;
        if (rendsPortal != null)
            for (int i = 0; i < rendsPortal.Length; i++)
            {
                var r = rendsPortal[i];
                r.GetPropertyBlock(mpb);
                var gris = new Color(0.32f, 0.32f, 0.35f, Mathf.Min(1f, baseOrig[i].a));
                mpb.SetColor("_BaseColor", gris); mpb.SetColor("_Color", gris);
                mpb.SetColor("_EmissionColor", Color.black);
                r.SetPropertyBlock(mpb);
            }
        if (luzPortal != null) luzPortal.intensity = 0f;
    }

    void ReabrirPortal()
    {
        sellado = false;
        if (portalScript != null) portalScript.enabled = true;
        if (rendsPortal != null)
            foreach (var r in rendsPortal) { r.SetPropertyBlock(null); }
        if (luzPortal != null) luzPortal.intensity = luzOrig;
        if (txtPortal != null) { txtPortal.gameObject.SetActive(false); txtRejugar.gameObject.SetActive(false); }
    }

    void Rejugar()
    {
        EstadoJuego.Reiniciar();
        TerminarCelebracion();
        ReabrirPortal();
    }

    // ================= Victoria =================
    static string Tiempo(float s)
    {
        int t = Mathf.FloorToInt(s);
        int h = t / 3600, m = (t % 3600) / 60, seg = t % 60;
        return h > 0 ? h + ":" + m.ToString("00") + ":" + seg.ToString("00") : m.ToString("00") + ":" + seg.ToString("00");
    }

    void MostrarVictoria()
    {
        int armas = 0; foreach (bool b in EstadoJuego.armas) if (b) armas++;
        var stats = (TMP_Text)panelVictoria.transform.Find("Panel/Estadisticas").GetComponent<TMP_Text>();
        stats.text =
            "Tiempo jugado: " + Tiempo(EstadoJuego.tiempoJugado) + "\n" +
            "Cristales: " + EstadoJuego.cristales + "/10\n" +
            "Enemigos derrotados: " + EstadoJuego.enemigosDerrotados + "\n" +
            "Armas: " + armas + "/" + EstadoJuego.armas.Length + "\n" +
            "Animales acariciados: " + EstadoJuego.animalesAcariciados + "\n" +
            "Dificultad: " + Dificultad.Nombre + "\n" +
            CalcularRango();
        AudioMundo.Victoria();
        panelVictoria.SetActive(true);
        Pausa.InterfazAbierta = true;
        Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
    }

    // Rango S/A/B: tiempo (50) + enemigos (30) + animales (20), con bonus/penalización por dificultad.
    string CalcularRango()
    {
        float min = EstadoJuego.tiempoJugado / 60f;
        float pt = Mathf.Clamp01((90f - min) / 60f) * 50f;
        float pe = Mathf.Min(EstadoJuego.enemigosDerrotados, 20) / 20f * 30f;
        float pa = Mathf.Min(EstadoJuego.animalesAcariciados, 10) / 10f * 20f;
        float mult = Dificultad.Actual == Dificultad.Nivel.Dificil ? 1.15f : (Dificultad.Actual == Dificultad.Nivel.Facil ? 0.85f : 1f);
        float total = (pt + pe + pa) * mult;
        string r = total >= 80f ? "S" : (total >= 55f ? "A" : "B");
        string k = "MejorTiempo_" + (int)Dificultad.Actual;
        float mejor = PlayerPrefs.GetFloat(k, 0f);
        bool record = mejor <= 0f || EstadoJuego.tiempoJugado < mejor;
        if (record) { PlayerPrefs.SetFloat(k, EstadoJuego.tiempoJugado); PlayerPrefs.Save(); mejor = EstadoJuego.tiempoJugado; }
        return "\n<size=150%><b>RANGO: " + r + "</b></size>\nMejor tiempo (" + Dificultad.Nombre + "): " + Tiempo(mejor) + (record ? "  ¡NUEVO RÉCORD!" : "");
    }

    void SeguirExplorando()
    {
        panelVictoria.SetActive(false);
        Pausa.InterfazAbierta = false;
        Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
    }

    void VolverAlMenu()
    {
        Pausa.InterfazAbierta = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(escenaMenu);
    }

    void OnDestroy() { Pausa.InterfazAbierta = false; }

    // ================= Celebración =================
    void IniciarCelebracion()
    {
        celebrando = true;
        finCelebracion = Time.time + duracionCelebracion;

        // cielo de atardecer cálido
        ciclo = FindFirstObjectByType<CicloDiaNoche>();
        if (ciclo != null) { cicloPausaPrev = ciclo.pausado; ciclo.pausado = true; EstadoMundo.Hora = horaAtardecer; ciclo.AplicarHora(horaAtardecer); }

        CrearConfeti();
        ReunirGente();
        StartCoroutine(FuegosArtificiales());
    }

    // Cohetes que suben y estallan en colores sobre la plaza mientras dura la celebracion.
    System.Collections.IEnumerator FuegosArtificiales()
    {
        Vector3 c = portal != null ? portal.position : Vector3.zero;
        Color[] cols = { new Color(1f, 0.35f, 0.3f), new Color(0.4f, 0.9f, 1f), new Color(1f, 0.85f, 0.3f), new Color(0.75f, 0.45f, 1f), new Color(0.5f, 1f, 0.55f), new Color(1f, 0.6f, 0.85f) };
        yield return new WaitForSeconds(1.5f);
        while (celebrando)
        {
            Vector2 r = Random.insideUnitCircle * 22f;
            Vector3 baseP = new Vector3(c.x + r.x, 0.5f, c.z + r.y);
            float alto = Random.Range(26f, 42f);
            var col = cols[Random.Range(0, cols.Length)]; var col2 = cols[Random.Range(0, cols.Length)];
            StartCoroutine(Cohete(baseP, alto, col, col2));
            yield return new WaitForSeconds(Random.Range(0.5f, 1.3f));
        }
    }

    System.Collections.IEnumerator Cohete(Vector3 p, float alto, Color c1, Color c2)
    {
        var go = new GameObject("Cohete"); go.transform.position = p;
        var estela = EfectosRuntime.Continuo(go.transform, Vector3.zero, new Color(1f, 0.9f, 0.6f), new Color(1f, 0.6f, 0.2f), 40f, 0.5f, 0.5f, 0.6f, true, 0.3f);
        float t = 0f, dur = 1.1f;
        while (t < dur) { t += Time.deltaTime; go.transform.position = p + Vector3.up * alto * (1f - (1f - t / dur) * (1f - t / dur)); yield return null; }
        Vector3 pos = go.transform.position;
        estela.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        EfectosRuntime.Rafaga(pos, c1, c2, 90, 1.1f, 16f, 2.2f, true, 0.12f, 0.3f);
        EfectosRuntime.Rafaga(pos, Color.white, c1, 30, 0.7f, 9f, 1.6f, true, 0.1f, 0.2f);
        Destroy(go, 1.5f);
    }

    void TerminarCelebracion()
    {
        if (!celebrando) return;
        celebrando = false;
        if (ciclo != null) ciclo.pausado = cicloPausaPrev;
        if (confeti != null) confeti.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        foreach (var a in aplaudidores) if (a != null) Destroy(a);
        foreach (var p in peatonesUsados) if (p != null) p.enabled = true;
        aplaudidores.Clear(); peatonesUsados.Clear();
    }

    void ReunirGente()
    {
        var gente = GameObject.Find("Gente");
        if (gente == null) return;
        var cand = new List<Peaton>();
        foreach (var p in gente.GetComponentsInChildren<Peaton>())
        {
            if (!p.enabled || !p.gameObject.activeInHierarchy) continue;
            var r = p.GetComponentInChildren<Renderer>();
            if (r == null || !r.enabled) continue;          // los que están dentro de edificios no participan
            if (p.cuerpo == null || p.hombroI == null) continue;
            cand.Add(p);
        }
        cand.Sort((a, b) => (a.transform.position.x * a.transform.position.x + a.transform.position.z * a.transform.position.z)
                           .CompareTo(b.transform.position.x * b.transform.position.x + b.transform.position.z * b.transform.position.z));
        int n = Mathf.Min(maxPersonas, cand.Count);
        if (n == 0) return;

        // 10 al azar miran al Jugador
        var idx = new List<int>(); for (int i = 0; i < n; i++) idx.Add(i);
        for (int i = n - 1; i > 0; i--) { int j = Random.Range(0, i + 1); int tmp = idx[i]; idx[i] = idx[j]; idx[j] = tmp; }
        var miran = new HashSet<int>(); for (int i = 0; i < Mathf.Min(miranAlJugador, n); i++) miran.Add(idx[i]);

        Vector3 centro = portal != null ? portal.position : Vector3.zero; centro.y = 0f;
        int anillo1 = Mathf.Min(n, 14);
        for (int i = 0; i < n; i++)
        {
            var p = cand[i];
            bool fila1 = i < anillo1;
            int k = fila1 ? i : i - anillo1, total = fila1 ? anillo1 : n - anillo1;
            float ang = (k + (fila1 ? 0f : 0.5f)) / Mathf.Max(1, total) * Mathf.PI * 2f;
            float rad = fila1 ? 10.5f : 12.8f;
            Vector3 dest = centro + new Vector3(Mathf.Sin(ang), 0f, Mathf.Cos(ang)) * rad;

            p.enabled = false; peatonesUsados.Add(p);
            var a = p.gameObject.AddComponent<AplaudirPersona>();
            a.cuerpo = p.cuerpo; a.torso = p.torso; a.cabeza = p.cabeza;
            a.hombroI = p.hombroI; a.hombroD = p.hombroD; a.codoI = p.codoI; a.codoD = p.codoD;
            a.musloI = p.musloI; a.musloD = p.musloD; a.rodI = p.rodI; a.rodD = p.rodD;
            a.destino = dest; a.centro = centro;
            a.mirarA = miran.Contains(i) ? jugador : null;
            if (p.taza != null) p.taza.SetActive(false);
            aplaudidores.Add(a);
        }
    }

    void CrearConfeti()
    {
        var go = new GameObject("Confeti");
        go.transform.SetParent(transform, false);
        Vector3 c = portal != null ? portal.position : Vector3.zero;
        go.transform.position = new Vector3(c.x, 9f, c.z);
        confeti = go.AddComponent<ParticleSystem>();
        confeti.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = confeti.main;
        main.loop = true; main.duration = 5f; main.playOnAwake = false;
        main.startLifetime = 5.5f; main.startSpeed = 0f; main.gravityModifier = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.26f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        main.maxParticles = 40;                                     // tope de partículas
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var g = new Gradient();
        g.mode = GradientMode.Fixed;
        g.SetKeys(new[] {
            new GradientColorKey(new Color(0.8f, 0.2f, 0.3f), 0.2f), new GradientColorKey(new Color(0.2f, 0.65f, 0.8f), 0.4f),
            new GradientColorKey(new Color(0.8f, 0.7f, 0.2f), 0.6f), new GradientColorKey(new Color(0.55f, 0.3f, 0.8f), 0.8f),
            new GradientColorKey(new Color(0.3f, 0.8f, 0.4f), 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        main.startColor = new ParticleSystem.MinMaxGradient(g) { mode = ParticleSystemGradientMode.RandomColor };

        var em = confeti.emission; em.rateOverTime = 7f;
        var sh = confeti.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(22f, 0.5f, 22f);
        var vel = confeti.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f); vel.y = new ParticleSystem.MinMaxCurve(-1.5f, -1f); vel.z = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);
        var rot = confeti.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-3f, 3f);

        var rend = go.GetComponent<ParticleSystemRenderer>();
        rend.renderMode = ParticleSystemRenderMode.Billboard;
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var sombra = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (sombra == null) sombra = Shader.Find("Sprites/Default");
        var m = new Material(sombra);
        var tope = new Color(0.8f, 0.8f, 0.8f, 1f);                 // salida máxima 0.8
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tope);
        m.color = tope;
        rend.sharedMaterial = m;
        confeti.Play();
    }

    // ================= UI =================
    TMP_Text NuevoTexto(string nombre, Transform padre, Vector2 ancla, Vector2 pos, Vector2 tam, float fs)
    {
        var go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = ancla; rt.pivot = new Vector2(0.5f, 0.5f); rt.sizeDelta = tam; rt.anchoredPosition = pos;
        var t = go.AddComponent<TextMeshProUGUI>();
        t.alignment = TextAlignmentOptions.Center; t.fontSize = fs; t.color = Color.white; t.raycastTarget = false;
        return t;
    }

    Button NuevoBoton(string etiqueta, Transform padre, Vector2 pos, UnityEngine.Events.UnityAction accion)
    {
        var go = new GameObject("Boton" + etiqueta, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(padre, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f); rt.pivot = new Vector2(0.5f, 0.5f); rt.sizeDelta = new Vector2(420f, 90f); rt.anchoredPosition = pos;
        var im = go.GetComponent<Image>(); im.color = Color.white;
        var b = go.GetComponent<Button>(); b.targetGraphic = im;
        var c = b.colors; c.normalColor = new Color(0.16f, 0.12f, 0.38f, 0.95f); c.highlightedColor = new Color(0.15f, 0.7f, 0.8f, 1f);
        c.selectedColor = c.normalColor; c.pressedColor = new Color(0.1f, 0.5f, 0.6f, 1f); c.fadeDuration = 0.1f; b.colors = c;
        var t = NuevoTexto("Texto", go.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(400f, 80f), 40f);
        t.text = etiqueta; t.fontStyle = FontStyles.Bold;
        b.onClick.AddListener(accion);
        return b;
    }

    void CrearUI()
    {
        if (FindFirstObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem"); es.AddComponent<EventSystem>();
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }
        var go = new GameObject("CanvasFinal");
        canvas = go.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 70;
        var cs = go.AddComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920, 1080); cs.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();

        // textos del portal sellado
        txtPortal = NuevoTexto("TextoPortal", go.transform, new Vector2(0.5f, 0f), new Vector2(0f, 300f), new Vector2(1600f, 80f), 44f);
        txtPortal.text = "El portal ha cerrado, el planeta quedó atrás";
        txtPortal.color = new Color(0.85f, 0.88f, 0.95f);
        txtRejugar = NuevoTexto("TextoRejugar", go.transform, new Vector2(0.5f, 0f), new Vector2(0f, 235f), new Vector2(1200f, 60f), 34f);
        txtRejugar.text = "Pulsa E para volver a jugar";
        txtPortal.gameObject.SetActive(false); txtRejugar.gameObject.SetActive(false);

        // pantalla de victoria
        panelVictoria = new GameObject("Victoria", typeof(RectTransform), typeof(Image));
        panelVictoria.transform.SetParent(go.transform, false);
        var vr = (RectTransform)panelVictoria.transform; vr.anchorMin = Vector2.zero; vr.anchorMax = Vector2.one; vr.offsetMin = vr.offsetMax = Vector2.zero;
        var vi = panelVictoria.GetComponent<Image>(); vi.color = new Color(0.02f, 0.01f, 0.07f, 0.55f);

        var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(panelVictoria.transform, false);
        var pr = (RectTransform)panel.transform; pr.anchorMin = pr.anchorMax = new Vector2(0.5f, 0.5f); pr.sizeDelta = new Vector2(1000f, 820f); pr.anchoredPosition = Vector2.zero;
        panel.GetComponent<Image>().color = new Color(0.07f, 0.05f, 0.2f, 0.95f);
        var titulo = NuevoTexto("Titulo", panel.transform, new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(940f, 120f), 78f);
        titulo.text = "¡Has vuelto a casa!"; titulo.color = new Color(0.85f, 1f, 1f); titulo.fontStyle = FontStyles.Bold;
        var stats = NuevoTexto("Estadisticas", panel.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(900f, 400f), 40f);
        stats.lineSpacing = 12f;
        NuevoBoton("Seguir explorando", panel.transform, new Vector2(-230f, 90f), SeguirExplorando);
        NuevoBoton("Volver al menú", panel.transform, new Vector2(230f, 90f), VolverAlMenu);
        panelVictoria.SetActive(false);
    }
}
