using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(BoxCollider))]
public class PortalEscena : MonoBehaviour
{
    public string nombreEscena = "SampleScene";
    public float cooldown = 2f;   // s entre cruces (evita bucles y dobles disparos)
    [Tooltip("Cristales que hay que reunir para que este portal se abra (0 = siempre abierto)")]
    public int cristalesNecesarios = 0;
    [Tooltip("Si esta activo el portal no deja pasar nunca (ignora los cristales)")]
    public bool sellado = false;
    float proximoAviso;

    static float bloqueadoHasta;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar() { bloqueadoHasta = 0f; }

    // Ningun portal se activa durante 'segundos' (lo usa AparicionJugador al aparecer)
    public static void Bloquear(float segundos) { bloqueadoHasta = Mathf.Max(bloqueadoHasta, Time.unscaledTime + segundos); }

    void Reset() { GetComponent<BoxCollider>().isTrigger = true; }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (CargaEscena.EnCurso || Time.unscaledTime < bloqueadoHasta) return;   // ya se esta cruzando
        if (sellado || (cristalesNecesarios > 0 && EstadoJuego.cristales < cristalesNecesarios))
        {
            // portal sellado: avisa (sin repetir cada frame) y no deja pasar
            if (Time.unscaledTime >= proximoAviso)
            {
                proximoAviso = Time.unscaledTime + 3f;
                var inv = FindAnyObjectByType<InventarioArmas>();
                if (inv != null) inv.Mensaje(sellado ? "El portal esta sellado. No se puede cruzar." : "El portal esta sellado. Reune los cristales ("+ EstadoJuego.cristales + "/" + cristalesNecesarios + ") para abrirlo.", 3f);
            }
            return;
        }
        bloqueadoHasta = Time.unscaledTime + cooldown;
        Debug.Log("Portal activado, cargando " + nombreEscena);
        Aparicion.LlegadaPorPortal = true;     // en la otra escena el Jugador aparece en Spawn_Portal
        EstadoMundo.InvertirDiaNoche();        // una sola vez por cruce
        Time.timeScale = 1f;
        CargaEscena.Ir(nombreEscena);
    }
}
