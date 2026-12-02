using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CristalEscudo : MonoBehaviour
{
    public Vida vida; public Material mat;
}

// Habilidades, brillo, escudo e invocaciones del Guardian.
public partial class Guardian
{
    [Header("Invocados")]
    public float vidaInvocado = 40f;
    public float escalaInvocado = 0.65f;

    bool cargandoRayo, escudoUsado;
    float brilloActual = 1f;
    Light luzDestello;
    readonly List<Vida> invocados = new List<Vida>();

    // ---------- brillo de ojos y grietas ----------
    struct MatBrillo { public Material m; public Color baseE; }
    readonly List<MatBrillo> brillos = new List<MatBrillo>();
    float brilloAplicado = -1f;

    void PrepararBrillo()
    {
        brillos.Clear();
        var lomo = transform.Find("Visual/Costra");
        var lista = new List<Renderer>();
        if (lomo != null) lista.AddRange(lomo.GetComponentsInChildren<Renderer>(true));
        if (cabeza != null)
            foreach (var r in cabeza.GetComponentsInChildren<Renderer>(true))
                if (r.name.StartsWith("Ojo")) lista.Add(r);
        foreach (var r in lista)
        {
            var ms = r.materials;   // instancias propias (no tocan el asset)
            foreach (var m in ms)
                if (m != null && m.HasProperty("_EmissionColor")) brillos.Add(new MatBrillo { m = m, baseE = m.GetColor("_EmissionColor") });
        }
    }

    void ActualizarBrillo(float dt)
    {
        float obj = 1f;
        if (faseActual >= 3) obj = Mathf.Min(brilloMaxFuria, 1.1f + 0.1f * Mathf.Sin(Time.time * 5f));
        if (cargandoRayo) obj = brilloMaxFuria;
        brilloActual = Mathf.MoveTowards(brilloActual, obj, dt * 1.5f);
        if (Mathf.Abs(brilloActual - brilloAplicado) < 0.002f) return;
        brilloAplicado = brilloActual;
        foreach (var b in brillos)
        {
            if (b.m == null) continue;
            Color e = b.baseE * brilloActual;
            float mx = Mathf.Max(e.r, Mathf.Max(e.g, e.b));
            if (mx > JefeFx.EmisionMax) e *= JefeFx.EmisionMax / mx;
            b.m.SetColor("_EmissionColor", e);
        }
    }

    // ---------- destello al cambiar de fase ----------
    void PrepararDestello()
    {
        var g = new GameObject("LuzDestello"); g.transform.SetParent(transform, false);
        g.transform.localPosition = new Vector3(0, 3.5f, 1.5f);
        luzDestello = g.AddComponent<Light>();
        luzDestello.type = LightType.Point; luzDestello.color = new Color(1f, 0.6f, 0.3f);
        luzDestello.intensity = 0f; luzDestello.range = 8f; luzDestello.shadows = LightShadows.None; luzDestello.enabled = false;
    }

    IEnumerator Destello()
    {
        if (luzDestello == null) yield break;
        luzDestello.enabled = true; luzDestello.range = 8f;
        float t = 0f;
        while (t < 0.6f)
        {
            t += Time.deltaTime;
            luzDestello.intensity = 1.5f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.6f));
            yield return null;
        }
        luzDestello.intensity = 0f; luzDestello.enabled = false;
    }

    IEnumerator Esperar(float seg, bool mirar)
    {
        mirarJugador = mirar; anticipando = true;
        float t = 0f;
        while (t < seg) { t += Time.deltaTime; yield return null; }
        anticipando = false;
    }

    // ---------- utilidades de posicion ----------
    bool PuntoLibre(Vector3 p)
    {
        if (Mathf.Abs(p.x) > limiteMapa - 1f || Mathf.Abs(p.z) > limiteMapa - 1f) return false;
        if (Suelo(p) < 2.5f) return false;
        foreach (var c in Physics.OverlapSphere(new Vector3(p.x, Suelo(p) + 2.2f, p.z), radioCuerpo * 1.2f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (c is TerrainCollider) continue;
            if (c.transform.IsChildOf(transform)) continue;
            if (jugador != null && c.transform.IsChildOf(jugador)) continue;
            if (c.GetComponentInParent<CristalEscudo>() != null || c.GetComponentInParent<Acechador>() != null) continue;
            return false;
        }
        return true;
    }

    Vector3 ObjetivoLibre(Vector3 p)
    {
        p.x = Mathf.Clamp(p.x, -limiteMapa + 2f, limiteMapa - 2f); p.z = Mathf.Clamp(p.z, -limiteMapa + 2f, limiteMapa - 2f);
        for (int i = 0; i < 10; i++)
        {
            if (PuntoLibre(p)) break;
            p = Vector3.MoveTowards(p, transform.position, 2f);
        }
        p.y = Suelo(p);
        return p;
    }

    Vector3 ClampMapa(Vector3 p)
    {
        p.x = Mathf.Clamp(p.x, -limiteMapa, limiteMapa); p.z = Mathf.Clamp(p.z, -limiteMapa, limiteMapa);
        p.y = Suelo(p);
        return p;
    }

    bool Aereo(Transform j) { return j.position.y - Suelo(j.position) > 0.45f; }

    Vector3 Boca()
    {
        Vector3 b = cabeza != null ? cabeza.position : transform.position + Vector3.up * 3f;
        return b + transform.forward * 1.8f + Vector3.up * 0.2f;
    }

    // ---------- a) Salto con onda de choque ----------
    IEnumerator Salto()
    {
        if (jugador == null) yield break;
        Vector3 atras = transform.position - jugador.position; atras.y = 0;
        atras = atras.sqrMagnitude < 0.01f ? -transform.forward : atras.normalized;
        Vector3 obj = ObjetivoLibre(jugador.position + atras * 4.6f);   // cae junto al Jugador, no encima
        JefeFx.Aviso(obj, radioOnda, tiempoAviso);
        yield return StartCoroutine(Esperar(tiempoAviso, true));
        mirarJugador = false;
        Vector3 ini = transform.position;
        float dur = Mathf.Max(0.4f, duracionSalto), tt = 0f;
        while (tt < dur)
        {
            tt += Time.deltaTime;
            float k = Mathf.Clamp01(tt / dur);
            Vector3 p = Vector3.Lerp(ini, obj, Mathf.SmoothStep(0f, 1f, k));
            transform.position = new Vector3(p.x, transform.position.y, p.z);
            alturaExtra = 4f * alturaSalto * k * (1f - k);
            GirarHacia(obj - ini, Time.deltaTime, 300f);
            yield return null;
        }
        alturaExtra = 0f;
        transform.position = new Vector3(obj.x, Suelo(obj), obj.z);
        TemblorCamara.Temblar(0.7f, 0.1f);
        JefeAtaques.Chispas(obj + Vector3.up * 0.4f, new Color(1f, 0.5f, 0.15f), 22);
        StartCoroutine(Onda(obj));
        yield return new WaitForSeconds(0.5f);
    }

    IEnumerator Onda(Vector3 centro)
    {
        var mat = JefeFx.MatTransparente(new Color(1f, 0.43f, 0.12f, 0.6f), 1.0f);
        var g = JefeFx.Visual("OndaChoque", JefeFx.Banda(), mat);
        float r = 0.8f; bool resuelto = false;
        while (r < radioOnda)
        {
            r += velocidadOnda * Time.deltaTime;
            g.transform.position = new Vector3(centro.x, Suelo(centro) - 0.4f, centro.z);
            g.transform.localScale = new Vector3(r, 2.4f, r);
            JefeFx.Color(mat, new Color(1f, 0.43f, 0.12f, Mathf.Lerp(0.6f, 0.15f, r / radioOnda)));
            if (!resuelto && jugador != null && vidaJ != null && !vidaJ.Muerto)
            {
                Vector3 d = jugador.position - centro; d.y = 0;
                float dj = d.magnitude;
                if (Mathf.Abs(dj - r) < 1.0f)
                {
                    resuelto = true;
                    if (!Aereo(jugador)) { vidaJ.RecibirDanio(danioOnda); TemblorCamara.Temblar(0.4f, 0.06f); }
                }
                else if (dj < r - 1f) resuelto = true;
            }
            yield return null;
        }
        Destroy(mat); Destroy(g);
    }

    // ---------- b) Proyectiles de lava ----------
    IEnumerator Lava()
    {
        if (jugador == null) yield break;
        Vector3 baseDir = jugador.position - transform.position; baseDir.y = 0;
        float d = Mathf.Clamp(baseDir.magnitude, 8f, 40f);
        baseDir.Normalize();
        var destinos = new Vector3[cantidadLava];
        for (int i = 0; i < cantidadLava; i++)
        {
            float ang = (i - (cantidadLava - 1) * 0.5f) * anguloAbanico;
            destinos[i] = ClampMapa(transform.position + Quaternion.Euler(0, ang, 0) * baseDir * d);
            JefeFx.Aviso(destinos[i], diametroCharco * 0.5f + 0.8f, tiempoAviso);
        }
        rugidoAnim = tiempoAviso + 0.3f;
        yield return StartCoroutine(Esperar(tiempoAviso, true));
        mirarJugador = false;
        for (int i = 0; i < cantidadLava; i++)
        {
            ProyectilLava.Lanzar(Boca(), destinos[i], velocidadLava, danioLava, jugador, transform,
                duracionCharco, danioCharcoPorSegundo, diametroCharco);
        }
        TemblorCamara.Temblar(0.3f, 0.03f);
        yield return new WaitForSeconds(0.7f);
    }

    // ---------- c) Zonas de fuego ----------
    IEnumerator Fuego()
    {
        if (jugador == null) yield break;
        var centros = new Vector3[cantidadZonas];
        Vector3 pj = jugador.position;
        float a0 = Random.Range(0f, 360f);
        for (int i = 0; i < cantidadZonas; i++)
        {
            Vector3 c;
            if (i == 0) { Vector2 o = Random.insideUnitCircle * 1.5f; c = pj + new Vector3(o.x, 0, o.y); }
            else
            {
                float a = (a0 + (i - 1) * 360f / Mathf.Max(1, cantidadZonas - 1)) * Mathf.Deg2Rad;
                c = pj + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * Random.Range(5.5f, 8f);
            }
            centros[i] = ClampMapa(c);
            JefeFx.Aviso(centros[i], radioZona, tiempoZona);
        }
        rugidoAnim = 1f;
        yield return StartCoroutine(Esperar(tiempoZona, true));
        mirarJugador = false;
        for (int i = 0; i < cantidadZonas; i++) StartCoroutine(JefeAtaques.Explosion(centros[i], radioZona));
        TemblorCamara.Temblar(0.4f, 0.05f);
        if (jugador != null && vidaJ != null && !vidaJ.Muerto)
        {
            foreach (var c in centros)
            {
                Vector3 d = jugador.position - c; d.y = 0;
                if (d.magnitude < radioZona && jugador.position.y - Suelo(jugador.position) < 3f) { vidaJ.RecibirDanio(danioZona); break; }
            }
        }
        yield return new WaitForSeconds(0.5f);
    }

    // ---------- d) Rayo de ojos (fase 3) ----------
    Vector3 PosOjos()
    {
        if (cabeza == null) return transform.position + Vector3.up * 3f + transform.forward * 2f;
        Vector3 s = Vector3.zero; int n = 0;
        foreach (Transform t in cabeza.GetComponentsInChildren<Transform>())
            if (t.name.StartsWith("Ojo")) { s += t.position; n++; }
        return n > 0 ? s / n : cabeza.position + Vector3.up * 0.4f;
    }

    IEnumerator Rayo()
    {
        if (jugador == null) yield break;
        Vector3 haciaJ = jugador.position - transform.position; haciaJ.y = 0;
        float yaw0 = Mathf.Atan2(haciaJ.x, haciaJ.z) * Mathf.Rad2Deg;
        JefeFx.Aviso(transform.position, alcanceRayo, cargaRayo, arcoRayo, yaw0);
        cargandoRayo = true;
        yield return StartCoroutine(Esperar(cargaRayo, false));

        var go = new GameObject("RayoOjos");
        var lr = go.AddComponent<LineRenderer>();
        var mat = JefeFx.MatTransparente(new Color(1f, 0.08f, 0.06f, 0.95f), 1.0f);
        lr.sharedMaterial = mat; lr.useWorldSpace = true; lr.widthMultiplier = 0.14f; lr.numCapVertices = 2;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        float signo = Random.value < 0.5f ? -1f : 1f;
        float t = 0f, sigDanio = 0f;
        var dist = new float[] { 0f, 3f, 8f, 14f, 20f, 26f, alcanceRayo };
        lr.positionCount = dist.Length;
        while (t < duracionBarrido)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duracionBarrido);
            float yaw = yaw0 + signo * (-arcoRayo * 0.5f + arcoRayo * k);
            Vector3 dir = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            Vector3 o = PosOjos();
            Vector3 centro = transform.position;
            for (int i = 0; i < dist.Length; i++)
            {
                Vector3 p = i == 0 ? o : centro + dir * dist[i];
                if (i > 0) p.y = Suelo(p) + 0.9f;
                lr.SetPosition(i, p);
            }
            GirarHacia(dir, Time.deltaTime, 120f);
            if (jugador != null && vidaJ != null && !vidaJ.Muerto && Time.time >= sigDanio)
            {
                Vector3 rel = jugador.position - centro; rel.y = 0;
                float f = Vector3.Dot(rel, dir);
                float lateral = Mathf.Abs(rel.x * dir.z - rel.z * dir.x);
                if (f > 1.5f && f < alcanceRayo && lateral < 1.0f)
                {
                    Vector3 pecho = jugador.position + Vector3.up * 1f;
                    bool tapado = Physics.Linecast(o, pecho, out RaycastHit h, ~0, QueryTriggerInteraction.Ignore)
                        && !h.collider.transform.IsChildOf(jugador) && !h.collider.transform.IsChildOf(transform);
                    if (!tapado) { vidaJ.RecibirDanio(danioRayo); sigDanio = Time.time + intervaloDanioRayo; }
                }
            }
            yield return null;
        }
        cargandoRayo = false;
        Destroy(go); Destroy(mat);
        yield return new WaitForSeconds(0.3f);
    }

    // ---------- e) Invocar ----------
    int VivosInvocados()
    {
        invocados.RemoveAll(v => v == null || v.Muerto);
        return invocados.Count;
    }

    void DispersarInvocados()
    {
        foreach (var v in invocados) if (v != null) Destroy(v.gameObject);
        invocados.Clear();
    }

    IEnumerator Invocar()
    {
        sigInvocar = Time.time + intervaloInvocar;
        int n = Mathf.Min(cantidadInvocar, maxInvocados - VivosInvocados());
        if (n <= 0 || plantillaAcechador == null) yield break;
        Rugir();
        var puntos = new List<Vector3>();
        float a0 = Random.Range(0f, 360f);
        for (int i = 0; i < n; i++)
        {
            Vector3 p = transform.position; bool ok = false;
            for (int k = 0; k < 8 && !ok; k++)
            {
                float a = (a0 + i * 360f / n + Random.Range(-25f, 25f)) * Mathf.Deg2Rad;
                p = transform.position + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * Random.Range(5f, 8f);
                p.y = Suelo(p);
                ok = PuntoLibre(p);
            }
            if (!ok) continue;
            puntos.Add(p);
            JefeFx.Aviso(p, 1.4f, tiempoAviso);
        }
        yield return StartCoroutine(Esperar(tiempoAviso, false));
        foreach (var p in puntos)
        {
            if (VivosInvocados() >= maxInvocados) break;
            var go = Instantiate(plantillaAcechador, p, Quaternion.LookRotation(jugador != null ? (jugador.position - p).normalized : transform.forward));
            go.name = "AcechadorInvocado";
            go.transform.localScale = Vector3.one * escalaInvocado;
            go.SetActive(true);
            var ac = go.GetComponent<Acechador>();
            if (ac != null) { ac.invocado = true; ac.distanciaDia = 90f; ac.rangoDeteccion = 90f; ac.tiempoSinVer = 30f; }
            var v = go.GetComponent<Vida>();
            if (v != null) { v.vidaMax = vidaInvocado; v.vida = vidaInvocado; invocados.Add(v); }
            JefeAtaques.Chispas(p + Vector3.up * 0.5f, new Color(1f, 0.3f, 0.2f), 12);
        }
        yield return new WaitForSeconds(0.4f);
    }

    // ---------- f) Escudo de cristal ----------
    class DatosCristal { public GameObject go; public Vida vida; public Material mat; public LineRenderer enlace; }
    readonly List<DatosCristal> cristales = new List<DatosCristal>();
    GameObject aura; Material matAura; Light luzAura; Material matEnlace;

    void ActivarEscudo()
    {
        escudoUsado = true;
        vida.invulnerable = true;
        StartCoroutine(AparecerEscudo());
    }

    IEnumerator AparecerEscudo()
    {
        Rugir();
        StartCoroutine(Destello());
        var inv = InventarioArmas.Instancia;
        if (inv != null) inv.Mensaje("¡Escudo de cristal! Destruye los 3 cristales para romperlo", 3.5f);

        matAura = JefeFx.MatTransparente(new Color(0.2f, 0.85f, 1f, 0.2f), 1.0f);
        aura = JefeFx.Visual("AuraEscudo", JefeFx.Esfera(), matAura, transform);
        aura.transform.localPosition = new Vector3(0, 2f, 0.2f);
        aura.transform.localScale = Vector3.one * 9.5f;
        var lg = new GameObject("LuzAura"); lg.transform.SetParent(transform, false); lg.transform.localPosition = new Vector3(0, 2.5f, 0);
        luzAura = lg.AddComponent<Light>(); luzAura.type = LightType.Point; luzAura.color = new Color(0.3f, 0.9f, 1f);
        luzAura.intensity = 1.5f; luzAura.range = 8f; luzAura.shadows = LightShadows.None;

        matEnlace = JefeFx.MatTransparente(new Color(0.3f, 0.9f, 1f, 0.5f), 1.0f);
        float a0 = Random.Range(0f, 360f);
        for (int i = 0; i < cantidadCristales; i++)
        {
            Vector3 p = transform.position; bool ok = false;
            for (int k = 0; k < 8 && !ok; k++)
            {
                float a = (a0 + i * 360f / cantidadCristales + (k > 3 ? 40f : 0f)) * Mathf.Deg2Rad;
                float r = radioCristales - (k % 4) * 1.2f;
                p = transform.position + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * r;
                p.y = Suelo(p);
                ok = PuntoLibre(p);
            }
            if (!ok) { p = transform.position + transform.right * (i - 1) * 6f; p = ClampMapa(p); }
            var d = new DatosCristal();
            d.go = new GameObject("CristalEscudo"); d.go.transform.position = p;
            d.go.AddComponent<CristalEscudo>();
            d.mat = JefeFx.MatBrillo(new Color(0.25f, 0.85f, 1f, 1f), new Color(0.2f, 0.9f, 1f), 1.0f);
            var vis = JefeFx.Visual("Cristal", JefeFx.Cristal(), d.mat, d.go.transform);
            vis.transform.localScale = new Vector3(3.4f, 5.4f, 3.4f);
            var cap = d.go.AddComponent<CapsuleCollider>(); cap.radius = 0.95f; cap.height = 5.2f; cap.center = new Vector3(0, 2.6f, 0);
            d.vida = d.go.AddComponent<Vida>(); d.vida.vidaMax = vidaCristal; d.vida.vida = vidaCristal; d.vida.destruirAlMorir = false;
            d.go.GetComponent<CristalEscudo>().vida = d.vida;
            var dd = d; d.vida.AlMorir += (v) => AlMorirCristal(dd);
            var lgo = new GameObject("Enlace"); lgo.transform.SetParent(d.go.transform, false);
            d.enlace = lgo.AddComponent<LineRenderer>(); d.enlace.sharedMaterial = matEnlace; d.enlace.useWorldSpace = true;
            d.enlace.widthMultiplier = 0.1f; d.enlace.positionCount = 2;
            d.enlace.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            cristales.Add(d);
            JefeAtaques.Chispas(p + Vector3.up * 1f, new Color(0.3f, 0.9f, 1f), 10);
        }
        float t = 0f;
        while (t < 0.6f)
        {
            t += Time.deltaTime;
            foreach (var c in cristales) if (c.go != null) c.go.transform.localScale = Vector3.one * Mathf.SmoothStep(0.05f, 1f, t / 0.6f);
            yield return null;
        }
    }

    void ActualizarEscudo(float dt)
    {
        if (aura == null) return;
        float pulso = 0.5f + 0.5f * Mathf.Sin(Time.time * 4f);
        JefeFx.Color(matAura, new Color(0.2f, 0.85f, 1f, 0.14f + 0.12f * pulso));
        if (luzAura != null) luzAura.intensity = 1.2f + 0.3f * pulso;
        foreach (var c in cristales)
        {
            if (c.go == null) continue;
            c.mat.SetColor("_EmissionColor", new Color(0.2f, 0.9f, 1f) * (0.9f + 0.3f * pulso));
            c.enlace.SetPosition(0, transform.position + Vector3.up * 2.5f);
            c.enlace.SetPosition(1, c.go.transform.position + Vector3.up * 4.5f * c.go.transform.localScale.y);
        }
    }

    void AlMorirCristal(DatosCristal d)
    {
        if (d.go != null)
        {
            JefeAtaques.Chispas(d.go.transform.position + Vector3.up * 2f, new Color(0.3f, 0.9f, 1f), 18);
            Destroy(d.go);
        }
        if (d.mat != null) Destroy(d.mat);
        cristales.Remove(d);
        if (cristales.Count == 0 && vida.invulnerable && estado != Estado.Muerto) RomperEscudo();
        else
        {
            var inv = InventarioArmas.Instancia;
            if (inv != null) inv.Mensaje("Cristales por destruir: " + cristales.Count, 1.5f);
        }
    }

    void RomperEscudo()
    {
        StopAllCoroutines();
        accion = null;
        LimpiarEscudo(false);
        vida.invulnerable = false;
        vida.multiplicadorDanio = 1f + bonoDanioAturdido;
        alturaExtra = 0f; cargandoRayo = false; mirarJugador = false; velCuerpo = 0f;
        estado = Estado.Aturdido; t = 0f;
        JefeAtaques.Chispas(transform.position + Vector3.up * 3f, new Color(0.3f, 0.9f, 1f), 25);
        TemblorCamara.Temblar(0.8f, 0.08f);
        StartCoroutine(Destello());
        var inv = InventarioArmas.Instancia;
        if (inv != null) inv.Mensaje("¡Escudo roto! Ahora recibe un 50 % más de daño", 3f);
    }

    void Despertar()
    {
        vida.multiplicadorDanio = 1f;
        estado = Estado.Recuperar; t = 0f;
        sigHabilidad = Time.time + 1.5f;
        Rugir();
    }

    void LimpiarEscudo(bool incluirCristales)
    {
        if (aura != null) Destroy(aura);
        if (luzAura != null) Destroy(luzAura.gameObject);
        if (matAura != null) Destroy(matAura);
        if (matEnlace != null) Destroy(matEnlace);
        aura = null; luzAura = null; matAura = null; matEnlace = null;
        foreach (var c in cristales)
        {
            if (c.go != null) Destroy(c.go);
            if (c.mat != null) Destroy(c.mat);
        }
        cristales.Clear();
        if (incluirCristales && vida != null) vida.invulnerable = false;
    }
}
