using System.Collections;
using UnityEngine;

// Utilidades compartidas de las criaturas con vida (materiales/mallas runtime, drops y plantilla de botiquín pequeño).
public class GestorCriaturas : MonoBehaviour
{
    public static GestorCriaturas Instancia;
    public GameObject plantillaBotiquin;

    static Material mFondo, mRelleno, mChispa;
    static Mesh quad, quadIzq;

    void Awake() { Instancia = this; if (plantillaBotiquin != null) plantillaBotiquin.SetActive(false); }

    static Material Unlit(Color c, bool transp)
    {
        var sh = Shader.Find("Universal Render Pipeline/Unlit"); if (sh == null) sh = Shader.Find("Sprites/Default");
        var m = new Material(sh); m.SetColor("_BaseColor", c); m.color = c;
        if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
        if (transp)
        {
            m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetFloat("_SrcBlend", 5); m.SetFloat("_DstBlend", 10); m.SetFloat("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = 3000;
        }
        return m;
    }

    public static Material Fondo { get { if (mFondo == null) mFondo = Unlit(new Color(0.05f, 0.05f, 0.05f, 0.75f), true); return mFondo; } }
    public static Material Relleno { get { if (mRelleno == null) mRelleno = Unlit(new Color(0.9f, 0.25f, 0.2f, 1f), false); return mRelleno; } }
    public static Material Chispa { get { if (mChispa == null) mChispa = Unlit(new Color(1f, 0.45f, 0.35f, 1f), true); return mChispa; } }

    // quad unitario; centrado o con el pivote a la izquierda (para la barra de relleno)
    public static Mesh Quad(bool izquierda)
    {
        if (izquierda) { if (quadIzq == null) quadIzq = Crear(0f, 1f); return quadIzq; }
        if (quad == null) quad = Crear(-0.5f, 0.5f);
        return quad;
    }

    static Mesh Crear(float x0, float x1)
    {
        var m = new Mesh();
        m.vertices = new[] { new Vector3(x0, -0.5f, 0), new Vector3(x1, -0.5f, 0), new Vector3(x1, 0.5f, 0), new Vector3(x0, 0.5f, 0) };
        m.triangles = new[] { 0, 2, 1, 0, 3, 2 };
        m.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
        m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }

    // 30 %: cristal recogible o botiquín pequeño (+15 vida)
    public static void Soltar(Vector3 pos, float prob, bool agua = false)
    {
        if (Random.value > prob) return;
        var t = Terrain.activeTerrain;
        float suelo = t != null ? t.SampleHeight(pos) + t.transform.position.y : pos.y;
        if (!agua) suelo = Mathf.Max(suelo, 2.4f);
        bool cristal = Random.value < 0.5f;
        var tormenta = TormentaCristales.Instancia;
        if (cristal && tormenta != null && tormenta.plantilla != null)
        {
            var go = Instantiate(tormenta.plantilla, new Vector3(pos.x, Mathf.Max(pos.y, suelo), pos.z), Quaternion.identity);
            go.name = "CristalDrop"; go.SetActive(true);
            var c = go.GetComponent<CristalTormenta>();
            if (c != null) { c.destinoY = suelo; c.vida = 90f; c.sinLuz = true; c.matEfecto = tormenta.matEfecto; }
            return;
        }
        if (Instancia != null && Instancia.plantillaBotiquin != null)
        {
            var b = Instantiate(Instancia.plantillaBotiquin, new Vector3(pos.x, suelo + 0.5f, pos.z), Quaternion.identity);
            b.name = "BotiquinPequeno"; b.SetActive(true);
        }
    }
}

[RequireComponent(typeof(Vida))]
public class CriaturaVida : MonoBehaviour
{
    public enum Tipo { Medusa, MedusaGrande, Bicho }
    public Tipo tipo;
    public float tiempoReaparicion = 30f, distMinReaparicion = 30f, probDrop = 0.3f;

    Vida vida; Renderer[] rends; Collider[] cols; Color[] baseCols; MaterialPropertyBlock mpb;
    Medusa med; MedusaFlotante medG; Criatura bicho;
    Transform jug; Vida vj;
    ParticleSystem chispas;
    GameObject barra; Transform relleno;
    float parpadeoHasta, barraHasta, sigMordisco, lungeHasta, alturaBarra, alt0;
    bool muriendo, parpadeando;
    Vector3 escala0;

    void Awake()
    {
        vida = GetComponent<Vida>(); vida.destruirAlMorir = false;
        med = GetComponent<Medusa>(); medG = GetComponent<MedusaFlotante>(); bicho = GetComponent<Criatura>();
        escala0 = transform.localScale;
        var lista = new System.Collections.Generic.List<Renderer>();
        foreach (var r in GetComponentsInChildren<Renderer>(true)) if (r is MeshRenderer || r is SkinnedMeshRenderer) lista.Add(r);
        rends = lista.ToArray();
        baseCols = new Color[rends.Length];
        for (int i = 0; i < rends.Length; i++)
        {
            var m = rends[i].sharedMaterial;
            baseCols[i] = m != null && m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : (m != null && m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white);
        }
        cols = GetComponentsInChildren<Collider>(true);
        mpb = new MaterialPropertyBlock();

        Bounds b = new Bounds(transform.position, Vector3.zero); bool f = false;
        foreach (var r in rends) { if (!f) { b = r.bounds; f = true; } else b.Encapsulate(r.bounds); }
        alturaBarra = b.max.y - transform.position.y + 0.4f;

        // destello de partículas (máx 8)
        var go = new GameObject("ChispasDanio"); go.transform.SetParent(transform, false); go.transform.position = b.center;
        chispas = go.AddComponent<ParticleSystem>(); chispas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var mm = chispas.main; mm.playOnAwake = false; mm.loop = false; mm.duration = 0.5f; mm.startLifetime = 0.4f; mm.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3f);
        mm.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.15f); mm.maxParticles = 8; mm.gravityModifier = 0.5f; mm.simulationSpace = ParticleSystemSimulationSpace.World;
        mm.startColor = new Color(1f, 0.45f, 0.35f, 1f);
        var em = chispas.emission; em.enabled = false;
        var sh = chispas.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.25f;
        var col = chispas.colorOverLifetime; col.enabled = true; var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(1f, 0), new GradientAlphaKey(0f, 1) }); col.color = g;
        var pr = go.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = GestorCriaturas.Chispa; pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    void OnEnable() { vida.AlRecibirDanio += AlDanio; vida.AlMorir += AlMorir; }
    void OnDisable() { vida.AlRecibirDanio -= AlDanio; vida.AlMorir -= AlMorir; }
    void OnDestroy() { if (barra != null) Destroy(barra); }

    void BuscarJugador()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) { jug = p.transform; vj = p.GetComponent<Vida>(); }
    }

    // ---------- reacción al daño ----------
    void AlDanio(float d)
    {
        parpadeoHasta = Time.time + 0.1f; barraHasta = Time.time + 3f;
        if (chispas != null) chispas.Emit(6);
        if (jug == null) BuscarJugador();
        Vector3 lejos = jug != null ? transform.position - jug.position : transform.forward; lejos.y = 0;
        lejos = lejos.sqrMagnitude > 0.001f ? lejos.normalized : transform.forward;
        if (tipo == Tipo.Medusa && med != null) med.Huir(lejos, 3f);
        else if (tipo == Tipo.MedusaGrande && medG != null) medG.Huir(lejos, 3f);
        else if (tipo == Tipo.Bicho && bicho != null) bicho.huirHasta = Time.time + 4f;
    }

    void Parpadeo(bool on)
    {
        for (int i = 0; i < rends.Length; i++)
        {
            if (rends[i] == null) continue;
            if (on)
            {
                rends[i].GetPropertyBlock(mpb);
                var c = Color.Lerp(baseCols[i], new Color(1f, 0.1f, 0.1f, baseCols[i].a), 0.85f);
                mpb.SetColor("_BaseColor", c); mpb.SetColor("_Color", c);
                rends[i].SetPropertyBlock(mpb);
            }
            else rends[i].SetPropertyBlock(null);
        }
    }

    void Update()
    {
        if (muriendo) return;
        if (jug == null) BuscarJugador();

        if (parpadeoHasta > 0f)
        {
            if (Time.time < parpadeoHasta) { if (!parpadeando) { parpadeando = true; Parpadeo(true); } }
            else { parpadeoHasta = 0f; parpadeando = false; Parpadeo(false); }
        }

        // bicho acorralado: se defiende con un mordisco de 5
        if (tipo == Tipo.Bicho && bicho != null && jug != null && vj != null && !vj.Muerto && bicho.Acorralado && Time.time >= sigMordisco)
        {
            Vector3 d = jug.position - transform.position; d.y = 0;
            if (d.magnitude < 2.2f)
            {
                sigMordisco = Time.time + 1.2f; lungeHasta = Time.time + 0.2f;
                vj.RecibirDanio(5f);
                if (InventarioArmas.Instancia != null) InventarioArmas.Instancia.Mensaje("¡La criatura te ha mordido! -5", 1.2f);
            }
        }
        if (Time.time < lungeHasta) transform.localScale = escala0 * (1f + 0.25f * Mathf.Sin((lungeHasta - Time.time) / 0.2f * Mathf.PI));
        else if (transform.localScale != escala0) transform.localScale = escala0;
    }

    // ---------- barra de vida ----------
    void CrearBarra()
    {
        barra = new GameObject("BarraVida_" + name);
        var fondo = new GameObject("Fondo"); fondo.transform.SetParent(barra.transform, false); fondo.transform.localScale = new Vector3(1.0f, 0.13f, 1f);
        fondo.AddComponent<MeshFilter>().sharedMesh = GestorCriaturas.Quad(false); var rf = fondo.AddComponent<MeshRenderer>(); rf.sharedMaterial = GestorCriaturas.Fondo; rf.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var rel = new GameObject("Relleno"); rel.transform.SetParent(barra.transform, false); rel.transform.localPosition = new Vector3(-0.5f, 0, -0.01f); relleno = rel.transform;
        rel.AddComponent<MeshFilter>().sharedMesh = GestorCriaturas.Quad(true); var rr = rel.AddComponent<MeshRenderer>(); rr.sharedMaterial = GestorCriaturas.Relleno; rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    void LateUpdate()
    {
        bool ver = !muriendo && Time.time < barraHasta && jug != null && Vector3.Distance(jug.position, transform.position) < 20f && Camera.main != null;
        if (!ver) { if (barra != null && barra.activeSelf) barra.SetActive(false); return; }
        if (barra == null) CrearBarra();
        if (!barra.activeSelf) barra.SetActive(true);
        barra.transform.position = transform.position + Vector3.up * alturaBarra;
        barra.transform.rotation = Camera.main.transform.rotation;
        float k = Mathf.Clamp01(vida.vida / vida.vidaMax);
        relleno.localScale = new Vector3(Mathf.Max(0.001f, k), 0.1f, 1f);
    }

    // ---------- muerte y reaparición ----------
    void AlMorir(Vida v)
    {
        if (muriendo) return;
        muriendo = true;
        StartCoroutine(Morir());
    }

    void Comportamientos(bool on)
    {
        if (med != null) med.enabled = on;
        if (medG != null) medG.enabled = on;
        if (bicho != null) bicho.enabled = on;
        foreach (var c in cols) if (c != null) c.enabled = on;
    }

    IEnumerator Morir()
    {
        Parpadeo(false); parpadeando = false;
        var t = Terrain.activeTerrain;
        float suelo = t != null ? t.SampleHeight(transform.position) + t.transform.position.y : 0f;
        alt0 = Mathf.Max(1.2f, transform.position.y - suelo);
        Comportamientos(false);
        if (barra != null) barra.SetActive(false);
        GestorCriaturas.Soltar(transform.position, probDrop);

        float tt = 0f; Vector3 s0 = escala0;
        while (tt < 0.5f)
        {
            tt += Time.deltaTime; float k = Mathf.Clamp01(tt / 0.5f);
            if (tipo == Tipo.Bicho) transform.localScale = new Vector3(s0.x * (1f + 0.4f * k), s0.y * Mathf.Lerp(1f, 0.08f, k), s0.z * (1f + 0.4f * k));   // se aplasta
            else transform.localScale = s0 * Mathf.Lerp(1f, 0.02f, k);                                                                                       // se encoge
            yield return null;
        }
        transform.localScale = escala0;
        var g = GestorCriaturas.Instancia;
        if (g != null) g.StartCoroutine(Reaparecer());
        gameObject.SetActive(false);
    }

    IEnumerator Reaparecer()
    {
        yield return new WaitForSeconds(tiempoReaparicion);
        Vector3 p;
        while (true)
        {
            if (jug == null) BuscarJugador();
            Vector3 evitar = jug != null ? jug.position : Vector3.zero;
            if (Acechador.BuscarPunto(evitar, distMinReaparicion, out p)) break;
            yield return new WaitForSeconds(2f);
        }
        if (tipo == Tipo.Medusa && med != null) med.Origen = p + Vector3.up * alt0;
        else if (tipo == Tipo.MedusaGrande && medG != null) medG.Centro = new Vector3(p.x, 0f, p.z);
        else if (tipo == Tipo.Bicho && bicho != null) { transform.position = p + Vector3.up * bicho.alturaCuerpo; bicho.huirHasta = 0f; }
        transform.localScale = escala0;
        vida.Revivir();
        muriendo = false; parpadeoHasta = 0f; barraHasta = 0f;
        gameObject.SetActive(true);
        Comportamientos(true);
    }
}
