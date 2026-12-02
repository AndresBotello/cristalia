using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;

// Menú de inicio: Jugar / Elegir personaje / Controles / Salir.
public class MenuPrincipal : MonoBehaviour
{
    public string titulo = "JUEGO";
    public string escenaJuego = "SampleScene";
    public TMP_Text textoTitulo;
    public GameObject panelMenu;
    public GameObject panelControles;
    public GameObject panelSeleccion;   // pantalla "Elige tu personaje" (SeleccionPersonajeUI)

    void OnValidate() { if (textoTitulo != null) textoTitulo.text = titulo; }

    void Start()
    {
        Time.timeScale = 1f;
        if (textoTitulo != null) textoTitulo.text = titulo;
        MostrarControles(false);
        LiberarCursor();
    }

    void Update()
    {
        // por si algo lo vuelve a bloquear
        if (Cursor.lockState != CursorLockMode.None || (!Cursor.visible && !Entrada.UsaMando)) LiberarCursor();
        if (panelControles != null && panelControles.activeSelf && Entrada.Cancelar)
            MostrarControles(false);
    }

    static void LiberarCursor() { Cursor.lockState = CursorLockMode.None; Cursor.visible = !Entrada.UsaMando; }   // con mando el cursor se oculta; al mover el raton vuelve

    public void Jugar()
    {
        EstadoJuego.Reiniciar();
        EstadoJuego.introPendiente = true;   // al llegar se ve el choque de la nave y se presenta la misión
        Time.timeScale = 1f;
        SceneManager.LoadScene(escenaJuego);
    }

    public void MostrarControles(bool ver)
    {
        if (textoTitulo != null) textoTitulo.gameObject.SetActive(true);
        if (panelSeleccion != null) panelSeleccion.SetActive(false);
        if (panelControles != null) panelControles.SetActive(ver);
        if (panelMenu != null) panelMenu.SetActive(!ver);
    }
    public void AbrirControles() { MostrarControles(true); }
    public void Volver() { MostrarControles(false); }

    public void MostrarSeleccion(bool ver)
    {
        if (textoTitulo != null) textoTitulo.gameObject.SetActive(!ver);
        if (panelControles != null) panelControles.SetActive(false);
        if (panelMenu != null) panelMenu.SetActive(!ver);
        if (panelSeleccion != null) panelSeleccion.SetActive(ver);
    }
    public void AbrirSeleccion() { MostrarSeleccion(true); }

    public void Salir()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
        Application.Quit();
    }
}
