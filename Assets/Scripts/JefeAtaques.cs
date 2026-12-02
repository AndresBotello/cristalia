using System.Collections;
using UnityEngine;

public class ProyectilLava : MonoBehaviour
{
    Vector3 ini, fin; float vel, danio, dur, t, arco; Transform jugador; Vida vidaJ; Transform dueno;
    float tiempoPozo, dpsPozo, radioPozo; Material mat; bool listo;
    public static readonly Color Naranja = new Color(255f / 255f, 110f / 255f, 30f / 255f, 1f);

    public static ProyectilLava Lanzar(Vector3 origen, Vector3 destino, float velocidad, float dano, Transform jug, Transform duenoT,
        float tPozo, float dps, float rPozo)
    {
        if (JefeFx.Activos >= JefeFx.TopeActivos) return null;
        var g = new GameObject("ProyectilLava");
        g.transform.position = origen;
        var mat = JefeFx.MatBrillo(Naranja, Naranja, 1.0f);
        var vis = JefeFx.Visual("Esfera", JefeFx.Esfera(), mat, g.transform);
        vis.transform.localScale = Vector3.one * 1.1f;
        var p = g.AddComponent<ProyectilLava>();
        p.ini = origen; p.fin = destino; p.vel = velocidad; p.danio = dano; p.jugador = jug; p.dueno = duenoT;
        p.vidaJ = jug != null ? jug.GetComponent<Vida>() : null;
        p.tiempoPozo = tPozo; p.dpsPozo = dps; p.radioPozo = rPozo; p.mat = mat;
        float d = Vector3.Distance(new Vector3(origen.x, 0, origen.z), new Vector3(destino.x, 0, destino.z));
        p.dur = Mathf.Max(0.25f, d / Mathf.Max(1f, velocidad));
        p.arco = Mathf.Clamp(d * 0.08f, 0.6f, 2.5f);
        p.listo = true; JefeFx.Activos++;
        return p;
    }

    void Update()
    {
        if (!listo) return;
        Vector3 ant = transform.position;
        t += Time.deltaTime;
        float k = Mathf.Clamp01(t / dur);
        Vector3 pos = Vector3.Lerp(ini, fin, k);
        pos.y += 4f * arco * k * (1f - k);
        transform.position = pos;

        if (jugador != null && vidaJ != null && !vidaJ.Muerto &&
            Vector3.Distance(pos, jugador.position + Vector3.up * 0.9f) < 1.1f)
        {
            vidaJ.RecibirDanio(danio);
            Terminar(new Vector3(pos.x, JefeFx.Suelo(pos), pos.z));
            return;
        }
        Vector3 dir = pos - ant;
        if (dir.sqrMagnitude > 0.0001f)
        {
            var hs = Physics.RaycastAll(ant, dir.normalized, dir.magnitude + 0.3f, ~0, QueryTriggerInteraction.Ignore);
            foreach (var h in hs)
            {
                if (h.collider is TerrainCollider) continue;
                if (dueno != null && h.collider.transform.IsChildOf(dueno)) continue;
                if (jugador != null && h.collider.transform.IsChildOf(jugador)) continue;
                if (h.collider.GetComponentInParent<ProyectilLava>() != null) continue;
                Terminar(new Vector3(h.point.x, JefeFx.Suelo(h.point), h.point.z));
                return;
            }
        }
        if (k >= 1f) Terminar(new Vector3(pos.x, JefeFx.Suelo(pos), pos.z));
    }

    void Terminar(Vector3 suelo)
    {
        listo = false;
        PozoFuego.Crear(suelo, radioPozo, tiempoPozo, dpsPozo, jugador);
        JefeAtaques.Chispas(suelo + Vector3.up * 0.3f, Naranja, 14);
        JefeFx.Activos = Mathf.Max(0, JefeFx.Activos - 1);
        if (mat != null) Destroy(mat);
        Destroy(gameObject);
    }

    void OnDestroy()
    {
        if (listo) JefeFx.Activos = Mathf.Max(0, JefeFx.Activos - 1);
    }
}

public class PozoFuego : MonoBehaviour
{
    float radio, dur, dps, t; Transform jugador; Vida vidaJ; Material mat; bool cuenta;
    public static int Cuantos;

    public static PozoFuego Crear(Vector3 centro, float diametro, float duracion, float dps, Transform jug)
    {
        if (JefeFx.Activos >= JefeFx.TopeActivos) return null;
        var mesh = JefeFx.Sector(1f, 360f, 24);
        var mat = new Material(JefeFx.MatTransparente(new Color(1f, 0.43f, 0.12f, 0.6f), 1.0f));
        var g = JefeFx.Visual("PozoFuego", mesh, mat);
        float r = diametro * 0.5f;
        g.transform.position = new Vector3(centro.x, 0, centro.z);
        g.transform.localScale = new Vector3(r, 1f, r);
        JefeFx.AjustarARelieve(mesh, g.transform.position, Quaternion.identity, g.transform.localScale, 0.12f);
        var p = g.AddComponent<PozoFuego>();
        p.radio = r; p.dur = duracion; p.dps = dps; p.jugador = jug; p.mat = mat;
        p.vidaJ = jug != null ? jug.GetComponent<Vida>() : null;
        p.cuenta = true; JefeFx.Activos++;
        var ps = JefeAtaques.Llamas(g.transform, r);
        return p;
    }

    void Update()
    {
        t += Time.deltaTime;
        float fade = Mathf.Clamp01((dur - t) / 0.8f);
        float pulso = 0.85f + 0.15f * Mathf.Sin(t * 8f);
        JefeFx.Color(mat, new Color(1f, 0.43f * pulso, 0.12f, 0.6f * fade));
        if (jugador != null && vidaJ != null && !vidaJ.Muerto && t < dur)
        {
            Vector3 d = jugador.position - transform.position; d.y = 0;
            float h = jugador.position.y - JefeFx.Suelo(jugador.position);
            if (d.magnitude < radio && h < 1.2f) vidaJ.RecibirDanio(dps * Time.deltaTime);
        }
        if (t >= dur) Destroy(gameObject);
    }

    void OnDestroy()
    {
        if (cuenta) JefeFx.Activos = Mathf.Max(0, JefeFx.Activos - 1);
        var mf = GetComponent<MeshFilter>();
        if (mf != null && mf.sharedMesh != null) Destroy(mf.sharedMesh);
        if (mat != null) Destroy(mat);
    }
}

public static class JefeAtaques
{
    static Material matParticula;

    static Material MatPart()
    {
        if (matParticula == null)
        {
            var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            matParticula = new Material(sh);
            matParticula.SetColor("_BaseColor", Color.white);
            matParticula.SetFloat("_Surface", 1f); matParticula.SetFloat("_Blend", 1f);
            matParticula.SetFloat("_SrcBlend", 5f); matParticula.SetFloat("_DstBlend", 1f); matParticula.SetFloat("_ZWrite", 0f);
            matParticula.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            matParticula.renderQueue = 3000;
        }
        return matParticula;
    }

    // Rafaga de chispas (maximo 25 particulas).
    public static void Chispas(Vector3 pos, Color c, int n)
    {
        n = Mathf.Min(n, 25);
        var g = new GameObject("ChispasJefe"); g.transform.position = pos;
        var ps = g.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main; main.duration = 0.5f; main.loop = false; main.startLifetime = 0.7f; main.startSpeed = 6f;
        main.startSize = 0.25f; main.startColor = c; main.maxParticles = 25; main.gravityModifier = 1.2f;
        var em = ps.emission; em.enabled = false;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.3f;
        var rd = g.GetComponent<ParticleSystemRenderer>(); rd.sharedMaterial = MatPart();
        ps.Emit(n);
        Object.Destroy(g, 1.5f);
    }

    // Llamas suaves sobre un charco (maximo 12 particulas).
    public static ParticleSystem Llamas(Transform padre, float radio)
    {
        var g = new GameObject("Llamas"); g.transform.SetParent(padre, false);
        g.transform.localPosition = new Vector3(0, 0.3f, 0);
        var ps = g.AddComponent<ParticleSystem>();
        var main = ps.main; main.loop = true; main.startLifetime = 0.8f; main.startSpeed = 0.8f; main.startSize = 0.45f;
        main.startColor = new Color(1f, 0.45f, 0.1f, 0.8f); main.maxParticles = 12; main.gravityModifier = -0.2f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var em = ps.emission; em.rateOverTime = 12f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = radio * 0.8f; sh.rotation = new Vector3(-90, 0, 0);
        var rd = g.GetComponent<ParticleSystemRenderer>(); rd.sharedMaterial = MatPart();
        return ps;
    }

    // Explosion de zona de fuego: disco que se expande y chispas.
    public static IEnumerator Explosion(Vector3 centro, float radio)
    {
        var mesh = JefeFx.Sector(1f, 360f, 24);
        var mat = JefeFx.MatTransparente(new Color(1f, 0.43f, 0.12f, 0.7f), 1.0f);
        var g = JefeFx.Visual("ExplosionZona", mesh, mat);
        g.transform.position = new Vector3(centro.x, 0, centro.z);
        g.transform.localScale = new Vector3(radio, 1f, radio);
        JefeFx.AjustarARelieve(mesh, g.transform.position, Quaternion.identity, g.transform.localScale, 0.3f);
        Chispas(new Vector3(centro.x, JefeFx.Suelo(centro) + 0.6f, centro.z), new Color(1f, 0.45f, 0.1f), 20);
        float t = 0f;
        while (t < 0.35f)
        {
            t += Time.deltaTime;
            float k = t / 0.35f;
            g.transform.localScale = new Vector3(radio * Mathf.Lerp(0.6f, 1f, k), 1f, radio * Mathf.Lerp(0.6f, 1f, k));
            JefeFx.Color(mat, new Color(1f, 0.43f, 0.12f, 0.7f * (1f - k)));
            yield return null;
        }
        Object.Destroy(mesh); Object.Destroy(mat); Object.Destroy(g);
    }
}
