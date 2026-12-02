using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

// Convierte NaveEstrellada en la salida del nivel: zona de 6 m, reparación (~8 s),
// despegue con fundido y carga de la siguiente escena.
public class SalidaNivel : MonoBehaviour
{
    [Header("Destino")]
    public string escenaDestino = "Escena2";

    [Header("Zona y tiempos")]
    public float radioZona = 6f;
    public float esperaMensaje = 3f;
    public float duracionReparacion = 8f;
    public float duracionFundido = 1.5f;
    public float esperaTextoFinal = 2.5f;

    [Header("Nave")]
    public Transform nave;
    public Transform cabina;
    public Transform bisagraDomo;
    public Transform[] secciones;
    public Renderer[] brilloTurbina;     // núcleo y aletas de la turbina trasera
    public Light luzTurbina;
    public GameObject indicio;           // luz cian suave sobre la nave
    public Light luzIndicio;

    // Topes
    const float LuzMax = 1.5f, RangoMax = 8f, EmisionMax = 1.0f, EmisionIndicioMax = 0.8f;
    static readonly Color BlancoCian = new Color(0.85f, 1f, 1f, 1f);

    class FxPart { public ParticleSystem ps; public float tasa; public Light luz; public float luzBase; }
    class LuzAmb { public Light luz; public Color color; public float intensidad, rango; }
    class Seccion { public Transform t; public Vector3 pos0; public Quaternion rot0, rotFin; public float deficit0; public Renderer[] rends; }

    readonly List<FxPart> fx = new List<FxPart>();
    readonly List<LuzAmb> luces = new List<LuzAmb>();
    readonly List<Seccion> parts = new List<Seccion>();
    MaterialPropertyBlock mpb;
    static readonly int IdEmision = Shader.PropertyToID("_EmissionColor");

    Transform jugador;
    JugadorControl control;
    bool dentro, ocupado, iniciado;
    float ultimoMensaje = -999f, ultimaPresencia = -999f;

    Canvas canvas;
    TMP_Text txtPrompt, txtRep, txtFinal;
    GameObject panelRep;
    RectTransform barra;
    Image fundido;

    void Start()
    {
        mpb = new MaterialPropertyBlock();
        if (nave == null) nave = transform.parent != null ? transform.parent : transform;
        var sc = GetComponent<SphereCollider>();
        if (sc != null) { sc.isTrigger = true; sc.radius = radioZona; }

        foreach (var ps in nave.GetComponentsInChildren<ParticleSystem>(true))
        {
            string n = ps.name;
            if (!(n.StartsWith("Humo") || n.StartsWith("Fuego") || n.StartsWith("Chispa"))) continue;
            var f = new FxPart { ps = ps, tasa = ps.emission.rateOverTimeMultiplier };
            f.luz = ps.GetComponentInChildren<Light>(true);
            if (f.luz != null) f.luzBase = f.luz.intensity;
            fx.Add(f);
        }

        // luces rosa y cian de los charcos de alrededor
        var cp = cabina != null ? cabina.position : transform.position;
        foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (l.type == LightType.Directional || l.transform.IsChildOf(nave)) continue;
            var par = l.transform.parent;
            if (par == null || !par.name.StartsWith("Charco")) continue;
            if (Vector3.Distance(l.transform.position, cp) > 45f) continue;
            luces.Add(new LuzAmb { luz = l, color = l.color, intensidad = l.intensity, rango = l.range });
        }

        foreach (var t in secciones)
        {
            if (t == null) continue;
            var s = new Seccion { t = t, pos0 = t.localPosition, rot0 = t.localRotation, rends = t.GetComponentsInChildren<MeshRenderer>() };
            bool ala = t.name.StartsWith("Ala");
            s.rotFin = ala ? Quaternion.identity : Quaternion.Euler(6f, 0f, 0f);
            s.deficit0 = Deficit(s);
            parts.Add(s);
        }

        if (luzTurbina != null) { luzTurbina.intensity = 0f; luzTurbina.range = RangoMax; }
        if (indicio != null) indicio.SetActive(false);
        FijarEmisionTurbina(0f);
        CrearUI();
        iniciado = true;
    }

    // ---------------- UI ----------------
    TMP_Text NuevoTexto(string nombre, Transform padre, Vector2 ancla, Vector2 pos, float tam)
    {
        var go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = ancla; rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(1500f, 90f); rt.anchoredPosition = pos;
        var t = go.AddComponent<TextMeshProUGUI>();
        t.alignment = TextAlignmentOptions.Center; t.fontSize = tam; t.color = Color.white;
        t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.NoWrap;
        return t;
    }

    void CrearUI()
    {
        var go = new GameObject("CanvasSalida");
        canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 60;
        var cs = go.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920, 1080); cs.matchWidthOrHeight = 0f;

        txtPrompt = NuevoTexto("Prompt", go.transform, new Vector2(0.5f, 0f), new Vector2(0f, 150f), 28f);
        txtPrompt.text = "Pulsa E para reparar la nave y despegar";
        txtPrompt.gameObject.SetActive(false);

        panelRep = new GameObject("PanelReparacion", typeof(RectTransform));
        panelRep.transform.SetParent(go.transform, false);
        var prt = (RectTransform)panelRep.transform;
        prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0f); prt.sizeDelta = new Vector2(760f, 120f); prt.anchoredPosition = new Vector2(0f, 220f);
        txtRep = NuevoTexto("Texto", panelRep.transform, new Vector2(0.5f, 1f), new Vector2(0f, -25f), 30f);
        txtRep.text = "Reparando la nave...";
        var bg = new GameObject("Fondo", typeof(RectTransform), typeof(Image));
        bg.transform.SetParent(panelRep.transform, false);
        var brt = (RectTransform)bg.transform;
        brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0f); brt.sizeDelta = new Vector2(700f, 26f); brt.anchoredPosition = new Vector2(0f, 25f);
        var bi = bg.GetComponent<Image>(); bi.color = new Color(0f, 0f, 0f, 0.6f); bi.raycastTarget = false;
        var fill = new GameObject("Relleno", typeof(RectTransform), typeof(Image));
        fill.transform.SetParent(bg.transform, false);
        barra = (RectTransform)fill.transform;
        barra.anchorMin = new Vector2(0f, 0f); barra.anchorMax = new Vector2(0f, 1f);
        barra.offsetMin = new Vector2(3f, 3f); barra.offsetMax = new Vector2(-3f, -3f);
        var fi = fill.GetComponent<Image>(); fi.color = new Color(0.55f, 0.95f, 1f, 1f); fi.raycastTarget = false;
        panelRep.SetActive(false);
        PonerBarra(0f);

        var f = new GameObject("Fundido", typeof(RectTransform), typeof(Image));
        f.transform.SetParent(go.transform, false);
        var frt = (RectTransform)f.transform;
        frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one; frt.offsetMin = frt.offsetMax = Vector2.zero;
        fundido = f.GetComponent<Image>(); fundido.color = new Color(0f, 0f, 0f, 0f); fundido.raycastTarget = false;

        txtFinal = NuevoTexto("TextoFinal", go.transform, new Vector2(0.5f, 0.5f), Vector2.zero, 48f);
        txtFinal.text = "El primer mundo ha quedado atrás...";
        txtFinal.color = new Color(1f, 1f, 1f, 0f);
    }

    void PonerBarra(float p)
    {
        if (barra == null) return;
        // el ancho del relleno crece desde la izquierda dentro del fondo (700 - 6 px de margen)
        barra.anchorMax = new Vector2(Mathf.Clamp01(p), 1f);
    }

    // ---------------- Zona ----------------
    void OnTriggerEnter(Collider o) { if (o.GetComponentInParent<JugadorControl>() != null) { dentro = true; ultimaPresencia = Time.time; } }
    void OnTriggerStay(Collider o) { if (o.GetComponentInParent<JugadorControl>() != null) { dentro = true; ultimaPresencia = Time.time; } }
    void OnTriggerExit(Collider o) { if (o.GetComponentInParent<JugadorControl>() != null) dentro = false; }

    void Update()
    {
        if (!iniciado) return;
        if (jugador == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p == null) return;
            jugador = p.transform; control = p.GetComponent<JugadorControl>();
        }
        var en = EstadoNivel.Instancia;
        bool completo = en != null && en.Completo();

        // indicio cian suave cuando el nivel está completo
        if (indicio != null && indicio.activeSelf != completo) indicio.SetActive(completo);
        if (completo && luzIndicio != null)
        {
            luzIndicio.range = Mathf.Min(RangoMax, 8f);
            luzIndicio.intensity = Mathf.Min(LuzMax, 0.55f + 0.25f * (0.5f + 0.5f * Mathf.Sin(Time.time * 1.6f)));
        }

        if (ocupado) return;
        if (dentro && Time.time - ultimaPresencia > 0.5f) dentro = false;   // por si el trigger no avisa la salida

        // con el nivel completo, la investigación vieja de la cabina cede el sitio
        if (completo && cabina != null)
        {
            var inv = cabina.GetComponent<InvestigarNave>();
            if (inv != null && inv.enabled)
            {
                if (inv.panelAviso != null) inv.panelAviso.SetActive(false);
                if (inv.panelMensaje != null) inv.panelMensaje.SetActive(false);
                inv.enabled = false;
            }
        }

        bool mostrar = false;
        if (dentro)
        {
            if (!completo)
            {
                if (Time.time - ultimoMensaje >= esperaMensaje)
                {
                    ultimoMensaje = Time.time;
                    var inv = InventarioArmas.Instancia;
                    if (inv != null && en != null) inv.Mensaje(en.TextoFalta(), esperaMensaje);
                }
            }
            else
            {
                mostrar = true;
                if (Entrada.Interactuar)
                {
                    mostrar = false;
                    StartCoroutine(Secuencia());
                }
            }
        }
        if (txtPrompt != null && txtPrompt.gameObject.activeSelf != mostrar) txtPrompt.gameObject.SetActive(mostrar);
    }

    // ---------------- Secuencia ----------------
    void PausarEnemigos()
    {
        Acechador.detenerReaparicion = true;
        foreach (var a in FindObjectsByType<Acechador>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { a.StopAllCoroutines(); a.enabled = false; }
        foreach (var a in FindObjectsByType<AcechadorRayo>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { a.StopAllCoroutines(); a.enabled = false; }
        foreach (var g in FindObjectsByType<Guardian>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { g.StopAllCoroutines(); g.enabled = false; }
        // red de seguridad: nada más puede dañar al jugador durante la secuencia
        var v = jugador != null ? jugador.GetComponent<Vida>() : null;
        if (v != null) v.invulnerable = true;
    }

    IEnumerator Secuencia()
    {
        ocupado = true;
        PausarEnemigos();
        if (txtPrompt != null) txtPrompt.gameObject.SetActive(false);
        if (panelRep != null) panelRep.SetActive(true);
        TemblorCamara.Temblar(1.2f, 0.02f);

        foreach (var mb in nave.GetComponentsInChildren<MonoBehaviour>(true))
        {
            string tn = mb.GetType().Name;
            if (tn == "LuzParpadeo" || tn == "ChispasPeriodicas") mb.enabled = false;
        }

        var cc = jugador.GetComponent<CharacterController>();
        Vector3 inicioJ = jugador.position, destinoJ = DestinoCabina(cc);
        bool entrando = false;

        float t = 0f;
        while (t < duracionReparacion)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / duracionReparacion);
            if (control != null) control.Aturdir(0.3f);   // el Jugador no puede moverse
            PonerBarra(p);
            if (txtRep != null) txtRep.text = "Reparando la nave...  " + Mathf.RoundToInt(p * 100f) + "%";

            // humo y fuegos: se apagan poco a poco
            float apag = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.75f, p));
            foreach (var f in fx)
            {
                if (f.ps == null) continue;
                var em = f.ps.emission; em.rateOverTimeMultiplier = f.tasa * apag;
                if (p >= 0.75f && f.ps.isEmitting) f.ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                if (f.luz != null) f.luz.intensity = Mathf.Min(LuzMax, f.luzBase * apag * (0.9f + 0.1f * Mathf.PerlinNoise(Time.time * 6f, f.luzBase * 10f)));
            }

            // luces rosa y cian -> blanco-cian ; turbina trasera enciende
            float col = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 0.9f, p));
            foreach (var l in luces)
            {
                if (l.luz == null) continue;
                l.luz.color = Color.Lerp(l.color, BlancoCian, col);
                l.luz.intensity = Mathf.Min(LuzMax, l.intensidad); l.luz.range = Mathf.Min(RangoMax, l.rango);
            }
            float turb = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 0.95f, p));
            FijarEmisionTurbina(turb);
            if (luzTurbina != null) { luzTurbina.color = BlancoCian; luzTurbina.range = RangoMax; luzTurbina.intensity = Mathf.Min(LuzMax, 1.5f * turb); }

            // casco: las secciones se acomodan hacia el fuselaje
            float asent = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.1f, 0.85f, p));
            AcomodarSecciones(asent);

            // la cabina se abre y el Jugador entra
            float ab = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 0.78f, p));
            if (bisagraDomo != null) bisagraDomo.localRotation = Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(-65f, 0f, 0f), ab);

            if (p >= 0.78f)
            {
                if (!entrando) { entrando = true; if (cc != null) cc.enabled = false; inicioJ = jugador.position; }
                float e = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.78f, 1f, p));
                jugador.position = Vector3.Lerp(inicioJ, destinoJ, e);
            }
            yield return null;
        }
        PonerBarra(1f);
        if (txtRep != null) txtRep.text = "Nave reparada";
        foreach (var f in fx) if (f.ps != null) f.ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        if (!entrando && cc != null) cc.enabled = false;
        jugador.position = destinoJ;
        jugador.SetParent(cabina, true);
        yield return new WaitForSeconds(0.4f);

        // despegue: la nave se eleva mientras todo se funde a negro
        if (panelRep != null) panelRep.SetActive(false);
        yield return CinematicaFinal.Ejecutar(nave, fundido, txtFinal, () => { if (control != null) control.Aturdir(0.3f); }, esperaTextoFinal);

        if (!Application.CanStreamedLevelBeLoaded(escenaDestino))
        {
            Debug.LogError("SalidaNivel: la escena '" + escenaDestino + "' no está en Build Settings.");
            yield break;
        }
        EstadoJuego.juegoTerminado = true;
        EstadoMundo.InvertirDiaNoche();
        Time.timeScale = 1f;
        CargaEscena.Ir(escenaDestino);
    }

    Vector3 DestinoCabina(CharacterController cc)
    {
        Vector3 suelo = cabina.TransformPoint(new Vector3(0f, 0.2f, 0.2f));
        float h = cc != null ? cc.height : 1.8f, cy = cc != null ? cc.center.y : 0.9f;
        return new Vector3(suelo.x, suelo.y + h * 0.5f - cy + 0.05f, suelo.z);
    }

    // ---------------- Casco ----------------
    void AcomodarSecciones(float e)
    {
        foreach (var s in parts)
        {
            if (s.t == null) continue;
            s.t.localPosition = s.pos0;
            s.t.localRotation = Quaternion.Slerp(s.rot0, s.rotFin, e);
            // sin tocar el terreno: si el nuevo giro la hunde más que al inicio, se sube lo justo
            float lift = Mathf.Max(0f, Deficit(s) + 0.05f - Mathf.Max(s.deficit0, 0f));
            if (lift > 0f) s.t.position += Vector3.up * lift;
        }
    }

    float Deficit(Seccion s)
    {
        if (s.rends == null || s.rends.Length == 0) return -100f;
        bool primero = true; Bounds b = new Bounds();
        foreach (var r in s.rends) { if (r == null) continue; if (primero) { b = r.bounds; primero = false; } else b.Encapsulate(r.bounds); }
        if (primero) return -100f;
        float peor = -100f;
        for (int ix = 0; ix <= 2; ix++)
            for (int iz = 0; iz <= 2; iz++)
            {
                float x = Mathf.Lerp(b.min.x, b.max.x, ix / 2f), z = Mathf.Lerp(b.min.z, b.max.z, iz / 2f);
                peor = Mathf.Max(peor, Suelo(x, z) - b.min.y);
            }
        return peor;
    }

    float Suelo(float x, float z)
    {
        var t = Terrain.activeTerrain;
        if (t != null) return t.SampleHeight(new Vector3(x, 0f, z)) + t.transform.position.y;
        var hits = Physics.RaycastAll(new Vector3(x, 500f, z), Vector3.down, 1000f, ~0, QueryTriggerInteraction.Ignore);
        float best = -1000f;
        foreach (var h in hits) if (!h.collider.transform.IsChildOf(nave)) best = Mathf.Max(best, h.point.y);
        return best;
    }

    // ---------------- Emisión ----------------
    void FijarEmisionTurbina(float k)
    {
        if (brilloTurbina == null) return;
        Color c = BlancoCian * Mathf.Min(EmisionMax, k * EmisionMax);
        c.a = 1f;
        foreach (var r in brilloTurbina)
        {
            if (r == null) continue;
            r.GetPropertyBlock(mpb);
            mpb.SetColor(IdEmision, c);
            r.SetPropertyBlock(mpb);
        }
    }

    void OnDestroy()
    {
        if (canvas != null) Destroy(canvas.gameObject);
    }
}
