using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Vida))]
public class Acechador : MonoBehaviour
{
    public static bool detenerReaparicion;
    public bool invocado;   // invocado por el Guardian: no reaparece
    public Transform visual;
    public Transform cabeza;
    public Transform[] patas;

    public float velocidadCaminar = 1.6f;
    public float velocidadCorrer = 5f;
    public float rangoDeteccion = 25f;
    public float distanciaDia = 20f;
    public float distanciaAtaque = 2f;
    public float cadenciaAtaque = 1.2f;
    public float danio = 10f;
    public float tiempoSinVer = 5f;
    public float tiempoReaparicion = 20f;
    public float distanciaMinReaparicion = 30f;
    public float radioCuerpo = 0.35f;

    enum Estado { Deambular, Esperar, Perseguir, Muerto }
    Estado estado = Estado.Esperar;
    public bool Persiguiendo { get { return estado == Estado.Perseguir; } }

    Vida vida;
    Transform jugador;
    Vida vidaJugador;
    CicloDiaNoche ciclo;
    Terrain terreno;
    Collider col;
    Vector3 destino, ultimaPos;
    float espera = 1f, sinVer, sigAtaque, fase, velActual, bloqueado, preferencia = 1f, ataqueAnim;
    Quaternion[] patasBase;
    RaycastHit[] hits = new RaycastHit[10];
    static readonly float[] angulos = { 0, 30, -30, 60, -60, 90, -90, 135, -135, 180 };

    void Awake()
    {
        vida = GetComponent<Vida>();
        vida.destruirAlMorir = false;
        col = GetComponent<Collider>();
    }

    void OnEnable() { vida.AlMorir += AlMorir; }
    void OnDisable() { vida.AlMorir -= AlMorir; }

    void Start()
    {
        terreno = Terrain.activeTerrain;
        ciclo = FindObjectOfType<CicloDiaNoche>();
        patasBase = new Quaternion[patas.Length];
        for (int i = 0; i < patas.Length; i++) patasBase[i] = patas[i].localRotation;
        var rb = GetComponent<Rigidbody>();
        if (rb != null) { rb.isKinematic = true; rb.useGravity = false; }
        BuscarJugador();
        espera = Random.Range(0.5f, 3f);
    }

    void BuscarJugador()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) { jugador = p.transform; vidaJugador = p.GetComponent<Vida>(); }
    }

    float AlturaSuelo(Vector3 p)
    {
        if (terreno == null) return 0f;
        return terreno.SampleHeight(p) + terreno.transform.position.y;
    }

    bool EsNoche()
    {
        if (ciclo == null) ciclo = FindObjectOfType<CicloDiaNoche>();
        float t = Mathf.Repeat(0.25f + EstadoMundo.Hora, 1f);
        if (ciclo != null && ciclo.factorNoche != null && ciclo.factorNoche.length > 0)
            return ciclo.factorNoche.Evaluate(t) > 0.5f;
        return EstadoMundo.Hora > 0.3f && EstadoMundo.Hora < 0.7f;
    }

    bool LineaDeVision(Vector3 aPos)
    {
        Vector3 o = transform.position + Vector3.up * 0.8f;
        Vector3 d = aPos + Vector3.up * 1.0f - o;
        float dist = d.magnitude;
        if (Physics.Raycast(o, d / dist, out RaycastHit h, dist, ~0, QueryTriggerInteraction.Ignore))
        {
            if (h.collider.transform.IsChildOf(transform)) return true;
            if (jugador != null && h.collider.transform.IsChildOf(jugador)) return true;
            return false;
        }
        return true;
    }

    void Update()
    {
        if (estado == Estado.Muerto) return;
        float dt = Time.deltaTime;
        if (jugador == null) BuscarJugador();

        bool jugadorVivo = jugador != null && (vidaJugador == null || !vidaJugador.Muerto);
        float dist = 9999f; Vector3 aj = Vector3.zero;
        if (jugador != null) { aj = jugador.position - transform.position; aj.y = 0; dist = aj.magnitude; }

        bool hostil = EstadoJuego.misionAceptada && jugadorVivo && (EsNoche() || dist < distanciaDia);   // sin aceptar la misión no atacan
        bool ve = jugadorVivo && dist <= rangoDeteccion && LineaDeVision(jugador.position);
        velActual = 0f;

        if (estado != Estado.Perseguir && hostil && ve)
        {
            estado = Estado.Perseguir; sinVer = 0f; ultimaPos = jugador.position;
        }

        switch (estado)
        {
            case Estado.Deambular:
                {
                    Vector3 d = destino - transform.position; d.y = 0;
                    if (d.magnitude < 0.8f) { estado = Estado.Esperar; espera = Random.Range(2f, 4f); }
                    else Mover(d, velocidadCaminar, dt);
                    break;
                }
            case Estado.Esperar:
                espera -= dt;
                if (espera <= 0f) { ElegirDestino(); estado = Estado.Deambular; }
                break;
            case Estado.Perseguir:
                {
                    if (hostil && ve) { sinVer = 0f; ultimaPos = jugador.position; }
                    else sinVer += dt;
                    if (sinVer >= tiempoSinVer || !jugadorVivo) { estado = Estado.Esperar; espera = 1f; break; }
                    Vector3 hacia = ultimaPos - transform.position; hacia.y = 0;
                    if (ve && dist < distanciaAtaque)
                    {
                        Mirar(aj, dt);
                        if (Time.time >= sigAtaque && vidaJugador != null)
                        {
                            sigAtaque = Time.time + cadenciaAtaque;
                            ataqueAnim = 1f;
                            vidaJugador.RecibirDanio(danio);
                        }
                    }
                    else if (hacia.magnitude > 0.6f) Mover(hacia, velocidadCorrer, dt);
                    break;
                }
        }

        var pos = transform.position; pos.y = AlturaSuelo(pos); transform.position = pos;
        Animar(dt);
    }

    void ElegirDestino()
    {
        for (int i = 0; i < 15; i++)
        {
            float a = Random.Range(0f, 6.283f); float r = Random.Range(8f, 15f);
            Vector3 p = transform.position + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * r;
            if (PuntoValido(p, 0.8f)) { destino = p; return; }
        }
        destino = transform.position;
    }

    bool PuntoValido(Vector3 p, float radio)
    {
        if (Mathf.Abs(p.x) > 95f || Mathf.Abs(p.z) > 95f) return false;
        float h = AlturaSuelo(p);
        if (h < 2.7f) return false;
        if (Charco.Cerca(p, 1.5f)) return false;
        if (terreno != null)
        {
            var td = terreno.terrainData; var tp = terreno.transform.position;
            if (td.GetSteepness((p.x - tp.x) / td.size.x, (p.z - tp.z) / td.size.z) > 30f) return false;
        }
        foreach (var c in Physics.OverlapSphere(new Vector3(p.x, h + 1.0f, p.z), radio, ~0, QueryTriggerInteraction.Ignore))
        {
            if (c is TerrainCollider) continue;
            if (c.transform.IsChildOf(transform)) continue;
            return false;
        }
        return true;
    }

    bool EsLibre(Vector3 dir, float alcance)
    {
        Vector3 fin = transform.position + dir * alcance;
        if (Mathf.Abs(fin.x) > 96f || Mathf.Abs(fin.z) > 96f) return false;
        if (AlturaSuelo(fin) < 2.5f) return false;
        if (Charco.Cerca(fin, radioCuerpo + 0.5f)) return false;
        Vector3 origen = transform.position + Vector3.up * 0.7f;
        int n = Physics.SphereCastNonAlloc(origen, radioCuerpo, dir, hits, alcance, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var h = hits[i];
            if (h.collider.transform.IsChildOf(transform)) continue;
            if (jugador != null && h.collider.transform.IsChildOf(jugador)) continue;
            if (h.distance <= 0.001f) continue;
            if (h.normal.y > 0.65f) continue;
            return false;
        }
        return true;
    }

    void Mover(Vector3 dir, float vel, float dt)
    {
        dir.y = 0;
        if (dir.sqrMagnitude < 0.0001f) return;
        dir.Normalize();
        float alcance = 1.0f + vel * dt;
        Vector3 elegido = Vector3.zero; bool ok = false;
        for (int i = 0; i < angulos.Length; i++)
        {
            Vector3 d = Quaternion.Euler(0, angulos[i] * preferencia, 0) * dir;
            if (EsLibre(d, alcance)) { elegido = d; ok = true; break; }
        }
        if (!ok)
        {
            bloqueado += dt;
            if (bloqueado > 1f) { bloqueado = 0f; preferencia = -preferencia; if (estado == Estado.Deambular) ElegirDestino(); }
            return;
        }
        bloqueado = 0f;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(elegido, Vector3.up), 400f * dt);
        float alin = Mathf.Clamp01(Vector3.Dot(transform.forward, elegido) * 1.5f);
        transform.position += elegido * (vel * alin * dt);
        velActual = vel * alin;
    }

    void Mirar(Vector3 dir, float dt)
    {
        dir.y = 0;
        if (dir.sqrMagnitude < 0.0001f) return;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir.normalized, Vector3.up), 400f * dt);
    }

    void Animar(float dt)
    {
        float amp = Mathf.Clamp01(velActual / 2f) * 35f;
        fase += velActual * dt * 4.5f;
        for (int i = 0; i < patas.Length && i < 4; i++)
        {
            float s = (i == 0 || i == 3) ? 1f : -1f;
            patas[i].localRotation = patasBase[i] * Quaternion.Euler(Mathf.Sin(fase) * amp * s, 0, 0);
        }
        ataqueAnim = Mathf.MoveTowards(ataqueAnim, 0f, dt * 4f);
        if (visual != null)
        {
            float rebote = velActual > 0.1f ? Mathf.Abs(Mathf.Sin(fase)) * 0.04f : 0f;
            visual.localPosition = new Vector3(0, rebote, ataqueAnim * 0.35f);
        }
        if (cabeza != null) cabeza.localRotation = Quaternion.Euler(ataqueAnim * 35f, 0, 0);
    }

    void AlMorir(Vida v)
    {
        StartCoroutine(MorirYReaparecer());
    }

    IEnumerator MorirYReaparecer()
    {
        estado = Estado.Muerto;
        if (col != null) col.enabled = false;
        float t = 0f;
        while (t < 0.6f)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / 0.6f);
            if (visual != null) visual.localScale = new Vector3(Mathf.Lerp(1f, 1.4f, k), Mathf.Lerp(1f, 0.08f, k), Mathf.Lerp(1f, 1.4f, k));
            yield return null;
        }
        if (visual != null) visual.gameObject.SetActive(false);
        if (invocado) { Destroy(gameObject); yield break; }
        if (detenerReaparicion) yield break;

        yield return new WaitForSeconds(tiempoReaparicion);
        if (detenerReaparicion) yield break;

        Vector3 p;
        if (BuscarPunto(jugador != null ? jugador.position : Vector3.zero, distanciaMinReaparicion, out p, this))
            transform.position = p;
        vida.Revivir();
        if (visual != null) { visual.localScale = Vector3.one; visual.localPosition = Vector3.zero; visual.gameObject.SetActive(true); }
        if (col != null) col.enabled = true;
        sinVer = 0f; espera = 2f; estado = Estado.Esperar;
    }

    // Busca un punto libre sobre el Terrain, lejos del Jugador.
    public static bool BuscarPunto(Vector3 evitar, float minDist, out Vector3 punto, Acechador quien = null)
    {
        var terr = Terrain.activeTerrain;
        punto = Vector3.zero;
        if (terr == null) return false;
        var td = terr.terrainData; var tp = terr.transform.position;
        for (int i = 0; i < 200; i++)
        {
            float x = Random.Range(-85f, 85f), z = Random.Range(-85f, 85f);
            float h = terr.SampleHeight(new Vector3(x, 0, z)) + tp.y;
            if (h < 2.8f) continue;
            if (Charco.Cerca(new Vector3(x, 0, z), 2f)) continue;
            if (td.GetSteepness((x - tp.x) / td.size.x, (z - tp.z) / td.size.z) > 25f) continue;
            var p = new Vector3(x, h, z);
            if (Vector2.Distance(new Vector2(x, z), new Vector2(evitar.x, evitar.z)) < minDist) continue;
            bool libre = true;
            foreach (var c in Physics.OverlapSphere(p + Vector3.up * 1.0f, 1.2f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (c is TerrainCollider) continue;
                if (quien != null && c.transform.IsChildOf(quien.transform)) continue;
                libre = false; break;
            }
            if (!libre) continue;
            punto = p; return true;
        }
        return false;
    }
}
