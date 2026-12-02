using System.Collections.Generic;
using UnityEngine;

public static class EnemigosUtil
{
    public static float Suelo(Vector3 p)
    {
        var t = Terrain.activeTerrain;
        if (t == null) return 0f;
        return t.SampleHeight(p) + t.transform.position.y;
    }

    public static Transform BuscarJugador(out Vida vida)
    {
        vida = null;
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p == null) return null;
        vida = p.GetComponent<Vida>();
        return p.transform;
    }

    public static void Sonido(AudioClip c, Vector3 pos, float vol)
    {
        if (c != null) AudioSource.PlayClipAtPoint(c, pos, vol);
    }

    static readonly Dictionary<string, Material> cacheMat = new Dictionary<string, Material>();
    public static Material Mat(Color c, float emi = 0f)
    {
        string k = c.ToString("F2") + emi.ToString("F1");
        Material m;
        if (cacheMat.TryGetValue(k, out m) && m != null) return m;
        m = EfectosRuntime.MatLit(c, 0.25f, 0f, c, emi);
        cacheMat[k] = m; return m;
    }
    public static Material MatUnico(Color c, float emi) { return EfectosRuntime.MatLit(c, 0.25f, 0f, c, emi); }

    public static GameObject Prim(PrimitiveType tipo, Transform padre, Vector3 pos, Vector3 esc, Material m, bool colision = false)
    {
        var g = GameObject.CreatePrimitive(tipo);
        if (!colision) { var c = g.GetComponent<Collider>(); if (c != null) Object.Destroy(c); }
        g.transform.SetParent(padre, false);
        g.transform.localPosition = pos; g.transform.localScale = esc;
        g.GetComponent<Renderer>().sharedMaterial = m;
        return g;
    }

    // Punto plano, sobre tierra firme, a una distancia dada
    public static bool PuntoLibre(Vector3 p)
    {
        if (Mathf.Abs(p.x) > 94f || Mathf.Abs(p.z) > 94f) return false;
        float h = Suelo(p);
        if (h < 2.8f) return false;
        var t = Terrain.activeTerrain;
        if (t != null)
        {
            var td = t.terrainData; var tp = t.transform.position;
            if (td.GetSteepness((p.x - tp.x) / td.size.x, (p.z - tp.z) / td.size.z) > 28f) return false;
        }
        foreach (var c in Physics.OverlapSphere(new Vector3(p.x, h + 1f, p.z), 0.7f, ~0, QueryTriggerInteraction.Ignore))
            if (!(c is TerrainCollider)) return false;
        return true;
    }
}

// Guarida que genera enemigos de un tipo. Se puede destruir a disparos.
public class NidoEnemigos : MonoBehaviour
{
    public enum Tipo { Vigia, Escupidor }
    public Tipo tipo = Tipo.Escupidor;
    public int maxVivos = 2;
    public float tiempoReaparicion = 28f;
    public float radioActivacion = 55f;
    public float vidaNido = 160f;

    public bool Vivo { get { return vida != null && !vida.Muerto; } }

    Vida vida; Transform jugador; Vida vJug;
    readonly List<GameObject> vivos = new List<GameObject>();
    float sigSpawn, fase;
    bool inicial;
    Light luz; Material matNucleo; Color color; Transform nucleo;
    Collider colNucleo;

    void Start()
    {
        color = tipo == Tipo.Vigia ? new Color(0.7f, 0.3f, 1f) : new Color(0.5f, 1f, 0.2f);
        Construir();
        vida = gameObject.AddComponent<Vida>();
        vida.vidaMax = vida.vida = vidaNido; vida.destruirAlMorir = false; vida.regeneracionPorSegundo = 0f;
        vida.AlMorir += AlDestruir;
        fase = Random.value * 6f;
        sigSpawn = 0f;
    }

    void Construir()
    {
        var roca = EnemigosUtil.Mat(new Color(0.16f, 0.14f, 0.15f), 0f);
        var baseG = EnemigosUtil.Prim(PrimitiveType.Sphere, transform, new Vector3(0, 0.3f, 0), new Vector3(4.2f, 1.4f, 4.2f), roca);
        for (int i = 0; i < 7; i++)
        {
            float a = i / 7f * Mathf.PI * 2f + 0.3f;
            var e = EnemigosUtil.Prim(PrimitiveType.Cube, transform, new Vector3(Mathf.Sin(a) * 1.7f, 1.0f, Mathf.Cos(a) * 1.7f), new Vector3(0.35f, 2.0f + (i % 3) * 0.5f, 0.35f), roca);
            e.transform.localRotation = Quaternion.Euler(Mathf.Cos(a) * 18f, 0, -Mathf.Sin(a) * 18f);
        }
        matNucleo = EnemigosUtil.Mat(color, 2.2f);
        var n = EnemigosUtil.Prim(PrimitiveType.Sphere, transform, new Vector3(0, 1.5f, 0), Vector3.one * 1.3f, matNucleo, true);
        nucleo = n.transform; colNucleo = n.GetComponent<Collider>();
        EfectosRuntime.Continuo(transform, Vector3.up * 1.6f, color, new Color(color.r, color.g, color.b, 0f), 2.5f, 0.2f, 1.5f, 2.0f, true, 0.5f);
    }

    void Update()
    {
        if (!Vivo) return;
        float k = 0.6f + 0.4f * Mathf.Sin(Time.time * 2.2f + fase);
        if (nucleo != null) nucleo.localScale = Vector3.one * (1.25f + 0.1f * k);

        if (jugador == null) jugador = EnemigosUtil.BuscarJugador(out vJug);
        if (jugador == null || !EstadoJuego.misionAceptada) return;
        float d = Vector3.Distance(jugador.position, transform.position);
        if (d > radioActivacion) return;

        vivos.RemoveAll(g => g == null);
        if (vivos.Count >= maxVivos) { sigSpawn = 0f; return; }
        if (sigSpawn <= 0f) sigSpawn = Time.time + (inicial ? tiempoReaparicion : 0.1f);
        if (Time.time < sigSpawn) return;
        sigSpawn = 0f; inicial = true;
        Generar();
    }

    void Generar()
    {
        for (int i = 0; i < 12; i++)
        {
            float a = Random.value * 6.283f; float r = Random.Range(3.5f, 6f);
            Vector3 p = transform.position + new Vector3(Mathf.Sin(a) * r, 0, Mathf.Cos(a) * r);
            if (tipo == Tipo.Escupidor && !EnemigosUtil.PuntoLibre(p)) continue;
            p.y = EnemigosUtil.Suelo(p);
            GameObject g = tipo == Tipo.Vigia ? VigiaAlado.Crear(p + Vector3.up * 3f, transform.position) : EscupidorAcido.Crear(p, transform.position);
            vivos.Add(g);
            EfectosRuntime.Rafaga(p + Vector3.up * 1f, color, new Color(color.r, color.g, color.b, 0f), 18, 0.25f, 3f, 0.7f, true);
            return;
        }
    }

    void AlDestruir(Vida v)
    {
        if (colNucleo != null) colNucleo.enabled = false;
        if (nucleo != null) nucleo.gameObject.SetActive(false);
        transform.localScale = new Vector3(1f, 0.55f, 1f);
        EfectosRuntime.Rafaga(transform.position + Vector3.up * 1.5f, color, Color.white, 60, 0.35f, 7f, 1f, true, 1f, 1f);
        EnemigosUtil.Sonido(EfectosRuntime.Estruendo(), transform.position, 0.9f);
        if (InventarioArmas.Instancia != null) InventarioArmas.Instancia.Mensaje("Nido destruido", 2.5f);
        foreach (var g in vivos) if (g != null) { var vv = g.GetComponent<Vida>(); if (vv != null) vv.RecibirDanio(9999f); }
    }
}
