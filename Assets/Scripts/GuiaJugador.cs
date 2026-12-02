using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Radar circular (arriba a la derecha) y mapa grande (tecla M) con marcadores.
public class GuiaJugador : MonoBehaviour
{
    public float rangoRadar = 55f;
    public float tamRadar = 210f;
    public float mitadMundo = 100f;
    public float tamMapa = 640f;

    enum Tipo { Cristal, Arma, Obelisco, Nave, Nucleo, Nido, Jefe, Cofre, Botiquin, Llave, Altar }
    static readonly Color[] colores = {
        new Color(0.35f, 0.95f, 1f), new Color(1f, 0.6f, 0.15f), new Color(0.75f, 0.45f, 1f), Color.white,
        new Color(0.4f, 1f, 0.4f), new Color(1f, 0.25f, 0.25f), new Color(1f, 0.1f, 0.1f), new Color(1f, 0.85f, 0.2f), new Color(0.5f, 1f, 0.7f), new Color(0.9f, 0.55f, 1f), new Color(0.65f, 0.5f, 1f) };
    static readonly float[] tamanos = { 9, 12, 14, 18, 16, 13, 18, 12, 8, 13, 17 };
    static readonly bool[] alBorde = { false, false, true, true, true, false, true, false, false, true, true };
    static readonly string[] nombres = { "Cristal", "Arma", "Obelisco", "Nave (despegue)", "Núcleo de reparación", "Nido enemigo", "Jefe", "Cofre", "Botiquín", "Llave de cristal", "Altar" };

    class Item { public Transform t; public Tipo tipo; public Func<bool> ok; public Image radar, mapa; public Renderer haz; }
    readonly Dictionary<Transform, Item> items = new Dictionary<Transform, Item>();
    readonly List<Transform> quitar = new List<Transform>();

    Canvas canvas; RectTransform radarRT, mapaRT, radarContenido, mapaContenido, flechaMapa;
    GameObject panelMapa, panelRadar;
    Sprite disco, triangulo, cuadrado;
    Transform jugador; Camera cam; float tRefresco;
    bool mapaAbierto;

    void Start()
    {
        disco = CrearDisco(); triangulo = CrearTriangulo(); cuadrado = CrearCuadrado();
        Construir();
        Refrescar();
    }

    // ---------- construcción de la interfaz ----------
    void Construir()
    {
        var go = new GameObject("GuiaCanvas");
        go.transform.SetParent(transform, false);
        canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 8;
        var cs = go.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1920, 1080); cs.matchWidthOrHeight = 0.5f;

        // radar
        panelRadar = Hijo(go.transform, "Radar", out radarRT);
        radarRT.anchorMin = radarRT.anchorMax = radarRT.pivot = new Vector2(1, 1);
        radarRT.sizeDelta = new Vector2(tamRadar, tamRadar); radarRT.anchoredPosition = new Vector2(-26, -70);
        var fondo = panelRadar.AddComponent<Image>(); fondo.sprite = disco; fondo.color = new Color(0.02f, 0.06f, 0.08f, 0.55f); fondo.raycastTarget = false;
        var mask = panelRadar.AddComponent<Mask>(); mask.showMaskGraphic = true;
        var cont = Hijo(panelRadar.transform, "Contenido", out radarContenido);
        Estirar(radarContenido);
        // anillos
        Anillo(panelRadar.transform, 1f, 0.5f); Anillo(panelRadar.transform, 0.5f, 0.25f);
        // flecha del jugador
        RectTransform fr; var fgo = Hijo(panelRadar.transform, "Yo", out fr);
        fr.sizeDelta = new Vector2(16, 20);
        var fi = fgo.AddComponent<Image>(); fi.sprite = triangulo; fi.color = Color.white; fi.raycastTarget = false;
        // borde
        var borde = Hijo(go.transform, "BordeRadar", out RectTransform br);
        br.anchorMin = br.anchorMax = br.pivot = new Vector2(1, 1); br.sizeDelta = new Vector2(tamRadar + 6, tamRadar + 6); br.anchoredPosition = new Vector2(-24, -68);
        var bi = borde.AddComponent<Image>(); bi.sprite = disco; bi.color = new Color(0.35f, 0.95f, 1f, 0.0f); bi.raycastTarget = false;
        borde.transform.SetSiblingIndex(0);

        RectTransform tr; var tgo = Hijo(go.transform, "TextoRadar", out tr);
        tr.anchorMin = tr.anchorMax = tr.pivot = new Vector2(1, 1); tr.sizeDelta = new Vector2(tamRadar, 30); tr.anchoredPosition = new Vector2(-26, -70 - tamRadar - 2);
        var tt = tgo.AddComponent<TextMeshProUGUI>(); tt.text = "M · mapa"; tt.fontSize = 20; tt.alignment = TextAlignmentOptions.Center; tt.color = new Color(1, 1, 1, 0.75f); tt.raycastTarget = false;

        // mapa grande
        panelMapa = Hijo(go.transform, "Mapa", out mapaRT);
        mapaRT.anchorMin = mapaRT.anchorMax = mapaRT.pivot = new Vector2(0.5f, 0.5f);
        mapaRT.sizeDelta = new Vector2(tamMapa + 20, tamMapa + 20);
        var mf = panelMapa.AddComponent<Image>(); mf.color = new Color(0.02f, 0.07f, 0.09f, 0.88f); mf.raycastTarget = false;
        var area = Hijo(panelMapa.transform, "Area", out mapaContenido);
        mapaContenido.anchorMin = mapaContenido.anchorMax = mapaContenido.pivot = new Vector2(0.5f, 0.5f);
        mapaContenido.sizeDelta = new Vector2(tamMapa, tamMapa);
        var ai = area.AddComponent<Image>(); ai.color = new Color(0.1f, 0.2f, 0.18f, 0.9f); ai.raycastTarget = false;
        // lago aproximado (agua en el origen)
        RectTransform lr; var lgo = Hijo(area.transform, "Lago", out lr);
        lr.sizeDelta = Vector2.one * (tamMapa * 0.34f); lr.anchoredPosition = Vector2.zero;
        var li = lgo.AddComponent<Image>(); li.sprite = disco; li.color = new Color(0.1f, 0.35f, 0.6f, 0.75f); li.raycastTarget = false;
        // cuadrícula
        for (int i = 1; i < 4; i++)
        {
            float f = i / 4f * tamMapa - tamMapa / 2f;
            Linea(area.transform, new Vector2(f, 0), new Vector2(1.5f, tamMapa));
            Linea(area.transform, new Vector2(0, f), new Vector2(tamMapa, 1.5f));
        }
        var fgo2 = Hijo(area.transform, "YoMapa", out flechaMapa);
        flechaMapa.sizeDelta = new Vector2(22, 28);
        var fi2 = fgo2.AddComponent<Image>(); fi2.sprite = triangulo; fi2.color = Color.white; fi2.raycastTarget = false;
        flechaMapa.SetAsLastSibling();

        RectTransform ttr; var ttgo = Hijo(panelMapa.transform, "TituloMapa", out ttr);
        ttr.anchorMin = new Vector2(0, 1); ttr.anchorMax = new Vector2(1, 1); ttr.pivot = new Vector2(0.5f, 1); ttr.sizeDelta = new Vector2(0, 34); ttr.anchoredPosition = new Vector2(0, -2);
        var tti = ttgo.AddComponent<TextMeshProUGUI>(); tti.text = "MAPA DEL PLANETA   ·   norte arriba   ·   M para cerrar"; tti.fontSize = 22; tti.alignment = TextAlignmentOptions.Center; tti.color = Color.white; tti.raycastTarget = false;

        RectTransform lgr; var lggo = Hijo(go.transform, "Leyenda", out lgr);
        lgr.anchorMin = lgr.anchorMax = lgr.pivot = new Vector2(0.5f, 0.5f);
        lgr.sizeDelta = new Vector2(300, 360); lgr.anchoredPosition = new Vector2((tamMapa + 20) / 2f + 170, 0);
        var lt = lggo.AddComponent<TextMeshProUGUI>(); lt.fontSize = 22; lt.alignment = TextAlignmentOptions.TopLeft; lt.raycastTarget = false; lt.richText = true;
        var sbL = new System.Text.StringBuilder();
        for (int i = 0; i < nombres.Length; i++)
            sbL.AppendLine("<color=#" + ColorUtility.ToHtmlStringRGB(colores[i]) + ">●</color> " + nombres[i]);
        lt.text = sbL.ToString();
        lggo.transform.SetParent(panelMapa.transform, true);
        panelMapa.SetActive(false);
    }

    GameObject Hijo(Transform padre, string nombre, out RectTransform rt)
    {
        var g = new GameObject(nombre, typeof(RectTransform));
        g.transform.SetParent(padre, false);
        rt = g.GetComponent<RectTransform>();
        return g;
    }

    void Estirar(RectTransform rt) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero; }

    void Anillo(Transform padre, float escala, float alfa)
    {
        RectTransform rt; var g = Hijo(padre, "Anillo", out rt);
        rt.sizeDelta = Vector2.one * tamRadar * escala; rt.anchoredPosition = Vector2.zero;
        var i = g.AddComponent<Image>(); i.sprite = disco; i.color = new Color(1, 1, 1, 0.06f * alfa * 2f); i.raycastTarget = false;
    }

    void Linea(Transform padre, Vector2 pos, Vector2 tam)
    {
        RectTransform rt; var g = Hijo(padre, "Linea", out rt);
        rt.sizeDelta = tam; rt.anchoredPosition = pos;
        var i = g.AddComponent<Image>(); i.color = new Color(1, 1, 1, 0.08f); i.raycastTarget = false;
    }

    // ---------- marcadores ----------
    void Anadir<T>(T[] lista, Tipo tipo, Func<T, Transform> raiz, Func<T, Func<bool>> ok = null) where T : Component
    {
        foreach (var c in lista)
        {
            if (c == null) continue;
            var t = raiz(c);
            if (t == null || items.ContainsKey(t)) continue;
            var it = new Item { t = t, tipo = tipo, ok = ok != null ? ok(c) : null };
            if (tipo == Tipo.Cristal) { var cc = c as CristalRecogible; var hz = HazCristal.Poner(t, cc != null ? cc.color : Color.cyan); if (hz != null) it.haz = hz.rend; }
            it.radar = NuevoMarcador(radarContenido, tipo);
            it.mapa = NuevoMarcador(mapaContenido, tipo);
            items[t] = it;
        }
    }

    Image NuevoMarcador(Transform padre, Tipo tipo)
    {
        RectTransform rt; var g = Hijo(padre, tipo.ToString(), out rt);
        float s = tamanos[(int)tipo];
        rt.sizeDelta = new Vector2(s, s);
        var i = g.AddComponent<Image>();
        i.sprite = (tipo == Tipo.Nave || tipo == Tipo.Nucleo) ? cuadrado : disco;
        i.color = colores[(int)tipo]; i.raycastTarget = false;
        return i;
    }

    bool estaticosHechos; float acum;
    void Refrescar()
    {
        if (!estaticosHechos) { RefrescarEstaticos(); estaticosHechos = true; }
        Anadir(FindObjectsOfType<NucleoReparacion>(), Tipo.Nucleo, c => c.transform);
        Anadir(FindObjectsOfType<LlaveCristal>(), Tipo.Llave, c => c.transform);
        Anadir(FindObjectsOfType<AltarOfrenda>(), Tipo.Altar, c => c.transform, c => (() => EstadoJuego.guardianDerrotado && !EstadoJuego.ofrendaHecha));
        Anadir(FindObjectsOfType<NidoEnemigos>(), Tipo.Nido, c => c.transform, c => (() => c.Vivo));
        if (JefeSerpiente.Actual != null) Anadir(new[] { JefeSerpiente.Actual }, Tipo.Jefe, c => c.transform);
        var gd = FindObjectOfType<Guardian>();
        if (gd != null) Anadir(new[] { gd }, Tipo.Jefe, c => c.transform, c => (() => c.gameObject.activeInHierarchy));
    }

    void RefrescarEstaticos()
    {
        Anadir(FindObjectsOfType<CristalRecogible>(), Tipo.Cristal, c =>
        {
            if (c.raiz != null) return c.raiz.transform;
            return c.transform.parent != null ? c.transform.parent : c.transform;
        });
        Anadir(FindObjectsOfType<RecogerArma>(), Tipo.Arma, c => c.transform);
        Anadir(FindObjectsOfType<Obelisco>(), Tipo.Obelisco, c => c.transform, c => (() => !c.Encendido));
        Anadir(FindObjectsOfType<SalidaNivel>(), Tipo.Nave, c => c.transform);
        Anadir(FindObjectsOfType<CofreDorado>(), Tipo.Cofre, c => c.transform);
        Anadir(FindObjectsOfType<Botiquin>(), Tipo.Botiquin, c => c.transform);
    }

    // ---------- bucle ----------
    void Update()
    {
        bool visible = EstadoJuego.misionAceptada && !Pausa.EnPausa;
        if (canvas.enabled != visible) canvas.enabled = visible;
        if (!visible) return;

        if (jugador == null) { var p = GameObject.FindGameObjectWithTag("Player"); if (p != null) jugador = p.transform; }
        if (cam == null) cam = Camera.main;
        if (jugador == null || cam == null) return;

        if (Entrada.Mapa) { mapaAbierto = !mapaAbierto; panelMapa.SetActive(mapaAbierto); }

        tRefresco -= Time.unscaledDeltaTime;
        if (tRefresco <= 0f) { tRefresco = 6f; Refrescar(); }

        acum += Time.unscaledDeltaTime;
        if (acum < 0.05f) return;      // los marcadores se actualizan a 20 Hz
        acum = 0f;
        float yaw = cam.transform.eulerAngles.y * Mathf.Deg2Rad;
        Vector3 f = new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw));
        Vector3 r = new Vector3(Mathf.Cos(yaw), 0, -Mathf.Sin(yaw));
        float radio = tamRadar * 0.5f;
        float escRadar = radio / rangoRadar;
        float escMapa = tamMapa / (mitadMundo * 2f);

        quitar.Clear();
        foreach (var kv in items)
        {
            var it = kv.Value;
            bool valido = it.t != null && it.t.gameObject.activeInHierarchy && (it.ok == null || it.ok());
            if (it.t == null) { quitar.Add(kv.Key); continue; }
            if (!valido) { it.radar.enabled = false; it.mapa.enabled = false; if (it.haz != null) it.haz.enabled = false; continue; }

            Vector3 d = it.t.position - jugador.position; d.y = 0;
            if (it.haz != null) it.haz.enabled = d.sqrMagnitude < 85f * 85f;
            // radar
            Vector2 p = new Vector2(Vector3.Dot(d, r), Vector3.Dot(d, f)) * escRadar;
            bool fuera = p.magnitude > radio - 8f;
            if (fuera && !alBorde[(int)it.tipo]) it.radar.enabled = false;
            else
            {
                it.radar.enabled = true;
                if (fuera) p = p.normalized * (radio - 8f);
                it.radar.rectTransform.anchoredPosition = p;
                float s = tamanos[(int)it.tipo] * (fuera ? 0.8f : 1f);
                if (it.radar.rectTransform.sizeDelta.x != s) it.radar.rectTransform.sizeDelta = new Vector2(s, s);
            }
            // mapa
            if (mapaAbierto)
            {
                it.mapa.enabled = true;
                it.mapa.rectTransform.anchoredPosition = new Vector2(it.t.position.x, it.t.position.z) * escMapa;
            }
        }
        foreach (var k in quitar)
        {
            var it = items[k];
            if (it.radar != null) Destroy(it.radar.gameObject);
            if (it.mapa != null) Destroy(it.mapa.gameObject);
            items.Remove(k);
        }

        if (mapaAbierto)
        {
            flechaMapa.anchoredPosition = new Vector2(jugador.position.x, jugador.position.z) * escMapa;
            flechaMapa.localRotation = Quaternion.Euler(0, 0, -jugador.eulerAngles.y);
        }
    }

    // ---------- sprites generados ----------
    static Sprite CrearDisco()
    {
        int n = 128; var tex = new Texture2D(n, n, TextureFormat.RGBA32, false); tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
        {
            float d = Vector2.Distance(new Vector2(x, y), new Vector2(n / 2f, n / 2f)) / (n / 2f);
            float a = Mathf.Clamp01((1f - d) * 24f);
            tex.SetPixel(x, y, new Color(1, 1, 1, a));
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
    }

    static Sprite CrearTriangulo()
    {
        int n = 64; var tex = new Texture2D(n, n, TextureFormat.RGBA32, false); tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
        {
            float v = y / (float)(n - 1);
            float ancho = (1f - v) * 0.5f;       // punta arriba
            float dx = Mathf.Abs(x / (float)(n - 1) - 0.5f);
            float a = dx <= ancho ? 1f : 0f;
            tex.SetPixel(x, y, new Color(1, 1, 1, a));
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
    }

    static Sprite CrearCuadrado()
    {
        var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        for (int y = 0; y < 4; y++) for (int x = 0; x < 4; x++) tex.SetPixel(x, y, Color.white);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f);
    }
}
