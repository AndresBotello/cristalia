using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Muralla invisible alrededor del terreno: impide salir al vacío y avisa al jugador cuando se acerca al borde.
public class LimiteMapa : MonoBehaviour
{
    public Vector2 centro = Vector2.zero;
    public Vector2 mitad = new Vector2(100f, 100f);   // semitamaño del terreno
    public float margen = 3f;                          // la muralla queda este margen dentro del borde
    public float anchoAviso = 5f;                      // franja previa a la muralla donde sale el aviso
    public float alto = 80f;
    public float alturaBase = -20f;
    public string mensaje = "Has llegado al límite del mapa. Da media vuelta.";

    Transform jugador;
    float ultimoAviso = -999f, visibleHasta;
    TMP_Text etiqueta;

    void Awake() { Construir(); CrearEtiqueta(); }

    void CrearEtiqueta()
    {
        var c = new GameObject("CanvasLimite"); c.transform.SetParent(transform, false);
        var cv = c.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 40;
        var cs = c.AddComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1920, 1080); cs.matchWidthOrHeight = 0.5f;
        var t = new GameObject("Texto", typeof(RectTransform)); t.transform.SetParent(c.transform, false);
        var rt = (RectTransform)t.transform; rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f); rt.pivot = new Vector2(0.5f, 1f); rt.anchoredPosition = new Vector2(0f, -90f); rt.sizeDelta = new Vector2(1000f, 44f);
        etiqueta = t.AddComponent<TextMeshProUGUI>(); etiqueta.alignment = TextAlignmentOptions.Center; etiqueta.fontSize = 28f; etiqueta.color = new Color(1f, 0.9f, 0.55f, 0f); etiqueta.raycastTarget = false;
        etiqueta.text = mensaje;
    }

    void Construir()
    {
        float hx = mitad.x - margen, hz = mitad.y - margen, g = 8f;      // g: grosor de cada muro
        Muro("Norte", new Vector3(centro.x, 0, centro.y + hz + g * 0.5f), new Vector3(mitad.x * 2f + g * 2f, alto, g));
        Muro("Sur",   new Vector3(centro.x, 0, centro.y - hz - g * 0.5f), new Vector3(mitad.x * 2f + g * 2f, alto, g));
        Muro("Este",  new Vector3(centro.x + hx + g * 0.5f, 0, centro.y), new Vector3(g, alto, mitad.y * 2f + g * 2f));
        Muro("Oeste", new Vector3(centro.x - hx - g * 0.5f, 0, centro.y), new Vector3(g, alto, mitad.y * 2f + g * 2f));
    }

    void Muro(string nombre, Vector3 pos, Vector3 tam)
    {
        var go = new GameObject("Muralla" + nombre);
        go.transform.SetParent(transform, false);
        go.transform.position = new Vector3(pos.x, alturaBase + alto * 0.5f, pos.z);
        go.layer = 2;                                       // Ignore Raycast: las balas no chocan con la muralla
        var b = go.AddComponent<BoxCollider>(); b.size = tam;
    }

    void Update()
    {
        if (jugador == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p == null) return;
            jugador = p.transform;
        }
        Vector3 d = jugador.position;
        float limX = mitad.x - margen - anchoAviso, limZ = mitad.y - margen - anchoAviso;
        bool cerca = Mathf.Abs(d.x - centro.x) > limX || Mathf.Abs(d.z - centro.y) > limZ;
        if (cerca) visibleHasta = Time.time + 1.2f;
        if (etiqueta != null)
        {
            float a = Mathf.MoveTowards(etiqueta.color.a, Time.time < visibleHasta ? 1f : 0f, Time.unscaledDeltaTime * 3f);
            var col = etiqueta.color; col.a = a; etiqueta.color = col;
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(new Vector3(centro.x, 0f, centro.y), new Vector3((mitad.x - margen) * 2f, 2f, (mitad.y - margen) * 2f));
    }
}
