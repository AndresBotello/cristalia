using UnityEngine;

// Cristal decorativo del menú: gira y flota suavemente.
public class CristalFlotante : MonoBehaviour
{
    public float velocidadGiro = 25f;
    public float amplitud = 0.25f;
    public float frecuencia = 0.6f;
    Vector3 inicio; float fase;

    void Start() { inicio = transform.position; fase = Random.value * 6.28f; }

    void Update()
    {
        transform.Rotate(0f, velocidadGiro * Time.deltaTime, 0f, Space.World);
        transform.position = inicio + Vector3.up * Mathf.Sin(Time.time * frecuencia * 6.28f + fase) * amplitud;
    }
}
