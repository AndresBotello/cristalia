using UnityEngine;

// Pulso suave de emision (maximo definido en emisionMax).
[RequireComponent(typeof(Renderer))]
public class BrilloSuave : MonoBehaviour
{
    public Color color = new Color(0.235f, 0.863f, 0.902f);
    public float emisionMin = 0.6f;
    public float emisionMax = 1.0f;
    public float velocidad = 1.5f;
    Renderer rend;
    MaterialPropertyBlock bloque;

    void Awake()
    {
        rend = GetComponent<Renderer>();
        bloque = new MaterialPropertyBlock();
    }

    void Update()
    {
        float k = 0.5f + 0.5f * Mathf.Sin(Time.time * velocidad);
        float e = Mathf.Lerp(emisionMin, emisionMax, k);
        rend.GetPropertyBlock(bloque);
        bloque.SetColor("_EmissionColor", color * e);
        rend.SetPropertyBlock(bloque);
    }
}
