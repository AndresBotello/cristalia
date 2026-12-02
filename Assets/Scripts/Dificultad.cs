using UnityEngine;

// Nivel de dificultad (se guarda en PlayerPrefs). Normal = valores originales del juego.
public static class Dificultad
{
    public enum Nivel { Facil = 0, Normal = 1, Dificil = 2 }
    static int actual = -1;

    public static Nivel Actual
    {
        get { if (actual < 0) actual = Mathf.Clamp(PlayerPrefs.GetInt("Dificultad", 1), 0, 2); return (Nivel)actual; }
        set { actual = (int)value; PlayerPrefs.SetInt("Dificultad", actual); PlayerPrefs.Save(); }
    }

    // multiplicador del daño que recibe el Jugador
    public static float DanioRecibido { get { return Actual == Nivel.Facil ? 0.6f : (Actual == Nivel.Dificil ? 1.35f : 1f); } }
    // los enemigos resisten más (o menos): el daño que reciben se divide entre este valor
    public static float VidaEnemigos { get { return Actual == Nivel.Facil ? 0.75f : (Actual == Nivel.Dificil ? 1.3f : 1f); } }

    public static string Nombre { get { return Actual == Nivel.Facil ? "Fácil" : (Actual == Nivel.Dificil ? "Difícil" : "Normal"); } }

    public static void Siguiente() { Actual = (Nivel)(((int)Actual + 1) % 3); }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar() { actual = -1; }
}
