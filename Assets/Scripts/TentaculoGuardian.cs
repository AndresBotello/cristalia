using System.Collections;
using UnityEngine;

// Tentáculo guardián: emerge de la orilla; si el Jugador pasa a menos de 4 lo agarra (daño + ralentiza 50 %).
public class TentaculoGuardian : CriaturaLago
{
    public Transform[] segmentos;       // cilindros segmentados
    public Transform[] golpes;          // colliders (uno por segmento)
    public Transform[] ventosas;        // 2 por segmento
    public float alcance = 3.4f;
    public float distanciaAgarre = 4f;
    public float danio = 12f;
    public float factorLento = 0.5f;
    public float duracionAgarre = 2f;
    public float danioParaSoltar = 40f;
    public float cooldownAgarre = 3f;
    public float radioBase = 0.32f;

    float ext = 0.3f, fase, sigAgarre, inicioAgarre, danioRecibido, sigLento;
    bool agarrando;
    Vector3 tipIdle, tipActual, p1Actual;
    Vector3 baseP, dir;

    protected override void Awake() { base.Awake(); fase = Random.Range(0f, 6.28f); }

    void Start()
    {
        baseP = transform.position;
        dir = transform.forward; dir.y = 0; dir.Normalize();
        tipActual = baseP + dir * 1.5f + Vector3.up * 1f;
        p1Actual = baseP + Vector3.up * 1.2f;
        Aplicar(Time.time);
    }

    protected override void OnEnable() { base.OnEnable(); vida.AlRecibirDanio += AlDanioRecibido; }
    protected override void OnDisable() { vida.AlRecibirDanio -= AlDanioRecibido; base.OnDisable(); }
    void AlDanioRecibido(float d) { if (agarrando) danioRecibido += d; }

    protected override void AlIniciarMuerte() { agarrando = false; }
    protected override void AlReaparecer() { ext = 0f; agarrando = false; sigAgarre = Time.time + 2f; }
    protected override Vector3 DondeSoltar() { return baseP + dir * 1.2f; }

    Vector3 Bezier(Vector3 a, Vector3 b, Vector3 c, float t)
    {
        float u = 1f - t;
        return u * u * a + 2f * u * t * b + t * t * c;
    }

    // coloca todos los segmentos sobre la curva
    void Aplicar(float tiempo)
    {
        Vector3 p0 = baseP;
        float e = Mathf.Max(0.02f, ext);
        Vector3 lado = Vector3.Cross(Vector3.up, dir);
        Vector3 idleTip = p0 + dir * (alcance * (0.35f + 0.65f * e)) + Vector3.up * (0.6f + 1.0f * e)
            + lado * Mathf.Sin(tiempo * 1.3f + fase) * 0.5f * e + Vector3.up * Mathf.Sin(tiempo * 1.9f + fase) * 0.25f * e;
        Vector3 idleP1 = p0 + Vector3.up * (0.4f + 3.0f * e) + dir * 0.3f;
        Vector3 tip, p1;
        if (agarrando && jug != null)
        {
            Vector3 objetivo = jug.position + Vector3.up * 1.1f;
            Vector3 d = objetivo - p0; if (d.magnitude > alcance * 1.5f) objetivo = p0 + d.normalized * alcance * 1.5f;
            tip = objetivo; p1 = (p0 + objetivo) * 0.5f + Vector3.up * 1.4f;
        }
        else { tip = idleTip; p1 = idleP1; }
        tipActual = Vector3.Lerp(tipActual, tip, 1f - Mathf.Exp(-6f * Time.deltaTime));
        p1Actual = Vector3.Lerp(p1Actual, p1, 1f - Mathf.Exp(-6f * Time.deltaTime));

        int n = segmentos.Length;
        for (int i = 0; i < n; i++)
        {
            float u0 = (float)i / n, u1 = (float)(i + 1) / n;
            Vector3 a = Bezier(p0, p1Actual, tipActual, u0), b = Bezier(p0, p1Actual, tipActual, u1);
            Vector3 d = b - a; float len = Mathf.Max(0.05f, d.magnitude);
            float r = Mathf.Lerp(radioBase, radioBase * 0.22f, u0) * Mathf.Lerp(0.4f, 1f, Mathf.Clamp01(e * 1.5f));
            var s = segmentos[i];
            s.position = a; s.rotation = Quaternion.LookRotation(d / len, Vector3.up);
            s.localScale = new Vector3(r, r, len * 1.05f);
            if (golpes != null && i < golpes.Length)
            {
                golpes[i].position = (a + b) * 0.5f;
                var sc = golpes[i].GetComponent<SphereCollider>(); if (sc != null) sc.radius = Mathf.Max(0.18f, r * 1.2f);
            }
            if (ventosas != null)
            {
                Vector3 tg = d / len; Vector3 sd = Vector3.Cross(tg, Vector3.up).normalized; Vector3 ab = Vector3.Cross(sd, tg).normalized;
                for (int k = 0; k < 2; k++)
                {
                    int idx = i * 2 + k; if (idx >= ventosas.Length) continue;
                    float side = k == 0 ? 1f : -1f;
                    ventosas[idx].position = (a + b) * 0.5f + (sd * side * 0.6f - ab * 0.55f).normalized * r * 0.95f;
                    ventosas[idx].localScale = Vector3.one * r * 0.55f;
                }
            }
        }
    }

    void Update()
    {
        if (muriendo) return;
        BuscarJugador();
        float dt = Time.deltaTime;
        bool reac = Reacciona;
        float dBase = jug != null ? Vector3.Distance(new Vector3(jug.position.x, 0, jug.position.z), new Vector3(baseP.x, 0, baseP.z)) : 999f;
        float dTip = jug != null ? Vector3.Distance(new Vector3(jug.position.x, 0, jug.position.z), new Vector3(tipActual.x, 0, tipActual.z)) : 999f;

        if (agarrando)
        {
            ext = Mathf.MoveTowards(ext, 1f, dt * 3f);
            if (Time.time >= sigLento && jug != null)
            {
                sigLento = Time.time + 0.4f;
                var jc = jug.GetComponent<JugadorControl>(); if (jc != null) jc.Ralentizar(factorLento, 0.6f);
            }
            bool suelta = Time.time - inicioAgarre >= duracionAgarre || danioRecibido >= danioParaSoltar || vj == null || vj.Muerto || dBase > 7f;
            if (suelta)
            {
                if (danioRecibido >= danioParaSoltar && InventarioArmas.Instancia != null) InventarioArmas.Instancia.Mensaje("¡Te has liberado del tentáculo!", 1.5f);
                agarrando = false; sigAgarre = Time.time + cooldownAgarre;
                if (jug != null) { var jc = jug.GetComponent<JugadorControl>(); if (jc != null) jc.Ralentizar(factorLento, Mathf.Max(0.05f, 2f - (Time.time - inicioAgarre))); }
            }
        }
        else
        {
            float obj = (reac && dBase < 14f) ? 1f : 0.3f;
            ext = Mathf.MoveTowards(ext, obj, dt * 1.2f);
            if (reac && Time.time >= sigAgarre && ext > 0.8f && Mathf.Min(dBase, dTip) < distanciaAgarre)
            {
                agarrando = true; inicioAgarre = Time.time; danioRecibido = 0f; sigLento = 0f;
                vj.RecibirDanio(danio);
                var jc = jug.GetComponent<JugadorControl>(); if (jc != null) jc.Ralentizar(factorLento, duracionAgarre);
                TemblorCamara.Temblar(0.3f, 0.04f);
                if (InventarioArmas.Instancia != null) InventarioArmas.Instancia.Mensaje("¡Un tentáculo te ha atrapado! -" + Mathf.RoundToInt(danio), 2f);
            }
        }
        Aplicar(Time.time);
    }

    // se retrae hacia la orilla
    protected override IEnumerator AnimMuerte()
    {
        float t = 0f, e0 = ext;
        while (t < 1f)
        {
            t += Time.deltaTime;
            ext = Mathf.Lerp(e0, 0f, t);
            Aplicar(Time.time);
            yield return null;
        }
        foreach (var s in segmentos) s.localScale = Vector3.zero;
        foreach (var v in ventosas) v.localScale = Vector3.zero;
    }
}
