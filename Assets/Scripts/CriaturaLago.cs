using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ---------- base de todas las criaturas del lago ----------
[RequireComponent(typeof(Vida))]
public abstract class CriaturaLago : MonoBehaviour
{
    public static readonly List<CriaturaLago> Todas = new List<CriaturaLago>();
    public float probDrop = 0.4f, tiempoReaparicion = 40f;

    protected Vida vida; protected Transform jug; protected Vida vj; protected bool muriendo;
    protected Vector3 escala0;
    Collider[] cols;
    ParticleSystem chispas;
    Renderer[] rends; Color[] baseCols; MaterialPropertyBlock mpb; float parpadeoHasta;

    protected bool Reacciona { get { return ZonaLago.JugadorDentro && jug != null && vj != null && !vj.Muerto; } }

    protected virtual void Awake()
    {
        vida = GetComponent<Vida>(); vida.destruirAlMorir = false;
        escala0 = transform.localScale;
        cols = GetComponentsInChildren<Collider>(true);
        mpb = new MaterialPropertyBlock();
        var l = new List<Renderer>();
        foreach (var r in GetComponentsInChildren<Renderer>(true)) if (r is MeshRenderer) l.Add(r);
        rends = l.ToArray(); baseCols = new Color[rends.Length];
        for (int i = 0; i < rends.Length; i++)
        {
            var m = rends[i].sharedMaterial;
            baseCols[i] = m != null && m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white;
        }
    }

    protected virtual void OnEnable()
    {
        if (!Todas.Contains(this)) Todas.Add(this);
        vida.AlMorir += AlMorir; vida.AlRecibirDanio += AlDanio;
        BuscarJugador(); IgnorarJugador();
    }

    protected virtual void OnDisable()
    {
        Todas.Remove(this);
        vida.AlMorir -= AlMorir; vida.AlRecibirDanio -= AlDanio;
    }

    protected void BuscarJugador()
    {
        if (jug != null) return;
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) { jug = p.transform; vj = p.GetComponent<Vida>(); }
    }

    void IgnorarJugador()
    {
        if (jug == null) return;
        var cc = jug.GetComponent<CharacterController>();
        if (cc == null) return;
        foreach (var c in GetComponentsInChildren<Collider>(true)) if (c != null && c.enabled) Physics.IgnoreCollision(cc, c, true);
    }

    // parpadeo rojo breve al recibir daño
    void AlDanio(float d) { parpadeoHasta = Time.time + 0.1f; Parpadeo(true); }

    void Parpadeo(bool on)
    {
        for (int i = 0; i < rends.Length; i++)
        {
            if (rends[i] == null) continue;
            if (on)
            {
                rends[i].GetPropertyBlock(mpb);
                mpb.SetColor("_BaseColor", Color.Lerp(baseCols[i], new Color(1f, 0.15f, 0.1f), 0.8f));
                rends[i].SetPropertyBlock(mpb);
            }
            else rends[i].SetPropertyBlock(null);
        }
    }

    protected virtual void LateUpdate()
    {
        if (parpadeoHasta > 0f && Time.time >= parpadeoHasta) { parpadeoHasta = 0f; Parpadeo(false); }
    }

    void AlMorir(Vida v)
    {
        if (muriendo) return;
        muriendo = true;
        StartCoroutine(Morir());
    }

    protected virtual void AlIniciarMuerte() { }

    protected virtual IEnumerator AnimMuerte()
    {
        float t = 0f;
        while (t < 0.5f)
        {
            t += Time.deltaTime;
            transform.localScale = escala0 * Mathf.Lerp(1f, 0.05f, t / 0.5f);
            yield return null;
        }
    }

    IEnumerator Morir()
    {
        Parpadeo(false); parpadeoHasta = 0f;
        AlIniciarMuerte();
        foreach (var c in cols) if (c != null) c.enabled = false;
        GestorCriaturas.Soltar(DondeSoltar(), probDrop, true);
        yield return StartCoroutine(AnimMuerte());
        transform.localScale = escala0;
        if (ZonaLago.Instancia != null) ZonaLago.Instancia.Programar(this);
        gameObject.SetActive(false);
    }

    protected virtual Vector3 DondeSoltar() { return transform.position; }

    protected virtual void AlReaparecer() { }

    public void Reaparecer()
    {
        vida.Revivir(); muriendo = false;
        transform.localScale = escala0;
        foreach (var c in cols) if (c != null) c.enabled = true;
        AlReaparecer();
        gameObject.SetActive(true);
    }


}
