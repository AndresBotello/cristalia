using UnityEngine;

// Medusa venenosa flotante sobre el agua: al tocarla el Jugador queda envenenado (4 s, 4 de daño por segundo).
public class MedusaVenenosa : CriaturaLago
{
    public Transform domo;
    public Transform[] tentaculos;
    public float altura = 1.25f;
    public float velOrbita = 0.05f;
    public float velPersecucion = 1.2f;
    public float tiempoVeneno = 4f, danioVeneno = 4f;
    public float radioContacto = 1.3f;
    public float cooldownContacto = 1.5f;
    public float radioMaximo = 31f;

    Vector3 centroLago, pos;
    float ang, rad, fase, sigContacto;

    protected override void Awake() { base.Awake(); fase = Random.Range(0f, 6.28f); }

    void Start() { Iniciar(); }

    void Iniciar()
    {
        centroLago = ZonaLago.Instancia != null ? ZonaLago.Instancia.transform.position : Vector3.zero;
        Vector3 d = transform.position - centroLago; d.y = 0;
        rad = Mathf.Clamp(d.magnitude, 5f, radioMaximo - 4f); ang = Mathf.Atan2(d.z, d.x);
        pos = transform.position;
        if (Random.value < 0.5f) velOrbita = -velOrbita;
    }

    protected override void AlReaparecer()
    {
        if (ZonaLago.Instancia == null) return;
        Vector3 p; if (ZonaLago.AguaAleatoria(centroLago, 24f, 0.8f, out p)) { pos = p; transform.position = p; Vector3 d = p - centroLago; ang = Mathf.Atan2(d.z, d.x); rad = Mathf.Clamp(d.magnitude, 5f, radioMaximo - 4f); }
    }

    void Update()
    {
        if (muriendo) return;
        BuscarJugador();
        float dt = Time.deltaTime, t = Time.time;
        float nivel = ZonaLago.Nivel;

        Vector3 obj;
        if (Reacciona && Vector3.Distance(new Vector3(jug.position.x, 0, jug.position.z), new Vector3(pos.x, 0, pos.z)) < 14f)
        {
            obj = new Vector3(jug.position.x, 0, jug.position.z);
            Vector3 dc = obj - centroLago; dc.y = 0; if (dc.magnitude > radioMaximo) obj = centroLago + dc.normalized * radioMaximo;
            Vector3 d = obj - new Vector3(pos.x, 0, pos.z);
            Vector3 np = pos + d.normalized * Mathf.Min(d.magnitude, velPersecucion * dt); np.y = pos.y;
            pos = np;
            Vector3 q = pos - centroLago; q.y = 0; ang = Mathf.Atan2(q.z, q.x); rad = Mathf.Clamp(q.magnitude, 3f, radioMaximo);
        }
        else
        {
            ang += velOrbita * dt;
            float r = rad + Mathf.Sin(t * 0.2f + fase) * 2.5f;
            Vector3 o = centroLago + new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * r;
            pos = Vector3.Lerp(pos, o, 1f - Mathf.Exp(-1.5f * dt));
        }
        pos.y = nivel + altura + Mathf.Sin(t * 1.1f + fase) * 0.2f;
        transform.position = pos;
        transform.rotation = Quaternion.Euler(0, t * 12f + fase * 20f, 0);

        // pulso del domo y movimiento de los tentáculos
        if (domo != null)
        {
            float p = 1f + 0.12f * Mathf.Sin(t * 2.4f + fase);
            domo.localScale = new Vector3(1f / Mathf.Sqrt(p), p, 1f / Mathf.Sqrt(p));
        }
        for (int i = 0; i < tentaculos.Length; i++)
            tentaculos[i].localRotation = Quaternion.Euler(Mathf.Sin(t * 2f + i) * 8f, 0, Mathf.Cos(t * 1.7f + i * 1.3f) * 8f);

        // contacto
        if (jug != null && vj != null && !vj.Muerto && Time.time >= sigContacto)
        {
            Vector3 c = jug.position + Vector3.up * 0.9f;
            if (Vector3.Distance(c, pos + Vector3.down * 0.3f) < radioContacto + 0.4f)
            {
                sigContacto = Time.time + cooldownContacto;
                Envenenado.Aplicar(jug, tiempoVeneno, danioVeneno);
            }
        }
    }
}
