using UnityEngine;

public class MedusaFlotante : MonoBehaviour
{
    public Transform domo;
    public Transform[] tentaculos;
    public float radio = 4f, velAng = 0.2f, altura = 5f, amp = 0.5f, freq = 0.8f;

    Vector3 centro; float ang, fase;
    float huida; Vector3 dirHuida;

    public Vector3 Centro { get { return centro; } set { centro = new Vector3(value.x, centro.y, value.z); } }

    // al recibir daño se aleja flotando más rápido durante 'seg'
    public void Huir(Vector3 dir, float seg) { dirHuida = dir; huida = seg; }

    void Start()
    {
        centro = transform.position; ang = Random.Range(0f, 6.28f); fase = Random.Range(0f, 6.28f);
    }

    void Update()
    {
        float t = Time.time;
        float dt = Time.deltaTime;
        float mult = 1f;
        if (huida > 0f)
        {
            huida -= dt; mult = 2.5f;
            centro += dirHuida * 3f * dt;
            centro.x = Mathf.Clamp(centro.x, -85f, 85f); centro.z = Mathf.Clamp(centro.z, -85f, 85f);
        }
        ang += velAng * mult * dt;
        Vector3 p = new Vector3(centro.x + Mathf.Cos(ang) * radio, altura + Mathf.Sin(t * freq + fase) * amp, centro.z + Mathf.Sin(ang) * radio);
        Vector3 tg = new Vector3(-Mathf.Sin(ang), 0, Mathf.Cos(ang)) * Mathf.Sign(velAng);
        transform.position = p;
        if (tg.sqrMagnitude > 0.001f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(tg), dt * 1.5f);
        float s = Mathf.Sin(t * freq * 1.6f + fase);
        domo.localScale = new Vector3(1f + 0.07f * s, 1f - 0.1f * s, 1f + 0.07f * s);
        for (int i = 0; i < tentaculos.Length; i++)
            tentaculos[i].localRotation = Quaternion.Euler(Mathf.Sin(t * 1.3f + i * 1.7f + fase) * 10f, 0, Mathf.Cos(t * 1.1f + i * 2.3f) * 10f);
    }
}
