using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Switch;
using UnityEngine.InputSystem.XInput;

public enum EsquemaEntrada { Teclado, Mando }
public enum TipoMando { Xbox, PlayStation, Switch, Generico }

// Fachada unica de entrada. Todo el juego lee de aqui (acciones del asset ControlesJuego), no de Keyboard/Mouse/Gamepad.
// El asset se carga de Resources/Input/ControlesJuego; si no existe se construye en codigo (misma definicion).
public static class Entrada
{
    public const string MapaJugador = "Jugador", MapaUI = "UI";
    public const string EsqTeclado = "Teclado y Mouse", EsqMando = "Mando";

    static InputActionAsset acciones;
    public static InputActionAsset Acciones { get { if (acciones == null) Asegurar(); return acciones; } }

    public static EsquemaEntrada Esquema { get; private set; }
    public static bool UsaMando { get { return Esquema == EsquemaEntrada.Mando; } }
    public static event System.Action AlCambiarDispositivo;
    // pantallas que necesitan el modo UI aunque Pausa no lo indique
    public static int ForzarUI;

    // ---- acciones del mapa Jugador
    static InputAction aMover, aMirar, aSaltar, aCorrer, aAtacar, aApuntar, aVista, aDron, aInteractuar, aPausa, aMapa, aLinterna, aRecargar, aSoltar, aAntArma, aSigArma;
    static readonly InputAction[] aArma = new InputAction[5];
    // ---- mapa UI
    static InputAction uNavegar, uEnviar, uCancelar, uOmitir, uPausa, uAnterior, uSiguiente, uPuntero, uClic, uClicMedio, uClicDerecho, uRueda;

    static InputAction[] juego, uiNav, uiPuntero;
    static readonly Dictionary<InputAction, InputActionReference> refs = new Dictionary<InputAction, InputActionReference>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar()
    {
        acciones = null; Esquema = EsquemaEntrada.Teclado; ForzarUI = 0; AlCambiarDispositivo = null; refs.Clear();
    }

    // ---------- creacion del asset ----------
    public static InputActionAsset Crear()
    {
        var a = ScriptableObject.CreateInstance<InputActionAsset>();
        a.name = "ControlesJuego";
        a.AddControlScheme(EsqTeclado).WithRequiredDevice("<Keyboard>").WithRequiredDevice("<Mouse>");
        a.AddControlScheme(EsqMando).WithRequiredDevice("<Gamepad>");
        const string zm = "stickDeadzone(min=0.18,max=0.95)";

        var j = a.AddActionMap(MapaJugador);
        var mover = j.AddAction("Mover", InputActionType.Value, expectedControlLayout: "Vector2");
        mover.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w", EsqTeclado).With("Down", "<Keyboard>/s", EsqTeclado)
            .With("Left", "<Keyboard>/a", EsqTeclado).With("Right", "<Keyboard>/d", EsqTeclado);
        mover.AddBinding("<Gamepad>/leftStick", null, zm, EsqMando);

        var mirar = j.AddAction("Mirar", InputActionType.Value, expectedControlLayout: "Vector2");
        mirar.AddBinding("<Mouse>/delta", null, null, EsqTeclado);
        mirar.AddBinding("<Gamepad>/rightStick", null, zm, EsqMando);

        Boton(j, "Saltar", "<Keyboard>/space", "<Gamepad>/buttonSouth");
        Boton(j, "Correr", "<Keyboard>/leftShift", "<Gamepad>/leftStickPress");
        Boton(j, "Atacar", "<Mouse>/leftButton", "<Gamepad>/rightTrigger");
        var ap = Boton(j, "Apuntar", "<Mouse>/rightButton", "<Gamepad>/leftTrigger");
        ap.AddBinding("<Keyboard>/c", null, null, EsqTeclado);
        string[] teclas = { "<Keyboard>/1", "<Keyboard>/2", "<Keyboard>/3", "<Keyboard>/4", "<Keyboard>/5" };
        string[] cruz = { "<Gamepad>/dpad/up", "<Gamepad>/dpad/right", "<Gamepad>/dpad/down", "<Gamepad>/dpad/left", null };
        for (int i = 0; i < 5; i++) Boton(j, "Arma" + (i + 1), teclas[i], cruz[i]);
        Boton(j, "ArmaAnterior", "<Mouse>/scroll/up", "<Gamepad>/leftShoulder");
        Boton(j, "ArmaSiguiente", "<Mouse>/scroll/down", "<Gamepad>/rightShoulder");
        Boton(j, "CambiarVista", "<Keyboard>/v", "<Gamepad>/rightStickPress");
        Boton(j, "Dron", "<Keyboard>/t", "<Gamepad>/buttonNorth");
        Boton(j, "Interactuar", "<Keyboard>/e", "<Gamepad>/buttonWest");
        Boton(j, "Pausa", "<Keyboard>/escape", "<Gamepad>/start");
        // mando: Select = mapa (toque) / linterna (mantener); B = recargar (toque) / soltar (mantener)
        var mapa = j.AddAction("Mapa", InputActionType.Button);
        mapa.AddBinding("<Keyboard>/m", null, null, EsqTeclado); mapa.AddBinding("<Gamepad>/select", "tap(duration=0.3)", null, EsqMando);
        var lin = j.AddAction("Linterna", InputActionType.Button);
        lin.AddBinding("<Keyboard>/f", null, null, EsqTeclado); lin.AddBinding("<Gamepad>/select", "hold(duration=0.45)", null, EsqMando);
        var rec = j.AddAction("Recargar", InputActionType.Button);
        rec.AddBinding("<Keyboard>/r", null, null, EsqTeclado); rec.AddBinding("<Gamepad>/buttonEast", "tap(duration=0.3)", null, EsqMando);
        var sol = j.AddAction("Soltar", InputActionType.Button);
        sol.AddBinding("<Keyboard>/g", null, null, EsqTeclado); sol.AddBinding("<Gamepad>/buttonEast", "hold(duration=0.5)", null, EsqMando);

        var u = a.AddActionMap(MapaUI);
        var nav = u.AddAction("Navegar", InputActionType.Value, expectedControlLayout: "Vector2");
        nav.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/upArrow", EsqTeclado).With("Down", "<Keyboard>/downArrow", EsqTeclado)
            .With("Left", "<Keyboard>/leftArrow", EsqTeclado).With("Right", "<Keyboard>/rightArrow", EsqTeclado);
        nav.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w", EsqTeclado).With("Down", "<Keyboard>/s", EsqTeclado)
            .With("Left", "<Keyboard>/a", EsqTeclado).With("Right", "<Keyboard>/d", EsqTeclado);
        nav.AddBinding("<Gamepad>/dpad", null, null, EsqMando);
        nav.AddBinding("<Gamepad>/leftStick", null, zm, EsqMando);
        var env = u.AddAction("Enviar", InputActionType.Button);
        env.AddBinding("<Keyboard>/enter", null, null, EsqTeclado); env.AddBinding("<Keyboard>/numpadEnter", null, null, EsqTeclado); env.AddBinding("<Gamepad>/buttonSouth", null, null, EsqMando);
        var can = u.AddAction("Cancelar", InputActionType.Button);
        can.AddBinding("<Keyboard>/escape", null, null, EsqTeclado); can.AddBinding("<Gamepad>/buttonEast", null, null, EsqMando);
        var omi = u.AddAction("Omitir", InputActionType.Button);
        omi.AddBinding("<Keyboard>/space", null, null, EsqTeclado); omi.AddBinding("<Keyboard>/enter", null, null, EsqTeclado); omi.AddBinding("<Keyboard>/escape", null, null, EsqTeclado);
        omi.AddBinding("<Gamepad>/buttonSouth", null, null, EsqMando); omi.AddBinding("<Gamepad>/buttonEast", null, null, EsqMando); omi.AddBinding("<Gamepad>/start", null, null, EsqMando);
        var pa = u.AddAction("Anterior", InputActionType.Button); pa.AddBinding("<Gamepad>/leftShoulder", null, null, EsqMando);
        var ps = u.AddAction("Siguiente", InputActionType.Button); ps.AddBinding("<Gamepad>/rightShoulder", null, null, EsqMando);
        var up = u.AddAction("Pausa", InputActionType.Button);
        up.AddBinding("<Gamepad>/start", null, null, EsqMando);
        var pt = u.AddAction("Puntero", InputActionType.PassThrough, expectedControlLayout: "Vector2"); pt.AddBinding("<Pointer>/position");
        var cl = u.AddAction("Clic", InputActionType.PassThrough, expectedControlLayout: "Button"); cl.AddBinding("<Pointer>/press");
        var cm = u.AddAction("ClicMedio", InputActionType.PassThrough, expectedControlLayout: "Button"); cm.AddBinding("<Mouse>/middleButton");
        var cd = u.AddAction("ClicDerecho", InputActionType.PassThrough, expectedControlLayout: "Button"); cd.AddBinding("<Mouse>/rightButton");
        var ru = u.AddAction("Rueda", InputActionType.PassThrough, expectedControlLayout: "Vector2"); ru.AddBinding("<Mouse>/scroll");
        return a;
    }

    static InputAction Boton(InputActionMap m, string nombre, string teclado, string mando)
    {
        var x = m.AddAction(nombre, InputActionType.Button);
        if (teclado != null) x.AddBinding(teclado, null, null, EsqTeclado);
        if (mando != null) x.AddBinding(mando, null, null, EsqMando);
        return x;
    }

    public static void Asegurar()
    {
        if (acciones != null) return;
        var origen = Resources.Load<InputActionAsset>("Input/ControlesJuego");
        acciones = origen != null ? Object.Instantiate(origen) : Crear();
        acciones.name = "ControlesJuego (runtime)";
        var j = acciones.FindActionMap(MapaJugador, true); var u = acciones.FindActionMap(MapaUI, true);
        aMover = j["Mover"]; aMirar = j["Mirar"]; aSaltar = j["Saltar"]; aCorrer = j["Correr"]; aAtacar = j["Atacar"]; aApuntar = j["Apuntar"];
        for (int i = 0; i < 5; i++) aArma[i] = j["Arma" + (i + 1)];
        aAntArma = j["ArmaAnterior"]; aSigArma = j["ArmaSiguiente"]; aVista = j["CambiarVista"]; aDron = j["Dron"]; aInteractuar = j["Interactuar"];
        aPausa = j["Pausa"]; aMapa = j["Mapa"]; aLinterna = j["Linterna"]; aRecargar = j["Recargar"]; aSoltar = j["Soltar"];
        uNavegar = u["Navegar"]; uEnviar = u["Enviar"]; uCancelar = u["Cancelar"]; uOmitir = u["Omitir"]; uPausa = u["Pausa"]; uAnterior = u["Anterior"]; uSiguiente = u["Siguiente"];
        uPuntero = u["Puntero"]; uClic = u["Clic"]; uClicMedio = u["ClicMedio"]; uClicDerecho = u["ClicDerecho"]; uRueda = u["Rueda"];
        var lj = new List<InputAction>();
        foreach (var a in j.actions) if (a != aPausa) lj.Add(a);
        juego = lj.ToArray();
        uiNav = new[] { uNavegar, uEnviar, uCancelar, uOmitir, uPausa, uAnterior, uSiguiente };
        uiPuntero = new[] { uPuntero, uClic, uClicMedio, uClicDerecho, uRueda };
        AplicarModo(false, true);
    }

    // Activa los controles del juego (modo juego) o los de menu (modo UI). Pausa (Esc/Start) siempre disponible.
    public static void AplicarModo(bool ui, bool forzar = false)
    {
        if (acciones == null) return;
        if (!aPausa.enabled) aPausa.Enable();
        foreach (var a in juego) if (forzar || a.enabled == ui) { if (ui) a.Disable(); else a.Enable(); }
        foreach (var a in uiNav) if (forzar || a.enabled != ui) { if (ui) a.Enable(); else a.Disable(); }
        foreach (var a in uiPuntero) if (!a.enabled) a.Enable();
    }

    public static InputActionReference Ref(InputAction a)
    {
        InputActionReference r;
        if (a == null) return null;
        if (!refs.TryGetValue(a, out r) || r == null) { r = InputActionReference.Create(a); refs[a] = r; }
        return r;
    }
    public static InputAction UI_Puntero { get { Asegurar(); return uPuntero; } }
    public static InputAction UI_Clic { get { Asegurar(); return uClic; } }
    public static InputAction UI_ClicMedio { get { Asegurar(); return uClicMedio; } }
    public static InputAction UI_ClicDerecho { get { Asegurar(); return uClicDerecho; } }
    public static InputAction UI_Rueda { get { Asegurar(); return uRueda; } }
    public static InputAction UI_Navegar { get { Asegurar(); return uNavegar; } }
    public static InputAction UI_Enviar { get { Asegurar(); return uEnviar; } }
    public static InputAction UI_Cancelar { get { Asegurar(); return uCancelar; } }

    // ---------- dispositivo ----------
    public static void FijarEsquema(EsquemaEntrada e)
    {
        if (e == Esquema) return;
        Esquema = e;
        if (AlCambiarDispositivo != null) AlCambiarDispositivo();
    }

    public static TipoMando TipoDeMando
    {
        get
        {
            var g = Gamepad.current;
            if (g == null) return TipoMando.Xbox;
            if (g is DualShockGamepad) return TipoMando.PlayStation;
            string n = ((g.description.product ?? "") + " " + (g.description.manufacturer ?? "") + " " + g.displayName).ToLowerInvariant();
            if (n.Contains("dualsense") || n.Contains("dualshock") || n.Contains("playstation") || n.Contains("wireless controller") || n.Contains("sony")) return TipoMando.PlayStation;
            if (n.Contains("nintendo") || n.Contains("switch") || n.Contains("pro controller")) return TipoMando.Switch;
            return n.Contains("xbox") || n.Contains("xinput") ? TipoMando.Xbox : TipoMando.Generico;
        }
    }

    // ---------- lecturas (modo juego) ----------
    static bool Pulso(InputAction a) { if (acciones == null) Asegurar(); return a.enabled && a.WasPerformedThisFrame(); }
    static bool Sost(InputAction a) { if (acciones == null) Asegurar(); return a.enabled && a.IsPressed(); }

    public static Vector2 Mover { get { if (acciones == null) Asegurar(); return aMover.enabled ? Vector2.ClampMagnitude(aMover.ReadValue<Vector2>(), 1f) : Vector2.zero; } }
    public static Vector2 Mirar { get { if (acciones == null) Asegurar(); return aMirar.enabled ? aMirar.ReadValue<Vector2>() : Vector2.zero; } }
    // true si la mirada de este fotograma viene del stick (velocidad), false si es el raton (delta)
    public static bool MirarEsMando { get { if (acciones == null) Asegurar(); var c = aMirar.activeControl; return c != null && c.device is Gamepad; } }
    public static bool MoverEsMando { get { if (acciones == null) Asegurar(); var c = aMover.activeControl; return c != null && c.device is Gamepad; } }
    public static bool Saltar { get { return Pulso(aSaltar); } }
    public static bool Correr { get { return Sost(aCorrer); } }
    public static bool AtacarMantenido { get { return Sost(aAtacar); } }
    public static bool AtacarPulsado { get { return Pulso(aAtacar); } }
    public static bool ApuntarPulsado { get { return Pulso(aApuntar); } }
    public static bool ApuntarMantenido { get { return Sost(aApuntar); } }
    public static bool ArmaPulsada(int i) { return i >= 0 && i < 5 && Pulso(aArma[i]); }
    public static bool ArmaAnterior { get { return Pulso(aAntArma); } }
    public static bool ArmaSiguiente { get { return Pulso(aSigArma); } }
    public static bool CambiarVista { get { return Pulso(aVista); } }
    public static bool Dron { get { return Pulso(aDron); } }
    public static bool Interactuar { get { return Pulso(aInteractuar); } }
    public static bool Mapa { get { return Pulso(aMapa); } }
    public static bool Linterna { get { return Pulso(aLinterna); } }
    public static bool Recargar { get { return Pulso(aRecargar); } }
    public static bool Soltar { get { return Pulso(aSoltar); } }
    public static bool Pausar { get { if (acciones == null) Asegurar(); return Pulso(aPausa) || Pulso(uPausa); } }

    // ---------- lecturas (modo UI) ----------
    public static bool Enviar { get { return Pulso(uEnviar); } }
    public static bool Cancelar { get { return Pulso(uCancelar); } }
    // cualquiera de Espacio / Enter / Esc / A / B / Start (saltar escenas)
    public static bool Omitir { get { return Pulso(uOmitir); } }
    public static bool PestanaAnterior { get { return Pulso(uAnterior); } }     // LB
    public static bool PestanaSiguiente { get { return Pulso(uSiguiente); } }   // RB
    public static Vector2 Navegacion { get { if (acciones == null) Asegurar(); return uNavegar.enabled ? uNavegar.ReadValue<Vector2>() : Vector2.zero; } }

    // ---------- textos segun el dispositivo (diccionario facil de ampliar) ----------
    public static string Etiqueta(GamepadButton b)
    {
        var t = TipoDeMando; bool ps = t == TipoMando.PlayStation, sw = t == TipoMando.Switch;
        switch (b)
        {
            case GamepadButton.South: return ps ? "Cruz" : sw ? "B" : "A";
            case GamepadButton.East: return ps ? "Círculo" : sw ? "A" : "B";
            case GamepadButton.West: return ps ? "Cuadrado" : sw ? "Y" : "X";
            case GamepadButton.North: return ps ? "Triángulo" : sw ? "X" : "Y";
            case GamepadButton.LeftShoulder: return ps ? "L1" : sw ? "L" : "LB";
            case GamepadButton.RightShoulder: return ps ? "R1" : sw ? "R" : "RB";
            case GamepadButton.LeftTrigger: return ps ? "L2" : sw ? "ZL" : "LT";
            case GamepadButton.RightTrigger: return ps ? "R2" : sw ? "ZR" : "RT";
            case GamepadButton.LeftStick: return "L3";
            case GamepadButton.RightStick: return "R3";
            case GamepadButton.Start: return ps ? "Options" : sw ? "+" : "Menú";
            case GamepadButton.Select: return ps ? "Share" : sw ? "-" : "Vista";
            case GamepadButton.DpadUp: case GamepadButton.DpadDown: case GamepadButton.DpadLeft: case GamepadButton.DpadRight: return "Cruceta";
        }
        return b.ToString();
    }

    // Convierte las indicaciones de teclado de un texto ("Pulsa E", "[T]", "(Enter)"...) a las del mando activo.
    // Con teclado y raton devuelve el texto tal cual. Para ampliar: anade una linea mas aqui.
    public static string Adaptar(string s)
    {
        if (string.IsNullOrEmpty(s)) return s;
        if (EntradaTactil.Activa) return AdaptarTactil(s);
        if (Esquema != EsquemaEntrada.Mando) return s;
        if (s.Contains("WASD  -  Mover")) return TextoControlesMando();
        string x = Etiqueta(GamepadButton.West), y = Etiqueta(GamepadButton.North), a = Etiqueta(GamepadButton.South), st = Etiqueta(GamepadButton.Start), se = Etiqueta(GamepadButton.Select);
        return s.Replace("Pulsa E ", "Pulsa " + x + " ").Replace("pulsa E ", "pulsa " + x + " ").Replace("[E]", "[" + x + "]")
                .Replace("[T]", "[" + y + "]").Replace("(Enter)", "(" + a + ")").Replace("[Esc]", "[" + st + "]")
                .Replace("Pulsa M ", "Pulsa " + se + " ").Replace("con E.", "con " + x + ".");
    }

    // textos de ayuda para el movil: los nombres de los botones en pantalla en lugar de las teclas
    static string AdaptarTactil(string s)
    {
        if (s.Contains("WASD  -  Mover")) return TextoControlesTactil();
        return s.Replace("Pulsa E ", "Toca ACTUAR ").Replace("pulsa E ", "toca ACTUAR ").Replace("[E]", "[ACTUAR]")
                .Replace("[T]", "[DRON]").Replace("(Enter)", "(toca)").Replace("[Esc]", "[II]")
                .Replace("Pulsa M ", "Toca MAPA ").Replace("con E.", "con ACTUAR.");
    }

    public static string TextoControlesTactil()
    {
        return "Stick (lado izquierdo)  -  Mover\nDeslizar (lado derecho)  -  Mirar\nCORRER  -  Correr (toque: activar/desactivar)\nSALTAR  -  Saltar\nDISPARAR  -  Disparar / atacar\nAPUNTAR  -  Apuntar (toque: activar/desactivar)\nESQUIVAR  -  Esquivar\nR  -  Recargar\nCAMBIAR ARMA  -  Siguiente arma\nACTUAR  -  Interactuar\nLUZ / DRON / SOLTAR  -  Linterna, dron, soltar taza\nMAPA  -  Mapa      II  -  Pausa";
    }

    // pantalla de ayuda de controles con mando
    public static string TextoControlesMando()
    {
        string A = Etiqueta(GamepadButton.South), B = Etiqueta(GamepadButton.East), X = Etiqueta(GamepadButton.West), Y = Etiqueta(GamepadButton.North);
        string LB = Etiqueta(GamepadButton.LeftShoulder), RB = Etiqueta(GamepadButton.RightShoulder), LT = Etiqueta(GamepadButton.LeftTrigger), RT = Etiqueta(GamepadButton.RightTrigger);
        string Sel = Etiqueta(GamepadButton.Select), Sta = Etiqueta(GamepadButton.Start);
        return "Stick izquierdo  -  Mover\n" + "Stick derecho  -  Mirar\n" + "L3  -  Correr\n" + A + "  -  Saltar\n" + RT + "  -  Disparar / atacar\n" +
               B + "  -  Recargar (mantener: soltar taza)\n" + "Cruceta  -  Armas 1-4   ("+ LB + " / " + RB + ": anterior / siguiente)\n" + X + "  -  Interactuar\n" +
               Sel + " (mantener)  -  Linterna\n" + Y + "  -  Modo dron\n" + LT + "  -  Apuntar (café sin arma)\n" + "R3  -  Cambiar vista\n" + Sel + " (toque)  -  Mapa\n" + Sta + "  -  Pausa";
    }

    // ---------- vibracion ----------
    public static bool Vibracion
    {
        get { return PlayerPrefs.GetInt("Vibracion", 1) == 1; }
        set { PlayerPrefs.SetInt("Vibracion", value ? 1 : 0); if (!value) DetenerVibracion(); }
    }
    public static void Vibrar(float bajo, float alto, float seg) { if (GestorEntrada.Instancia != null) GestorEntrada.Instancia.Vibrar(bajo, alto, seg); }
    public static void DetenerVibracion() { if (GestorEntrada.Instancia != null) GestorEntrada.Instancia.DetenerVibracion(); }

    // true si la accion de menu "Cancelar" de este fotograma viene del mando
    public static bool CancelarEsMando { get { var c = uCancelar.activeControl; return c != null && c.device is Gamepad; } }
}
