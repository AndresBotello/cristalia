using UnityEngine;

// Trampolín: lanza al Jugador (tag "Player") hacia arriba al pisar el sombrero.
public class HongoRebote : MonoBehaviour
{
    public Transform sombrero;
    public ParticleSystem efecto;
    public float impulso = 14f;
    float t = 1f, ultimo = -9f; Vector3 esc;

    void Start() { esc = sombrero.localScale; }

    void OnTriggerEnter(Collider o) { Probar(o); }
    void OnTriggerStay(Collider o) { Probar(o); }

    void Probar(Collider o)
    {
        if (!o.CompareTag("Player") || Time.time - ultimo < 0.5f) return;
        var c = o.GetComponent<JugadorControl>(); if (c == null) return;
        ultimo = Time.time; c.Lanzar(impulso); t = 0f;
        if (efecto != null) efecto.Play();
    }

    void Update()
    {
        if (t < 1f)
        {
            t = Mathf.Min(1f, t + Time.deltaTime / 0.6f);
            float s = Mathf.Sin(t * Mathf.PI * 3f) * (1f - t) * 0.25f;
            sombrero.localScale = new Vector3(esc.x * (1f + s), esc.y * (1f - s * 1.6f), esc.z * (1f + s));
        }
    }
}
