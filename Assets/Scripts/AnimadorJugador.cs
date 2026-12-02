using UnityEngine;

// Alimenta el Animator del modelo con los parametros Speed (m/s: 0 quieto, 2.5 caminar, 5 correr), Grounded y Jump.
public class AnimadorJugador : MonoBehaviour
{
    public Animator animator;
    public JugadorControl control;

    static readonly int pSpeed = Animator.StringToHash("Speed");
    static readonly int pGrounded = Animator.StringToHash("Grounded");
    static readonly int pJump = Animator.StringToHash("Jump");
    bool tieneSpeed, tieneGrounded, tieneJump;

    void Awake()
    {
        if (control == null) control = GetComponentInParent<JugadorControl>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (animator == null) return;
        foreach (var p in animator.parameters)
        {
            if (p.nameHash == pSpeed) tieneSpeed = true;
            else if (p.nameHash == pGrounded) tieneGrounded = true;
            else if (p.nameHash == pJump) tieneJump = true;
        }
    }

    void OnEnable() { if (control != null) control.AlSaltar += Saltar; }
    void OnDisable() { if (control != null) control.AlSaltar -= Saltar; }

    void Saltar() { if (animator != null && tieneJump) animator.SetTrigger(pJump); }

    void Update()
    {
        if (animator == null || control == null) return;
        float v = control.VelocidadPlana;
        float s = v <= 0.05f ? 0f : v; // m/s: el Blend Tree usa umbrales 0 / 2.5 / 5
        if (tieneSpeed) animator.SetFloat(pSpeed, s, 0.1f, Time.deltaTime);
        if (tieneGrounded) animator.SetBool(pGrounded, control.EnSuelo);
    }
}
