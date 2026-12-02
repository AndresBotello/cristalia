using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

// Introducción al pulsar Jugar: la nave se estrella en el planeta y después aparece el cartel de misión.
// Los acechadores no atacan hasta que el jugador acepta (EstadoJuego.misionAceptada).
public class IntroNave : MonoBehaviour
{
    public Transform nave;                 // NaveEstrellada (pose final = pose actual en la escena)
    public GameObject[] ocultarHastaImpacto; // escombros, fuego, luz
    public float duracionCaida = 7f;

    Camera camIntro;
    Image negro;
    Canvas canvasFx;
    readonly List<Canvas> ocultos = new List<Canvas>();
    bool saltar;
    GameObject cartel;
    bool aceptada;

    class Pieza { public Transform t; public Vector3 pA, pF; public Quaternion rA, rF; public float delay; }
    readonly List<Pieza> piezas = new List<Pieza>();
    static float EaseOutBack(float x) { const float c1 = 1.2f, c3 = c1 + 1f; return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f); }
    void Romper(float s)
    {
        foreach (var p in piezas)
        {
            float e = EaseOutBack(Mathf.Clamp01((s - p.delay) / 0.8f));
            p.t.localPosition = Vector3.LerpUnclamped(p.pA, p.pF, e);
            p.t.localRotation = Quaternion.SlerpUnclamped(p.rA, p.rF, e);
        }
    }
    IEnumerator RestaurarTiempo(float seg) { yield return new WaitForSecondsRealtime(seg); if (!Pausa.EnPausa) Time.timeScale = 1f; }

    void Start()
    {
        if (!EstadoJuego.introPendiente) return;
        EstadoJuego.introPendiente = false;
        EstadoJuego.misionAceptada = false;
        StartCoroutine(Secuencia());
    }

    static string[] Textos(out string titulo)
    {
        titulo = "MISIÓN: REPARAR LA NAVE Y ABANDONAR EL PLANETA";
        return new[]
        {
            "Tu nave se ha estrellado en un planeta desconocido y el núcleo de reparación ha quedado destruido. Sin él no podrás despegar.",
            "CÓMO SALIR DEL PLANETA",
            "1. Recoge los 10 cristales repartidos por el terreno. Al reunirlos, el Guardián despertará.",
            "2. Derrota al Guardián. Después emergerá la Serpiente de Cristal.",
            "3. Derrota a la Serpiente: soltará el núcleo de reparación. Recógelo con E.",
            "4. Regresa a la nave y pulsa E junto a ella para repararla y despegar.",
            "EN EL CAMINO",
            "Consigue las 4 armas escondidas en el planeta. Una caja guarda además un cañón de cristal, ideal contra los jefes. Los acechadores atacan de noche; cuida tu salud y busca botiquines."
        };
    }

    IEnumerator Secuencia()
    {
        Pausa.InterfazAbierta = true;
        OptimizadorDistancia.Pausado = true;
        Cursor.lockState = CursorLockMode.None; Cursor.visible = false;
        foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            if (c.isActiveAndEnabled && c.renderMode == RenderMode.ScreenSpaceOverlay && c.name.StartsWith("Canvas")) { c.enabled = false; ocultos.Add(c); }
        CrearFundido();

        Vector3 pFin = nave.position; Quaternion rFin = nave.rotation;
        if (ocultarHastaImpacto != null) foreach (var g in ocultarHastaImpacto) if (g != null) g.SetActive(false);
        Vector3 fw = nave.forward; fw.y = 0f; fw.Normalize();
        // la parte trasera viaja pegada al fuselaje y se rompe al chocar
        string[] rotas = { "Cola", "Turbina_Grande", "Turbina_Pequena_Der", "Turbina_Pequena_Izq", "Puntal", "Ala_Der_A", "Ala_Der_B", "Ala_Izq_Enterrada" };
        piezas.Clear();
        foreach (Transform c in nave)
        {
            if (System.Array.IndexOf(rotas, c.name) < 0) continue;
            var p = new Pieza { t = c, pF = c.localPosition, rF = c.localRotation };
            p.pA = new Vector3(p.pF.x * 0.5f, p.pF.y * 0.6f, p.pF.z + 3.5f); p.rA = Quaternion.identity;
            p.delay = Mathf.InverseLerp(5f, -12f, p.pF.z) * 0.25f;
            piezas.Add(p); c.localPosition = p.pA; c.localRotation = p.rA;
        }
        var surcoGo = GameObject.Find("SurcoNave"); var surco = new List<KeyValuePair<float, Transform>>();
        var humo = GameObject.Find("HumoNave"); if (humo != null) humo.SetActive(false);

        Vector3 dir = -fw;                       // llega por detras: la nariz apunta hacia donde se desliza
        Vector3 pIni = pFin + dir * 120f + Vector3.up * 170f;
        // punto del choque (antes de su pose final): toca el suelo y se desliza hasta pFin
        Vector3 pImp = pFin + dir * 30f; pImp.y = pFin.y;
        RaycastHit hSuelo;
        if (Physics.Raycast(pImp + Vector3.up * 80f, Vector3.down, out hSuelo, 300f, ~0, QueryTriggerInteraction.Ignore)) pImp.y = hSuelo.point.y + 0.2f;
        Vector3 pCtl = Vector3.Lerp(pIni, pImp, 0.6f) + Vector3.up * (pIni.y - pImp.y) * 0.3f;   // trayectoria curva: planea alto y pica al final
        Quaternion miraPrev = Quaternion.identity;
        Vector3 cPos = pFin + fw * 16f + nave.right * 34f + Vector3.up * 6f;   // lateral y lejos del risco: se ve llegar a la nave contra el cielo
        if (surcoGo != null) { foreach (Transform c in surcoGo.transform) { surco.Add(new KeyValuePair<float, Transform>(Vector3.Dot(c.position - pImp, fw), c)); c.gameObject.SetActive(false); } }
        var go = new GameObject("CamaraIntro"); camIntro = go.AddComponent<Camera>(); camIntro.fieldOfView = 55f; camIntro.depth = 100; camIntro.farClipPlane = 1000f;
        go.transform.position = cPos;
        var al = go.AddComponent<AudioListener>();
        var otros = FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
        foreach (var o in otros) if (o != al) o.enabled = false;

        var audio = go.AddComponent<AudioSource>(); audio.spatialBlend = 0f; audio.volume = 0.9f;
        audio.PlayOneShot(EfectosRuntime.Silbido());

        var fuego = EfectosRuntime.Continuo(nave, Vector3.zero, new Color(1f, 0.55f, 0.15f, 0.9f), new Color(0.25f, 0.2f, 0.2f, 0.6f), 140f, 3.4f, 3f, 2.6f, true, 2f);
        var estela = EfectosRuntime.Continuo(nave, new Vector3(0f, 0f, -6f), new Color(0.14f, 0.13f, 0.15f, 0.95f), new Color(0.25f, 0.23f, 0.26f, 0.7f), 80f, 8f, 4f, 2.6f, false, 2.5f);
        nave.position = pIni; nave.rotation = Quaternion.LookRotation(-dir + Vector3.down * 0.5f);

        yield return Fundir(1f, 0f, 1.2f);
        float t = 0f;
        while (t < duracionCaida && !saltar)
        {
            t += Time.deltaTime;
            if (Entrada.Omitir) saltar = true;
            float k = Mathf.Clamp01(t / duracionCaida); float u = Mathf.Pow(k, 1.7f);   // acelera hacia el suelo
            nave.position = Bezier(pIni, pCtl, pImp, u);
            Vector3 vel = Bezier(pIni, pCtl, pImp, Mathf.Min(1f, u + 0.01f)) - nave.position;
            if (vel.sqrMagnitude > 0.0001f) miraPrev = Quaternion.LookRotation(vel.normalized);
            float balanceo = Mathf.Sin(t * 2.3f) * 14f * k + Mathf.Sin(t * 5.1f) * 5f * k;   // nave danada: se bambolea mas al acercarse
            nave.rotation = miraPrev * Quaternion.Euler(0f, 0f, balanceo);
            // en el ultimo tramo levanta la nariz para tocar el suelo casi de panza y deslizarse
            float flare = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.78f, 1f, k));
            nave.rotation = Quaternion.Slerp(nave.rotation, rFin * Quaternion.Euler(9f, 0f, 0f), flare);
            Quaternion deseada = Quaternion.LookRotation(nave.position - cPos);
            camIntro.transform.rotation = Quaternion.Slerp(camIntro.transform.rotation, deseada, Time.deltaTime * 4f);
            camIntro.fieldOfView = Mathf.Lerp(50f, 66f, k);
            camIntro.transform.position = cPos + Random.insideUnitSphere * (0.03f + 0.22f * k * k);
            yield return null;
        }

        // impacto
        Quaternion rImp = nave.rotation;
        nave.position = pImp;
        audio.Stop(); audio.PlayOneShot(EfectosRuntime.Estruendo());
        EfectosRuntime.Rafaga(pImp, new Color(1f, 0.7f, 0.2f, 1f), new Color(0.3f, 0.25f, 0.2f, 0.8f), 160, 4f, 22f, 2.2f, true, -2f, 3f);
        EfectosRuntime.Rafaga(pImp, new Color(0.5f, 0.42f, 0.35f, 0.9f), new Color(0.3f, 0.28f, 0.25f, 0.6f), 120, 5f, 14f, 3.5f, false, 0f, 4f);
        if (ocultarHastaImpacto != null) foreach (var g in ocultarHastaImpacto) if (g != null) g.SetActive(true);
        TemblorCamara.Temblar(2.2f, 1.3f);
        if (humo != null) humo.SetActive(true);
        EfectosRuntime.Rafaga(pImp, new Color(0.45f, 0.36f, 0.3f, 0.95f), new Color(0.3f, 0.26f, 0.22f, 0.7f), 90, 6f, 18f, 1.4f, false, 6f, 3f);   // tierra y rocas proyectadas
        Time.timeScale = 0.35f; StartCoroutine(RestaurarTiempo(0.7f));
        // desliza por el suelo frenando poco a poco, soltando chispas y polvo, y se asienta en su pose final
        float tt = 0f, tChispa = 0f; const float durDesliz = 3.6f;
        while (tt < durDesliz && !saltar)
        {
            tt += Time.deltaTime;
            if (Entrada.Omitir) saltar = true;
            float s = Mathf.Clamp01(tt / durDesliz);
            float e = 1f - Mathf.Pow(1f - s, 2.4f);
            float sac = 1f - s;
            nave.position = Vector3.Lerp(pImp, pFin, e);
            Romper(tt);
            float avance = Vector3.Dot(nave.position - pImp, fw) + 6f;
            foreach (var sc in surco) if (!sc.Value.gameObject.activeSelf && sc.Key <= avance) sc.Value.gameObject.SetActive(true);
            nave.rotation = Quaternion.Slerp(rImp, rFin, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.85f, s)))
                          * Quaternion.Euler(Mathf.Sin(tt * 14f) * 2.5f * sac, Mathf.Sin(tt * 6f) * 5f * sac, Mathf.Sin(tt * 9f) * 4f * sac);
            tChispa -= Time.deltaTime;
            if (tChispa <= 0f && s < 0.8f)
            {
                tChispa = 0.2f;
                EfectosRuntime.Rafaga(nave.position, new Color(1f, 0.75f, 0.3f, 1f), new Color(0.3f, 0.25f, 0.2f, 0.6f), 30, 2f, 9f, 1.2f, true, -2f, 1.5f);
                EfectosRuntime.Rafaga(nave.position, new Color(0.5f, 0.42f, 0.35f, 0.8f), new Color(0.3f, 0.28f, 0.25f, 0.5f), 25, 3f, 5f, 2.5f, false, 0f, 3f);
            }
            camIntro.transform.position = cPos + Random.insideUnitSphere * 0.45f * Mathf.Clamp01(1f - tt / 1.6f);
            camIntro.transform.rotation = Quaternion.Slerp(camIntro.transform.rotation, Quaternion.LookRotation(nave.position + Vector3.up * 2f - camIntro.transform.position), Time.deltaTime * 3f);
            yield return null;
        }
        nave.position = pFin; nave.rotation = rFin;
        Time.timeScale = 1f; Romper(10f);
        foreach (var sc in surco) sc.Value.gameObject.SetActive(true);
        if (humo != null) humo.SetActive(true);
        if (fuego != null) Destroy(fuego.gameObject, 0.1f);
        if (estela != null) Destroy(estela.gameObject, 4f);
        EfectosRuntime.Rafaga(pFin, new Color(0.5f, 0.42f, 0.35f, 0.8f), new Color(0.3f, 0.28f, 0.25f, 0.5f), 40, 4f, 6f, 3f, false, 0f, 3.5f);
        float t3 = 0f;
        while (t3 < 1.4f)
        {
            t3 += Time.deltaTime;
            camIntro.transform.rotation = Quaternion.Slerp(camIntro.transform.rotation, Quaternion.LookRotation(pFin + Vector3.up * 2f - camIntro.transform.position), Time.deltaTime * 3f);
            yield return null;
        }

        yield return Fundir(0f, 1f, 0.9f);
        Destroy(camIntro.gameObject); camIntro = null;
        OptimizadorDistancia.Pausado = false;
        foreach (var o in otros) if (o != null) o.enabled = true;
        foreach (var c in ocultos) if (c != null) c.enabled = true;
        yield return Fundir(1f, 0f, 0.9f);

        // el cartel con la lista de objetivos se sustituyo por el tutorial con diapositivas (TutorialMision)
        Time.timeScale = 1f; Pausa.InterfazAbierta = false;
        if (!EntradaTactil.Activa) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        EstadoJuego.misionAceptada = true;
        var dron = FindAnyObjectByType<DronCompanero>();
        if (dron != null) dron.Dialogo("Sistemas en línea, capitán. Busca un arma: en cuanto tengas una, yo me encargo de los que se acerquen. Pulsa M para ver el mapa.");
        var inv = InventarioArmas.Instancia;
        if (SeleccionPersonaje.Indice == 1 && dron != null)   // Betsy contesta cuando el dron termina de hablar
            while (Time.unscaledTime < dron.HablandoHasta + 0.5f) yield return null;
        if (inv != null)
        {
            string frase = SeleccionPersonaje.Indice == 1 ? "Betsy: ¡Erda Carajo!  " : "";   // Betsy reacciona al aceptar la misión
            if (frase.Length > 0)
            {
                var voz = Resources.Load<AudioClip>("Voces/Betsy_ErdaCarajo");
                if (voz != null) { var vgo = new GameObject("VozBetsy"); var a = vgo.AddComponent<AudioSource>(); a.spatialBlend = 0f; a.volume = 1f; a.PlayOneShot(voz); Destroy(vgo, voz.length + 0.5f); }
            }
            inv.Mensaje(frase + "Misión aceptada. Busca los cristales y consigue un arma: los acechadores ya te vigilan.", frase.Length > 0 ? 7f : 6f);
        }
        if (canvasFx != null) Destroy(canvasFx.gameObject);
    }

    static Vector3 Bezier(Vector3 a, Vector3 b, Vector3 c, float u)
    {
        float v = 1f - u;
        return v * v * a + 2f * v * u * b + u * u * c;
    }

    void CrearFundido()
    {
        var g = new GameObject("CanvasIntro"); canvasFx = g.AddComponent<Canvas>(); canvasFx.renderMode = RenderMode.ScreenSpaceOverlay; canvasFx.sortingOrder = 500;
        var cs = g.AddComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1920, 1080); cs.matchWidthOrHeight = 1f;
        var i = new GameObject("Negro", typeof(RectTransform), typeof(Image)); i.transform.SetParent(g.transform, false);
        var rt = (RectTransform)i.transform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        negro = i.GetComponent<Image>(); negro.color = Color.black; negro.raycastTarget = false;
    }

    IEnumerator Fundir(float de, float a, float dur)
    {
        float t = 0f;
        while (t < dur) { t += Time.unscaledDeltaTime; var c = negro.color; c.a = Mathf.Lerp(de, a, t / dur); negro.color = c; yield return null; }
        var f = negro.color; f.a = a; negro.color = f;
    }

    TMP_Text Texto(Transform padre, string nombre, string txt, float tam, FontStyles est, Color col, Vector2 pos, Vector2 dim)
    {
        var go = new GameObject(nombre, typeof(RectTransform)); go.transform.SetParent(padre, false);
        var rt = (RectTransform)go.transform; rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f); rt.pivot = new Vector2(0.5f, 1f); rt.anchoredPosition = pos; rt.sizeDelta = dim;
        var t = go.AddComponent<TextMeshProUGUI>(); t.text = Entrada.Adaptar(txt); t.fontSize = tam; t.fontStyle = est; t.color = col; t.alignment = TextAlignmentOptions.TopLeft; t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.Normal;
        return t;
    }

    IEnumerator MostrarCartel()
    {
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        string titulo; var lineas = Textos(out titulo);

        cartel = new GameObject("CartelMision", typeof(RectTransform), typeof(Image)); cartel.transform.SetParent(canvasFx.transform, false);
        var rt = (RectTransform)cartel.transform; rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.sizeDelta = new Vector2(1100f, 760f);
        cartel.GetComponent<Image>().color = new Color(0.04f, 0.07f, 0.1f, 0.94f);
        var t = Texto(cartel.transform, "Titulo", titulo, 36f, FontStyles.Bold, new Color(0.45f, 1f, 1f), new Vector2(0f, -22f), new Vector2(1040f, 100f));
        t.alignment = TextAlignmentOptions.Center;
        float y = -110f;
        for (int i = 0; i < lineas.Length; i++)
        {
            bool cab = lineas[i] == "CÓMO SALIR DEL PLANETA" || lineas[i] == "EN EL CAMINO";
            float h = cab ? 40f : (lineas[i].Length > 90 ? 76f : 42f);
            Texto(cartel.transform, "L" + i, lineas[i], cab ? 28f : 25f, cab ? FontStyles.Bold : FontStyles.Normal, cab ? new Color(1f, 0.85f, 0.4f) : Color.white, new Vector2(0f, y), new Vector2(1000f, h));
            y -= h + (cab ? 2f : 8f);
        }

        var bg = new GameObject("Aceptar", typeof(RectTransform), typeof(Image), typeof(Button)); bg.transform.SetParent(cartel.transform, false);
        var brt = (RectTransform)bg.transform; brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0f); brt.pivot = new Vector2(0.5f, 0f); brt.sizeDelta = new Vector2(360f, 64f); brt.anchoredPosition = new Vector2(0f, 26f);
        bg.GetComponent<Image>().color = new Color(0.1f, 0.55f, 0.6f);
        var btn = bg.GetComponent<Button>(); btn.onClick.AddListener(() => aceptada = true);
        var bt = Texto(bg.transform, "Txt", Entrada.Adaptar("ACEPTAR MISIÓN  (Enter)"), 26f, FontStyles.Bold, Color.white, Vector2.zero, new Vector2(360f, 64f));
        bt.alignment = TextAlignmentOptions.Center; bt.rectTransform.anchorMin = Vector2.zero; bt.rectTransform.anchorMax = Vector2.one; bt.rectTransform.offsetMin = bt.rectTransform.offsetMax = Vector2.zero;
        if (UnityEngine.EventSystems.EventSystem.current == null)
            new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
        if (canvasFx.GetComponent<GraphicRaycaster>() == null) canvasFx.gameObject.AddComponent<GraphicRaycaster>();

        while (!aceptada)
        {
            if (Entrada.Enviar) aceptada = true;
            yield return null;
        }
        Destroy(cartel);
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
        Pausa.InterfazAbierta = false;
    }
}
