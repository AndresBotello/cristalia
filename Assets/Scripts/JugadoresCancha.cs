using UnityEngine;

// Partido de microfutbol decorativo en la cancha del campus: los jugadores corren tras el balon y el balon rebota.
public class JugadoresCancha : MonoBehaviour
{
    public Transform[] jugadores;
    public Transform balon;
    public Vector2 mitad = new Vector2(10.5f, 6f);   // media longitud y media anchura de la cancha (x, z)
    public float velocidad = 3.2f;

    Vector3[] objetivo; float[] fase; Vector3 centro, destinoBalon, velBalon; float tCambio;

    void Start()
    {
        centro = transform.position;
        objetivo = new Vector3[jugadores.Length]; fase = new float[jugadores.Length];
        for (int i = 0; i < jugadores.Length; i++) { fase[i] = Random.value * 6f; objetivo[i] = Elegir(); }
        destinoBalon = balon != null ? balon.position : centro;
    }

    Vector3 Elegir() { return centro + new Vector3(Random.Range(-mitad.x, mitad.x), 0f, Random.Range(-mitad.y, mitad.y)); }

    void Update()
    {
        if (balon != null)
        {
            tCambio -= Time.deltaTime;
            if (tCambio <= 0f) { tCambio = Random.Range(1.2f, 2.6f); destinoBalon = Elegir(); }
            Vector3 p = balon.position; Vector3 plano = new Vector3(destinoBalon.x - p.x, 0f, destinoBalon.z - p.z);
            Vector3 mov = plano.normalized * Mathf.Min(plano.magnitude, 5.5f) * Time.deltaTime;
            float alto = 0.25f + Mathf.Abs(Mathf.Sin(Time.time * 6f)) * 0.55f * Mathf.Clamp01(plano.magnitude * 0.3f);
            balon.position = new Vector3(p.x + mov.x, centro.y + alto, p.z + mov.z);
        }
        for (int i = 0; i < jugadores.Length; i++)
        {
            var j = jugadores[i]; if (j == null) continue;
            Vector3 meta = (balon != null && i % 2 == 0) ? new Vector3(balon.position.x, j.position.y, balon.position.z) : objetivo[i];
            Vector3 d = meta - j.position; d.y = 0f;
            if (d.magnitude < 1.2f) { if (i % 2 != 0) objetivo[i] = Elegir(); }
            Vector3 paso = d.normalized * velocidad * (0.8f + 0.2f * Mathf.Sin(Time.time + fase[i])) * Time.deltaTime;
            Vector3 np = j.position + paso;
            np.x = Mathf.Clamp(np.x, centro.x - mitad.x, centro.x + mitad.x); np.z = Mathf.Clamp(np.z, centro.z - mitad.y, centro.z + mitad.y);
            np.y = centro.y + Mathf.Abs(Mathf.Sin(Time.time * 9f + fase[i])) * 0.08f;
            j.position = np;
            if (d.sqrMagnitude > 0.01f) j.rotation = Quaternion.Slerp(j.rotation, Quaternion.LookRotation(d.normalized) * Quaternion.Euler(8f, 0f, Mathf.Sin(Time.time * 9f + fase[i]) * 4f), Time.deltaTime * 8f);
        }
    }
}
