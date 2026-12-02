using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Estilo de boton del menu: panel oscuro translucido con barra de acento a la izquierda que reacciona al raton / teclado / mando.
[RequireComponent(typeof(Button))]
public class BotonMenuEstilo : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public bool principal;
    public bool centrado;

    static readonly Color Normal = new Color(0.03f, 0.06f, 0.13f, 0.74f);
    static readonly Color Sobre = new Color(0.07f, 0.30f, 0.46f, 0.94f);
    static readonly Color Prin = new Color(0.05f, 0.40f, 0.58f, 0.92f);
    static readonly Color Acento = new Color(0.35f, 0.92f, 1f, 1f);

    Image fondo, barra; TMP_Text texto; RectTransform rt, rtTexto;
    float k; bool sobre;

    void Awake()
    {
        fondo = GetComponent<Image>(); rt = (RectTransform)transform;
        GetComponent<Button>().transition = Selectable.Transition.None;
        texto = GetComponentInChildren<TMP_Text>(true);
        if (texto != null)
        {
            rtTexto = texto.rectTransform;
            rtTexto.anchorMin = Vector2.zero; rtTexto.anchorMax = Vector2.one;
            rtTexto.offsetMin = new Vector2(centrado ? 10f : 42f, 0f); rtTexto.offsetMax = new Vector2(-10f, 0f);
            texto.alignment = centrado ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft;
            texto.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
            texto.characterSpacing = 5f; texto.fontSize = principal ? 38f : 32f; texto.textWrappingMode = TextWrappingModes.NoWrap;
            texto.raycastTarget = false;
        }
        var b = transform.Find("Acento");
        if (b == null)
        {
            var g = new GameObject("Acento", typeof(RectTransform), typeof(Image));
            g.transform.SetParent(transform, false); g.transform.SetAsFirstSibling();
            b = g.transform;
        }
        barra = b.GetComponent<Image>(); barra.raycastTarget = false; barra.color = Acento;
        var brt = (RectTransform)b; brt.anchorMin = new Vector2(0f, 0f); brt.anchorMax = new Vector2(0f, 1f); brt.pivot = new Vector2(0f, 0.5f);
        brt.sizeDelta = new Vector2(centrado ? 0f : 6f, 0f); brt.anchoredPosition = Vector2.zero;
        if (centrado) barra.enabled = false;
        Aplicar();
    }

    void OnEnable() { k = 0f; sobre = false; if (fondo != null) Aplicar(); }
    public void OnPointerEnter(PointerEventData e) { sobre = true; }
    public void OnPointerExit(PointerEventData e) { sobre = false; }

    void Update()
    {
        bool sel = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;
        k = Mathf.MoveTowards(k, (sobre || sel) ? 1f : 0f, Time.unscaledDeltaTime * 9f);
        Aplicar();
    }

    void Aplicar()
    {
        float e = k * k * (3f - 2f * k);
        fondo.color = Color.Lerp(principal ? Prin : Normal, Sobre, e);
        if (!centrado) { var s = barra.rectTransform.sizeDelta; s.x = Mathf.Lerp(6f, principal ? 14f : 12f, e); barra.rectTransform.sizeDelta = s; }
        barra.color = Color.Lerp(new Color(0.35f, 0.92f, 1f, principal ? 1f : 0.65f), Color.white, e);
        if (rtTexto != null && !centrado) rtTexto.offsetMin = new Vector2(42f + 12f * e, 0f);
        if (texto != null) texto.color = Color.Lerp(new Color(0.86f, 0.93f, 1f), Color.white, e);
        rt.localScale = Vector3.one * (1f + 0.025f * e);
    }
}
