using System.Collections.Generic;
using UnityEngine;

// Progreso global del juego (estático, sobrevive a los cambios de escena).
// Flujo: MenuPrincipal -> SampleScene (choque de la nave, misión) -> Escena2 (final).
public static class EstadoJuego
{
    public static int cristales;                 // cristales recogidos (tope 10)
    public static int cristalesExtra;            // cristales extra (tormenta)
    // pistola, rifle, cuchillo, machete, cañón de cristal (opcional)
    public static bool[] armas = new bool[5];
    public static bool guardianDerrotado;
    public static bool serpienteDerrotada;       // segundo jefe: la Serpiente de Cristal
    public static bool nucleoSoltado;            // la serpiente ya dejó caer el núcleo de reparación
    public static bool nucleoRecogido;           // el jugador ya tiene el núcleo
    public static Vector3 posNucleo;
    public static bool llaveSoltada;             // el Guardián dejó caer la llave de cristal
    public static bool llaveRecogida;            // el jugador tiene la llave
    public static bool ofrendaHecha;             // la llave ya está en el altar: la serpiente despierta
    public static Vector3 posLlave;
    // mejoras de armas compradas en el terminal con cristales extra
    public static bool mejDanio, mejMunicion, mejRecarga;             // dónde quedó el núcleo si aún no se recogió
    public static bool juegoTerminado;
    public static float tiempoJugado;            // segundos
    public static int enemigosDerrotados;
    public static int animalesAcariciados;
    public static bool victoriaMostrada;         // la pantalla de victoria sale una sola vez por partida
    public static bool introPendiente;           // true tras pulsar Jugar: falta ver el choque de la nave y aceptar la misión
    public static bool misionAceptada = true;    // mientras sea false los Acechadores no atacan
    // cristales ya recogidos (para que no reaparezcan al volver a SampleScene)
    public static readonly HashSet<string> cristalesRecogidos = new HashSet<string>();

    public static void Reiniciar()
    {
        cristales = 0; cristalesExtra = 0;
        for (int i = 0; i < armas.Length; i++) armas[i] = false;
        guardianDerrotado = false; serpienteDerrotada = false; nucleoSoltado = false; nucleoRecogido = false;
        posNucleo = Vector3.zero;
        llaveSoltada = false; llaveRecogida = false; ofrendaHecha = false; posLlave = Vector3.zero;
        mejDanio = false; mejMunicion = false; mejRecarga = false;
        juegoTerminado = false;
        tiempoJugado = 0f; enemigosDerrotados = 0; animalesAcariciados = 0; victoriaMostrada = false;
        introPendiente = false; misionAceptada = true;
        cristalesRecogidos.Clear();
        PuntoControl.TieneActual = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void AlIniciar() { Reiniciar(); }

    // Objeto persistente que mide el tiempo jugado.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CrearMedidor()
    {
        if (Object.FindFirstObjectByType<MedidorJuego>() != null) return;
        var go = new GameObject("MedidorJuego");
        Object.DontDestroyOnLoad(go);
        go.AddComponent<MedidorJuego>();
    }
}
