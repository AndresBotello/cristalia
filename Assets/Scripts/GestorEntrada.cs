using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Unico gestor persistente de entrada: carga el asset de acciones, activa el mapa que toca (juego / menu),
// detecta el ultimo dispositivo usado, deja UN EventSystem con InputSystemUIInputModule y mantiene siempre algo
// seleccionado en los menus cuando se juega con mando.
[DefaultExecutionOrder(-10000)]
public class GestorEntrada : MonoBehaviour
{
    static GestorEntrada inst;
    public static GestorEntrada Instancia { get { return inst; } }

    [Header("Mando")]
    public float umbralStick = 0.5f;
    public float umbralRaton = 4f;       // pixeles por fotograma para considerar que se usa el raton

    bool esMenuEscena, uiAntes, inicial = true, vibrando;
    float tConfig, tEscaneo, vibFin, tResalte;
    GameObject ultimoSel;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar() { inst = null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Crear()
    {
        if (inst != null) return;
        var go = new GameObject("GestorEntrada");
        DontDestroyOnLoad(go);
        inst = go.AddComponent<GestorEntrada>();
    }

    void Awake()
    {
        if (inst != null && inst != this) { Destroy(gameObject); return; }
        inst = this;
        Entrada.Asegurar();
        SceneManager.sceneLoaded += AlCargarEscena;
        esMenuEscena = SceneManager.GetActiveScene().name == "MenuPrincipal";
    }

    void OnDisable() { DetenerVibracion(); }
    void OnApplicationQuit() { DetenerVibracion(); }
    void OnApplicationFocus(bool f) { if (!f) DetenerVibracion(); }
    void OnDestroy() { DetenerVibracion(); SceneManager.sceneLoaded -= AlCargarEscena; if (inst == this) inst = null; }

    // ---------- vibracion (pulsos cortos y suaves; nunca se queda pegada) ----------
    public void Vibrar(float bajo, float alto, float seg)
    {
        if (!Entrada.Vibracion || !Entrada.UsaMando || EnUI) return;
        var g = Gamepad.current; if (g == null) return;
        g.SetMotorSpeeds(Mathf.Clamp01(bajo), Mathf.Clamp01(alto));
        vibFin = Time.unscaledTime + Mathf.Clamp(seg, 0.02f, 0.6f); vibrando = true; Pulsos++;
    }

    public int Pulsos;   // (diagnostico) pulsos enviados

    public void DetenerVibracion()
    {
        vibrando = false;
        foreach (var g in Gamepad.all) g.SetMotorSpeeds(0f, 0f);
    }

    void AlCargarEscena(Scene s, LoadSceneMode m)
    {
        esMenuEscena = s.name == "MenuPrincipal";
        DetenerVibracion();
        tEscaneo = 1.5f;
        Entrada.ForzarUI = 0;
        ultimoSel = null;
        ConfigurarEventSystem();
        tConfig = 1f;
    }

    public static bool EnUI
    {
        get
        {
            return Pausa.EnPausa || Pausa.InterfazAbierta || Time.timeScale <= 0.0001f || Entrada.ForzarUI > 0 || (inst != null && inst.esMenuEscena);
        }
    }

    bool bloqueoNav;

    void Update()
    {
        if (bloqueoNav) { bloqueoNav = false; if (EventSystem.current != null) EventSystem.current.sendNavigationEvents = true; }
        var antes = Entrada.Esquema;
        DetectarDispositivo();
        bool ui = EnUI;
        // la primera pulsacion con mando en un menu solo hace aparecer la seleccion (no acciona nada)
        if (ui && antes == EsquemaEntrada.Teclado && Entrada.Esquema == EsquemaEntrada.Mando && EventSystem.current != null)
        { EventSystem.current.sendNavigationEvents = false; bloqueoNav = true; }
        Entrada.AplicarModo(ui);
        if (vibrando && (ui || Time.unscaledTime >= vibFin)) DetenerVibracion();
        if (tEscaneo > 0f) { tEscaneo -= Time.unscaledDeltaTime; if (tEscaneo <= 0f) EscanearTextos(); }
        if (inicial || ui != uiAntes)
        {
            inicial = false; uiAntes = ui; ultimoSel = null; tResalte = 0f;
            if (EventSystem.current != null && !ui) EventSystem.current.SetSelectedGameObject(null);   // al jugar no queda nada "seleccionado"
        }
        tConfig -= Time.unscaledDeltaTime;
        if (tConfig <= 0f) { tConfig = 1f; ConfigurarEventSystem(); }
        if (ui)
        {
            PoliticaCursor(); MantenerSeleccion();
            tResalte -= Time.unscaledDeltaTime;
            if (tResalte <= 0f) { tResalte = 0.5f; ResaltarSelectables(); }
        }
    }

    // todos los botones/sliders de menu reciben el resaltado visual de seleccion
    static void ResaltarSelectables()
    {
        var todos = Selectable.allSelectablesArray;
        for (int i = 0; i < todos.Length; i++)
            if (todos[i] != null && todos[i].GetComponent<ResaltadoMando>() == null) todos[i].gameObject.AddComponent<ResaltadoMando>();
    }

    // textos de ayuda con teclas (escena): pasan a mostrar el boton del dispositivo activo
    static void EscanearTextos()
    {
        foreach (var t in FindObjectsByType<TMPro.TMP_Text>(FindObjectsInactive.Include))
        {
            string x = t.text;
            if (string.IsNullOrEmpty(x) || t.GetComponent<TextoAdaptable>() != null) continue;
            if (x.Contains("Pulsa ") || x.Contains("pulsa E") || x.Contains("[T]") || x.Contains("[E]") || x.Contains("(Enter)") || x.Contains("[Esc]") || x.Contains("WASD  -  Mover"))
                t.gameObject.AddComponent<TextoAdaptable>();
        }
    }

    // ---------- ultimo dispositivo usado ----------
    void DetectarDispositivo()
    {
        var g = Gamepad.current;
        if (g != null && (g.leftStick.ReadValue().sqrMagnitude > umbralStick * umbralStick || g.rightStick.ReadValue().sqrMagnitude > umbralStick * umbralStick
            || g.leftTrigger.ReadValue() > 0.4f || g.rightTrigger.ReadValue() > 0.4f
            || g.buttonSouth.isPressed || g.buttonEast.isPressed || g.buttonWest.isPressed || g.buttonNorth.isPressed
            || g.leftShoulder.isPressed || g.rightShoulder.isPressed || g.startButton.isPressed || g.selectButton.isPressed
            || g.dpad.up.isPressed || g.dpad.down.isPressed || g.dpad.left.isPressed || g.dpad.right.isPressed))
        { Entrada.FijarEsquema(EsquemaEntrada.Mando); return; }
        var k = Keyboard.current; var m = Mouse.current;
        if ((k != null && k.anyKey.isPressed) || (m != null && (m.delta.ReadValue().sqrMagnitude > umbralRaton * umbralRaton || m.leftButton.isPressed || m.rightButton.isPressed || Mathf.Abs(m.scroll.ReadValue().y) > 0.1f)))
            Entrada.FijarEsquema(EsquemaEntrada.Teclado);
    }

    // en menus: con mando el cursor se oculta; al mover el raton vuelve
    void PoliticaCursor()
    {
        if (EntradaTactil.Activa) return;
        if (Cursor.lockState == CursorLockMode.None) Cursor.visible = !Entrada.UsaMando;
    }

    // con mando en un menu siempre hay un elemento seleccionado
    void MantenerSeleccion()
    {
        var es = EventSystem.current;
        if (es == null || !Entrada.UsaMando) return;
        var sel = es.currentSelectedGameObject;
        if (Valido(sel)) { ultimoSel = sel; return; }
        // preferir el ultimo seleccionado si sigue vivo; si no, el mejor boton activo
        if (Valido(ultimoSel)) { es.SetSelectedGameObject(ultimoSel); return; }
        Selectable mejor = null;
        var todos = Selectable.allSelectablesArray;
        for (int i = 0; i < todos.Length; i++)
        {
            var s = todos[i];
            if (s == null || !s.IsInteractable() || !s.gameObject.activeInHierarchy || s.navigation.mode == Navigation.Mode.None) continue;
            var cv = s.GetComponentInParent<Canvas>();
            if (cv == null || !cv.isActiveAndEnabled) continue;
            if (mejor == null) { mejor = s; continue; }
            if (Puntos(s, cv) > Puntos(mejor, mejor.GetComponentInParent<Canvas>())) mejor = s;
        }
        if (mejor != null) { es.SetSelectedGameObject(mejor.gameObject); ultimoSel = mejor.gameObject; }
    }

    // seleccionable utilizable: activo, interactuable y con su Canvas visible
    static bool Valido(GameObject g)
    {
        if (g == null || !g.activeInHierarchy) return false;
        var s = g.GetComponent<Selectable>();
        if (s != null && !s.IsInteractable()) return false;
        var cv = g.GetComponentInParent<Canvas>();
        return cv == null || cv.isActiveAndEnabled;
    }

    // boton por defecto: el de accion principal (Jugar, Continuar, Aceptar...) y, a igual nombre, el del panel superior
    static float Puntos(Selectable s, Canvas cv)
    {
        string n = s.name.ToLowerInvariant();
        float p = cv.sortingOrder;
        if (n.Contains("jugar") && !n.Contains("rejugar")) p += 1500f;
        else if (n.Contains("aceptar") || n.Contains("reanudar") || n.Contains("rejugar")) p += 1400f;
        else if (n.Contains("continuar")) p += 1200f;
        return p;
    }

    // ---------- EventSystem unico con modulo del Input System ----------
    public void ConfigurarEventSystem()
    {
        var todos = FindObjectsByType<EventSystem>();
        if (todos.Length == 0) return;
        EventSystem principal = null;
        foreach (var e in todos) if (e == EventSystem.current) principal = e;
        if (principal == null) principal = todos[0];
        foreach (var e in todos)
        {
            if (e == principal) continue;
            foreach (var mod in e.GetComponents<BaseInputModule>()) mod.enabled = false;
            e.enabled = false;
            Destroy(e.gameObject.name.StartsWith("EventSystem") ? e.gameObject : (Object)e);
        }
        var modulo = principal.GetComponent<InputSystemUIInputModule>();
        foreach (var viejo in principal.GetComponents<BaseInputModule>())
            if (viejo != modulo && !(viejo is InputSystemUIInputModule)) { viejo.enabled = false; Destroy(viejo); }
        if (modulo == null) modulo = principal.gameObject.AddComponent<InputSystemUIInputModule>();
        if (modulo.actionsAsset != Entrada.Acciones) modulo.actionsAsset = Entrada.Acciones;
        var p = Entrada.Ref(Entrada.UI_Puntero);
        if (modulo.point != p) modulo.point = p;
        modulo.leftClick = Entrada.Ref(Entrada.UI_Clic);
        modulo.middleClick = Entrada.Ref(Entrada.UI_ClicMedio);
        modulo.rightClick = Entrada.Ref(Entrada.UI_ClicDerecho);
        modulo.scrollWheel = Entrada.Ref(Entrada.UI_Rueda);
        modulo.move = Entrada.Ref(Entrada.UI_Navegar);
        modulo.submit = Entrada.Ref(Entrada.UI_Enviar);
        modulo.cancel = Entrada.Ref(Entrada.UI_Cancelar);
    }
}
