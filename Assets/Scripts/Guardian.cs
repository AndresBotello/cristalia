using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Vida))]
public partial class Guardian : MonoBehaviour
{
    public static event System.Action<Vector3> AlMorirGuardian;
    public static event System.Action<int> AlCambiarFase;     // 2 o 3

    public Transform visual;
    public Transform cabeza;
    public Transform[] patas;
    public JefeControl jefe;
    public GameObject plantillaAcechador;

    [Header("Vida y fases")]
    public float vidaMaxima = 1400f;
    [Range(0f, 1f)] public float umbralFase2 = 0.66f;
    [Range(0f, 1f)] public float umbralFase3 = 0.33f;
    public float multVelocidadFase2 = 1.2f;
    public float multVelocidadFase3 = 1.4f;
    public float multCooldownFase3 = 0.7f;
    public float brilloMaxFuria = 1.2f;
    public float curaAlReiniciar = 0.2f;
    public float tiempoAviso = 0.8f;
    public float pausaHabilidades = 3f;

    [Header("Movimiento")]
    public float velocidadBase = 4f;
    public float aceleracion = 9f;
    public float giroSuavizado = 0.28f;
    public float giroMaximo = 150f;
    public float radioCuerpo = 1.4f;
    public float limiteMapa = 94f;
    public float intervaloRugido = 12f;

    [Header("Embestida y pata")]
    public float velocidadEmbestida = 10f;
    public float cadenciaEmbestida = 6f;
    public float danioEmbestida = 30f;
    public float danioPata = 25f;
    public float alcancePata = 4f;
    public float cadenciaPata = 1.4f;

    [Header("Salto con onda de choque")]
    public float alturaSalto = 8f;
    public float duracionSalto = 1f;
    public float radioOnda = 12f;
    public float velocidadOnda = 16f;
    public float danioOnda = 35f;
    public float cadenciaSalto = 11f;

    [Header("Proyectiles de lava (fase 2+)")]
    public int cantidadLava = 3;
    public float anguloAbanico = 20f;
    public float velocidadLava = 14f;
    public float danioLava = 20f;
    public float diametroCharco = 3f;
    public float duracionCharco = 6f;
    public float danioCharcoPorSegundo = 5f;
    public float cadenciaLava = 9f;

    [Header("Zonas de fuego (fase 2+)")]
    public int cantidadZonas = 4;
    public float radioZona = 4f;
    public float tiempoZona = 1.2f;
    public float danioZona = 25f;
    public float cadenciaZona = 13f;

    [Header("Rayo de ojos (fase 3)")]
    public float arcoRayo = 90f;
    public float cargaRayo = 1f;
    public float duracionBarrido = 1.5f;
    public float danioRayo = 15f;
    public float intervaloDanioRayo = 0.3f;
    public float alcanceRayo = 32f;
    public float cadenciaRayo = 14f;

    [Header("Invocar")]
    public float intervaloInvocar = 25f;
    public int cantidadInvocar = 3;
    public int maxInvocados = 6;

    [Header("Escudo de cristal")]
    [Range(0f, 1f)] public float umbralEscudo = 0.5f;
    public int cantidadCristales = 3;
    public float vidaCristal = 120f;
    public float radioCristales = 8f;
    public float aturdimiento = 4f;
    public float bonoDanioAturdido = 0.5f;

    enum Estado { Inactivo, Perseguir, Preparar, Embestir, Recuperar, Habilidad, Aturdido, Reinicio, Muerto }
    Estado estado = Estado.Inactivo;

    public int FaseActual { get { return faseActual; } }
    public bool Activo { get { return estado != Estado.Inactivo && estado != Estado.Muerto; } }
    float MultCd { get { return faseActual >= 3 ? multCooldownFase3 : 1f; } }
    float MultVel { get { return faseActual >= 3 ? multVelocidadFase3 : (faseActual == 2 ? multVelocidadFase2 : 1f); } }

    Vida vida;
    Collider col;
    Terrain terreno;
    Transform jugador;
    Vida vidaJ;
    AudioSource fuente;
    float sigEmbestida, sigPata, sigRugido, sigHabilidad, sigSalto, sigLava, sigFuego, sigRayo, sigInvocar;
    float t, fase, velActual, velCuerpo, velObjetivo, pataAnim, rugidoAnim, bloqueado, pref = 1f, yawVel, alturaExtra;
    Vector3 dirEmb, dirMov;
    bool golpeo, mirarJugador;
    int faseActual = 1;
    Quaternion[] patasBase;
    RaycastHit[] hits = new RaycastHit[12];
    static readonly float[] angulos = { 0, 20, -20, 40, -40, 65, -65, 90, -90, 125, -125, 180 };
    static AudioClip clipRugido;
    static readonly List<int> opciones = new List<int>(6);

    void Awake()
    {
        vida = GetComponent<Vida>();
        vida.destruirAlMorir = false;
        vida.vidaMax = vidaMaxima; vida.vida = vidaMaxima;
        col = GetComponent<Collider>();
        patasBase = new Quaternion[patas.Length];
        for (int i = 0; i < patas.Length; i++) patasBase[i] = patas[i].localRotation;
        fuente = GetComponent<AudioSource>();
        if (fuente == null) fuente = gameObject.AddComponent<AudioSource>();
        fuente.playOnAwake = false; fuente.spatialBlend = 0f; fuente.volume = 0.8f;
        if (clipRugido == null) clipRugido = CrearRugido();
        PrepararBrillo();
        PrepararDestello();
        PrepararAnimacion();
    }

    void OnEnable() { vida.AlMorir += AlMorir; vida.AlRecibirDanio += AlRecibirDanio; }
    void OnDisable()
    {
        vida.AlMorir -= AlMorir; vida.AlRecibirDanio -= AlRecibirDanio;
        if (vidaJ != null) vidaJ.AlMorir -= AlMorirJugador;
    }

    public void Iniciar()
    {
        terreno = Terrain.activeTerrain;
        vida.vidaMax = vidaMaxima;
        if (vida.vida <= 0f || vida.vida > vidaMaxima) vida.vida = vidaMaxima;
        BuscarJugador();
        faseActual = FaseDe(vida.vida / vida.vidaMax);
        ReiniciarTemporizadores();
        estado = Estado.Perseguir;
        Rugir();
    }

    void ReiniciarTemporizadores()
    {
        float n = Time.time;
        sigEmbestida = n + 3f; sigSalto = n + 5f; sigLava = n + 4f; sigFuego = n + 7f; sigRayo = n + 5f;
        sigInvocar = n + intervaloInvocar; sigHabilidad = n + 2.5f; sigPata = n + 0.5f;
        sigRugido = n + intervaloRugido;
    }

    void BuscarJugador()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null)
        {
            jugador = p.transform;
            if (vidaJ != null) vidaJ.AlMorir -= AlMorirJugador;
            vidaJ = p.GetComponent<Vida>();
            if (vidaJ != null) { vidaJ.AlMorir -= AlMorirJugador; vidaJ.AlMorir += AlMorirJugador; }
        }
    }

    static AudioClip CrearRugido()
    {
        int sr = 22050; int n = (int)(sr * 1.6f);
        var d = new float[n]; var rnd = new System.Random(3);
        float lp = 0f, ph = 0f;
        for (int i = 0; i < n; i++)
        {
            float tt = i / (float)sr;
            float f = 70f - 30f * tt / 1.6f;
            ph += 2f * Mathf.PI * f / sr;
            float saw = Mathf.Repeat(ph / (2f * Mathf.PI), 1f) * 2f - 1f;
            float noise = (float)(rnd.NextDouble() * 2.0 - 1.0);
            lp += 0.08f * (noise - lp);
            float env = Mathf.Clamp01(tt / 0.15f) * Mathf.Pow(1f - tt / 1.6f, 1.5f);
            d[i] = (saw * 0.5f + lp * 2f) * env * 0.8f;
        }
        var c = AudioClip.Create("Rugido", n, 1, sr, false);
        c.SetData(d, 0);
        return c;
    }

    public void Rugir()
    {
        if (fuente != null && clipRugido != null) fuente.PlayOneShot(clipRugido);
        float att = 1f;
        if (jugador != null) att = Mathf.Clamp01(1.3f - Vector3.Distance(jugador.position, transform.position) / 70f);
        TemblorCamara.Temblar(1.3f, 0.08f * att);
        rugidoAnim = 1.2f;
    }

    float Suelo(Vector3 p)
    {
        if (terreno == null) return p.y;
        return terreno.SampleHeight(p) + terreno.transform.position.y;
    }

    int FaseDe(float r) { return r > umbralFase2 ? 1 : (r > umbralFase3 ? 2 : 3); }

    // ---------- Vida / fases / escudo ----------
    void AlRecibirDanio(float cantidad)
    {
        if (estado == Estado.Muerto || estado == Estado.Inactivo) return;
        float r = vida.vida / vida.vidaMax;
        int nueva = FaseDe(r);
        if (nueva > faseActual)
        {
            faseActual = nueva;
            Rugir();
            StartCoroutine(Destello());
            if (AlCambiarFase != null) AlCambiarFase(nueva);
        }
        if (!escudoUsado && r <= umbralEscudo && !vida.Muerto) ActivarEscudo();
    }

    // ---------- Update ----------
    void Update()
    {
        if (estado == Estado.Inactivo || estado == Estado.Muerto) return;
        float dt = Time.deltaTime;
        if (jugador == null) { BuscarJugador(); if (jugador == null) return; }
        bool vivo = vidaJ == null || !vidaJ.Muerto;
        Vector3 aj = jugador.position - transform.position; aj.y = 0f;
        float dist = aj.magnitude;
        Vector3 pj = jugador.position + Vector3.up * 0.9f;
        float dSup = Vector3.Distance(col.ClosestPoint(pj), pj);
        velObjetivo = 0f;
        ActualizarBrillo(dt);
        ActualizarEscudo(dt);

        if (Time.time >= sigRugido && estado == Estado.Perseguir)
        {
            Rugir();
            sigRugido = Time.time + intervaloRugido * Random.Range(0.8f, 1.2f);
        }

        switch (estado)
        {
            case Estado.Perseguir:
                if (!vivo) break;
                if (dSup < alcancePata && Time.time >= sigPata)
                {
                    sigPata = Time.time + cadenciaPata * MultCd;
                    pataAnim = 1f;
                    StartCoroutine(GolpePata());
                }
                else if (dSup > 2f) Mover(aj, velocidadBase * MultVel, dt);
                else Mirar(aj, dt);
                if (estado == Estado.Perseguir) ElegirHabilidad(dist);
                break;

            case Estado.Preparar:
                t += dt; Mirar(aj, dt);
                if (t >= 0.45f) { dirEmb = aj.normalized; estado = Estado.Embestir; t = 0f; golpeo = false; }
                break;

            case Estado.Embestir:
                {
                    t += dt;
                    float ve = velocidadEmbestida * MultVel;
                    if (!EsLibre(dirEmb, ve * dt + 1.0f))
                    {
                        TemblorCamara.Temblar(0.4f, 0.04f);
                        Terminar(); break;
                    }
                    GirarHacia(dirEmb, dt, 300f);
                    transform.position += dirEmb * ve * dt;
                    velCuerpo = ve;
                    if (!golpeo && vivo && dSup < 1.6f)
                    {
                        golpeo = true;
                        vidaJ?.RecibirDanio(danioEmbestida);
                        TemblorCamara.Temblar(0.5f, 0.06f);
                        Terminar();
                    }
                    else if (t > 1.6f) Terminar();
                    break;
                }

            case Estado.Recuperar:
                t += dt;
                if (t >= 0.5f) estado = Estado.Perseguir;
                break;

            case Estado.Habilidad:
                if (mirarJugador) Mirar(aj, dt);
                break;

            case Estado.Aturdido:
                t += dt;
                if (t >= aturdimiento) Despertar();
                break;
        }

        // movimiento suavizado (aceleracion)
        if (estado != Estado.Embestir)
        {
            velCuerpo = Mathf.MoveTowards(velCuerpo, velObjetivo, aceleracion * dt);
            if (velCuerpo > 0.01f && velObjetivo > 0f) transform.position += dirMov * velCuerpo * dt;
            else if (velCuerpo > 0.01f) transform.position += transform.forward * velCuerpo * 0.5f * dt;
        }
        velActual = velCuerpo;

        var pos = transform.position;
        pos.x = Mathf.Clamp(pos.x, -limiteMapa, limiteMapa); pos.z = Mathf.Clamp(pos.z, -limiteMapa, limiteMapa);
        pos.y = Suelo(pos) + alturaExtra;
        transform.position = pos;
        Animar(dt);
    }

    void Terminar()
    {
        estado = Estado.Recuperar; t = 0f;
        sigHabilidad = Time.time + pausaHabilidades * MultCd;
    }

    void ElegirHabilidad(float dist)
    {
        if (Time.time < sigHabilidad) return;
        if (Time.time >= sigInvocar && VivosInvocados() < maxInvocados && plantillaAcechador != null)
        {
            Lanzar(Invocar()); return;
        }
        opciones.Clear();
        if (Time.time >= sigEmbestida && dist > 6f && dist < 45f) opciones.Add(0);
        if (Time.time >= sigSalto && dist > 4f && dist < 45f) opciones.Add(1);
        if (faseActual >= 2 && Time.time >= sigLava && dist > 8f && dist < 42f) opciones.Add(2);
        if (faseActual >= 2 && Time.time >= sigFuego && dist < 42f) opciones.Add(3);
        if (faseActual >= 3 && Time.time >= sigRayo && dist > 6f && dist < 34f) opciones.Add(4);
        if (opciones.Count == 0) return;
        switch (opciones[Random.Range(0, opciones.Count)])
        {
            case 0:
                estado = Estado.Preparar; t = 0f;
                sigEmbestida = Time.time + cadenciaEmbestida * MultCd; break;
            case 1: sigSalto = Time.time + cadenciaSalto * MultCd; Lanzar(Salto()); break;
            case 2: sigLava = Time.time + cadenciaLava * MultCd; Lanzar(Lava()); break;
            case 3: sigFuego = Time.time + cadenciaZona * MultCd; Lanzar(Fuego()); break;
            case 4: sigRayo = Time.time + cadenciaRayo * MultCd; Lanzar(Rayo()); break;
        }
    }

    Coroutine accion;
    void Lanzar(IEnumerator rutina)
    {
        estado = Estado.Habilidad; mirarJugador = false; velCuerpo = 0f;
        accion = StartCoroutine(Envolver(rutina));
    }

    IEnumerator Envolver(IEnumerator r)
    {
        yield return StartCoroutine(r);
        alturaExtra = 0f; mirarJugador = false;
        if (estado == Estado.Habilidad) Terminar();
    }

    IEnumerator GolpePata()
    {
        yield return new WaitForSeconds(0.25f);
        if (estado == Estado.Muerto || jugador == null || vidaJ == null) yield break;
        Vector3 pj = jugador.position + Vector3.up * 0.9f;
        if (Vector3.Distance(col.ClosestPoint(pj), pj) < alcancePata + 0.6f) vidaJ.RecibirDanio(danioPata);
    }

    bool EsLibre(Vector3 dir, float alcance)
    {
        Vector3 fin = transform.position + dir * alcance;
        if (Mathf.Abs(fin.x) > limiteMapa || Mathf.Abs(fin.z) > limiteMapa) return false;
        if (Suelo(fin) < 2.5f) return false;
        Vector3 origen = transform.position + Vector3.up * 1.4f;
        int n = Physics.SphereCastNonAlloc(origen, radioCuerpo, dir, hits, alcance, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var h = hits[i];
            if (h.collider.transform.IsChildOf(transform)) continue;
            if (jugador != null && h.collider.transform.IsChildOf(jugador)) continue;
            if (h.collider.GetComponentInParent<CristalEscudo>() != null) continue;
            if (h.collider.GetComponentInParent<Acechador>() != null) continue;
            if (h.distance <= 0.001f) continue;
            if (h.normal.y > 0.65f) continue;
            return false;
        }
        return true;
    }

    // Direccion libre mas cercana a la deseada (esquiva obstaculos y la nave). Guarda dirMov / velObjetivo.
    void Mover(Vector3 dir, float vel, float dt)
    {
        dir.y = 0;
        if (dir.sqrMagnitude < 0.0001f) return;
        dir.Normalize();
        float alcance = 3.5f + vel * dt;
        Vector3 elegido = Vector3.zero; bool ok = false;
        for (int i = 0; i < angulos.Length; i++)
        {
            Vector3 d = Quaternion.Euler(0, angulos[i] * pref, 0) * dir;
            if (EsLibre(d, alcance)) { elegido = d; ok = true; break; }
        }
        if (!ok)
        {
            bloqueado += dt;
            if (bloqueado > 0.8f) { bloqueado = 0f; pref = -pref; }
            Mirar(dir, dt);
            return;
        }
        bloqueado = 0f;
        GirarHacia(elegido, dt, giroMaximo);
        float alin = Mathf.Clamp01(Vector3.Dot(transform.forward, elegido) * 1.5f);
        dirMov = Vector3.Slerp(dirMov.sqrMagnitude < 0.01f ? transform.forward : dirMov, transform.forward, Mathf.Clamp01(dt * 6f)).normalized;
        velObjetivo = vel * alin;
    }

    void GirarHacia(Vector3 dir, float dt, float maxVel)
    {
        dir.y = 0;
        if (dir.sqrMagnitude < 0.0001f) return;
        float objetivo = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        float actual = transform.eulerAngles.y;
        float nuevo = Mathf.SmoothDampAngle(actual, objetivo, ref yawVel, giroSuavizado, maxVel, dt);
        transform.rotation = Quaternion.Euler(0, nuevo, 0);
    }

    void Mirar(Vector3 dir, float dt) { GirarHacia(dir, dt, giroMaximo); }

    void Animar(float dt)
    {
        float amp = Mathf.Clamp01(velActual / 3f) * 28f;
        float ampF = amp / 28f;
        fase += velActual * dt * 2.1f;
        pataAnim = Mathf.MoveTowards(pataAnim, 0f, dt / 0.6f);
        rugidoAnim = Mathf.MoveTowards(rugidoAnim, 0f, dt);
        if (estado != Estado.Habilidad) anticipando = false;
        AnimarCuerpo(dt);
        bool salto = alturaExtra > 0.5f;
        for (int i = 0; i < patas.Length; i++)
        {
            float s = (i % 2 == 0) ? 1f : -1f;
            if ((i / 2) % 2 == 1) s = -s;
            float ang = Mathf.Sin(fase) * amp * s;
            float rod = Mathf.Max(0f, Mathf.Cos(fase) * s) * 55f * ampF + agachar * 38f;
            if (i == 1 && pataAnim > 0f)
            {
                float k = Mathf.Sin(Mathf.PI * (1f - pataAnim));
                ang = -80f * k; rod = 10f * k;
            }
            if (salto) { ang = -35f * s; rod = 45f; }
            patas[i].localRotation = patasBase[i] * Quaternion.Euler(ang, 0, 0);
            if (rodillas != null && rodillas[i] != null) rodillas[i].localRotation = Quaternion.Euler(rod, 0, 0);
        }
    }

    // ---------- Muerte y reinicio ----------
    void AlMorir(Vida v)
    {
        StopAllCoroutines();
        LimpiarEscudo(true);
        DispersarInvocados();
        alturaExtra = 0f; cargandoRayo = false;
        if (vida != null) { vida.invulnerable = false; vida.multiplicadorDanio = 1f; }
        if (brasas != null) brasas.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        StartCoroutine(Desplomar());
    }

    void AlMorirJugador(Vida v)
    {
        if (estado == Estado.Muerto || estado == Estado.Inactivo) return;
        StopAllCoroutines();
        accion = null;
        LimpiarPeligros();
        LimpiarEscudo(true);
        DispersarInvocados();
        alturaExtra = 0f; cargandoRayo = false; mirarJugador = false; velCuerpo = 0f;
        vida.invulnerable = false; vida.multiplicadorDanio = 1f;
        vida.vida = Mathf.Min(vida.vidaMax, vida.vida + vida.vidaMax * curaAlReiniciar);
        float r = vida.vida / vida.vidaMax;
        faseActual = FaseDe(r);
        escudoUsado = r <= umbralEscudo;
        estado = Estado.Reinicio;
        StartCoroutine(Reiniciar());
    }

    IEnumerator Reiniciar()
    {
        yield return new WaitForSeconds(3.6f);
        if (jefe != null) jefe.Reubicar(this);
        ReiniciarTemporizadores();
        estado = Estado.Perseguir;
        Rugir();
    }

    static void LimpiarPeligros()
    {
        foreach (var p in FindObjectsOfType<ProyectilLava>()) Destroy(p.gameObject);
        foreach (var p in FindObjectsOfType<PozoFuego>()) Destroy(p.gameObject);
        foreach (var p in FindObjectsOfType<AvisoJefe>()) Destroy(p.gameObject);
        JefeFx.Activos = 0;
    }

    // Devuelve al jefe a su estado inicial tras morir (tecla de prueba).
    public void Resucitar()
    {
        StopAllCoroutines();
        LimpiarPeligros(); LimpiarEscudo(true); DispersarInvocados();
        estado = Estado.Inactivo; alturaExtra = 0f; cargandoRayo = false;
        vida.Revivir(); vida.vida = vidaMaxima; vida.invulnerable = false; vida.multiplicadorDanio = 1f;
        escudoUsado = false; faseActual = 1;
        if (col != null) col.enabled = true;
        if (visual != null) { visual.localScale = Vector3.one; visual.localPosition = Vector3.zero; visual.localRotation = Quaternion.identity; }
        for (int i = 0; i < patas.Length; i++) patas[i].localRotation = patasBase[i];
        if (cabeza != null) cabeza.localRotation = Quaternion.identity;
        foreach (var l in GetComponentsInChildren<Light>(true)) if (l != luzDestello) l.enabled = true;
    }

    IEnumerator Desplomar()
    {
        estado = Estado.Muerto;
        if (col != null) col.enabled = false;
        float dur = 2.2f, tt = 0f;
        while (tt < dur)
        {
            tt += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, tt / dur);
            if (visual != null)
            {
                visual.localScale = new Vector3(Mathf.Lerp(1f, 1.1f, k), Mathf.Lerp(1f, 0.55f, k), Mathf.Lerp(1f, 1.1f, k));
                visual.localPosition = new Vector3(0, Mathf.Lerp(0f, -0.25f, k), 0);
                visual.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(0f, 10f, k));
            }
            for (int i = 0; i < patas.Length; i++)
            {
                float lado = patas[i].localPosition.x >= 0 ? -1f : 1f;
                patas[i].localRotation = patasBase[i] * Quaternion.Euler(0, 0, lado * 50f * k);
            }
            if (cabeza != null) cabeza.localRotation = Quaternion.Euler(40f * k, 0, 0);
            yield return null;
        }
        foreach (var l in GetComponentsInChildren<Light>()) l.enabled = false;
        TemblorCamara.Temblar(0.8f, 0.07f);
        if (AlMorirGuardian != null) AlMorirGuardian(transform.position);
    }
}
