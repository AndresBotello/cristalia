using UnityEngine;

public class ChispasPeriodicas : MonoBehaviour
{
    public ParticleSystem chispas;
    public float tiempoMin = 2f;
    public float tiempoMax = 4f;
    public int cantidadMin = 10;
    public int cantidadMax = 18;
    public Light luz;
    public float luzMax = 1f;
    public float duracionLuz = 0.35f;
    float siguiente;
    float tLuz;

    void Start()
    {
        siguiente = Time.time + Random.Range(tiempoMin, tiempoMax);
        if (luz != null) { luz.intensity = 0f; luz.enabled = false; }
    }

    void Update()
    {
        if (luz != null && tLuz > 0f)
        {
            tLuz -= Time.deltaTime;
            float k = Mathf.Clamp01(tLuz / duracionLuz);
            luz.intensity = luzMax * k * (0.7f + 0.3f * Mathf.PerlinNoise(Time.time * 30f, 0f));
            if (tLuz <= 0f) { luz.intensity = 0f; luz.enabled = false; }
        }

        if (chispas == null || Time.time < siguiente) return;
        chispas.Emit(Random.Range(cantidadMin, cantidadMax + 1));
        siguiente = Time.time + Random.Range(tiempoMin, tiempoMax);
        if (luz != null) { luz.enabled = true; tLuz = duracionLuz; }
    }
}
