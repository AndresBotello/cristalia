using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Final en Escena2: la nave reparada desciende desde el cielo y aterriza en la plataforma mientras una camara la sigue.
// CelebracionFinal espera a que termine (EnCurso) para mostrar la victoria y lanzar la celebracion.
public class NaveLlegada : MonoBehaviour
{
    public static bool EnCurso;
    public GameObject plataforma;
    public float altura = 60f, duracion = 10f;
    public Vector3 camPos = new Vector3(-26f, 8f, 40f);

    Vector3 destino; Quaternion rotDestino;

    static float Suave(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

    void Awake()
    {
        destino = transform.position; rotDestino = transform.rotation;
        EnCurso = false;
        if (!EstadoJuego.juegoTerminado) { Ocultar(); return; }
        if (EstadoJuego.victoriaMostrada) return;      // ya se vio: la nave solo esta aparcada
        EnCurso = true;
        transform.position = destino + new Vector3(0f, altura, -34f);
    }

    void Ocultar() { if (plataforma != null) plataforma.SetActive(false); gameObject.SetActive(false); }

    void Start() { if (EnCurso) StartCoroutine(Aterrizar()); }

    IEnumerator Aterrizar()
    {
        yield return null;
        var principal = Camera.main;
        var go = new GameObject("CamLlegada"); var cam = go.AddComponent<Camera>();
        if (principal != null)
        {
            cam.CopyFrom(principal);
            var dp = principal.GetUniversalAdditionalCameraData(); var dn = go.AddComponent<UniversalAdditionalCameraData>();
            if (dp != null && dn != null) { dn.renderPostProcessing = dp.renderPostProcessing; dn.antialiasing = dp.antialiasing; }
            var al = principal.GetComponent<AudioListener>(); if (al != null) al.enabled = false;
            principal.enabled = false;
        }
        cam.depth = 50f; go.AddComponent<AudioListener>(); cam.fieldOfView = 58f;
        var ocultos = new System.Collections.Generic.List<Canvas>();
        foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            if (c.enabled && c.renderMode == RenderMode.ScreenSpaceOverlay) { c.enabled = false; ocultos.Add(c); }
        var pj = GameObject.FindGameObjectWithTag("Player"); var ctl = pj != null ? pj.GetComponent<JugadorControl>() : null;

        var fuego = EfectosRuntime.Continuo(transform, new Vector3(0f, 2.5f, -11.5f), new Color(1f, 0.85f, 0.5f, 1f), new Color(0.4f, 0.8f, 1f, 1f), 0f, 2.2f, 12f, 1f, true, 0.6f);
        var lgo = new GameObject("LuzAterrizaje"); lgo.transform.SetParent(transform, false); lgo.transform.localPosition = new Vector3(0f, -1f, 0f);
        var luz = lgo.AddComponent<Light>(); luz.type = LightType.Point; luz.color = new Color(0.6f, 0.95f, 1f); luz.range = 22f; luz.intensity = 0f;

        Vector3 inicio = transform.position; float t = 0f, polvo = 0f; bool puffFinal = false;
        Vector3 mira = destino + Vector3.up * 8f;
        while (t < duracion + 1.5f)
        {
            t += Time.deltaTime; if (ctl != null) ctl.Aturdir(0.3f);
            float k = Mathf.Clamp01(t / duracion);
            float e = 1f - Mathf.Pow(1f - k, 2.3f);               // frena al acercarse
            transform.position = Vector3.Lerp(inicio, destino, e);
            float cabeceo = k < 0.75f ? Mathf.Lerp(12f, -6f, Suave(k / 0.75f)) : Mathf.Lerp(-6f, 0f, Suave((k - 0.75f) / 0.25f));
            float alabeo = Mathf.Sin(k * 5f) * 5f * (1f - k);
            transform.rotation = rotDestino * Quaternion.Euler(cabeceo, 0f, alabeo);

            float pot = k < 0.96f ? 1f : Mathf.Clamp01(1f - (k - 0.96f) / 0.04f);
            var em = fuego.emission; em.rateOverTime = 110f * pot;
            luz.intensity = 2f * pot * (0.9f + 0.1f * Mathf.PerlinNoise(t * 9f, 1f));
            float alto = transform.position.y - destino.y;
            polvo -= Time.deltaTime;
            if (alto < 20f && polvo <= 0f && k < 1f)
            {
                polvo = 0.18f;
                EfectosRuntime.Rafaga(new Vector3(destino.x, 0.4f, destino.z - 2f), new Color(0.62f, 0.55f, 0.48f, 0.7f), new Color(0.4f, 0.38f, 0.36f, 0.5f), 34, 3.4f, 13f, 2.6f, false, -0.02f, 7f);
            }
            if (k >= 1f && !puffFinal) { puffFinal = true; TemblorCamara.Temblar(0.5f, 0.03f); EfectosRuntime.Rafaga(new Vector3(destino.x, 0.5f, destino.z - 2f), new Color(0.7f, 0.62f, 0.55f, 0.8f), new Color(0.5f, 0.46f, 0.42f, 0.5f), 60, 4.2f, 15f, 3f, false, -0.02f, 9f); }

            // camara: toma lateral que sigue a la nave y se acerca despacio
            Vector3 pos = Vector3.Lerp(camPos, camPos + new Vector3(10f, 2f, 8f), Suave(t / (duracion + 1.5f)));
            Vector3 objetivo = transform.position + Vector3.up * 3f;
            mira = Vector3.Lerp(mira, objetivo, Mathf.Clamp01(Time.deltaTime * 4f));
            cam.transform.position = pos; cam.transform.rotation = Quaternion.LookRotation(mira - pos, Vector3.up);
            yield return null;
        }
        luz.intensity = 0.8f; luz.color = new Color(0.5f, 0.9f, 1f); luz.range = 14f;
        transform.position = destino; transform.rotation = rotDestino;
        fuego.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        if (principal != null) { principal.enabled = true; var al = principal.GetComponent<AudioListener>(); if (al != null) al.enabled = true; }
        foreach (var c in ocultos) if (c != null) c.enabled = true;
        Destroy(go);
        EnCurso = false;
    }
}
