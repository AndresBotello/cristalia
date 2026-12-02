using UnityEngine;

// Indica como se llego a la escena: por un portal (true) o empezando / dando Play (false).
public static class Aparicion
{
    public static bool LlegadaPorPortal;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar() { LlegadaPorPortal = false; }
}

// Coloca al Jugador al cargar la escena: en "Spawn_Portal" si llega por un portal, en "Spawn_Inicio" en cualquier otro caso.
[DefaultExecutionOrder(-1000)]
public class AparicionJugador : MonoBehaviour
{
    public string spawnInicio = "Spawn_Inicio";
    public string spawnPortal = "Spawn_Portal";
    public float bloqueoPortal = 2f;   // s sin poder activar portales tras aparecer (evita bucles)

    void Awake()
    {
        bool porPortal = Aparicion.LlegadaPorPortal;
        Aparicion.LlegadaPorPortal = false;

        var punto = GameObject.Find(porPortal ? spawnPortal : spawnInicio);
        if (punto == null) punto = GameObject.Find(porPortal ? spawnInicio : spawnPortal);
        if (punto == null)
        {
            Debug.LogWarning("AparicionJugador: no hay " + spawnInicio + " ni " + spawnPortal + " en esta escena; el Jugador se queda donde esta.");
        }
        else
        {
            var control = GetComponent<JugadorControl>();
            if (control != null) control.Teletransportar(punto.transform.position, punto.transform.eulerAngles.y);
            else
            {
                var cc = GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                transform.SetPositionAndRotation(punto.transform.position, Quaternion.Euler(0f, punto.transform.eulerAngles.y, 0f));
                if (cc != null) cc.enabled = true;
            }
        }
        PortalEscena.Bloquear(bloqueoPortal);
    }
}
