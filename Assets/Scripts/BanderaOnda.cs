using UnityEngine;

public class BanderaOnda : MonoBehaviour
{
    public float amplitud = 10f;
    public float velocidad = 1.6f;
    Quaternion baseRot;
    float desfase;

    void Start()
    {
        baseRot = transform.localRotation;
        desfase = Random.value * 6.28f;
    }

    void Update()
    {
        float t = Time.time * velocidad + desfase;
        transform.localRotation = baseRot * Quaternion.Euler(Mathf.Sin(t * 1.7f) * 3f, Mathf.Sin(t) * amplitud, 0);
    }
}
