using UnityEngine;

// Personaje elegido en el menu principal. Estatica (sobrevive a los cambios de escena y portales) y guardada en PlayerPrefs
// para recordarla entre sesiones. 0 = Jesus (prefab "Jugador"), 1 = Betsy (prefab "Jugador2"), 2 = Andres (prefab "Jugador3").
public static class SeleccionPersonaje
{
    public const string Clave = "PersonajeElegido";
    public static readonly string[] Nombres = { "Jesús", "Betsy", "Andres" };

    static int indice = -1;

    public static int Cantidad { get { return Nombres.Length; } }

    public static int Indice
    {
        get
        {
            if (indice < 0) indice = Mathf.Clamp(PlayerPrefs.GetInt(Clave, 0), 0, Nombres.Length - 1);
            return indice;
        }
        set
        {
            indice = Mathf.Clamp(value, 0, Nombres.Length - 1);
            PlayerPrefs.SetInt(Clave, indice);
            PlayerPrefs.Save();
        }
    }

    public static string Nombre { get { return Nombres[Indice]; } }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar() { indice = -1; }
}
