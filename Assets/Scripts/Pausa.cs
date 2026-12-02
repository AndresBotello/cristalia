using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Menú de pausa: Esc alterna. Congela todo con Time.timeScale = 0 (ciclo día/noche, enemigos, jefe, humo)
// y con AudioListener.pause (sonidos). La UI usa tiempo sin escala.
public class Pausa : MonoBehaviour
{
    public static bool EnPausa { get; private set; }
    // true mientras otra pantalla (p. ej. la victoria) tiene el cursor libre: bloquea mirada y movimiento
    public static bool InterfazAbierta;

    public string escenaMenu = "MenuPrincipal";
    public GameObject raiz;               // pantalla oscura semitransparente
    public CanvasGroup grupo;
    public GameObject panelPrincipal;
    public GameObject panelControles;
    public Slider volumen;
    public float duracionFundido = 0.15f;

    JugadorControl jugador;
    bool habilitadoAntes;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar() { EnPausa = false; InterfazAbierta = false; }

    void Start()
    {
        EnPausa = false;
        if (volumen != null)
        {
            volumen.minValue = 0f; volumen.maxValue = 1f; volumen.wholeNumbers = false;
            volumen.SetValueWithoutNotify(AudioListener.volume);
            volumen.onValueChanged.AddListener(v => AudioListener.volume = v);
        }
        if (raiz != null) raiz.SetActive(false);
    }

    void OnDisable() { Restablecer(); }
    void OnDestroy() { Restablecer(); }

    static void Restablecer()
    {
        if (EnPausa) { EnPausa = false; }
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    void Update()
    {
        if (jugador == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) jugador = p.GetComponent<JugadorControl>();
        }

        // Esc / Start abren y cierran; en pausa, Esc / B tambien cierran (con mando, B vuelve primero del panel de controles)
        bool pausar = Entrada.Pausar, cancelar = Entrada.Cancelar;
        if (EnPausa)
        {
            if (pausar) Continuar();
            else if (cancelar)
            {
                if (Entrada.CancelarEsMando && panelControles != null && panelControles.activeSelf) Volver();
                else Continuar();
            }
        }
        // no se abre si otra pantalla (diario, etc.) tenía el control y Esc la cerró este mismo fotograma
        else if (pausar && jugador != null && jugador.enabled && habilitadoAntes) Pausar();
        if (!EnPausa) habilitadoAntes = jugador != null && jugador.enabled;

        if (EnPausa && grupo != null && grupo.alpha < 1f)
            grupo.alpha = Mathf.Min(1f, grupo.alpha + Time.unscaledDeltaTime / Mathf.Max(0.01f, duracionFundido));
    }

    public void Pausar()
    {
        EnPausa = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        if (grupo != null) grupo.alpha = 0f;
        if (raiz != null) raiz.SetActive(true);
        Mostrar(false);
    }

    public void Continuar()
    {
        EnPausa = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        if (raiz != null) raiz.SetActive(false);
        Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
    }

    void Mostrar(bool controles)
    {
        if (panelPrincipal != null) panelPrincipal.SetActive(!controles);
        if (panelControles != null) panelControles.SetActive(controles);
    }

    public void AbrirControles() { Mostrar(true); }
    public void Volver() { Mostrar(false); }

    public void IrAlMenu()
    {
        Restablecer();
        SceneManager.LoadScene(escenaMenu);
    }

    public void Salir()
    {
        Restablecer();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
        Application.Quit();
    }
}
