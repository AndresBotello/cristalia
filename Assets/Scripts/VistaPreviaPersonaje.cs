using UnityEngine;

// Vista previa 3D de un personaje en el menu: el modelo (con el mismo Animator Controller del juego, en Idle) se ve a traves de una
// camara propia que dibuja en una RenderTexture. El escenario esta en la capa "VistaPrevia", lejos del resto, y la camara del menu
// no dibuja esa capa; las camaras de las vistas solo dibujan esa capa, asi que no afecta a las escenas del juego.
public class VistaPreviaPersonaje : MonoBehaviour
{
    public Transform pivote;          // se gira sobre Y
    public Animator animator;
    public Camera camara;
    public float velocidadGiro = 28f; // grados por segundo mientras esta resaltado
    public float velocidadRetorno = 140f;

    [System.NonSerialized] public bool girar;
    float angulo;

    void Awake()
    {
        if (animator != null)
        {
            animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            animator.SetBool("Grounded", true);
            animator.SetFloat("Speed", 0f);
        }
    }

    public void Activar(bool activo)
    {
        if (camara != null) camara.enabled = activo;
    }

    void Update()
    {
        if (pivote == null) return;
        float dt = Time.unscaledDeltaTime;
        if (girar) angulo = Mathf.Repeat(angulo + velocidadGiro * dt, 360f);
        else if (angulo != 0f) angulo = Mathf.MoveTowardsAngle(angulo, 360f * Mathf.Round(angulo / 360f), velocidadRetorno * dt);
        pivote.localRotation = Quaternion.Euler(0f, angulo, 0f);
    }
}
