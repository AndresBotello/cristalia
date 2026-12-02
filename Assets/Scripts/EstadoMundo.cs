using UnityEngine;

// Estado compartido entre escenas (estatico, no es MonoBehaviour).
// Hora: 0 = mediodia, 0.25 = atardecer, 0.5 = medianoche, 0.75 = amanecer.
public static class EstadoMundo
{
    public static float Hora = 0f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar() { Hora = 0f; }

    public static void InvertirDiaNoche()
    {
        Hora = (Hora + 0.5f) % 1f;
    }
}
