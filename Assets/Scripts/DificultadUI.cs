using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Botones "Dificultad" (menú principal y pausa) y "Continuar partida" (menú principal). Se crea solo al cargar cualquier escena.
public class DificultadUI : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Crear()
    {
        if (FindFirstObjectByType<DificultadUI>() != null) return;
        var g = new GameObject("DificultadUI");
        DontDestroyOnLoad(g);
        g.AddComponent<DificultadUI>();
    }

    Canvas canvas; GameObject bDif, bCont, bVib; TMP_Text tDif, tVib;
    MenuPrincipal menu; string escenaMenu = "";

    void Awake()
    {
        var go = new GameObject("Canvas"); go.transform.SetParent(transform, false);
        canvas = go.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 60;
        var cs = go.AddComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1920, 1080); cs.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        bDif = Boton(go.transform, "Dificultad", new Vector2(0, 70), out tDif, () => { Dificultad.Siguiente(); Refrescar(); });
        TMP_Text tc;
        bCont = Boton(go.transform, "Continuar", new Vector2(0, 150), out tc, () => { if (Guardado.Cargar()) { Time.timeScale = 1f; SceneManager.LoadScene("SampleScene"); } });
        tc.text = "Continuar partida guardada";
        bVib = Boton(go.transform, "Vibracion", new Vector2(0, 230), out tVib, () => { Entrada.Vibracion = !Entrada.Vibracion; Refrescar(); });
        Refrescar();
        canvas.enabled = false;
    }

    GameObject Boton(Transform padre, string nombre, Vector2 pos, out TMP_Text texto, UnityEngine.Events.UnityAction accion)
    {
        var g = new GameObject(nombre, typeof(RectTransform)); g.transform.SetParent(padre, false);
        var rt = g.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f);
        rt.sizeDelta = new Vector2(520, 64); rt.anchoredPosition = pos;
        var img = g.AddComponent<Image>(); img.color = new Color(0.05f, 0.15f, 0.18f, 0.88f);
        var b = g.AddComponent<Button>(); b.targetGraphic = img; b.onClick.AddListener(accion);
        var cols = b.colors; cols.highlightedColor = new Color(0.4f, 1f, 1f, 1f); cols.pressedColor = new Color(0.7f, 1f, 1f, 1f); b.colors = cols;
        var tg = new GameObject("Texto", typeof(RectTransform)); tg.transform.SetParent(g.transform, false);
        var tr = tg.GetComponent<RectTransform>(); tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = tr.offsetMax = Vector2.zero;
        texto = tg.AddComponent<TextMeshProUGUI>(); texto.fontSize = 32; texto.alignment = TextAlignmentOptions.Center; texto.color = Color.white; texto.raycastTarget = false;
        return g;
    }

    void Refrescar() { tDif.text = "Dificultad: " + Dificultad.Nombre; if (tVib != null) tVib.text = "Vibración del mando: " + (Entrada.Vibracion ? "Sí" : "No"); }

    void Update()
    {
        string esc = SceneManager.GetActiveScene().name;
        if (esc != escenaMenu) { escenaMenu = esc; menu = FindFirstObjectByType<MenuPrincipal>(); }
        bool enMenu = menu != null;
        bool visible;
        if (enMenu) visible = false;   // en el menu principal los botones viven dentro del propio menu (PanelMenuExtra)
        else visible = Pausa.EnPausa;
        if (canvas.enabled != visible) canvas.enabled = visible;
        if (!visible) return;
        bCont.SetActive(enMenu && Guardado.Hay);
        bDif.SetActive(true);
        bVib.SetActive(UnityEngine.InputSystem.Gamepad.current != null);
        Refrescar();
        if (EventSystem.current == null) return;
    }
}
