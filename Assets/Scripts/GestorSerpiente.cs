using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Dirige el segundo jefe: cuando el Guardián cae, hace emerger a la Serpiente de Cristal cerca del jugador, muestra su barra de vida
// y los avisos, y al morir la serpiente deja caer el núcleo de reparación. Si el jugador abandona y vuelve a la escena, retoma el punto en el que iba.
public class GestorSerpiente : MonoBehaviour
{
    public float esperaTrasGuardian = 6f;
    public float distanciaAparicion = 38f;

    JefeSerpiente serpiente;
    bool invocando;
    Canvas canvas;
    GameObject panelBarra; RectTransform relleno; TMP_Text textoVida, textoAnuncio, textoDetalle;
    Coroutine corAviso;
    Transform jugador;

    void OnEnable()
    {
        AltarOfrenda.AlOfrendar += AlOfrendar;
        JefeSerpiente.AlMorirSerpiente += AlMorirSerpiente;
        JefeSerpiente.AlCambiarFase += AlCambiarFase;
    }

    void OnDisable()
    {
        AltarOfrenda.AlOfrendar -= AlOfrendar;
        JefeSerpiente.AlMorirSerpiente -= AlMorirSerpiente;
        JefeSerpiente.AlCambiarFase -= AlCambiarFase;
    }

    void Start()
    {
        CrearUI();
        if (EstadoJuego.serpienteDerrotada)
        {
            if (EstadoJuego.nucleoSoltado && !EstadoJuego.nucleoRecogido) NucleoReparacion.Crear(EstadoJuego.posNucleo);
        }
        else if (EstadoJuego.ofrendaHecha) StartCoroutine(Invocar(3f));
    }

    // la serpiente ya no sale sola al caer el Guardián: despierta cuando se coloca la llave en el altar
    void AlOfrendar()
    {
        if (!EstadoJuego.serpienteDerrotada && serpiente == null && !invocando) StartCoroutine(Invocar(2.5f));
    }

    void AlCambiarFase(int fase)
    {
        Anunciar("¡LA SERPIENTE SE ENFURECE!", "Ahora es más rápida y escupe más veneno.", 3.5f);
    }

    void AlMorirSerpiente(Vector3 pos)
    {
        EstadoJuego.serpienteDerrotada = true;
        EstadoJuego.nucleoSoltado = true;
        EstadoJuego.posNucleo = pos;
        NucleoReparacion.Crear(pos);
        Anunciar("¡HAS DERROTADO A LA SERPIENTE DE CRISTAL!", "Recoge el núcleo de reparación que ha dejado caer.", 6f);
    }

    IEnumerator Invocar(float espera)
    {
        invocando = true;
        yield return new WaitForSeconds(espera);
        // no aparece mientras el cartel de misión esté abierto ni con el jugador caído
        while (!EstadoJuego.misionAceptada || FindJugador() == null) yield return null;
        var vj = jugador.GetComponent<Vida>();
        while (vj != null && vj.Muerto) yield return new WaitForSeconds(0.5f);

        Vector3 origen = jugador.position;
        Vector3 pos = PuntoLejano(origen);
        serpiente = JefeSerpiente.Crear(pos, origen);
        Anunciar("¡LA SERPIENTE DE CRISTAL HA EMERGIDO!", "Derrótala para conseguir el núcleo de reparación de la nave.", 5f);
        invocando = false;
    }

    Transform FindJugador()
    {
        if (jugador == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) jugador = p.transform;
        }
        return jugador;
    }

    static float Suelo(float x, float z)
    {
        var t = Terrain.activeTerrain;
        return t == null ? 0f : t.SampleHeight(new Vector3(x, 0f, z)) + t.transform.position.y;
    }

    bool PosicionValida(Vector3 p)
    {
        if (Mathf.Abs(p.x) > 88f || Mathf.Abs(p.z) > 88f) return false;
        float g = Suelo(p.x, p.z);
        if (g < 2.8f) return false;
        var t = Terrain.activeTerrain; if (t == null) return true;
        var td = t.terrainData; var tp = t.transform.position;
        if (td.GetSteepness((p.x - tp.x) / td.size.x, (p.z - tp.z) / td.size.z) > 25f) return false;
        foreach (var c in Physics.OverlapSphere(new Vector3(p.x, g + 1.5f, p.z), 3f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (c is TerrainCollider) continue;
            if (jugador != null && c.transform.IsChildOf(jugador)) continue;
            return false;
        }
        return true;
    }

    Vector3 PuntoLejano(Vector3 origen)
    {
        for (int i = 0; i < 300; i++)
        {
            float a = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float d = distanciaAparicion + (i > 150 ? Random.Range(-8f, 8f) : 0f);
            Vector3 p = origen + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * d;
            if (PosicionValida(p)) { p.y = Suelo(p.x, p.z); return p; }
        }
        Vector3 f = origen + new Vector3(distanciaAparicion, 0f, 0f);
        f.x = Mathf.Clamp(f.x, -88f, 88f); f.z = Mathf.Clamp(f.z, -88f, 88f); f.y = Suelo(f.x, f.z);
        return f;
    }

    // ---------- Interfaz ----------
    TMP_Text NuevoTexto(string nombre, Transform padre, Vector2 ancla, Vector2 pos, Vector2 tam, float fuente, FontStyles estilo)
    {
        var go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = ancla; rt.pivot = new Vector2(0.5f, ancla.y); rt.sizeDelta = tam; rt.anchoredPosition = pos;
        var t = go.AddComponent<TextMeshProUGUI>();
        t.alignment = TextAlignmentOptions.Center; t.fontSize = fuente; t.fontStyle = estilo; t.color = Color.white;
        t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.Normal;
        return t;
    }

    void CrearUI()
    {
        var go = new GameObject("CanvasSerpiente");
        canvas = go.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 45;
        var cs = go.AddComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1920, 1080); cs.matchWidthOrHeight = 0.5f;

        panelBarra = new GameObject("PanelBarra", typeof(RectTransform)); panelBarra.transform.SetParent(go.transform, false);
        var prt = (RectTransform)panelBarra.transform; prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 1f); prt.pivot = new Vector2(0.5f, 1f);
        prt.sizeDelta = new Vector2(760f, 70f); prt.anchoredPosition = new Vector2(0f, -28f);
        textoVida = NuevoTexto("Nombre", panelBarra.transform, new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(760f, 34f), 26f, FontStyles.Bold);
        var fondo = new GameObject("Fondo", typeof(RectTransform), typeof(Image)); fondo.transform.SetParent(panelBarra.transform, false);
        var frt = (RectTransform)fondo.transform; frt.anchorMin = frt.anchorMax = new Vector2(0.5f, 0f); frt.sizeDelta = new Vector2(720f, 22f); frt.anchoredPosition = new Vector2(0f, 12f);
        var fi = fondo.GetComponent<Image>(); fi.color = new Color(0f, 0f, 0f, 0.65f); fi.raycastTarget = false;
        var rel = new GameObject("Relleno", typeof(RectTransform), typeof(Image)); rel.transform.SetParent(fondo.transform, false);
        relleno = (RectTransform)rel.transform; relleno.anchorMin = new Vector2(0f, 0f); relleno.anchorMax = new Vector2(1f, 1f);
        relleno.offsetMin = new Vector2(3f, 3f); relleno.offsetMax = new Vector2(-3f, -3f);
        var ri = rel.GetComponent<Image>(); ri.color = new Color(0.25f, 0.9f, 0.95f, 1f); ri.raycastTarget = false;
        panelBarra.SetActive(false);

        textoAnuncio = NuevoTexto("Anuncio", go.transform, new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(1500f, 50f), 34f, FontStyles.Bold);
        textoAnuncio.color = new Color(0.55f, 1f, 1f, 1f);
        textoDetalle = NuevoTexto("Detalle", go.transform, new Vector2(0.5f, 1f), new Vector2(0f, -165f), new Vector2(1500f, 40f), 24f, FontStyles.Normal);
        textoAnuncio.gameObject.SetActive(false); textoDetalle.gameObject.SetActive(false);
    }

    public void Anunciar(string titulo, string detalle, float duracion)
    {
        if (textoAnuncio == null) return;
        textoAnuncio.text = titulo; textoDetalle.text = detalle;
        if (corAviso != null) StopCoroutine(corAviso);
        corAviso = StartCoroutine(MostrarAviso(duracion));
    }

    IEnumerator MostrarAviso(float dur)
    {
        textoAnuncio.gameObject.SetActive(true); textoDetalle.gameObject.SetActive(true);
        float t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            float a = Mathf.Clamp01(Mathf.Min(t / 0.3f, (dur - t) / 0.8f));
            var c = textoAnuncio.color; c.a = a; textoAnuncio.color = c;
            var d = textoDetalle.color; d.a = a; textoDetalle.color = d;
            yield return null;
        }
        textoAnuncio.gameObject.SetActive(false); textoDetalle.gameObject.SetActive(false);
    }

    void Update()
    {
        bool ver = serpiente != null && serpiente.Activa && !serpiente.Vida.Muerto;
        if (panelBarra != null && panelBarra.activeSelf != ver) panelBarra.SetActive(ver);
        if (!ver) return;
        float r = Mathf.Clamp01(serpiente.Vida.vida / serpiente.Vida.vidaMax);
        if (relleno != null) relleno.anchorMax = new Vector2(r, 1f);
        if (textoVida != null) textoVida.text = "SERPIENTE DE CRISTAL   " + Mathf.CeilToInt(serpiente.Vida.vida) + " / " + Mathf.CeilToInt(serpiente.Vida.vidaMax);
    }

    void OnDestroy() { if (canvas != null) Destroy(canvas.gameObject); }
}
