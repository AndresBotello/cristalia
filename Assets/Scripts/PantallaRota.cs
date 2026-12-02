using UnityEngine;

// Parpadeo de una pantalla rota: emision inestable con cortes ocasionales.
[RequireComponent(typeof(Renderer))]
public class PantallaRota : MonoBehaviour
{
    public Color colorEmision = new Color(0.24f, 0.86f, 0.9f);
    public float emisionMax = 0.6f;
    Renderer rend;
    MaterialPropertyBlock bloque;
    float semilla, corte;

    void Awake()
    {
        rend = GetComponent<Renderer>();
        bloque = new MaterialPropertyBlock();
        semilla = Random.value * 50f;
    }

    void Update()
    {
        corte -= Time.deltaTime;
        if (corte <= 0f && Random.value < Time.deltaTime * 0.8f) corte = Random.Range(0.05f, 0.25f);
        float n = Mathf.PerlinNoise(Time.time * 9f, semilla);
        float k = corte > 0f ? 0f : Mathf.Lerp(0.15f, 1f, n);
        rend.GetPropertyBlock(bloque);
        bloque.SetColor("_EmissionColor", colorEmision * (emisionMax * k));
        rend.SetPropertyBlock(bloque);
    }
}
