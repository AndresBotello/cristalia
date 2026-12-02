using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class Linterna : MonoBehaviour
{
    public Light luz;
    public Image icono;
    public RectTransform relleno;
    public Image rellenoImagen;
    public CanvasGroup grupo;
    public CharacterController jugador;
    public CicloDiaNoche ciclo;

    public float bateria = 100f;
    public float segundosPorPunto = 3f;     // gasto: 1 punto cada 3 s encendida
    public float recargaPorSegundo = 1f;    // recarga: 1 punto por segundo apagada
    public float intensidadDia = 1.3f;
    public float intensidadNoche = 2f;      // tope
    public float balanceoPos = 0.012f;
    public float balanceoRot = 1.2f;

    bool encendida, agotada;
    float tiempoParpadeo, fase, amp;
    int parpadeosRestantes;
    AudioSource fuente;
    AudioClip clic;
    Vector3 posBase;
    Quaternion rotBase;

    static readonly Color tintaEncendida = new Color32(255, 235, 200, 255);

    void Awake()
    {
        if (luz != null)
        {
            posBase = luz.transform.localPosition;
            rotBase = luz.transform.localRotation;
            luz.enabled = false;
        }
        fuente = gameObject.AddComponent<AudioSource>();
        fuente.playOnAwake = false; fuente.spatialBlend = 0f; fuente.volume = 0.5f;
        clic = CrearClic();
    }

    static AudioClip CrearClic()
    {
        int sr = 22050; int n = (int)(sr * 0.04f);
        var d = new float[n]; var rnd = new System.Random(5);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)n;
            float env = Mathf.Exp(-t * 9f);
            d[i] = ((float)(rnd.NextDouble() * 2 - 1) * 0.6f + Mathf.Sin(i * 0.5f) * 0.4f) * env * 0.6f;
        }
        var c = AudioClip.Create("ClicLinterna", n, 1, sr, false);
        c.SetData(d, 0);
        return c;
    }

    float FactorNoche()
    {
        if (ciclo == null) ciclo = FindFirstObjectByType<CicloDiaNoche>();
        if (ciclo != null && ciclo.factorNoche != null && ciclo.factorNoche.length > 0)
            return Mathf.Clamp01(ciclo.factorNoche.Evaluate(Mathf.Repeat(0.25f + EstadoMundo.Hora, 1f)));
        return 0f;
    }

    void Alternar(bool on)
    {
        encendida = on;
        if (luz != null) luz.enabled = on;
        if (fuente != null && clic != null) fuente.PlayOneShot(clic);
    }

    void Update()
    {
        if (Pausa.EnPausa) return;
        float dt = Time.deltaTime;

        if (Entrada.Linterna && parpadeosRestantes == 0)
        {
            if (encendida) Alternar(false);
            else if (!agotada && bateria > 0f) Alternar(true);
        }

        if (encendida)
        {
            bateria = Mathf.Max(0f, bateria - dt / segundosPorPunto);
            if (bateria <= 0f && !agotada)
            {
                bateria = 0f;
                agotada = true;
                parpadeosRestantes = 8;      // parpadeo corto y se apaga
                tiempoParpadeo = 0f;
            }
        }
        else
        {
            bateria = Mathf.Min(100f, bateria + recargaPorSegundo * dt);
            if (agotada && bateria >= 5f) agotada = false;
        }

        if (parpadeosRestantes > 0)
        {
            tiempoParpadeo += dt;
            if (tiempoParpadeo >= 0.09f)
            {
                tiempoParpadeo = 0f;
                parpadeosRestantes--;
                bool on = parpadeosRestantes % 2 == 1;
                if (luz != null) luz.enabled = on && parpadeosRestantes > 0;
                if (parpadeosRestantes == 0)
                {
                    encendida = false;
                    if (luz != null) luz.enabled = false;
                    if (fuente != null && clic != null) fuente.PlayOneShot(clic);
                }
            }
        }

        if (luz != null && luz.enabled)
        {
            float nf = FactorNoche();
            luz.intensity = Mathf.Min(2f, Mathf.Lerp(intensidadDia, intensidadNoche, nf));
            luz.range = Mathf.Min(luz.range, 25f);
            Balanceo(dt);
        }

        ActualizarUI();
    }

    void Balanceo(float dt)
    {
        float vel = 0f;
        if (jugador != null) { var v = jugador.velocity; v.y = 0f; vel = v.magnitude; }
        amp = Mathf.MoveTowards(amp, Mathf.Clamp01(vel / 5f), dt * 4f);
        fase += dt * (6f + vel);
        var t = luz.transform;
        t.localPosition = posBase + new Vector3(Mathf.Sin(fase * 0.5f) * balanceoPos, Mathf.Abs(Mathf.Sin(fase)) * balanceoPos, 0f) * amp;
        t.localRotation = rotBase * Quaternion.Euler(Mathf.Sin(fase) * balanceoRot * amp, Mathf.Sin(fase * 0.5f) * balanceoRot * amp, 0f);
    }

    void ActualizarUI()
    {
        float r = Mathf.Clamp01(bateria / 100f);
        if (relleno != null) relleno.anchorMax = new Vector2(r, 1f);
        Color cb = r < 0.2f ? new Color(0.95f, 0.2f, 0.15f) : new Color(1f, 0.85f, 0.45f);
        if (rellenoImagen != null) rellenoImagen.color = cb;
        if (icono != null)
        {
            Color c = encendida ? tintaEncendida : new Color(0.6f, 0.6f, 0.6f, 1f);
            if (agotada) c = new Color(0.95f, 0.25f, 0.2f, 1f);
            icono.color = c;
        }
        if (grupo != null)
            grupo.alpha = agotada ? (Mathf.Sin(Time.unscaledTime * 12f) > 0f ? 1f : 0.25f) : 1f;
    }
}
