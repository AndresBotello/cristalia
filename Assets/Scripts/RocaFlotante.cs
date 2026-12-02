using UnityEngine;

public class RocaFlotante : MonoBehaviour
{
    public float amp = 0.4f, freq = 0.3f, giro = 6f;
    float baseY, fase, yaw; Vector3 tilt;

    void Start()
    {
        baseY = transform.position.y; fase = Random.Range(0f, 6.28f); yaw = Random.Range(0f, 360f);
        tilt = new Vector3(Random.Range(2f, 6f), 0, Random.Range(2f, 6f));
    }

    void Update()
    {
        float t = Time.time;
        yaw += giro * Time.deltaTime;
        var p = transform.position; p.y = baseY + Mathf.Sin(t * freq + fase) * amp; transform.position = p;
        transform.rotation = Quaternion.Euler(Mathf.Sin(t * 0.2f + fase) * tilt.x, yaw, Mathf.Cos(t * 0.17f + fase) * tilt.z);
    }
}
