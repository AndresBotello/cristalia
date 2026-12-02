using System.Collections.Generic;
using UnityEngine;

// Sonido del planeta, todo generado por código (no hace falta ningún archivo de audio):
//  - ambiente: viento, agua del lago (3D), géiseres (3D), insectos de noche
//  - música: tres capas (día, noche, combate) que se mezclan según la hora y los enemigos cercanos
//  - pasos del jugador y efectos de recoger / curar / recibir daño
public class AudioMundo : MonoBehaviour
{
    public static AudioMundo Instancia { get; private set; }

    [Header("Volúmenes")]
    [Range(0f, 1f)] public float volViento = 0.22f;
    [Range(0f, 1f)] public float volAgua = 0.5f;
    [Range(0f, 1f)] public float volGeiser = 0.45f;
    [Range(0f, 1f)] public float volInsectos = 0.2f;
    [Range(0f, 1f)] public float volMusica = 0.2f;
    [Range(0f, 1f)] public float volPasos = 0.35f;
    [Range(0f, 1f)] public float volEfectos = 0.6f;

    [Header("Fuentes 3D (se buscan solas si están vacías)")]
    public Transform lago;
    public Transform[] geiseres;

    const int SR = 22050;
    AudioSource viento, insectos, musDia, musNoche, musCombate, musJefe, sfx, pasos;
    AudioClip[] pasosMadera, pasosAgua; AudioClip cEsquive, cGolpe, cGolpeFuerte, cMuerte, cVictoria;
    float jefeF, jefeObj; int superficie;
    Transform jugador; CharacterController cc; Vida vidaJugador;
    CicloDiaNoche ciclo;
    float proxPaso, combate, proxBusqueda;
    AudioClip[] clipsPaso;

    // ------------------------------------------------------------ API estática
    public static void Recoger() { if (Instancia != null) Instancia.Tocar(Instancia.cRecoger, 0.9f); }
    public static void Cristal() { if (Instancia != null) Instancia.Tocar(Instancia.cCristal, 1f); }
    public static void Curar() { if (Instancia != null) Instancia.Tocar(Instancia.cCurar, 0.9f); }

    AudioClip cRecoger, cCristal, cCurar, cDanio;

    void Tocar(AudioClip c, float v) { if (c != null && sfx != null) sfx.PlayOneShot(c, v * volEfectos); }

    // ------------------------------------------------------------ Ciclo de vida
    void Awake()
    {
        Instancia = this;
        clipsPaso = new AudioClip[4];
        for (int i = 0; i < clipsPaso.Length; i++) clipsPaso[i] = Paso(i);
        cRecoger = Recogida(); cCristal = ClipCristal(); cCurar = ClipCurar(); cDanio = ClipDanio();
        pasosMadera = new AudioClip[3]; pasosAgua = new AudioClip[3];
        for (int i = 0; i < 3; i++) { pasosMadera[i] = PasoSuperficie(true, i); pasosAgua[i] = PasoSuperficie(false, i); }
        cEsquive = ClipEsquive(); cGolpe = ClipGolpe(false); cGolpeFuerte = ClipGolpe(true); cMuerte = ClipMuerte();
        cVictoria = Notas("Victoria", new[] { 523.3f, 659.3f, 784f, 1046.5f, 1318.5f }, 0.13f, 1.1f, 3f, 0.3f);
        Vida.AlRecibirDanioGlobal += AlGolpeGlobal;

        viento = Fuente("Viento", Viento(), false);
        insectos = Fuente("Insectos", Insectos(), false);
        musDia = Fuente("MusicaDia", Pad(0), false);
        musNoche = Fuente("MusicaNoche", Pad(1), false);
        musCombate = Fuente("MusicaCombate", Pad(2), false);
        musJefe = Fuente("MusicaJefe", Pad(3), false); musJefe.volume = 0f;
        sfx = Fuente("Efectos", null, false); sfx.loop = false;
        pasos = Fuente("Pasos", null, false); pasos.loop = false;

        if (lago == null) { var a = GameObject.Find("Agua"); if (a != null) lago = a.transform; }
        if (lago != null)
        {
            var s = Fuente("AguaLago", Agua(), true); s.transform.position = new Vector3(lago.position.x, lago.position.y + 1f, lago.position.z);
            Distancias(s, 18f, 80f); s.volume = volAgua;
        }
        if (geiseres == null || geiseres.Length == 0)
        {
            var g = GameObject.Find("Geiseres"); var l = new List<Transform>();
            if (g != null) foreach (Transform t in g.transform) l.Add(t);
            geiseres = l.ToArray();
        }
        var cGeiser = Geiser();
        foreach (var gt in geiseres)
        {
            if (gt == null) continue;
            var s = Fuente("Geiser_" + gt.name, cGeiser, true); s.transform.position = gt.position + Vector3.up * 1f;
            Distancias(s, 5f, 45f); s.volume = volGeiser; s.time = Random.value * cGeiser.length; s.pitch = Random.Range(0.92f, 1.08f);
        }
    }

    void OnDestroy() { Vida.AlRecibirDanioGlobal -= AlGolpeGlobal; if (Instancia == this) Instancia = null; }

    public static void Esquive() { if (Instancia != null) Instancia.Tocar(Instancia.cEsquive, 0.8f); }
    public static void Victoria() { if (Instancia != null) Instancia.Tocar(Instancia.cVictoria, 1f); }
    void AlGolpeGlobal(Vida v, float d) { if (v == null || v.esJugador) return; Tocar(d >= 50f ? cGolpeFuerte : cGolpe, d >= 50f ? 1f : 0.7f); }
    void AlMorirJugador(Vida v) { Tocar(cMuerte, 1f); }

    bool HayJefe()
    {
        foreach (var g in FindObjectsByType<Guardian>(FindObjectsSortMode.None)) if (g != null && g.enabled && g.Activo) return true;
        var js = JefeSerpiente.Actual; return js != null && js.Activa && !js.Vida.Muerto;
    }

    AudioSource Fuente(string nombre, AudioClip clip, bool tresD)
    {
        var go = new GameObject(nombre); go.transform.SetParent(transform, false);
        var s = go.AddComponent<AudioSource>();
        s.playOnAwake = false; s.loop = true; s.clip = clip; s.spatialBlend = tresD ? 1f : 0f;
        if (clip != null) s.Play();
        return s;
    }

    static void Distancias(AudioSource s, float min, float max)
    {
        s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = min; s.maxDistance = max;
    }

    float Noche()
    {
        if (ciclo == null) ciclo = FindFirstObjectByType<CicloDiaNoche>();
        if (ciclo != null && ciclo.factorNoche != null && ciclo.factorNoche.length > 0)
            return Mathf.Clamp01(ciclo.factorNoche.Evaluate(Mathf.Repeat(0.25f + EstadoMundo.Hora, 1f)));
        return 0f;
    }

    bool HayCombate()
    {
        foreach (var a in FindObjectsByType<Acechador>(FindObjectsSortMode.None)) if (a != null && a.enabled && a.Persiguiendo) return true;
        foreach (var g in FindObjectsByType<Guardian>(FindObjectsSortMode.None)) if (g != null && g.enabled) return true;
        var js = JefeSerpiente.Actual; if (js != null && js.Activa && !js.Vida.Muerto) return true;
        return false;
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        float noche = Noche();

        // búsqueda periódica de combate
        if (Time.unscaledTime > proxBusqueda) { proxBusqueda = Time.unscaledTime + 0.5f; combateObjetivo = HayCombate() ? 1f : 0f; jefeObj = HayJefe() ? 1f : 0f; }
        jefeF = Mathf.MoveTowards(jefeF, jefeObj, dt * (jefeObj > jefeF ? 0.8f : 0.3f));
        combate = Mathf.MoveTowards(combate, combateObjetivo, dt * (combateObjetivo > combate ? 0.7f : 0.25f));

        if (viento != null) viento.volume = volViento * Mathf.Lerp(0.8f, 1.1f, noche);
        if (insectos != null) insectos.volume = volInsectos * noche * (1f - combate * 0.7f);
        float calma = 1f - combate;
        if (musDia != null) musDia.volume = volMusica * calma * (1f - noche) * (1f - jefeF);
        if (musNoche != null) musNoche.volume = volMusica * calma * noche * (1f - jefeF);
        if (musCombate != null) musCombate.volume = volMusica * 1.15f * combate * (1f - jefeF);
        if (musJefe != null) musJefe.volume = volMusica * 1.3f * jefeF;

        Pasos(dt);
    }
    float combateObjetivo;

    // ------------------------------------------------------------ Pasos y daño
    void Pasos(float dt)
    {
        if (jugador == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p == null) return;
            jugador = p.transform; cc = p.GetComponent<CharacterController>();
            vidaJugador = p.GetComponent<Vida>();
            if (vidaJugador != null) { vidaJugador.AlRecibirDanio += AlDanio; vidaJugador.AlMorir += AlMorirJugador; }
        }
        if (cc == null || !cc.enabled) return;
        float v = new Vector2(cc.velocity.x, cc.velocity.z).magnitude;
        if (cc.isGrounded && v > 0.6f && !Pausa.EnPausa && !Pausa.InterfazAbierta)
        {
            proxPaso -= dt;
            if (proxPaso <= 0f)
            {
                bool corre = v > 4.2f;
                proxPaso = corre ? 0.3f : 0.46f;
                pasos.pitch = Random.Range(0.9f, 1.12f) * (corre ? 1.08f : 1f);
                superficie = DetectarSuperficie();
                var set = superficie == 1 ? pasosMadera : (superficie == 2 ? pasosAgua : clipsPaso);
                pasos.PlayOneShot(set[Random.Range(0, set.Length)], volPasos * (corre ? 1.2f : 0.9f) * (superficie == 2 ? 1.3f : 1f));
            }
        }
        else proxPaso = Mathf.Min(proxPaso, 0.12f);
    }

    // 0 = tierra/hierba, 1 = madera (pasarelas, muelles), 2 = agua
    int DetectarSuperficie()
    {
        if (jugador == null) return 0;
        if (lago != null && jugador.position.y < lago.position.y + 0.25f && Mathf.Abs(jugador.position.x - lago.position.x) < 200f)
        {
            var rr = lago.GetComponent<Renderer>(); if (rr == null || rr.bounds.Contains(new Vector3(jugador.position.x, rr.bounds.center.y, jugador.position.z))) return 2;
        }
        RaycastHit h;
        if (Physics.Raycast(jugador.position + Vector3.up * 0.3f, Vector3.down, out h, 2f, ~0, QueryTriggerInteraction.Ignore))
        {
            string n = h.collider.name.ToLowerInvariant();
            if (n.Contains("pasarela") || n.Contains("muelle") || n.Contains("puente") || n.Contains("madera") || n.Contains("tabla") || n.Contains("tablon")) return 1;
            var p = h.collider.transform.parent; if (p != null) { string pn = p.name.ToLowerInvariant(); if (pn.Contains("pasarela") || pn.Contains("muelle") || pn.Contains("puente")) return 1; }
        }
        return 0;
    }

    void AlDanio(float c) { Tocar(cDanio, Mathf.Clamp(0.5f + c / 40f, 0.5f, 1.2f)); }

    // ------------------------------------------------------------ Generación de clips
    static AudioClip Crear(string nombre, float[] d, bool bucle)
    {
        int n = d.Length;
        for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(d[i], -1f, 1f);
        if (bucle)
        {
            int f = Mathf.Min(SR / 2, n / 4);                 // fundido cruzado para que el bucle no tenga corte
            for (int i = 0; i < f; i++) { float k = i / (float)f; d[i] = Mathf.Lerp(d[n - f + i], d[i], k); }
            n -= f;
        }
        var c = AudioClip.Create(nombre, n, 1, SR, false);
        var o = new float[n]; System.Array.Copy(d, o, n); c.SetData(o, 0);
        return c;
    }

    static AudioClip Viento()
    {
        int n = SR * 12; var d = new float[n]; var r = new System.Random(101); float lp = 0f, lp2 = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float rui = (float)(r.NextDouble() * 2.0 - 1.0);
            float coef = 0.02f + 0.05f * (0.5f + 0.5f * Mathf.Sin(t * 0.55f)) + 0.02f * Mathf.Sin(t * 1.3f);
            lp += coef * (rui - lp); lp2 += 0.3f * (lp - lp2);
            float amp = 0.5f + 0.5f * Mathf.Sin(t * 0.35f + 1f) * Mathf.Sin(t * 0.8f + 0.3f);
            d[i] = lp2 * (0.45f + 0.55f * amp) * 2.2f;
        }
        return Crear("Viento", d, true);
    }

    static AudioClip Agua()
    {
        int n = SR * 8; var d = new float[n]; var r = new System.Random(102); float lp = 0f, lpb = 0f, mod = 0f, modT = 0f;
        for (int i = 0; i < n; i++)
        {
            float rui = (float)(r.NextDouble() * 2.0 - 1.0);
            lp += 0.32f * (rui - lp); lpb += 0.04f * (rui - lpb);
            modT += 0.0006f * ((float)(r.NextDouble() * 2.0 - 1.0) - modT); mod = 0.55f + 0.45f * Mathf.Clamp01(modT * 9f + 0.5f);
            float t = i / (float)SR;
            d[i] = (lp - lpb) * mod * (0.7f + 0.3f * Mathf.Sin(t * 1.7f)) * 1.3f;
        }
        return Crear("Agua", d, true);
    }

    static AudioClip Geiser()
    {
        int n = SR * 4; var d = new float[n]; var r = new System.Random(103); float lp = 0f, baja = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float rui = (float)(r.NextDouble() * 2.0 - 1.0);
            lp += 0.5f * (rui - lp); float alto = rui - lp;
            baja += 0.02f * (rui - baja);
            float pulso = 0.65f + 0.35f * Mathf.Sin(t * 2f * Mathf.PI * 0.75f);
            d[i] = (alto * 0.7f + baja * 5f) * pulso * 0.7f;
        }
        return Crear("Geiser", d, true);
    }

    static AudioClip Insectos()
    {
        int n = SR * 8; var d = new float[n]; var r = new System.Random(104);
        // varios "grillos": trenes de pulsos de tono agudo con ritmo propio
        float[] frec = { 4100f, 3650f, 4800f, 3300f }; float[] cad = { 0.42f, 0.55f, 0.37f, 0.7f }; float[] fas = { 0f, 0.13f, 0.27f, 0.4f };
        for (int v = 0; v < frec.Length; v++)
        {
            float ph = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR + fas[v];
                float c = Mathf.Repeat(t, cad[v]) / cad[v];
                float tren = c < 0.55f ? Mathf.Pow(Mathf.Sin(c / 0.55f * Mathf.PI * 3f * 2f) * 0.5f + 0.5f, 2f) * Mathf.Sin(c / 0.55f * Mathf.PI) : 0f;
                ph += 2f * Mathf.PI * frec[v] / SR;
                d[i] += Mathf.Sin(ph) * tren * 0.12f;
            }
        }
        return Crear("Insectos", d, true);
    }

    static float Cuantizar(float f, float dur) { return Mathf.Round(f * dur) / dur; }   // ciclos enteros: bucle sin corte

    // 0 = día (acorde abierto y claro), 1 = noche (menor, grave), 2 = combate (pulso grave)
    static AudioClip Pad(int modo)
    {
        float dur = 16f; int n = (int)(SR * dur); var d = new float[n]; var r = new System.Random(200 + modo);
        float[] notas; float[] amps;
        if (modo == 0) { notas = new[] { 110f, 164.8f, 220f, 277.2f, 329.6f, 659.3f }; amps = new[] { 0.5f, 0.35f, 0.3f, 0.2f, 0.12f, 0.03f }; }
        else if (modo == 1) { notas = new[] { 55f, 110f, 130.8f, 164.8f, 196f, 392f }; amps = new[] { 0.55f, 0.35f, 0.25f, 0.22f, 0.12f, 0.04f }; }
        else if (modo == 3) { notas = new[] { 49f, 73.4f, 98f, 103.8f, 146.8f, 207.7f }; amps = new[] { 0.6f, 0.3f, 0.25f, 0.22f, 0.14f, 0.1f }; }
        else { notas = new[] { 55f, 82.4f, 110f, 116.5f, 164.8f }; amps = new[] { 0.55f, 0.3f, 0.25f, 0.18f, 0.1f }; }
        for (int k = 0; k < notas.Length; k++)
        {
            float f1 = Cuantizar(notas[k], dur), f2 = Cuantizar(notas[k] * 1.004f, dur);       // dos voces ligeramente desafinadas
            float lfo = Cuantizar(0.12f + 0.03f * k, dur); float fase = k * 0.9f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float suave = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * lfo * t + fase);
                float s = Mathf.Sin(2f * Mathf.PI * f1 * t) + 0.8f * Mathf.Sin(2f * Mathf.PI * f2 * t + 0.4f);
                d[i] += s * amps[k] * suave * 0.22f;
            }
        }
        if (modo == 2 || modo == 3)
        {
            float ritmo = modo == 3 ? 0.4f : 0.5f;   // jefe: más rápido (150 bpm); 16 s son ciclos enteros
            // latido grave + redoble sordo
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR; float c = Mathf.Repeat(t, ritmo);
                float golpe = Mathf.Exp(-c * 14f);
                float rui = (float)(r.NextDouble() * 2.0 - 1.0); lp += 0.05f * (rui - lp);
                d[i] += (Mathf.Sin(2f * Mathf.PI * 52f * c) * 0.55f + lp * 2.2f) * golpe * 0.5f;
                float c2 = Mathf.Repeat(t + ritmo * 0.5f, ritmo);
                d[i] += lp * Mathf.Exp(-c2 * 30f) * 0.5f;
            }
        }
        for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(d[i], -1f, 1f);
        var clip = AudioClip.Create("Musica" + modo, n, 1, SR, false); clip.SetData(d, 0); return clip;
    }

    static AudioClip PasoSuperficie(bool madera, int v)
    {
        int n = (int)(SR * (madera ? 0.16f : 0.28f)); var d = new float[n]; var r = new System.Random((madera ? 400 : 500) + v); float lp = 0f, lp2 = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR; float rui = (float)(r.NextDouble() * 2.0 - 1.0);
            if (madera)
            {
                lp += 0.35f * (rui - lp);
                float tono = Mathf.Sin(2f * Mathf.PI * (190f + 35f * v) * t) * Mathf.Exp(-t * 45f);
                d[i] = (lp * 1.6f * Mathf.Exp(-t * 55f) + tono * 0.9f) * Mathf.Clamp01(t / 0.002f);
            }
            else
            {
                lp += 0.5f * (rui - lp); lp2 += 0.08f * (lp - lp2);
                d[i] = (lp - lp2) * 2.2f * Mathf.Exp(-t * 11f) * Mathf.Clamp01(t / 0.01f) * (0.8f + 0.2f * Mathf.Sin(t * 60f + v));
            }
        }
        var c = AudioClip.Create(madera ? "PasoMadera" + v : "PasoAgua" + v, n, 1, SR, false); c.SetData(d, 0); return c;
    }

    static AudioClip ClipEsquive()
    {
        int n = (int)(SR * 0.28f); var d = new float[n]; var r = new System.Random(610); float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR; float k = t / 0.28f; float rui = (float)(r.NextDouble() * 2.0 - 1.0);
            lp += Mathf.Lerp(0.05f, 0.5f, Mathf.Sin(k * Mathf.PI)) * (rui - lp);
            d[i] = lp * 2.4f * Mathf.Sin(k * Mathf.PI) * 0.7f;
        }
        var c = AudioClip.Create("Esquive", n, 1, SR, false); c.SetData(d, 0); return c;
    }

    static AudioClip ClipGolpe(bool fuerte)
    {
        int n = (int)(SR * (fuerte ? 0.3f : 0.15f)); var d = new float[n]; var r = new System.Random(fuerte ? 620 : 621); float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR; float rui = (float)(r.NextDouble() * 2.0 - 1.0); lp += (fuerte ? 0.2f : 0.35f) * (rui - lp);
            float f = fuerte ? 70f : 120f;
            d[i] = (lp * 1.8f * Mathf.Exp(-t * (fuerte ? 20f : 45f)) + Mathf.Sin(2f * Mathf.PI * f * t) * 0.8f * Mathf.Exp(-t * (fuerte ? 14f : 30f))) * Mathf.Clamp01(t / 0.002f) * 0.8f;
        }
        var c = AudioClip.Create(fuerte ? "GolpeFuerte" : "Golpe", n, 1, SR, false); c.SetData(d, 0); return c;
    }

    static AudioClip ClipMuerte()
    {
        int n = (int)(SR * 1.2f); var d = new float[n]; float ph = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR; float f = Mathf.Lerp(220f, 55f, t / 1.2f); ph += 2f * Mathf.PI * f / SR;
            d[i] = (Mathf.Sin(ph) + 0.4f * Mathf.Sin(ph * 2.02f)) * Mathf.Exp(-t * 2.2f) * Mathf.Clamp01(t / 0.01f) * 0.5f;
        }
        var c = AudioClip.Create("Muerte", n, 1, SR, false); c.SetData(d, 0); return c;
    }

    static AudioClip Paso(int variante)
    {
        int n = (int)(SR * 0.2f); var d = new float[n]; var r = new System.Random(300 + variante); float lp = 0f;
        float coef = 0.12f + 0.05f * variante;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float rui = (float)(r.NextDouble() * 2.0 - 1.0); lp += coef * (rui - lp);
            d[i] = (lp * 2.2f * Mathf.Exp(-t * 32f) + Mathf.Sin(2f * Mathf.PI * (75f + 8f * variante) * t) * 0.7f * Mathf.Exp(-t * 38f)) * Mathf.Clamp01(t / 0.004f);
        }
        var c = AudioClip.Create("Paso" + variante, n, 1, SR, false); c.SetData(d, 0); return c;
    }

    static AudioClip Notas(string nombre, float[] frecs, float sep, float dur, float caida, float amp)
    {
        int n = (int)(SR * (dur + sep * frecs.Length)); var d = new float[n];
        for (int k = 0; k < frecs.Length; k++)
        {
            int ini = (int)(SR * sep * k);
            for (int i = 0; ini + i < n && i < (int)(SR * dur); i++)
            {
                float t = i / (float)SR; float env = Mathf.Clamp01(t / 0.006f) * Mathf.Exp(-t * caida);
                d[ini + i] += (Mathf.Sin(2f * Mathf.PI * frecs[k] * t) + 0.3f * Mathf.Sin(4f * Mathf.PI * frecs[k] * t)) * env * amp;
            }
        }
        for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(d[i], -1f, 1f);
        var c = AudioClip.Create(nombre, n, 1, SR, false); c.SetData(d, 0); return c;
    }

    static AudioClip Recogida() { return Notas("Recoger", new[] { 660f, 880f, 1320f }, 0.07f, 0.28f, 9f, 0.3f); }
    static AudioClip ClipCristal() { return Notas("Cristal", new[] { 1568f, 2093f, 2637f }, 0.06f, 0.7f, 5f, 0.25f); }
    static AudioClip ClipCurar() { return Notas("Curar", new[] { 523f, 659f, 784f }, 0.1f, 0.5f, 5.5f, 0.28f); }

    static AudioClip ClipDanio()
    {
        int n = (int)(SR * 0.3f); var d = new float[n]; var r = new System.Random(77); float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR; float rui = (float)(r.NextDouble() * 2.0 - 1.0); lp += 0.18f * (rui - lp);
            d[i] = (Mathf.Sin(2f * Mathf.PI * (130f - 60f * t) * t) * 0.8f + lp * 1.1f) * Mathf.Exp(-t * 13f);
        }
        var c = AudioClip.Create("Danio", n, 1, SR, false); c.SetData(d, 0); return c;
    }
}
