using UnityEngine;
using UnityEngine.SceneManagement;

// Persiste entre escenas y suma el tiempo jugado (no cuenta en el menú ni en pausa).
public class MedidorJuego : MonoBehaviour
{
    void Update()
    {
        if (SceneManager.GetActiveScene().name == "MenuPrincipal") return;
        EstadoJuego.tiempoJugado += Time.deltaTime;
    }
}
