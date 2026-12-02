using UnityEngine;

// Ordena en columna los botones visibles del menu principal (los ocultos no dejan hueco).
public class PanelMenuExtra : MonoBehaviour
{
    public RectTransform[] orden;
    public float alto = 76f, separacion = 14f, ancho = 520f;
    public BotonMenuAccion[] extras;

    void OnEnable() { Colocar(); }
    void Update() { Colocar(); }

    void Colocar()
    {
        if (orden == null) return;
        int n = 0;
        foreach (var r in orden) if (r != null && Visible(r)) n++;
        float total = n * alto + Mathf.Max(0, n - 1) * separacion;
        float y = total * 0.5f - alto * 0.5f;
        foreach (var r in orden)
        {
            if (r == null) continue;
            bool v = Visible(r);
            if (r.gameObject.activeSelf != v) r.gameObject.SetActive(v);
            if (!v) continue;
            var ex = r.GetComponent<BotonMenuAccion>(); if (ex != null) ex.Refrescar();
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.sizeDelta = new Vector2(ancho, alto);
            r.anchoredPosition = new Vector2(0f, y);
            y -= alto + separacion;
        }
    }

    static bool Visible(RectTransform r) { var ex = r.GetComponent<BotonMenuAccion>(); return ex == null || ex.DebeVerse(); }
}
