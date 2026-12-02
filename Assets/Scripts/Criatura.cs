using UnityEngine;

public class Criatura : MonoBehaviour
{
    public float velocidad = 2f;
    public float velocidadHuida = 6f;
    public float distanciaHuida = 8f;
    public float alturaCuerpo = 0.45f;
    public Transform[] patas;
    public Transform jugador;
    Terrain terreno;
    Vector3 destino;
    float espera;
    bool caminando;
    float faseAnim;
    public float huirHasta;          // tras recibir daño huye aunque el Jugador esté lejos
    float bloqueadoHasta;
    public bool Acorralado { get { return Time.time < bloqueadoHasta; } }
    static readonly RaycastHit[] golpes = new RaycastHit[8];

    // busca una dirección de huida sin obstáculos; vector cero = sin salida
    Vector3 DirLibre(Vector3 dir, Vector3 pos)
    {
        if (dir.sqrMagnitude < 0.0001f) return dir;
        float[] ang = { 0, 45, -45, 90, -90, 135, -135 };
        for (int i = 0; i < ang.Length; i++)
        {
            Vector3 d = Quaternion.Euler(0, ang[i], 0) * dir;
            if (!Obstaculo(pos, d)) return d;
        }
        return Vector3.zero;
    }

    bool Obstaculo(Vector3 pos, Vector3 d)
    {
        int n = Physics.SphereCastNonAlloc(pos + Vector3.up * 0.5f, 0.3f, d, golpes, 1.2f, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var c = golpes[i].collider;
            if (c is TerrainCollider || c.transform.IsChildOf(transform)) continue;
            if (jugador != null && c.transform.IsChildOf(jugador)) continue;
            if (golpes[i].distance <= 0.001f || golpes[i].normal.y > 0.65f) continue;
            return true;
        }
        return false;
    }

    void Start()
    {
        terreno = Terrain.activeTerrain;
        if (jugador == null) { var j = GameObject.Find("Jugador"); if (j != null) jugador = j.transform; }
        espera = Random.Range(0f, 2f);
    }

    void Update()
    {
        Vector3 pos = transform.position;
        Vector3 dir = Vector3.zero;
        float vel = velocidad;
        bool huyendo = false;

        if (jugador != null)
        {
            Vector3 d = pos - jugador.position; d.y = 0;
            if (d.magnitude < distanciaHuida || Time.time < huirHasta)
            {
                huyendo = true; vel = velocidadHuida;
                dir = d.sqrMagnitude > 0.0001f ? d.normalized : transform.forward;
                caminando = false; espera = 0f;
            }
        }
        if (!huyendo)
        {
            if (caminando)
            {
                Vector3 d = destino - pos; d.y = 0;
                if (d.magnitude < 0.5f) { caminando = false; espera = Random.Range(2f, 4f); }
                else dir = d.normalized;
            }
            else
            {
                espera -= Time.deltaTime;
                if (espera <= 0f) { ElegirDestino(); caminando = true; }
            }
        }

        if (huyendo)
        {
            Vector3 libre = DirLibre(dir, pos);
            if (libre.sqrMagnitude < 0.0001f) bloqueadoHasta = Time.time + 0.4f;
            dir = libre;
        }
        bool mueve = dir.sqrMagnitude > 0.001f;
        if (mueve)
        {
            Vector3 np = pos + dir * vel * Time.deltaTime;
            Vector3 sinLimite = np;
            if (terreno != null)
            {
                Vector3 tp = terreno.transform.position; Vector3 ts = terreno.terrainData.size;
                np.x = Mathf.Clamp(np.x, tp.x + 3f, tp.x + ts.x - 3f);
                np.z = Mathf.Clamp(np.z, tp.z + 3f, tp.z + ts.z - 3f);
            }
            if (huyendo && (np - sinLimite).sqrMagnitude > 0.0004f) bloqueadoHasta = Time.time + 0.4f;
            pos = np;
            Quaternion r = Quaternion.LookRotation(dir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, r, Time.deltaTime * (huyendo ? 12f : 6f));
        }
        if (terreno != null) pos.y = terreno.SampleHeight(pos) + terreno.transform.position.y + alturaCuerpo;
        transform.position = pos;

        if (mueve) faseAnim += Time.deltaTime * vel * 4f;
        float amp = mueve ? 30f : 0f;
        if (patas != null)
            for (int i = 0; i < patas.Length; i++)
            {
                float s = Mathf.Sin(faseAnim + ((i % 2 == 0) ? 0f : Mathf.PI)) * amp;
                patas[i].localRotation = Quaternion.Euler(s, 0f, 0f);
            }
    }

    void ElegirDestino()
    {
        for (int i = 0; i < 10; i++)
        {
            float ang = Random.Range(0f, 6.2832f);
            float dist = Random.Range(10f, 20f);
            Vector3 p = transform.position + new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * dist;
            if (terreno != null)
            {
                Vector3 tp = terreno.transform.position; Vector3 ts = terreno.terrainData.size;
                if (p.x < tp.x + 6f || p.x > tp.x + ts.x - 6f || p.z < tp.z + 6f || p.z > tp.z + ts.z - 6f) continue;
            }
            destino = p; return;
        }
        destino = transform.position;
    }
}
