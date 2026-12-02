using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class Animal : MonoBehaviour
{
    public static readonly List<Animal> todos = new List<Animal>();

    public bool esGato;
    public Transform visual, cola, cabeza;
    public Transform[] patas; // 0 DI, 1 DD, 2 TI, 3 TD
    public Mesh mallaCorazon;
    public Material matCorazon;
    public float velocidadCaminar = 1.8f;
    public float velocidadCorrer = 4.5f;
    public float limite = 96f;
    public float radioCuerpo = 0.25f;

    enum Estado { Deambular, Esperar, Seguir, Acercar, Sentado, Huir, Acariciado }
    Estado estado = Estado.Esperar;

    Transform jugador;
    Vector3 destino;
    float espera = 1f, tEstado, fase, colaFase, velActual, bloqueado, sentar, preferencia = 1f;
    float duracionCaricia;
    Quaternion colaBase;
    Quaternion[] patasBase;
    RaycastHit[] hits = new RaycastHit[10];
    static readonly float[] angulos = { 0, 30, -30, 60, -60, 90, -90, 135, -135, 180 };

    public bool EstaAcariciado { get { return estado == Estado.Acariciado; } }
    public float Velocidad { get { return velActual; } }
    public float Fase { get { return fase; } }
    public float Sentar { get { return sentar; } }

    void OnEnable() { if (!todos.Contains(this)) todos.Add(this); }
    void OnDisable() { todos.Remove(this); }

    void Start()
    {
        if (cola != null) colaBase = cola.localRotation;
        patasBase = new Quaternion[patas.Length];
        for (int i = 0; i < patas.Length; i++) patasBase[i] = patas[i].localRotation;
        var rb = GetComponent<Rigidbody>();
        if (rb != null) { rb.isKinematic = true; rb.useGravity = false; }
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) jugador = p.transform;
        espera = Random.Range(0.5f, 2f);
        var pos = transform.position; pos.y = 0f; transform.position = pos;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (jugador == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) jugador = p.transform;
        }

        Vector3 aj = Vector3.zero; float dist = 999f;
        if (jugador != null) { aj = jugador.position - transform.position; aj.y = 0; dist = aj.magnitude; }
        bool corre = Entrada.Correr;

        velActual = 0f;
        if (estado == Estado.Acariciado)
        {
            tEstado -= dt;
            Mirar(aj, dt);
            if (tEstado <= 0f) { estado = Estado.Esperar; espera = 1f; }
        }
        else
        {
            Decidir(dist, corre);
            switch (estado)
            {
                case Estado.Deambular:
                    {
                        Vector3 d = destino - transform.position; d.y = 0;
                        if (d.magnitude < 0.6f) { estado = Estado.Esperar; espera = Random.Range(2f, 5f); }
                        else Mover(d, velocidadCaminar, dt);
                        break;
                    }
                case Estado.Esperar:
                    espera -= dt;
                    if (espera <= 0f) { ElegirDestino(); estado = Estado.Deambular; }
                    break;
                case Estado.Seguir:
                    if (dist > 2.2f) Mover(aj, dist > 5f ? velocidadCorrer : velocidadCaminar * 1.4f, dt);
                    else Mirar(aj, dt);
                    break;
                case Estado.Acercar:
                    Mover(aj, 0.9f, dt);
                    break;
                case Estado.Sentado:
                    Mirar(aj, dt);
                    break;
                case Estado.Huir:
                    tEstado -= dt;
                    Mover(-aj, 5f, dt);
                    break;
            }
        }

        var pos = transform.position;
        pos.x = Mathf.Clamp(pos.x, -limite, limite); pos.z = Mathf.Clamp(pos.z, -limite, limite); pos.y = 0f;
        transform.position = pos;

        Animar(dt, dist);
    }

    void Decidir(float dist, bool corre)
    {
        if (!esGato)
        {
            if (estado == Estado.Seguir) { if (dist > 10f) { estado = Estado.Esperar; espera = 1f; } }
            else if (dist < 8f) estado = Estado.Seguir;
            return;
        }
        if (estado == Estado.Huir)
        {
            if (tEstado <= 0f) { estado = Estado.Esperar; espera = 2f; }
            return;
        }
        if (dist < 2f && corre) { estado = Estado.Huir; tEstado = 1.6f; return; }
        if (estado == Estado.Sentado)
        {
            if (dist > 9f) { estado = Estado.Esperar; espera = 1f; }
            else if (dist > 5f) estado = Estado.Acercar;
        }
        else if (estado == Estado.Acercar)
        {
            if (dist > 9f) { estado = Estado.Esperar; espera = 1f; }
            else if (dist <= 4f) estado = Estado.Sentado;
        }
        else if (dist < 8f) estado = dist <= 4f ? Estado.Sentado : Estado.Acercar;
    }

    void ElegirDestino()
    {
        for (int i = 0; i < 15; i++)
        {
            float a = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float r = Random.Range(8f, 15f);
            Vector3 p = transform.position + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * r;
            if (Mathf.Abs(p.x) > limite - 2f || Mathf.Abs(p.z) > limite - 2f) continue;
            if (Physics.CheckSphere(p + Vector3.up * 0.5f, 0.5f, ~0, QueryTriggerInteraction.Ignore)) continue;
            destino = p; return;
        }
        destino = -transform.position.normalized * 8f;
    }

    bool EsLibre(Vector3 dir, float alcance)
    {
        Vector3 fin = transform.position + dir * alcance;
        if (Mathf.Abs(fin.x) > limite || Mathf.Abs(fin.z) > limite) return false;
        Vector3 origen = transform.position + Vector3.up * 0.3f;
        int n = Physics.SphereCastNonAlloc(origen, radioCuerpo, dir, hits, alcance, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var h = hits[i];
            if (h.collider.transform.IsChildOf(transform)) continue;
            if (h.distance <= 0.001f) continue;
            if (h.normal.y > 0.6f) continue;
            return false;
        }
        return true;
    }

    void Mover(Vector3 dir, float vel, float dt)
    {
        dir.y = 0;
        if (dir.sqrMagnitude < 0.0001f) return;
        dir.Normalize();
        float alcance = 0.9f + vel * dt;
        Vector3 elegido = Vector3.zero; bool ok = false;
        for (int i = 0; i < angulos.Length; i++)
        {
            float ang = angulos[i] * preferencia;
            Vector3 d = Quaternion.Euler(0, ang, 0) * dir;
            if (EsLibre(d, alcance)) { elegido = d; ok = true; if (i > 0 && Random.value < 0.0f) preferencia = -preferencia; break; }
        }
        if (!ok)
        {
            bloqueado += dt;
            if (bloqueado > 1.0f)
            {
                bloqueado = 0f; preferencia = -preferencia;
                if (estado == Estado.Deambular) ElegirDestino();
            }
            return;
        }
        bloqueado = 0f;
        Quaternion objetivo = Quaternion.LookRotation(elegido, Vector3.up);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, objetivo, 420f * dt);
        float alin = Mathf.Clamp01(Vector3.Dot(transform.forward, elegido) * 1.5f);
        transform.position += elegido * (vel * alin * dt);
        velActual = vel * alin;
    }

    void Mirar(Vector3 dir, float dt)
    {
        dir.y = 0;
        if (dir.sqrMagnitude < 0.0001f) return;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir.normalized, Vector3.up), 300f * dt);
    }

    void Animar(float dt, float dist)
    {
        // patas
        bool sentado = estado == Estado.Sentado || (esGato && estado == Estado.Acariciado);
        sentar = Mathf.MoveTowards(sentar, sentado ? 1f : 0f, dt * 4f);
        float amp = Mathf.Clamp01(velActual / 1.5f) * 32f;
        fase += velActual * dt * (esGato ? 6f : 5f);
        for (int i = 0; i < patas.Length && i < 4; i++)
        {
            float signo = (i == 0 || i == 3) ? 1f : -1f;
            float sw = Mathf.Sin(fase) * amp * signo;
            float extra = i < 2 ? 25f * sentar : -80f * sentar;
            patas[i].localRotation = patasBase[i] * Quaternion.Euler(sw + extra, 0, 0);
        }

        // cuerpo
        float salto = 0f;
        if (!esGato && estado == Estado.Acariciado)
        {
            float t = Mathf.Clamp01(1f - tEstado / duracionCaricia);
            salto = Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2f)) * 0.45f;
        }
        float vib = (esGato && estado == Estado.Acariciado) ? Mathf.Sin(Time.time * 60f) * 0.004f : 0f;
        float rebote = velActual > 0.1f ? Mathf.Abs(Mathf.Sin(fase)) * 0.02f : 0f;
        if (visual != null)
        {
            visual.localRotation = Quaternion.Euler(-25f * sentar, 0, 0);
            visual.localPosition = new Vector3(vib, salto + rebote - 0.05f * sentar, 0);
        }

        // cola
        if (cola != null)
        {
            float freq, amplitud; Vector3 eje;
            if (esGato)
            {
                if (estado == Estado.Acariciado) { freq = 5f; amplitud = 35f; eje = Vector3.right; }
                else { freq = 1.5f; amplitud = 14f; eje = Vector3.up; }
            }
            else
            {
                bool cerca = dist < 8f;
                freq = cerca ? 24f : 4f; amplitud = cerca ? 35f : 18f; eje = Vector3.up;
            }
            colaFase += dt * freq;
            cola.localRotation = colaBase * Quaternion.AngleAxis(Mathf.Sin(colaFase) * amplitud, eje);
        }
    }

    public void Acariciar()
    {
        if (estado == Estado.Acariciado) return;
        estado = Estado.Acariciado;
        EstadoJuego.animalesAcariciados++;
        duracionCaricia = esGato ? 3f : 1.4f;
        tEstado = duracionCaricia;
        StartCoroutine(Corazon());
    }

    IEnumerator Corazon()
    {
        if (mallaCorazon == null || matCorazon == null) yield break;
        var g = new GameObject("CorazonFlotante");
        g.AddComponent<MeshFilter>().sharedMesh = mallaCorazon;
        var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterial = matCorazon; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Vector3 p0 = (cabeza != null ? cabeza.position : transform.position) + Vector3.up * 0.4f;
        float t = 0f, dur = 1.8f;
        var cam = Camera.main;
        while (t < dur)
        {
            t += Time.deltaTime;
            float k = t / dur;
            g.transform.position = p0 + Vector3.up * (k * 1.1f) + transform.right * Mathf.Sin(t * 5f) * 0.06f;
            float esc = 0.3f * Mathf.Clamp01(t / 0.25f) * Mathf.Clamp01((dur - t) / 0.4f);
            g.transform.localScale = Vector3.one * esc;
            if (cam != null) g.transform.rotation = Quaternion.LookRotation(g.transform.position - cam.transform.position);
            yield return null;
        }
        Destroy(g);
    }
}
