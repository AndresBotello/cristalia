using UnityEngine;

public class Medusa : MonoBehaviour
{
    public float amplitud = 0.5f;
    public float velocidad = 1f;
    public float radioDeriva = 2f;
    public float velocidadDeriva = 0.15f;
    public float fase;
    Vector3 origen;
    float huida; Vector3 dirHuida;

    public Vector3 Origen { get { return origen; } set { origen = value; } }

    // al recibir daño se aleja flotando más rápido durante 'seg'
    public void Huir(Vector3 dir, float seg) { dirHuida = dir; huida = seg; }

    void Start()
    {
        origen = transform.position;
        if (velocidad <= 0f) velocidad = Random.Range(0.6f, 1.6f);
    }

    void Update()
    {
        if (huida > 0f)
        {
            huida -= Time.deltaTime;
            origen += dirHuida * 3f * Time.deltaTime;
            origen.x = Mathf.Clamp(origen.x, -90f, 90f); origen.z = Mathf.Clamp(origen.z, -90f, 90f);
        }
        float t = Time.time;
        float a = fase + t * velocidadDeriva;
        float y = Mathf.Sin(t * velocidad + fase) * amplitud;
        transform.position = origen + new Vector3(Mathf.Cos(a) * radioDeriva, y, Mathf.Sin(a) * radioDeriva);
        transform.rotation = Quaternion.Euler(0f, a * Mathf.Rad2Deg * 0.5f, 0f);
    }
}
