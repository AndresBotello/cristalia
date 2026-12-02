using UnityEngine;

// Clips procedurales (AudioClip.Create) para armas y dron. Se generan una sola vez y se reutilizan.
public static class SonidosArmas
{
    const int SR = 44100;

    static AudioClip pistola, rifle, tic, sordo, recarga, vacio, swish, dron, canon, explosion, recargaPesada;
    static AudioClip[] pistolas, rifles;

    // Disparos por capas: chasquido agudo + cuerpo de plasma + golpe grave + cola con eco. Tres variantes para que no suene siempre igual.
    public static AudioClip DisparoPistola
    {
        get
        {
            if (pistolas == null) { pistolas = new AudioClip[3]; for (int i = 0; i < 3; i++) pistolas[i] = Tiro("PewPistola" + i, 0.34f, 2000f + 160f * i, 240f, 0.35f, 0.5f, 120f, 0.55f, 0.9f, 0.22f, 0.14f, 11f, 0.5f, 10 + i, true); }
            return pistolas[Random.Range(0, pistolas.Length)];
        }
    }
    public static AudioClip DisparoRifle
    {
        get
        {
            if (rifles == null) { rifles = new AudioClip[3]; for (int i = 0; i < 3; i++) rifles[i] = Tiro("PewRifle" + i, 0.2f, 1500f + 120f * i, 170f, 0.75f, 0.5f, 95f, 0.5f, 1f, 0.16f, 0.1f, 22f, 0.35f, 20 + i, true); }
            return rifles[Random.Range(0, rifles.Length)];
        }
    }
    // Cañón de cristal: estallido grave, crujido y retumbar largo con eco.
    public static AudioClip DisparoCanon { get { if (canon == null) canon = Tiro("DisparoCanon", 1.9f, 700f, 40f, 0.5f, 0.9f, 55f, 1f, 1f, 0.7f, 0.035f, 2.3f, 0.9f, 31, false); return canon; } }
    public static AudioClip Explosion { get { if (explosion == null) explosion = CrearExplosion(); return explosion; } }
    public static AudioClip RecargaPesada { get { if (recargaPesada == null) recargaPesada = CrearRecargaPesada(); return recargaPesada; } }
    public static AudioClip DronPew { get { if (dron == null) dron = Pew("PewDron", 0.10f, 2400f, 1100f, 0f, 0.05f, 0.9f, 7f); return dron; } }
    public static AudioClip Tic { get { if (tic == null) tic = CrearTic(); return tic; } }
    public static AudioClip GolpeSordo { get { if (sordo == null) sordo = CrearSordo(); return sordo; } }
    public static AudioClip Recarga { get { if (recarga == null) recarga = CrearRecarga(); return recarga; } }
    public static AudioClip ClicVacio { get { if (vacio == null) vacio = CrearVacio(); return vacio; } }
    public static AudioClip Swish { get { if (swish == null) swish = CrearSwish(); return swish; } }

    static AudioClip Hacer(string nombre, float[] d)
    {
        float pico = 0.0001f;
        for (int i = 0; i < d.Length; i++) pico = Mathf.Max(pico, Mathf.Abs(d[i]));
        float g = 0.85f / pico;
        for (int i = 0; i < d.Length; i++) d[i] *= g;
        var c = AudioClip.Create(nombre, d.Length, 1, SR, false);
        c.SetData(d, 0);
        return c;
    }

    static float Ataque(float t, float dur) { return Mathf.Clamp01(t / 0.003f) * Mathf.Clamp01((dur - t) / 0.006f); }

    // barrido descendente exponencial f0 -> f1; cuadrada/seno mezcladas; ruido al inicio; filtro suave para sonar "seco"
    static AudioClip Pew(string nombre, float dur, float f0, float f1, float cuadrada, float ruido, float suavidadFiltro, float caida)
    {
        int n = (int)(SR * dur); var d = new float[n]; var rnd = new System.Random(nombre.GetHashCode() & 0xFFFF);
        float ph = 0f, lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n, ts = (float)i / SR;
            float f = f0 * Mathf.Pow(f1 / f0, t);
            ph += f / SR;
            float s = Mathf.Sin(ph * 6.28318f);
            float q = s >= 0f ? 1f : -1f;
            float w = Mathf.Lerp(s, q * 0.7f, cuadrada);
            float env = Mathf.Exp(-caida * t) * Ataque(ts, dur);
            float r = ((float)rnd.NextDouble() * 2f - 1f) * ruido * Mathf.Exp(-ts / 0.012f);
            float x = w * env + r;
            lp = Mathf.Lerp(lp, x, Mathf.Clamp01(suavidadFiltro));   // 1 = sin filtrar, <1 = más sordo/seco
            d[i] = lp;
        }
        return Hacer(nombre, d);
    }

    // capas: crack (ruido agudo), cuerpo (barrido f0->f1), sub (seno grave que cae), cola (ruido filtrado) y ecos
    static AudioClip Tiro(string nombre, float dur, float f0, float f1, float cuadrada, float ampCuerpo, float subF, float ampSub, float ampCrack, float ampCola, float lpCola, float decaimiento, float eco, int semilla, bool seco)
    {
        int n = (int)(SR * dur); var d = new float[n]; var rnd = new System.Random(semilla * 97 + 13);
        float ph = 0f, phs = 0f, lpc = 0f, lpb = 0f, prev = 0f;
        for (int i = 0; i < n; i++)
        {
            float ts = (float)i / SR, t = (float)i / n;
            float r = (float)rnd.NextDouble() * 2f - 1f;
            float hp = r - prev; prev = r;
            float crack = hp * Mathf.Exp(-ts / (seco ? 0.006f : 0.012f)) * ampCrack;
            float f = f0 * Mathf.Pow(Mathf.Max(f1, 1f) / f0, Mathf.Min(1f, t * (seco ? 3f : 5f)));
            ph += f / SR; float sn = Mathf.Sin(ph * 6.28318f); float q = sn >= 0f ? 1f : -1f;
            float cuerpo = Mathf.Lerp(sn, q * 0.7f, cuadrada) * Mathf.Exp(-ts * decaimiento * 1.4f) * ampCuerpo;
            phs += (subF * Mathf.Lerp(1.4f, 0.55f, Mathf.Min(1f, ts * 8f))) / SR;
            float sub = Mathf.Sin(phs * 6.28318f) * Mathf.Exp(-ts * decaimiento * 0.7f) * ampSub;
            lpc = Mathf.Lerp(lpc, r, lpCola); lpb = Mathf.Lerp(lpb, lpc, 0.5f);
            float cola = lpb * Mathf.Exp(-ts * decaimiento * 0.45f) * ampCola * 3.2f;
            d[i] = (crack + cuerpo + sub + cola) * Mathf.Clamp01(ts / 0.0015f);
        }
        if (eco > 0f)
        {
            int d1 = (int)(SR * (seco ? 0.045f : 0.13f)), d2 = (int)(SR * (seco ? 0.095f : 0.27f));
            for (int i = n - 1; i >= 0; i--)
            {
                float v = d[i];
                if (i - d1 >= 0) v += d[i - d1] * 0.33f * eco;
                if (i - d2 >= 0) v += d[i - d2] * 0.17f * eco;
                d[i] = v;
            }
        }
        for (int i = 0; i < n; i++) d[i] = (float)System.Math.Tanh(d[i] * 1.3f) * Mathf.Clamp01((dur - (float)i / SR) / 0.03f);   // saturación suave
        return Hacer(nombre, d);
    }

    static AudioClip CrearExplosion()
    {
        float dur = 2.2f; int n = (int)(SR * dur); var d = new float[n]; var rnd = new System.Random(77); float lp = 0f, lp2 = 0f, ph = 0f;
        for (int i = 0; i < n; i++)
        {
            float ts = (float)i / SR; float r = (float)rnd.NextDouble() * 2f - 1f;
            float c = Mathf.Lerp(0.5f, 0.02f, Mathf.Min(1f, ts / 1.2f));
            lp = Mathf.Lerp(lp, r, c); lp2 = Mathf.Lerp(lp2, lp, 0.6f);
            ph += Mathf.Lerp(80f, 30f, Mathf.Min(1f, ts / 0.8f)) / SR;
            float env = Mathf.Exp(-ts * 2.4f) * Mathf.Clamp01(ts / 0.003f);
            d[i] = (lp2 * 3.2f + Mathf.Sin(ph * 6.28318f) * 0.9f + (ts < 0.04f ? r * 0.8f : 0f)) * env;
        }
        for (int i = 0; i < n; i++) d[i] = (float)System.Math.Tanh(d[i] * 1.2f);
        return Hacer("Explosion", d);
    }

    // recarga del cañón: zumbido grave ascendente, golpe metálico y cierre
    static AudioClip CrearRecargaPesada()
    {
        float dz = 0.85f, dur = 1.35f; int n = (int)(SR * dur); var d = new float[n]; var rnd = new System.Random(88); float ph = 0f;
        for (int i = 0; i < n; i++)
        {
            float ts = (float)i / SR; float v = 0f;
            if (ts < dz) { float t = ts / dz; ph += Mathf.Lerp(90f, 520f, t * t) / SR; v = Mathf.Sin(ph * 6.28318f) * 0.55f * Mathf.Lerp(0.4f, 1f, t) * Mathf.Clamp01(ts / 0.04f); }
            float tc = ts - dz;
            if (tc > 0f && tc < 0.2f) v += (((float)rnd.NextDouble() * 2f - 1f) * 0.6f + Mathf.Sin(tc * 180f * 6.28318f) * 0.9f) * Mathf.Exp(-tc * 24f);
            float tc2 = ts - (dz + 0.28f);
            if (tc2 > 0f && tc2 < 0.15f) v += (((float)rnd.NextDouble() * 2f - 1f) * 0.5f + Mathf.Sin(tc2 * 2400f * 6.28318f) * 0.5f) * Mathf.Exp(-tc2 * 60f);
            d[i] = v;
        }
        return Hacer("RecargaPesada", d);
    }

    static AudioClip CrearTic()
    {
        int n = (int)(SR * 0.08f); var d = new float[n]; var rnd = new System.Random(5); float ph = 0f;
        for (int i = 0; i < n; i++)
        {
            float ts = (float)i / SR; ph += 2600f / SR;
            float env = Mathf.Exp(-ts * 55f) * Ataque(ts, 0.08f);
            d[i] = (Mathf.Sin(ph * 6.28318f) * 0.6f + ((float)rnd.NextDouble() * 2f - 1f) * 0.4f) * env;
        }
        return Hacer("Tic", d);
    }

    static AudioClip CrearSordo()
    {
        int n = (int)(SR * 0.14f); var d = new float[n]; var rnd = new System.Random(6); float ph = 0f, lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n, ts = (float)i / SR;
            ph += Mathf.Lerp(170f, 55f, t) / SR;
            lp = Mathf.Lerp(lp, (float)rnd.NextDouble() * 2f - 1f, 0.12f);
            float env = Mathf.Exp(-ts * 22f) * Ataque(ts, 0.14f);
            d[i] = (Mathf.Sin(ph * 6.28318f) * 0.8f + lp * 0.9f) * env;
        }
        return Hacer("GolpeSordo", d);
    }

    // zumbido ascendente 300 -> 1200 Hz (0.4 s) y clic final
    static AudioClip CrearRecarga()
    {
        float dz = 0.40f, dur = 0.46f; int n = (int)(SR * dur); var d = new float[n]; var rnd = new System.Random(7); float ph = 0f;
        for (int i = 0; i < n; i++)
        {
            float ts = (float)i / SR; float v = 0f;
            if (ts < dz)
            {
                float t = ts / dz; ph += Mathf.Lerp(300f, 1200f, t) / SR;
                float tri = 2f * Mathf.Abs(2f * (ph - Mathf.Floor(ph + 0.5f))) - 1f;
                v = (Mathf.Sin(ph * 6.28318f) * 0.5f + tri * 0.3f) * Mathf.Lerp(0.5f, 0.9f, t) * Mathf.Clamp01(ts / 0.02f) * Mathf.Clamp01((dz - ts) / 0.02f);
            }
            else
            {
                float tc = ts - dz;
                v = (((float)rnd.NextDouble() * 2f - 1f) * 0.6f + Mathf.Sin(tc * 3000f * 6.28318f) * 0.4f) * Mathf.Exp(-tc * 140f) * 1.1f;
            }
            d[i] = v;
        }
        return Hacer("Recarga", d);
    }

    static AudioClip CrearVacio()
    {
        int n = (int)(SR * 0.05f); var d = new float[n]; var rnd = new System.Random(8); float ph = 0f, prev = 0f;
        for (int i = 0; i < n; i++)
        {
            float ts = (float)i / SR; ph += 900f / SR;
            float r = (float)rnd.NextDouble() * 2f - 1f; float hp = r - prev; prev = r;     // ruido filtrado agudo = clic seco
            d[i] = (hp * 0.6f + Mathf.Sin(ph * 6.28318f) * 0.4f) * Mathf.Exp(-ts * 90f) * Ataque(ts, 0.05f);
        }
        return Hacer("ClicVacio", d);
    }

    // ruido filtrado: la banda sube y baja en el tajo
    static AudioClip CrearSwish()
    {
        float dur = 0.15f; int n = (int)(SR * dur); var d = new float[n]; var rnd = new System.Random(9); float a = 0f, b = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n; float r = (float)rnd.NextDouble() * 2f - 1f;
            float fa = Mathf.Lerp(0.04f, 0.35f, Mathf.Sin(t * Mathf.PI * 0.5f));
            a = Mathf.Lerp(a, r, fa); b = Mathf.Lerp(b, r, 0.03f);
            float env = Mathf.Pow(Mathf.Sin(Mathf.PI * t), 1.6f);
            d[i] = (a - b) * env;
        }
        return Hacer("Swish", d);
    }
}
