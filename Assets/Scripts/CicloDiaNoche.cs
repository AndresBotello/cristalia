using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Avanza EstadoMundo.Hora (0 = mediodia, 0.5 = medianoche) y aplica la hora a sol, ambiente, niebla, cielo y luces/emisiones nocturnas.
// Las curvas y gradientes se leen en la fase interna t = 0.25 + Hora (0 amanecer, 0.25 mediodia, 0.5 atardecer, 0.75 medianoche).
public class CicloDiaNoche : MonoBehaviour
{
    [Header("Tiempo")]
    public float duracionCiclo = 90f;                 // segundos para una vuelta completa
    [Range(0f, 1f)] public float hora;                // solo lectura: copia de EstadoMundo.Hora
    public bool pausado;

    [Header("Sol y ambiente")]
    public Light luzSol;
    public float yawSol = 300f;
    public Gradient colorLuz;
    public AnimationCurve intensidadLuz;
    public Gradient colorAmbiente;

    [Header("Niebla")]
    public Gradient colorNiebla;
    public AnimationCurve densidadNiebla;

    [Header("Cielo (Skybox Procedural)")]
    public Material skybox;
    public Gradient tintCielo;
    public Gradient colorSuelo;
    public AnimationCurve exposicionCielo;

    [Header("Noche")]
    public AnimationCurve factorNoche;                // 0 dia, 1 noche
    public Material[] materialesEmisivos;
    public Color[] coloresNoche;                      // opcional: color de emision nocturna por material (si no, usa el color base)
    public Color[] emisionDiaFija;                    // opcional: emision de dia por material (si no, la lee al iniciar)
    public float emisionNoche = 2.5f;
    public Light[] lucesNocturnas;                    // farolas, luces del letrero...
    public float[] intensidadesNoche;
    public Light luzLago;
    public float intensidadLuzLagoNoche = 2f;

    [Header("Bloom (opcional)")]
    public Volume volumenGlobal;
    public float bloomDia = 1.2f;
    public float bloomNoche = 2.4f;

    Bloom bloom;
    Color[] colorBase;
    Color[] emisionDia;
    bool guardado;

    void Awake()
    {
        Guardar();
        AplicarHora(EstadoMundo.Hora);   // aplica el estado inmediatamente
    }

    void Update()
    {
        if (!guardado) Guardar();

        if (!pausado && duracionCiclo > 0.01f)
            EstadoMundo.Hora = Mathf.Repeat(EstadoMundo.Hora + Time.deltaTime / duracionCiclo, 1f);

        AplicarHora(EstadoMundo.Hora);
    }

    void OnDisable()
    {
        if (!guardado || materialesEmisivos == null || !Application.isPlaying) return;
        for (int i = 0; i < materialesEmisivos.Length; i++)
            if (materialesEmisivos[i] != null) PonerEmision(materialesEmisivos[i], emisionDia[i]);
    }

    void Guardar()
    {
        int n = materialesEmisivos != null ? materialesEmisivos.Length : 0;
        colorBase = new Color[n];
        emisionDia = new Color[n];
        bool fija = emisionDiaFija != null && emisionDiaFija.Length == n;
        for (int i = 0; i < n; i++)
        {
            var m = materialesEmisivos[i];
            if (m == null) continue;
            colorBase[i] = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.GetColor("_Color");
            emisionDia[i] = fija ? emisionDiaFija[i] : m.GetColor("_EmissionColor");
        }
        guardado = true;
    }

    static void PonerEmision(Material m, Color c)
    {
        m.SetColor("_EmissionColor", c);
        if (c.maxColorComponent > 0.001f) m.EnableKeyword("_EMISSION"); else m.DisableKeyword("_EMISSION");
    }

    // salta a la siguiente fase de EstadoMundo.Hora: dia (0), atardecer (0.25), noche (0.5), amanecer (0.75)
    public void SiguienteFase()
    {
        float[] fases = { 0f, 0.25f, 0.5f, 0.75f };
        foreach (float f in fases)
            if (f > EstadoMundo.Hora + 0.001f) { EstadoMundo.Hora = f; return; }
        EstadoMundo.Hora = 0f;
    }

    [ContextMenu("Aplicar hora actual")]
    void AplicarAhora() { AplicarHora(EstadoMundo.Hora); }

    public void AplicarHora(float h)
    {
        if (!guardado) Guardar();
        hora = h;
        float t = Mathf.Repeat(0.25f + h, 1f);   // fase interna de las curvas

        if (luzSol != null)
        {
            luzSol.transform.rotation = Quaternion.Euler(t * 360f, yawSol, 0f);   // = 90 + Hora*360 (X=90 al mediodia)
            luzSol.color = colorLuz.Evaluate(t);
            luzSol.intensity = intensidadLuz.Evaluate(t);
            RenderSettings.sun = luzSol;
        }

        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = colorAmbiente.Evaluate(t);

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogColor = colorNiebla.Evaluate(t);
        RenderSettings.fogDensity = densidadNiebla.Evaluate(t);

        if (skybox != null)
        {
            if (RenderSettings.skybox != skybox) RenderSettings.skybox = skybox;
            skybox.SetColor("_SkyTint", tintCielo.Evaluate(t));
            skybox.SetColor("_GroundColor", colorSuelo.Evaluate(t));
            skybox.SetFloat("_Exposure", exposicionCielo.Evaluate(t));
        }

        float nf = Mathf.Clamp01(factorNoche.Evaluate(t));
        if (materialesEmisivos != null)
        {
            bool propios = coloresNoche != null && coloresNoche.Length == materialesEmisivos.Length;
            for (int i = 0; i < materialesEmisivos.Length; i++)
            {
                var m = materialesEmisivos[i];
                if (m == null) continue;
                Color baseN = propios ? coloresNoche[i] : colorBase[i];
                var noche = new Color(baseN.r * emisionNoche, baseN.g * emisionNoche, baseN.b * emisionNoche, 1f);
                PonerEmision(m, Color.Lerp(emisionDia[i], noche, nf));
            }
        }
        if (lucesNocturnas != null)
            for (int i = 0; i < lucesNocturnas.Length; i++)
            {
                var l = lucesNocturnas[i];
                if (l == null) continue;
                float baseI = (intensidadesNoche != null && i < intensidadesNoche.Length) ? intensidadesNoche[i] : 1.5f;
                l.intensity = baseI * nf;
                l.enabled = nf > 0.01f;
            }
        if (volumenGlobal != null)
        {
            if (bloom == null)
            {
                var perfil = Application.isPlaying ? volumenGlobal.profile : volumenGlobal.sharedProfile;
                if (perfil != null) perfil.TryGet(out bloom);
            }
            if (bloom != null) { bloom.intensity.overrideState = true; bloom.intensity.value = Mathf.Lerp(bloomDia, bloomNoche, nf); }
        }
        if (luzLago != null)
        {
            luzLago.intensity = intensidadLuzLagoNoche * nf;
            luzLago.enabled = nf > 0.01f;
        }
    }
}
