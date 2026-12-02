using UnityEngine;
using UnityEngine.Rendering;

// Utilidades para crear por código materiales, partículas y sonidos sencillos (cinemática de la nave y Serpiente de Cristal).
public static class EfectosRuntime
{
    static Texture2D disco;
    static Material matAlfa, matAditivo;
    static AudioClip siseo, silbido, estruendo, rugidoGrave;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar() { disco = null; matAlfa = null; matAditivo = null; siseo = null; silbido = null; estruendo = null; rugidoGrave = null; }

    // Círculo suave con borde transparente: evita que las partículas se vean como cuadrados.
    public static Texture2D Disco()
    {
        if (disco != null) return disco;
        const int n = 64;
        disco = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "DiscoSuave" };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - d); a = a * a * (3f - 2f * a);
                disco.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        disco.Apply();
        return disco;
    }

    public static Material MatLit(Color baseC, float suavidad, float metalico, Color emision, float intensidadEmision)
    {
        var sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Standard");
        var m = new Material(sh);
        m.SetColor("_BaseColor", baseC); m.color = baseC;
        m.SetFloat("_Smoothness", suavidad); m.SetFloat("_Metallic", metalico);
        if (intensidadEmision > 0f)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emision * intensidadEmision);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        }
        return m;
    }

    public static Material MatParticula(bool aditivo)
    {
        if (aditivo && matAditivo != null) return matAditivo;
        if (!aditivo && matAlfa != null) return matAlfa;
        var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        var m = new Material(sh);
        m.SetTexture("_BaseMap", Disco()); m.mainTexture = Disco();
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", aditivo ? 2f : 0f);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", aditivo ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
        m.SetOverrideTag("RenderType", "Transparent");
        if (aditivo) matAditivo = m; else matAlfa = m;
        return m;
    }

    static ParticleSystem Crear(Transform padre, Vector3 pos, bool aditivo, float duracionVida)
    {
        var go = new GameObject("Fx");
        if (padre != null) go.transform.SetParent(padre, false);
        go.transform.position = pos;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = MatParticula(aditivo);
        r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        var main = ps.main;
        main.playOnAwake = false; main.loop = false; main.duration = 1f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = duracionVida;
        return ps;
    }

    // Estallido único (polvo, chispas, impacto).
    public static ParticleSystem Rafaga(Vector3 pos, Color c0, Color c1, int cantidad, float tamano, float velocidad, float vida, bool aditivo, float gravedad = 0f, float radio = 0.5f)
    {
        var ps = Crear(null, pos, aditivo, vida);
        var main = ps.main;
        main.startSpeed = new ParticleSystem.MinMaxCurve(velocidad * 0.3f, velocidad);
        main.startSize = new ParticleSystem.MinMaxCurve(tamano * 0.6f, tamano);
        main.startColor = new ParticleSystem.MinMaxGradient(c0, c1);
        main.gravityModifier = gravedad;
        main.maxParticles = Mathf.Max(cantidad, 10);
        var em = ps.emission; em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)cantidad) });
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = radio;
        Desvanecer(ps, 1.8f);
        ps.Play();
        Object.Destroy(ps.gameObject, vida + 1.5f);
        return ps;
    }

    // Emisión continua pegada a un objeto (estela de fuego y humo).
    public static ParticleSystem Continuo(Transform padre, Vector3 posLocal, Color c0, Color c1, float tasa, float tamano, float velocidad, float vida, bool aditivo, float crecer = 1.8f)
    {
        var ps = Crear(padre, padre.TransformPoint(posLocal), aditivo, vida);
        var main = ps.main; main.loop = true; main.duration = 5f;
        main.startSpeed = new ParticleSystem.MinMaxCurve(velocidad * 0.3f, velocidad);
        main.startSize = new ParticleSystem.MinMaxCurve(tamano * 0.6f, tamano);
        main.startColor = new ParticleSystem.MinMaxGradient(c0, c1);
        main.maxParticles = 600;
        var em = ps.emission; em.rateOverTime = tasa;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = tamano * 0.25f;
        Desvanecer(ps, crecer);
        ps.Play();
        return ps;
    }

    static void Desvanecer(ParticleSystem ps, float crecer)
    {
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var sz = ps.sizeOverLifetime; sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(1f, crecer)));
    }

    // ---------- Sonidos ----------
    public static AudioClip Siseo()
    {
        if (siseo != null) return siseo;
        int sr = 22050, n = (int)(sr * 0.9f); var d = new float[n]; var rnd = new System.Random(11); float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr; float ruido = (float)(rnd.NextDouble() * 2.0 - 1.0);
            lp += 0.55f * (ruido - lp);
            float alto = ruido - lp;
            float env = Mathf.Clamp01(t / 0.08f) * Mathf.Pow(1f - t / 0.9f, 1.4f);
            d[i] = alto * env * 0.9f;
        }
        siseo = AudioClip.Create("Siseo", n, 1, sr, false); siseo.SetData(d, 0); return siseo;
    }

    // Silbido descendente de la nave al caer.
    public static AudioClip Silbido()
    {
        if (silbido != null) return silbido;
        int sr = 22050; float dur = 7f; int n = (int)(sr * dur); var d = new float[n]; var rnd = new System.Random(5); float fase = 0f, lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr, k = t / dur;
            float f = Mathf.Lerp(1500f, 240f, k * k);
            fase += 2f * Mathf.PI * f / sr;
            float ruido = (float)(rnd.NextDouble() * 2.0 - 1.0); lp += 0.2f * (ruido - lp);
            float env = Mathf.Clamp01(t / 1.2f) * (0.35f + 0.65f * k);
            d[i] = (Mathf.Sin(fase) * 0.35f + lp * 0.9f) * env * 0.7f;
        }
        silbido = AudioClip.Create("SilbidoNave", n, 1, sr, false); silbido.SetData(d, 0); return silbido;
    }

    // Explosión grave del impacto.
    public static AudioClip Estruendo()
    {
        if (estruendo != null) return estruendo;
        int sr = 22050; float dur = 4f; int n = (int)(sr * dur); var d = new float[n]; var rnd = new System.Random(9); float lp = 0f, fase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float f = 60f - 35f * Mathf.Min(1f, t / 1.5f); fase += 2f * Mathf.PI * f / sr;
            float ruido = (float)(rnd.NextDouble() * 2.0 - 1.0); lp += 0.06f * (ruido - lp);
            float env = Mathf.Exp(-t * 1.4f);
            d[i] = Mathf.Clamp((Mathf.Sin(fase) * 0.9f + lp * 3f) * env, -1f, 1f);
        }
        estruendo = AudioClip.Create("ImpactoNave", n, 1, sr, false); estruendo.SetData(d, 0); return estruendo;
    }

    public static AudioClip RugidoGrave()
    {
        if (rugidoGrave != null) return rugidoGrave;
        int sr = 22050; float dur = 1.8f; int n = (int)(sr * dur); var d = new float[n]; var rnd = new System.Random(21); float lp = 0f, ph = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float f = 55f + 25f * Mathf.Sin(t * 9f) - 20f * t / dur; ph += 2f * Mathf.PI * f / sr;
            float saw = Mathf.Repeat(ph / (2f * Mathf.PI), 1f) * 2f - 1f;
            float ruido = (float)(rnd.NextDouble() * 2.0 - 1.0); lp += 0.1f * (ruido - lp);
            float env = Mathf.Clamp01(t / 0.2f) * Mathf.Pow(1f - t / dur, 1.3f);
            d[i] = (saw * 0.45f + lp * 1.8f) * env * 0.85f;
        }
        rugidoGrave = AudioClip.Create("RugidoSerpiente", n, 1, sr, false); rugidoGrave.SetData(d, 0); return rugidoGrave;
    }
}
