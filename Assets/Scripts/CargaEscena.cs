using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Carga de escenas asincrona con pantalla de "Cargando": evita que el celular se congele
// (y Android cierre la app por no responder) al entrar a una escena pesada.
public class CargaEscena : MonoBehaviour
{
    static bool cargando;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar() { cargando = false; }

    public static bool EnCurso { get { return cargando; } }

    public static void Ir(string nombre)
    {
        if (cargando) return;
        cargando = true;
        Time.timeScale = 1f;
        var g = new GameObject("CargaEscena");
        DontDestroyOnLoad(g);
        g.AddComponent<CargaEscena>().StartCoroutine(g.GetComponent<CargaEscena>().Cargar(nombre));
    }

    IEnumerator Cargar(string nombre)
    {
        var cg = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler));
        cg.transform.SetParent(transform, false);
        var c = cg.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 500;
        var sc = cg.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080);
        var fondo = new GameObject("Fondo", typeof(RectTransform), typeof(Image)); fondo.transform.SetParent(cg.transform, false);
        var fr = fondo.GetComponent<RectTransform>(); fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one; fr.offsetMin = fr.offsetMax = Vector2.zero;
        fondo.GetComponent<Image>().color = new Color(0.02f, 0.03f, 0.06f, 1f);
        var tg = new GameObject("Texto", typeof(RectTransform)); tg.transform.SetParent(cg.transform, false);
        var tr = tg.GetComponent<RectTransform>(); tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = tr.offsetMax = Vector2.zero;
        var t = tg.AddComponent<TextMeshProUGUI>(); t.alignment = TextAlignmentOptions.Center; t.fontSize = 56; t.color = new Color(0.7f, 0.95f, 1f, 1f);
        t.text = "Cargando…";

        // deja pintar la pantalla negra antes de empezar el trabajo pesado
        yield return null; yield return null;
        System.GC.Collect();
        var op = SceneManager.LoadSceneAsync(nombre);
        while (op != null && !op.isDone)
        {
            t.text = "Cargando…  " + Mathf.RoundToInt(Mathf.Clamp01(op.progress / 0.9f) * 100f) + "%";
            yield return null;
        }
        yield return null; yield return null;
        cargando = false;
        Destroy(gameObject);
    }
}
