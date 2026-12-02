using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PiranaPez : CriaturaLago
{
    public PiranaBanco banco;
    public Transform cola;
    public float danioPorSegundo = 3f;
    public int maxMordiendo = 6;
    public float velocidadPersecucion = 6f;

    static readonly HashSet<PiranaPez> mordiendo = new HashSet<PiranaPez>();
    float fase, radioOrb, velAng, wag;
    Vector3 prev;

    protected override void Awake()
    {
        base.Awake();
        fase = Random.Range(0f, 6.28f); radioOrb = Random.Range(1.1f, 3.0f);
        velAng = Random.Range(0.8f, 1.5f) * (Random.value < 0.5f ? 1f : -1f);
    }

    void Start()
    {
        if (ZonaLago.PecesIniciados >= ZonaLago.CupoPeces) { ZonaLago.Pendientes.Add(this); gameObject.SetActive(false); return; }
        ZonaLago.PecesIniciados++;
        prev = transform.position;
    }

    protected override void OnDisable() { mordiendo.Remove(this); base.OnDisable(); }

    protected override void AlIniciarMuerte() { mordiendo.Remove(this); }

    protected override void AlReaparecer()
    {
        if (banco != null) transform.position = banco.Centro + new Vector3(Random.Range(-1.5f, 1.5f), 0f, Random.Range(-1.5f, 1.5f));
        var p = transform.position; p.y = Mathf.Max(ZonaLago.Suelo(p) + 0.3f, ZonaLago.Nivel - 0.7f); transform.position = p;
        prev = p;
    }

    void Update()
    {
        if (muriendo || banco == null) return;
        BuscarJugador();
        float dt = Time.deltaTime;
        Vector3 pos = transform.position;
        bool atacar = Reacciona && ZonaLago.JugadorEnAgua && banco.Alertado;
        float nivel = ZonaLago.Nivel;

        if (!atacar)
        {
            mordiendo.Remove(this);
            fase += velAng * dt;
            Vector3 c = banco.Centro;
            Vector3 obj = c + new Vector3(Mathf.Cos(fase), 0, Mathf.Sin(fase)) * radioOrb;
            if (!ZonaLago.EnAgua(obj)) obj = Vector3.Lerp(obj, c, 0.7f);
            float suelo = ZonaLago.Suelo(obj);
            obj.y = Mathf.Clamp(nivel - 0.6f + Mathf.Sin(Time.time * 1.3f + fase * 3f) * 0.25f, suelo + 0.25f, nivel - 0.25f);
            pos = Vector3.Lerp(pos, obj, 1f - Mathf.Exp(-4f * dt));
        }
        else
        {
            Vector3 centro = jug.position + Vector3.up * 0.9f;
            bool tengo = mordiendo.Contains(this);
            if (!tengo && mordiendo.Count < maxMordiendo && Vector3.Distance(pos, centro) < 2.6f) { mordiendo.Add(this); tengo = true; }
            fase += dt * (tengo ? 5f : 2.5f);
            float ro = tengo ? 0.5f : 1.9f;
            Vector3 obj = centro + new Vector3(Mathf.Cos(fase), 0, Mathf.Sin(fase)) * ro + Vector3.up * (tengo ? Mathf.Sin(fase * 2f) * 0.2f : 0f);
            Vector3 dir = obj - pos;
            Vector3 np = pos + dir.normalized * Mathf.Min(dir.magnitude, velocidadPersecucion * dt);
            bool agua = ZonaLago.EnAgua(np);
            if (!agua && ZonaLago.DistOrilla(np, 3.3f) > 3.3f) np = pos;
            float suelo = ZonaLago.Suelo(np);
            if (agua) np.y = Mathf.Clamp(np.y, suelo + 0.2f, nivel - 0.2f);
            else np.y = suelo + 0.3f + Mathf.Abs(Mathf.Sin(Time.time * 9f + fase)) * 0.35f;
            pos = np;
            if (tengo && vj != null && !vj.Muerto) vj.RecibirDanio(danioPorSegundo * dt);
        }

        Vector3 v = pos - prev; prev = pos;
        transform.position = pos;
        if (v.sqrMagnitude > 1e-6f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(v.normalized), 10f * dt);
        wag += dt * (atacar ? 28f : 12f);
        if (cola != null) cola.localRotation = Quaternion.Euler(0, Mathf.Sin(wag) * 28f, 0);
    }
}
