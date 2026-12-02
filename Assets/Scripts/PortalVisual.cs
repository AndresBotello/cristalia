using UnityEngine;

public class PortalVisual : MonoBehaviour
{
    public Transform disco;
    public float velocidadDisco = 15f;
    public Transform anilloA;
    public float velocidadA = 20f;
    public Transform anilloB;
    public float velocidadB = -35f;
    public Light luz;
    public float intensidadMin = 2f;
    public float intensidadMax = 4f;
    public float velocidadPulso = 2f;

    void Update()
    {
        float dt = Time.deltaTime;
        if (disco != null) disco.Rotate(0f, velocidadDisco * dt, 0f, Space.Self);
        if (anilloA != null) anilloA.Rotate(0f, 0f, velocidadA * dt, Space.Self);
        if (anilloB != null) anilloB.Rotate(0f, 0f, velocidadB * dt, Space.Self);
        if (luz != null) luz.intensity = Mathf.Lerp(intensidadMin, intensidadMax, 0.5f + 0.5f * Mathf.Sin(Time.time * velocidadPulso));
    }
}
