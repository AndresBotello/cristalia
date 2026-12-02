using UnityEngine;

[RequireComponent(typeof(Light))]
public class LuzParpadeo : MonoBehaviour
{
    public float intensidadMin = 0.6f;
    public float intensidadMax = 1.2f;
    public float velocidad = 1.8f;
    Light luz;
    float semilla;

    void Awake()
    {
        luz = GetComponent<Light>();
        semilla = Random.value * 100f;
    }

    void Update()
    {
        float n = Mathf.PerlinNoise(Time.time * velocidad, semilla);
        luz.intensity = Mathf.Lerp(intensidadMin, intensidadMax, n);
    }
}
