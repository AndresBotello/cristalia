using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Controles tactiles para Android. Crea un teclado y un raton virtuales del Input System,
// asi todos los scripts existentes (Keyboard.current / Mouse.current) funcionan sin cambios.
// En PC no hace nada (en el editor se activa con el menu Cristalia/Modo tactil).
[DefaultExecutionOrder(-1000)]
public class EntradaTactil : MonoBehaviour
{
    public static bool Activa;
    static EntradaTactil inst;

    const string PrefEditor = "Cristalia_Tactil";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar() { Activa = false; inst = null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Iniciar()
    {
        bool v = Application.isMobilePlatform;
#if UNITY_EDITOR
        v = UnityEditor.EditorPrefs.GetBool(PrefEditor, false);
#endif
        Activa = v;
        if (!v || inst != null) return;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        Application.targetFrameRate = 60;
        Screen.orientation = ScreenOrientation.LandscapeLeft;
        var go = new GameObject("EntradaTactil");
        DontDestroyOnLoad(go);
        inst = go.AddComponent<EntradaTactil>();
    }

    // ---------- estado ----------
    Keyboard kb; Mouse ms;
    readonly Dictionary<Key, int> mantenidas = new Dictionary<Key, int>();
    readonly List<KeyValuePair<int, Key>> sueltas = new List<KeyValuePair<int, Key>>();
    readonly HashSet<Key> ultimas = new HashSet<Key>();
    Vector2 stickVec; Vector2 miraAcum; bool dispara, disparabaAntes, deltaPrev, correr;
    static float SensMirar { get { return PlayerPrefs.GetFloat("Cristalia_SensTactil", 3.6f); } }   // sube/baja este valor para ajustar la velocidad de giro

    Canvas canvas; GameObject grupoJuego, grupoSiempre, grupoTaller; float tSafe; ZonaStickTactil zonaStick;
    Image botonCorrer; Sprite circulo;
    RectTransform stickBase, stickKnob;
    float tEventSystem;
    bool apuntarT; Image botonApuntar;
    int stickId = -1, lookId = -1; Vector2 stickOrigen; BotonTactil[] botones; float tSoltar;
    readonly HashSet<int> ignorados = new HashSet<int>();
    readonly Dictionary<int, BotonTactil> dedoBoton = new Dictionary<int, BotonTactil>();
    float tTut; bool tutLanzado; float tCorrer, cansadoHasta; bool eraCansado;
    readonly HashSet<int> vivos = new HashSet<int>(); readonly List<int> tmpIds = new List<int>(); float tPanel;
    readonly List<RaycastResult> rayRes = new List<RaycastResult>();

    void Awake()
    {
        kb = InputSystem.AddDevice<Keyboard>("CristaliaTecladoTactil");
        ms = InputSystem.AddDevice<Mouse>("CristaliaRatonTactil");
        kb.MakeCurrent(); ms.MakeCurrent();
        circulo = CrearCirculo();
        ConstruirUI();
        AsegurarEventSystem();
        botones = GetComponentsInChildren<BotonTactil>(true);
        SceneManager.sceneLoaded += AlCargarEscena;
        Application.focusChanged += AlCambiarFoco;
    }

    void AlCargarEscena(Scene s, LoadSceneMode m) { LiberarTodo(true); tTut = 0f; }
    void AlCambiarFoco(bool f) { if (!f) LiberarTodo(true); }

    // suelta stick, disparo y botones (p. ej. tras cambiar de escena, cuando se pierde el 'pointer up')
    void LiberarTodo(bool incluirCorrer)
    {
        stickVec = Vector2.zero; dispara = false; miraAcum = Vector2.zero; stickId = -1; lookId = -1; ignorados.Clear(); dedoBoton.Clear();
        if (incluirCorrer) { correr = false; apuntarT = false; ColorCorrer(); }
        if (zonaStick != null) zonaStick.Soltar();
        foreach (var b in GetComponentsInChildren<BotonTactil>(true)) b.Soltar();
        if (stickBase != null) ReposoStick();
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= AlCargarEscena; Application.focusChanged -= AlCambiarFoco;
        if (inst == this) inst = null;
        if (kb != null && kb.added) InputSystem.RemoveDevice(kb);
        if (ms != null && ms.added) InputSystem.RemoveDevice(ms);
    }

    // ---------- teclas ----------
    public void Mantener(Key k, bool on)
    {
        int n; mantenidas.TryGetValue(k, out n);
        n = Mathf.Max(0, n + (on ? 1 : -1));
        mantenidas[k] = n;
    }

    // pulsacion corta: se mantiene 3 frames para que wasPressedThisFrame no se pierda
    public void Pulsar(Key k)
    {
        Mantener(k, true);
        sueltas.Add(new KeyValuePair<int, Key>(Time.frameCount + 3, k));
    }

    // ---------- bucle ----------
    void Update()
    {
        for (int i = sueltas.Count - 1; i >= 0; i--)
            if (Time.frameCount >= sueltas[i].Key) { Mantener(sueltas[i].Value, false); sueltas.RemoveAt(i); }

        bool menu = SceneManager.GetActiveScene().name == "MenuPrincipal";
        bool ui = Pausa.EnPausa || Pausa.InterfazAbierta;
        bool juego = !menu && !ui;
        bool tut = TutorialMision.Abierto; bool verCanvas = !menu && !tut;
        if (canvas.gameObject.activeSelf != verCanvas) { canvas.gameObject.SetActive(verCanvas); if (!verCanvas) LiberarTodo(false); }
        if (grupoJuego.activeSelf != juego)
        {
            grupoJuego.SetActive(juego);
            if (!juego) { stickVec = Vector2.zero; dispara = false; miraAcum = Vector2.zero; ReposoStick(); }
        }

        // sin ningun dedo en pantalla no puede haber nada pulsado (evita el stick pegado)
        var ts = Touchscreen.current;
        if (ts != null)
        {
            bool alguno = false;
            foreach (var tc in ts.touches) if (tc.press.isPressed) { alguno = true; break; }
            if (!alguno && (stickVec != Vector2.zero || dispara || stickId >= 0 || lookId >= 0)) LiberarTodo(false);
            // ningun dedo: ningun boton puede seguir pulsado (p. ej. si el sistema cancela el toque y se pierde el 'pointer up')
            tSoltar -= Time.unscaledDeltaTime;
            if (!alguno) dedoBoton.Clear();
            if (!alguno && tSoltar <= 0f && botones != null) { tSoltar = 0.25f; foreach (var b in botones) if (b != null) b.Soltar(); }
        }

        if (botonApuntar != null) botonApuntar.color = apuntarT ? new Color(0.4f, 1f, 0.5f, 0.95f) : new Color(1f, 0.85f, 0.35f, 0.8f);
        if (grupoTaller != null && grupoTaller.activeSelf != TerminalDiario.TallerAbierto) grupoTaller.SetActive(TerminalDiario.TallerAbierto);
        tSafe -= Time.unscaledDeltaTime;
        if (tSafe <= 0f) { tSafe = 0.5f; AplicarAreaSegura(); }
        // correr dura 5 s: despues el personaje se cansa y no puede correr unos segundos
        if (correr) { tCorrer -= Time.deltaTime; if (tCorrer <= 0f) { correr = false; cansadoHasta = Time.time + 4f; Aviso("¡Estás cansado! Recupera el aliento..."); ColorCorrer(); } }
        bool cans = Time.time < cansadoHasta; if (cans != eraCansado) { eraCansado = cans; ColorCorrer(); }
        tPanel -= Time.unscaledDeltaTime;
        if (tPanel <= 0f) { tPanel = 1f; var en = EstadoNivel.Instancia; if (en != null && en.textoMision != null) { var pm = en.textoMision.transform.parent; if (pm != null && pm.gameObject.activeSelf) pm.gameObject.SetActive(false); } }   // en el movil el dron avisa lo que falta
        tEventSystem -= Time.unscaledDeltaTime;
        if (tEventSystem <= 0f) { tEventSystem = 1f; AsegurarEventSystem(); }

        ProcesarToques(juego);
        Enviar(juego);
    }

    // respeta muescas, esquinas redondeadas y barra de gestos: los botones quedan dentro del area segura
    void AplicarAreaSegura()
    {
        var sa = Screen.safeArea; if (Screen.width <= 0 || Screen.height <= 0) return;
        var amin = new Vector2(sa.xMin / Screen.width, sa.yMin / Screen.height); var amax = new Vector2(sa.xMax / Screen.width, sa.yMax / Screen.height);
        foreach (var g in new[] { grupoJuego, grupoSiempre, grupoTaller })
        {
            if (g == null) continue;
            var r = (RectTransform)g.transform; r.anchorMin = amin; r.anchorMax = amax; r.offsetMin = r.offsetMax = Vector2.zero;
        }
    }

    static readonly Vector2 posStick = new Vector2(250, 250);
    Vector2 BaseEnPantalla() { return RectTransformUtility.WorldToScreenPoint(null, stickBase.position); }
    void IniciarStick(int id) { stickId = id; MoverStick(posStick, Vector2.zero); stickOrigen = BaseEnPantalla(); }

    BotonTactil BotonEn(Vector2 pos)
    {
        if (botones == null) return null;
        BotonTactil mejor = null; float md = float.MaxValue;
        foreach (var b in botones)
        {
            if (b == null || !b.gameObject.activeInHierarchy) continue;
            float d; if (b.Contiene(pos, out d) && d < md) { md = d; mejor = b; }
        }
        return mejor;
    }

    // Lectura directa de TODOS los toques (botones, stick y mirada): cada dedo se asigna al empezar y se libera
    // al levantarlo. Asi se puede mover, saltar, correr, esquivar, recargar y mirar a la vez sin depender de la UI.
    void ProcesarToques(bool juego)
    {
        var ts = Touchscreen.current; if (ts == null) return;
        float esc = Mathf.Max(0.01f, canvas.scaleFactor);
        float radio = 130f * esc;
        if (!juego) { stickId = -1; lookId = -1; }
        vivos.Clear();
        foreach (var tc in ts.touches) { var fv = tc.phase.ReadValue(); if (fv == UnityEngine.InputSystem.TouchPhase.Began || fv == UnityEngine.InputSystem.TouchPhase.Moved || fv == UnityEngine.InputSystem.TouchPhase.Stationary) vivos.Add(tc.touchId.ReadValue()); }
        // dedos que desaparecieron sin 'Ended' (cambio de foco, gesto del sistema): se liberan
        if (stickId >= 0 && !vivos.Contains(stickId)) { stickId = -1; stickVec = Vector2.zero; ReposoStick(); }
        if (lookId >= 0 && !vivos.Contains(lookId)) lookId = -1;
        tmpIds.Clear(); foreach (var kv in dedoBoton) if (!vivos.Contains(kv.Key)) tmpIds.Add(kv.Key);
        foreach (var k2 in tmpIds) { dedoBoton[k2].Soltar(); dedoBoton.Remove(k2); }
        ignorados.RemoveWhere(x => !vivos.Contains(x));
        foreach (var tc in ts.touches)
        {
            int id = tc.touchId.ReadValue();
            var fase = tc.phase.ReadValue();
            Vector2 pos = tc.position.ReadValue();
            if (fase == UnityEngine.InputSystem.TouchPhase.None) continue;
            if (fase == UnityEngine.InputSystem.TouchPhase.Ended || fase == UnityEngine.InputSystem.TouchPhase.Canceled)
            {
                BotonTactil bf; if (dedoBoton.TryGetValue(id, out bf)) { bf.Soltar(); dedoBoton.Remove(id); }
                ignorados.Remove(id);
                if (id == stickId) { stickId = -1; stickVec = Vector2.zero; ReposoStick(); }
                if (id == lookId) lookId = -1;
                continue;
            }
            bool conocido = dedoBoton.ContainsKey(id) || id == stickId || id == lookId || ignorados.Contains(id);
            if (!conocido)
            {
                var bt = BotonEn(pos);
                if (bt != null) { dedoBoton[id] = bt; bt.Presionar(); continue; }
                if (!juego) { ignorados.Add(id); continue; }
                bool izq = (pos - BaseEnPantalla()).magnitude < radio * 2.4f;   // el joystick esta fijo: se agarra cerca de su base
                if (izq && stickId < 0) IniciarStick(id);
                else if (lookId < 0) lookId = id;
                else if (stickId < 0 && (pos - BaseEnPantalla()).magnitude < radio * 3.2f) IniciarStick(id);
                else ignorados.Add(id);
                continue;
            }
            BotonTactil bb;
            if (dedoBoton.TryGetValue(id, out bb))
            {
                if (bb.mira && juego) { Vector2 dm = tc.delta.ReadValue(); miraAcum += dm * (1f + Mathf.Clamp01(dm.magnitude / 40f) * 0.6f); }   // disparar y apuntar con el mismo dedo
                continue;
            }
            if (!juego) continue;
            if (id == stickId)
            {
                Vector2 d = (pos - stickOrigen) / radio;
                stickOrigen = BaseEnPantalla(); d = (pos - stickOrigen) / radio;
                if (d.magnitude > 1f) d = d.normalized;
                stickVec = d.magnitude < 0.12f ? Vector2.zero : d;
                MoverStick(posStick, d * 120f);
            }
            else if (id == lookId)
            {
                Vector2 dl = tc.delta.ReadValue();
                miraAcum += dl * (1f + Mathf.Clamp01(dl.magnitude / 40f) * 0.6f);
            }
        }
    }

    void Enviar(bool juego)
    {
        var set = new HashSet<Key>();
        foreach (var kv in mantenidas) if (kv.Value > 0) set.Add(kv.Key);
        if (juego)
        {
            if (stickVec.y > 0.3f) set.Add(Key.W);
            if (stickVec.y < -0.3f) set.Add(Key.S);
            if (stickVec.x > 0.3f) set.Add(Key.D);
            if (stickVec.x < -0.3f) set.Add(Key.A);
            if (correr) set.Add(Key.LeftShift);
            if (apuntarT) { if (CamaraJugador.ArmaFuegoEquipada) set.Add(Key.C); else apuntarT = false; }   // apuntar: se activa/desactiva con un toque
        }
        // reenvio periodico: si el sistema reinicia el dispositivo (cambio de foco), el estado vuelve a coincidir en pocos fotogramas
        if (!set.SetEquals(ultimas) || (set.Count > 0 && Time.frameCount % 8 == 0))
        {
            ultimas.Clear(); foreach (var k in set) ultimas.Add(k);
            var arr = new Key[set.Count]; set.CopyTo(arr);
            InputSystem.QueueStateEvent(kb, new KeyboardState(arr));
        }

        bool d = juego && dispara;
        Vector2 delta = juego ? miraAcum * SensMirar : Vector2.zero;
        miraAcum = Vector2.zero;
        bool hayDelta = delta.sqrMagnitude > 0f;
        if (hayDelta || deltaPrev || d != disparabaAntes)
        {
            var st = new MouseState { position = new Vector2(-10000f, -10000f), delta = delta };
            if (d) st = st.WithButton(MouseButton.Left, true);
            InputSystem.QueueStateEvent(ms, st);
        }
        deltaPrev = hayDelta; disparabaAntes = d;
    }

    // ---------- eventos de UI ----------
    public void FijarStick(Vector2 v) { stickVec = v; }
    public void FijarDisparo(bool on) { dispara = on; }
    public void SumarMirar(Vector2 d) { miraAcum += d; }

    public void MoverStick(Vector2 localBase, Vector2 localKnob)
    {
        stickBase.anchoredPosition = localBase; stickKnob.anchoredPosition = localKnob;
        stickBase.GetComponent<Image>().color = new Color(1, 1, 1, 0.35f);
    }

    public void ReposoStick()
    {
        stickBase.anchoredPosition = posStick; stickKnob.anchoredPosition = Vector2.zero;
        stickBase.GetComponent<Image>().color = new Color(1, 1, 1, 0.3f);
    }

    public float EscalaCanvas { get { return canvas.scaleFactor; } }

    // ---------- construccion de la interfaz ----------
    void AsegurarEventSystem()
    {
        var es = EventSystem.current;
        if (es == null) es = Object.FindFirstObjectByType<EventSystem>();
        if (es == null)
        {
            var g = new GameObject("EventSystem"); es = g.AddComponent<EventSystem>();
        }
        if (es.GetComponent<InputSystemUIInputModule>() == null)
        {
            var viejo = es.GetComponent<BaseInputModule>(); if (viejo != null) Destroy(viejo);
            es.gameObject.AddComponent<InputSystemUIInputModule>();
        }
    }

    static Sprite CrearCirculo()
    {
        int n = 128; var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01((1f - r) * 24f);
                float borde = Mathf.Clamp01(1f - Mathf.Abs(r - 0.93f) * 22f);
                float v = Mathf.Lerp(0.85f, 1f, borde);
                t.SetPixel(x, y, new Color(v, v, v, a * Mathf.Lerp(0.55f, 1f, borde)));
            }
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
    }

    void ConstruirUI()
    {
        var cg = new GameObject("CanvasTactil");
        cg.transform.SetParent(transform, false);
        canvas = cg.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 50;
        var sc = cg.AddComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
        cg.AddComponent<GraphicRaycaster>();

        grupoJuego = Grupo("Juego", cg.transform);
        grupoSiempre = Grupo("Siempre", cg.transform);

        // zona de mirada (lado derecho) y de movimiento (lado izquierdo): invisibles, detras de los botones
        var mirar = Zona("ZonaMirar", grupoJuego.transform, new Vector2(0.38f, 0f), new Vector2(1f, 1f));
        mirar.gameObject.AddComponent<ZonaMirarTactil>().ctl = this;
        var mover = Zona("ZonaMover", grupoJuego.transform, new Vector2(0f, 0f), new Vector2(0.38f, 0.75f));
        var zs = mover.gameObject.AddComponent<ZonaStickTactil>(); zs.ctl = this; zs.zona = mover;

        // stick visual
        var sb = new GameObject("StickBase", typeof(RectTransform), typeof(Image));
        sb.transform.SetParent(grupoJuego.transform, false);
        stickBase = sb.GetComponent<RectTransform>(); stickBase.sizeDelta = new Vector2(300, 300);
        stickBase.anchorMin = stickBase.anchorMax = Vector2.zero;
        var ib = sb.GetComponent<Image>(); ib.sprite = circulo; ib.raycastTarget = false;
        var sk = new GameObject("StickKnob", typeof(RectTransform), typeof(Image));
        sk.transform.SetParent(sb.transform, false);
        stickKnob = sk.GetComponent<RectTransform>(); stickKnob.sizeDelta = new Vector2(130, 130);
        var ik = sk.GetComponent<Image>(); ik.sprite = circulo; ik.raycastTarget = false; ik.color = new Color(1, 1, 1, 0.8f);
        zs.estaBase = stickBase; zs.estaKnob = stickKnob; zonaStick = zs;
        ReposoStick();

        // botones derecha (anclados abajo-derecha)
        var rojo = new Color(1f, 0.35f, 0.3f, 0.85f);
        var azul = new Color(0.35f, 0.7f, 1f, 0.8f);
        var gris = new Color(0.8f, 0.8f, 0.85f, 0.7f);
        var amar = new Color(1f, 0.85f, 0.35f, 0.8f);

        Boton("DISPARAR", grupoJuego.transform, true, new Vector2(230, 300), 230, rojo, on => FijarDisparo(on)).GetComponent<BotonTactil>().mira = true;
        Boton("SALTAR", grupoJuego.transform, true, new Vector2(470, 150), 170, azul, on => Mantener(Key.Space, on));
        botonCorrer = Boton("CORRER", grupoJuego.transform, true, new Vector2(110, 540), 150, gris, on => { if (!on) return; if (Time.time < cansadoHasta) { Aviso("Estás cansado, recupera el aliento..."); return; } correr = !correr; tCorrer = 5f; ColorCorrer(); });
        Boton("R\nRecargar", grupoJuego.transform, true, new Vector2(480, 380), 130, gris, on => { if (on) Pulsar(Key.R); });
        botonApuntar = Boton("Apuntar\n(café)", grupoJuego.transform, true, new Vector2(300, 590), 130, amar, on => { if (!on) return; if (CamaraJugador.ArmaFuegoEquipada) apuntarT = !apuntarT; else Pulsar(Key.C); });

        // utilidades arriba-izquierda (linterna, dron, soltar)
        Boton("F\nLuz", grupoJuego.transform, false, new Vector2(470, 985), 100, amar, on => { if (on) Pulsar(Key.F); }, true);
        Boton("T\nDron", grupoJuego.transform, false, new Vector2(580, 985), 100, amar, on => { if (on) Pulsar(Key.T); }, true);
        Boton("G\nSoltar", grupoJuego.transform, false, new Vector2(690, 985), 100, gris, on => { if (on) Pulsar(Key.G); }, true);

        Boton("V\nVista", grupoJuego.transform, false, new Vector2(800, 985), 100, gris, on => { if (on) Pulsar(Key.V); }, true);

        // un solo boton para cambiar de arma (recorre las que tiene el jugador)
        Boton("Cambiar\narma", grupoJuego.transform, true, new Vector2(300, 740), 130, new Color(0.6f, 0.85f, 1f, 0.85f), on => { if (on && InventarioArmas.Instancia != null) InventarioArmas.Instancia.Siguiente(); });

        // esquivar (Ctrl en PC)
        Boton("Esquivar", grupoJuego.transform, true, new Vector2(690, 90), 125, azul, on => { if (on) { var jc = Object.FindFirstObjectByType<JugadorControl>(); if (jc != null) jc.PedirEsquive(); } });

        // botones de compra del taller del terminal (solo visibles en esa pagina)
        grupoTaller = Grupo("Taller", cg.transform);
        Key[] kt = { Key.Digit1, Key.Digit2, Key.Digit3 }; string[] nt = { "Daño", "Munición", "Recarga" };
        for (int i = 0; i < 3; i++) { var kk = kt[i]; Boton((i + 1) + "\n" + nt[i], grupoTaller.transform, false, new Vector2(690 + 270 * i, 220), 190, amar, on => { if (on) Pulsar(kk); }); }
        grupoTaller.SetActive(false);

        // siempre visibles: interactuar (E) y pausa (Esc)
        Boton("E\nActuar", grupoSiempre.transform, true, new Vector2(700, 250), 170, amar, on => { if (on) Pulsar(Key.E); });
        Boton("M\nMapa", grupoSiempre.transform, true, new Vector2(330, 980), 100, gris, on => { if (on) Pulsar(Key.M); }, true);
        Boton("?", grupoSiempre.transform, false, new Vector2(1070, 980), 90, gris, on => { if (on && !Pausa.EnPausa) TutorialMision.Abrir(); }, true);
        Boton("II", grupoSiempre.transform, false, new Vector2(960, 980), 90, gris, on => { if (on) Pulsar(Key.Escape); }, true);
    }

    static void Aviso(string t) { if (InventarioArmas.Instancia != null) InventarioArmas.Instancia.Mensaje(t, 2f); }

    void ColorCorrer()
    {
        if (botonCorrer != null) botonCorrer.color = Time.time < cansadoHasta ? new Color(1f, 0.4f, 0.35f, 0.6f) : (correr ? new Color(0.4f, 1f, 0.5f, 0.95f) : new Color(0.8f, 0.8f, 0.85f, 0.7f));
    }

    static GameObject Grupo(string n, Transform p)
    {
        var g = new GameObject(n, typeof(RectTransform)); g.transform.SetParent(p, false);
        var r = g.GetComponent<RectTransform>(); r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
        return g;
    }

    static RectTransform Zona(string n, Transform p, Vector2 min, Vector2 max)
    {
        var g = new GameObject(n, typeof(RectTransform), typeof(Image)); g.transform.SetParent(p, false);
        var r = g.GetComponent<RectTransform>(); r.anchorMin = min; r.anchorMax = max; r.offsetMin = r.offsetMax = Vector2.zero;
        var im = g.GetComponent<Image>(); im.color = new Color(0, 0, 0, 0); im.raycastTarget = false;   // stick/mirada se leen directamente en ProcesarToques
        return r;
    }

    // pos: distancia al borde (derecho o izquierdo) y al borde inferior (o superior si arriba=true)
    Image Boton(string txt, Transform padre, bool derecha, Vector2 pos, float tam, Color col, System.Action<bool> accion, bool arriba = false)
    {
        var g = new GameObject("Btn_" + txt.Replace("\n", " "), typeof(RectTransform), typeof(Image));
        g.transform.SetParent(padre, false);
        var r = g.GetComponent<RectTransform>();
        float ay = arriba ? 1f : 0f;
        r.anchorMin = r.anchorMax = new Vector2(derecha ? 1f : 0f, ay);
        r.pivot = new Vector2(0.5f, 0.5f);
        r.sizeDelta = new Vector2(tam, tam);
        float y = arriba ? -(1080f - pos.y) : pos.y;
        r.anchoredPosition = new Vector2(derecha ? -pos.x : pos.x, y);
        var im = g.GetComponent<Image>(); im.sprite = circulo; im.color = col; im.raycastTarget = false;
        var tg = new GameObject("Txt", typeof(RectTransform)); tg.transform.SetParent(g.transform, false);
        var tr = tg.GetComponent<RectTransform>(); tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = tr.offsetMax = Vector2.zero;
        var t = tg.AddComponent<TextMeshProUGUI>();
        t.text = txt; t.alignment = TextAlignmentOptions.Center; t.color = new Color(0.05f, 0.07f, 0.12f, 1f);
        t.fontSize = tam > 200 ? 38 : (tam > 140 ? 28 : 24); t.enableAutoSizing = true; t.fontSizeMin = 14; t.fontSizeMax = t.fontSize;
        t.raycastTarget = false; t.fontStyle = FontStyles.Bold;
        var b = g.AddComponent<BotonTactil>(); b.accion = accion; b.imagen = im; b.colorBase = col;
        return im;
    }
}

public class BotonTactil : MonoBehaviour
{
    public System.Action<bool> accion; public Image imagen; public Color colorBase; public bool mira;
    bool abajo;
    public void Presionar()
    {
        if (abajo) return; abajo = true;
        if (imagen != null) imagen.color = Color.Lerp(colorBase, Color.white, 0.5f);
        if (accion != null) accion(true);
    }
    public void Soltar() { if (abajo) { abajo = false; if (accion != null) accion(false); if (imagen != null) imagen.color = colorBase; } }
    // zona de toque circular, algo mas grande que el dibujo para que sea facil acertar
    public bool Contiene(Vector2 pos, out float dist)
    {
        var r = (RectTransform)transform; var c = new Vector3[4]; r.GetWorldCorners(c);
        Vector2 centro = (c[0] + c[2]) * 0.5f; float rad = (c[2].x - c[0].x) * 0.5f * 1.15f;
        dist = Vector2.Distance(pos, centro); return dist <= rad;
    }
    void OnDisable() { Soltar(); }
}

public class ZonaMirarTactil : MonoBehaviour, IDragHandler, IPointerDownHandler
{
    public EntradaTactil ctl;
    public void OnPointerDown(PointerEventData e) { }
    public void OnDrag(PointerEventData e) { if (ctl != null) ctl.SumarMirar(e.delta); }
}

public class ZonaStickTactil : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    public EntradaTactil ctl; public RectTransform zona, estaBase, estaKnob;
    Vector2 origenPantalla; int id = int.MinValue;

    public void OnPointerDown(PointerEventData e)
    {
        if (id != int.MinValue) return;
        id = e.pointerId; origenPantalla = e.position;
        Vector2 local;
        var canvasRect = (RectTransform)zona.root;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, e.position, null, out local);
        // posicion relativa a la esquina inferior izquierda del canvas
        local += canvasRect.rect.size * canvasRect.pivot;
        ctl.MoverStick(local, Vector2.zero);
    }

    public void OnDrag(PointerEventData e)
    {
        if (e.pointerId != id) return;
        float radio = 120f * ctl.EscalaCanvas;
        Vector2 d = (e.position - origenPantalla) / radio;
        if (d.magnitude > 1f) d.Normalize();
        ctl.FijarStick(d);
        var canvasRect = (RectTransform)zona.root;
        Vector2 local;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, origenPantalla, null, out local);
        local += canvasRect.rect.size * canvasRect.pivot;
        ctl.MoverStick(local, d * 120f);
    }

    public void Soltar() { id = int.MinValue; if (ctl != null) { ctl.FijarStick(Vector2.zero); ctl.ReposoStick(); } }

    public void OnPointerUp(PointerEventData e)
    {
        if (e.pointerId != id) return;
        id = int.MinValue; ctl.FijarStick(Vector2.zero); ctl.ReposoStick();
    }
}
