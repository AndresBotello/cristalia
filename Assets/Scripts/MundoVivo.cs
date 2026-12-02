using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Construye en SampleScene, al empezar, los lugares con identidad: campamento de la expedición anterior, cueva,
// pasarela sobre el lago, bosque de hongos, cañón de cristal y zona volcánica.
public class MundoVivo : MonoBehaviour
{
    System.Random rnd = new System.Random(2718);
    float R(float a, float b) { return a + (float)rnd.NextDouble() * (b - a); }
    static float Suelo(Vector3 p) { return EnemigosUtil.Suelo(p); }
    static Material Mat(Color c, float emi = 0f) { return EnemigosUtil.Mat(c, emi); }
    static GameObject Prim(PrimitiveType t, Transform p, Vector3 pos, Vector3 esc, Material m, bool col = false) { return EnemigosUtil.Prim(t, p, pos, esc, m, col); }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Iniciar() { SceneManager.sceneLoaded -= AlCargar; SceneManager.sceneLoaded += AlCargar; Crear(SceneManager.GetActiveScene()); }
    static void AlCargar(Scene s, LoadSceneMode m) { Crear(s); }
    static void Crear(Scene s)
    {
        if (s.name != "SampleScene") return;
        if (FindFirstObjectByType<MundoVivo>() != null) return;
        new GameObject("MundoVivo").AddComponent<MundoVivo>();
    }

    IEnumerator Start()
    {
        yield return null; yield return null;
        Campamento(new Vector3(-64f, 0, -15f));
        Cueva(new Vector3(-66f, 0, 30f));
        Pasarela(-10f);
        BosqueHongos(new Vector3(30f, 0, 42f));
        CanonCristal(new Vector3(-6f, 0, -54f));
        ZonaVolcanica(new Vector3(58f, 0, -34f));
    }

    Transform Grupo(string n) { var g = new GameObject(n); g.transform.SetParent(transform, false); return g.transform; }
    Vector3 EnSuelo(float x, float z, float dy = 0f) { var p = new Vector3(x, 0, z); p.y = Suelo(p) + dy; return p; }

    ZonaIdentidad Zona(Transform g, Vector3 c, float radio, string nombre)
    {
        var z = g.gameObject.AddComponent<ZonaIdentidad>(); z.centro = c; z.radio = radio; z.nombre = nombre; return z;
    }

    static ParticleSystem Ambiente(Transform padre, Vector3 pos, Vector3 caja, Color c0, Color c1, float tasa, float tam, float vel, float vida, bool aditivo)
    {
        var go = new GameObject("Ambiente"); go.transform.SetParent(padre, false); go.transform.position = pos;
        var ps = go.AddComponent<ParticleSystem>(); ps.Stop();
        var main = ps.main; main.loop = true; main.duration = 5f; main.startLifetime = vida; main.startSpeed = vel; main.startSize = tam;
        main.maxParticles = 80; main.simulationSpace = ParticleSystemSimulationSpace.World; main.startColor = new ParticleSystem.MinMaxGradient(c0, c1);
        var em = ps.emission; em.rateOverTime = tasa;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = caja; sh.rotation = new Vector3(-90f, 0, 0);
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = EfectosRuntime.MatParticula(aditivo);
        ps.Play();
        return ps;
    }

    static Light Luz(Transform p, Vector3 pos, Color c, float rango, float inten, float parpadeo = 0f, bool importante = false)
    {
        if (!importante) return null;
        var g = new GameObject("Luz"); g.transform.SetParent(p, false); g.transform.position = pos;
        var l = g.AddComponent<Light>(); l.type = LightType.Point; l.color = c; l.range = rango; l.intensity = inten;
        if (parpadeo > 0f) { var pl = g.AddComponent<PulsoLuz>(); pl.baseInt = inten; pl.fuerza = parpadeo; }
        return l;
    }

    // ================= campamento de la expedición anterior =================
    void Campamento(Vector3 c)
    {
        var g = Grupo("Campamento_Aurora");
        var tela = Mat(new Color(0.5f, 0.42f, 0.28f)); var tela2 = Mat(new Color(0.32f, 0.38f, 0.42f));
        var metal = Mat(new Color(0.3f, 0.32f, 0.34f)); var caja = Mat(new Color(0.22f, 0.3f, 0.2f));
        var madera = Mat(new Color(0.3f, 0.2f, 0.12f)); var ceniza = Mat(new Color(0.07f, 0.07f, 0.07f));

        // tiendas (una caída)
        float[] ang = { 20f, 140f, 255f };
        for (int i = 0; i < 3; i++)
        {
            float a = ang[i] * Mathf.Deg2Rad; Vector3 p = EnSuelo(c.x + Mathf.Sin(a) * 5.5f, c.z + Mathf.Cos(a) * 5.5f);
            var t = new GameObject("Tienda").transform; t.SetParent(g, false); t.position = p; t.rotation = Quaternion.Euler(0, ang[i] + 180f + R(-15, 15), 0);
            bool caida = i == 2;
            var m = i == 1 ? tela2 : tela;
            var a1 = Prim(PrimitiveType.Cube, t, new Vector3(-0.65f, caida ? 0.35f : 0.85f, 0), new Vector3(1.9f, 0.05f, 2.4f), m); a1.transform.localRotation = Quaternion.Euler(0, 0, caida ? -12f : -52f);
            var a2 = Prim(PrimitiveType.Cube, t, new Vector3(0.65f, caida ? 0.2f : 0.85f, 0), new Vector3(1.9f, 0.05f, 2.4f), m); a2.transform.localRotation = Quaternion.Euler(0, 0, caida ? 4f : 52f);
            var bc = t.gameObject.AddComponent<BoxCollider>(); bc.center = new Vector3(0, caida ? 0.3f : 0.7f, 0); bc.size = new Vector3(2f, caida ? 0.6f : 1.4f, 2.4f);
        }
        // fogata apagada
        Vector3 f = EnSuelo(c.x, c.z, 0.04f);
        for (int i = 0; i < 9; i++)
        {
            float a = i / 9f * 6.283f;
            Prim(PrimitiveType.Sphere, g, f + new Vector3(Mathf.Sin(a) * 0.8f, 0.1f, Mathf.Cos(a) * 0.8f), Vector3.one * R(0.28f, 0.4f), Mat(new Color(0.2f, 0.19f, 0.2f)));
        }
        Prim(PrimitiveType.Cylinder, g, f, new Vector3(1.3f, 0.02f, 1.3f), ceniza);
        for (int i = 0; i < 3; i++) { var l = Prim(PrimitiveType.Cylinder, g, f + new Vector3(R(-.3f, .3f), 0.18f, R(-.3f, .3f)), new Vector3(0.1f, 0.5f, 0.1f), madera); l.transform.localRotation = Quaternion.Euler(R(60, 90), R(0, 360), 0); }
        // cajas y bidones
        for (int i = 0; i < 5; i++)
        {
            float a = R(0, 6.283f), r = R(2.2f, 4.2f); Vector3 p = EnSuelo(c.x + Mathf.Sin(a) * r, c.z + Mathf.Cos(a) * r, 0.4f);
            var cj = Prim(PrimitiveType.Cube, g, p, new Vector3(0.8f, 0.8f, 0.8f), caja, true); cj.transform.rotation = Quaternion.Euler(0, R(0, 360), 0);
            if (i % 2 == 0) { var cj2 = Prim(PrimitiveType.Cube, g, p + Vector3.up * 0.75f, new Vector3(0.6f, 0.6f, 0.6f), caja, true); cj2.transform.rotation = Quaternion.Euler(0, R(0, 360), 0); }
        }
        for (int i = 0; i < 3; i++)
        {
            Vector3 p = EnSuelo(c.x + R(-4f, 4f), c.z + R(-4f, -2f), 0.5f);
            var b = Prim(PrimitiveType.Cylinder, g, p, new Vector3(0.55f, 0.5f, 0.55f), metal, true);
            if (i == 1) b.transform.rotation = Quaternion.Euler(90, R(0, 360), 0);
        }
        // mesa con la nota
        Vector3 mp = EnSuelo(c.x + 1.8f, c.z - 1.6f);
        var mesa = new GameObject("MesaNotas").transform; mesa.SetParent(g, false); mesa.position = mp;
        Prim(PrimitiveType.Cube, mesa, new Vector3(0, 0.8f, 0), new Vector3(1.5f, 0.08f, 0.9f), madera, true);
        for (int i = 0; i < 4; i++) Prim(PrimitiveType.Cube, mesa, new Vector3((i % 2 - 0.5f) * 1.3f, 0.4f, (i / 2 - 0.5f) * 0.7f), new Vector3(0.08f, 0.8f, 0.08f), madera);
        var pad = Prim(PrimitiveType.Cube, mesa, new Vector3(0, 0.88f, 0), new Vector3(0.45f, 0.03f, 0.3f), Mat(new Color(0.3f, 0.9f, 1f), 2.2f));
        pad.transform.localRotation = Quaternion.Euler(0, 25, 0);
        var nota = mesa.gameObject.AddComponent<NotaExpedicion>();
        nota.textos = new[] {
            "Diario de la Dra. Salas, día 3.\nLos cristales vibran al caer la noche.\nLos Acechadores nos vigilan desde la orilla del lago.",
            "Día 9. Perdimos el segundo dron.\nAlgo enorme se mueve bajo las montañas.\nNo salgan del campamento de noche.",
            "Último registro. El Guardián solo despierta\ncuando se reúne suficiente energía de cristal.\nLa serpiente guarda el núcleo. Nosotros no pudimos con ella.\nQuizá ustedes sí. — Expedición Aurora" };
        // baliza antena rota
        Vector3 ap = EnSuelo(c.x - 3.5f, c.z + 3f);
        var an = Prim(PrimitiveType.Cylinder, g, ap + Vector3.up * 2.6f, new Vector3(0.12f, 2.7f, 0.12f), metal, true);
        an.transform.rotation = Quaternion.Euler(14, 30, 18);
        var dish = Prim(PrimitiveType.Sphere, g, ap + new Vector3(0.9f, 4.6f, 0.6f), new Vector3(1.2f, 0.25f, 1.2f), metal);
        dish.transform.rotation = Quaternion.Euler(40, 30, 15);
        var bl = Prim(PrimitiveType.Sphere, g, ap + new Vector3(0.6f, 5.4f, 0.4f), Vector3.one * 0.18f, Mat(Color.red, 3f));
        // bandera rota
        Vector3 bp = EnSuelo(c.x + 4.5f, c.z + 2.5f);
        Prim(PrimitiveType.Cylinder, g, bp + Vector3.up * 1.5f, new Vector3(0.07f, 1.5f, 0.07f), metal);
        var fl = Prim(PrimitiveType.Cube, g, bp + new Vector3(0.55f, 2.4f, 0), new Vector3(1.1f, 0.7f, 0.02f), Mat(new Color(0.7f, 0.15f, 0.15f))); fl.transform.rotation = Quaternion.Euler(0, 0, -8);
        // cápsula de escape medio enterrada
        Vector3 cp = EnSuelo(c.x - 5.5f, c.z - 4f, 0.2f);
        var cap = Prim(PrimitiveType.Sphere, g, cp, new Vector3(3.4f, 2.6f, 3.4f), Mat(new Color(0.25f, 0.27f, 0.3f), 0f));
        cap.AddComponent<SphereCollider>().radius = 0.5f; Destroy(cap.GetComponent<MeshCollider>());
        cap.transform.rotation = Quaternion.Euler(R(-10, 10), R(0, 360), R(-15, 15));
        Prim(PrimitiveType.Sphere, g, cp + new Vector3(0.7f, 0.9f, 1.2f), new Vector3(0.9f, 0.9f, 0.3f), Mat(new Color(0.4f, 0.8f, 1f), 0.6f));
        Zona(g, c, 14f, "Campamento abandonado");
    }

    // ================= cueva de cristal (interior) =================
    void Cueva(Vector3 c)
    {
        var g = Grupo("Cueva_Cristal");
        var roca = Mat(new Color(0.17f, 0.15f, 0.17f)); var roca2 = Mat(new Color(0.24f, 0.2f, 0.2f));
        float y0 = Suelo(c);
        c.y = y0;
        // muro en arco (abierto hacia +x, donde queda el centro del mapa)
        int n = 11; float radio = 5.2f;
        for (int i = 0; i < n; i++)
        {
            float a = Mathf.Lerp(60f, 300f, i / (n - 1f)) * Mathf.Deg2Rad;      // 0° = +x
            Vector3 p = new Vector3(c.x + Mathf.Cos(a) * radio, 0, c.z + Mathf.Sin(a) * radio); p.y = Suelo(p) + 1.9f;
            var b = Prim(PrimitiveType.Cube, g, p, new Vector3(R(2.8f, 3.6f), R(4.2f, 5.4f), 2.0f), i % 2 == 0 ? roca : roca2, true);
            b.transform.rotation = Quaternion.Euler(R(-4, 4), -a * Mathf.Rad2Deg + 90f + R(-8, 8), R(-4, 4));
        }
        // paredes de entrada (pasillo)
        for (int s = -1; s <= 1; s += 2)
            for (int i = 0; i < 2; i++)
            {
                Vector3 p = new Vector3(c.x + 4.2f + i * 2.4f, 0, c.z + s * 3.1f); p.y = Suelo(p) + 1.7f;
                var b = Prim(PrimitiveType.Cube, g, p, new Vector3(2.6f, 3.6f, 1.6f), roca2, true); b.transform.rotation = Quaternion.Euler(0, R(-10, 10), R(-3, 3));
            }
        // techo
        var techo = Prim(PrimitiveType.Cube, g, new Vector3(c.x + 0.6f, y0 + 4.6f, c.z), new Vector3(12.5f, 1.2f, 11.5f), roca, true);
        techo.transform.rotation = Quaternion.Euler(R(-1.5f, 1.5f), 0, R(-1.5f, 1.5f));
        var dintel = Prim(PrimitiveType.Cube, g, new Vector3(c.x + 6.3f, y0 + 3.7f, c.z), new Vector3(4.8f, 1.1f, 7f), roca2, true);
        // montículo exterior (decorativo)
        for (int i = 0; i < 8; i++)
        {
            float a = R(0, 6.283f); Vector3 p = new Vector3(c.x - 1f + Mathf.Cos(a) * R(1f, 5f), y0 + R(5.0f, 5.8f), c.z + Mathf.Sin(a) * R(1f, 4.5f));
            var s = Prim(PrimitiveType.Sphere, g, p, Vector3.one * R(2.2f, 3.6f), roca2);
        }
        // cristales interiores
        Color[] cols = { new Color(0.3f, 0.9f, 1f), new Color(0.7f, 0.4f, 1f), new Color(0.3f, 1f, 0.8f) };
        for (int i = 0; i < 14; i++)
        {
            float a = R(0, 6.283f), r = R(1.2f, 4.2f); Vector3 p = new Vector3(c.x - 0.8f + Mathf.Cos(a) * r, 0, c.z + Mathf.Sin(a) * r); p.y = Suelo(p);
            float h = R(0.7f, 2.6f);
            var cr = Prim(PrimitiveType.Cube, g, p + Vector3.up * h * 0.4f, new Vector3(0.28f, h, 0.28f), Mat(cols[i % 3], 2.2f), r > 3f);
            cr.transform.rotation = Quaternion.Euler(R(-20, 20), R(0, 90), R(-20, 20));
        }
        Luz(g, new Vector3(c.x - 0.5f, y0 + 2.2f, c.z), new Color(0.4f, 0.9f, 1f), 11f, 2.2f, 0.15f, true);
        // contenido: botiquín, munición y una nota
        var bot = FindObjectOfType<Botiquin>(); var cj = FindObjectOfType<CajaMunicion>();
        foreach (var b in FindObjectsOfType<Botiquin>()) if (!b.name.Contains("Plantilla") && b.gameObject.activeInHierarchy) { bot = b; break; }
        if (bot != null) { var cl = Instantiate(bot.gameObject, new Vector3(c.x - 2.2f, y0 + 0.1f, c.z + 2.3f), Quaternion.identity, g); cl.name = "Botiquin_Cueva"; }
        if (cj != null) { var cl = Instantiate(cj.gameObject, new Vector3(c.x - 2.4f, y0 + 0.1f, c.z - 2.0f), Quaternion.Euler(0, R(0, 360), 0), g); cl.name = "CajaMunicion_Cueva"; }
        var nota = Prim(PrimitiveType.Cube, g, new Vector3(c.x - 3.6f, y0 + 0.35f, c.z + 0.3f), new Vector3(0.7f, 0.7f, 0.7f), Mat(new Color(0.2f, 0.22f, 0.26f)), true);
        var np = Prim(PrimitiveType.Cube, nota.transform, new Vector3(0, 0.55f, 0), new Vector3(0.6f, 0.05f, 0.4f), Mat(new Color(0.3f, 0.9f, 1f), 2f));
        var ne = nota.AddComponent<NotaExpedicion>();
        ne.textos = new[] { "Grabado en la roca: «Aquí nos escondimos del Guardián.\nNo nos buscó… solo protegía los cristales.\nLa serpiente sí nos buscó.»" };
        Zona(g, c, 10f, "Cueva de cristal");
    }

    // ================= pasarela sobre el lago =================
    void Pasarela(float z)
    {
        var g = Grupo("Pasarela_Lago");
        float x0 = float.NaN, x1 = float.NaN;
        for (float x = -70f; x <= 70f; x += 0.5f) if (Suelo(new Vector3(x, 0, z)) < 2.75f) { if (float.IsNaN(x0)) x0 = x; x1 = x; }
        if (float.IsNaN(x0)) return;
        x0 -= 3.5f; x1 += 3.5f;
        float hA = Suelo(new Vector3(x0, 0, z)), hB = Suelo(new Vector3(x1, 0, z));
        float top = Mathf.Max(hA, hB, 3.0f) + 0.12f;
        float len = x1 - x0, cx = (x0 + x1) * 0.5f;
        var madera = Mat(new Color(0.36f, 0.25f, 0.15f)); var oscura = Mat(new Color(0.2f, 0.14f, 0.1f)); var farol = Mat(new Color(1f, 0.8f, 0.4f), 3f);
        var deck = Prim(PrimitiveType.Cube, g, new Vector3(cx, top - 0.12f, z), new Vector3(len, 0.24f, 2.6f), madera, true);
        // tablones (decorativos)
                // barandillas y postes
        for (int s = -1; s <= 1; s += 2)
        {
            var rail = Prim(PrimitiveType.Cube, g, new Vector3(cx, top + 0.95f, z + s * 1.25f), new Vector3(len, 0.1f, 0.1f), oscura, true);
            for (float x = x0 + 0.5f; x <= x1; x += 3f)
            {
                Prim(PrimitiveType.Cube, g, new Vector3(x, top + 0.5f, z + s * 1.25f), new Vector3(0.12f, 1.0f, 0.12f), oscura);
                float baseY = Mathf.Min(Suelo(new Vector3(x, 0, z)), 2.2f) - 0.2f;
                Prim(PrimitiveType.Cylinder, g, new Vector3(x, (baseY + top) * 0.5f - 0.2f, z + s * 1.0f), new Vector3(0.2f, (top - baseY) * 0.5f, 0.2f), oscura);
            }
        }
        // faroles
        int k = 0;
        for (float x = x0 + 4f; x < x1 - 2f; x += 9f)
        {
            Vector3 p = new Vector3(x, top + 1.25f, z + (k++ % 2 == 0 ? 1.25f : -1.25f));
            Prim(PrimitiveType.Sphere, g, p, Vector3.one * 0.26f, farol);
            Luz(g, p, new Color(1f, 0.75f, 0.4f), 9f, 1.2f, 0.15f);
        }
        var z2 = Zona(g, new Vector3(cx, top, z), len * 0.5f, "Pasarela del lago");
    }

    // ================= bosque de hongos =================
    void BosqueHongos(Vector3 c)
    {
        var g = Grupo("Bosque_Hongos");
        var plantillas = new System.Collections.Generic.List<Hongo>();
        foreach (var h in FindObjectsOfType<Hongo>()) if (h.gameObject.activeInHierarchy && h.sombrero != null && h.rendSombrero != null && h.GetComponent<HongoRebote>() == null) plantillas.Add(h);
        int hechos = 0;
        for (int i = 0; i < 90 && hechos < 14 && plantillas.Count > 0; i++)
        {
            float a = R(0, 6.283f), r = Mathf.Sqrt(R(0.04f, 1f)) * 14f;
            Vector3 p = new Vector3(c.x + Mathf.Cos(a) * r, 0, c.z + Mathf.Sin(a) * r);
            if (!EnemigosUtil.PuntoLibre(p)) continue;
            p.y = Suelo(p);
            var t = plantillas[rnd.Next(plantillas.Count)];
            var cl = Instantiate(t.gameObject, p, Quaternion.Euler(0, R(0, 360), 0), g);
            cl.name = "HongoBosque";
            cl.transform.localScale = t.transform.localScale * R(0.9f, 1.9f);
            hechos++;
        }
        foreach (var hr in FindObjectsOfType<HongoRebote>())
        {
            if (!hr.gameObject.activeInHierarchy) continue;
            for (int i = 0; i < 3; i++)
            {
                float a = i / 3f * 6.283f + 0.5f; Vector3 p = new Vector3(c.x + Mathf.Cos(a) * 3.5f, 0, c.z + Mathf.Sin(a) * 3.5f);
                if (!EnemigosUtil.PuntoLibre(p)) continue; p.y = Suelo(p);
                var cl = Instantiate(hr.gameObject, p, Quaternion.identity, g); cl.name = "HongoRebote_Bosque";
            }
            break;
        }
        Ambiente(g, c + Vector3.up * 0.3f, new Vector3(26f, 1f, 26f), new Color(0.9f, 0.4f, 1f, 0.8f), new Color(0.4f, 1f, 0.8f, 0.8f), 6f, 0.12f, 0.4f, 6f, true);
        Luz(g, c + Vector3.up * 2.5f, new Color(0.8f, 0.4f, 1f), 24f, 1.6f, 0.15f);
        Zona(g, c, 17f, "Bosque de hongos");
    }

    // ================= cañón de cristal =================
    void CanonCristal(Vector3 c)
    {
        var g = Grupo("Canon_Cristal");
        Color[] cols = { new Color(0.25f, 0.85f, 1f), new Color(0.75f, 0.4f, 1f), new Color(1f, 0.4f, 0.8f), new Color(0.3f, 1f, 0.7f) };
        int n = 0;
        for (int s = -1; s <= 1; s += 2)
            for (float x = -20f; x <= 8f; x += R(2.0f, 2.8f))
            {
                float z = s * R(5.2f, 6.8f);
                Vector3 p = new Vector3(c.x + x, 0, c.z + z); if (Suelo(p) < 2.8f) continue; p.y = Suelo(p);
                float h = R(4f, 12f); Color col = cols[rnd.Next(cols.Length)];
                var cr = Prim(PrimitiveType.Cube, g, p + Vector3.up * (h * 0.5f - 0.3f), new Vector3(R(1f, 1.7f), h, R(1f, 1.7f)), Mat(col * 0.8f, 1.6f), true);
                cr.transform.rotation = Quaternion.Euler(R(-6, 6), R(0, 90), R(-6, 6) + s * 3f);
                var punta = Prim(PrimitiveType.Cube, g, p + Vector3.up * (h - 0.3f), new Vector3(0.9f, 0.9f, 0.9f), Mat(col, 2.5f));
                punta.transform.rotation = Quaternion.Euler(45, cr.transform.eulerAngles.y, 45);
                if (n++ % 3 == 0) Luz(g, p + Vector3.up * 3f, col, 12f, 1.8f, 0.25f);
            }
        for (int i = 0; i < 10; i++)
        {
            Vector3 p = new Vector3(c.x + R(-20f, 8f), 0, c.z + R(-4.5f, 4.5f)); if (Suelo(p) < 2.8f) continue; p.y = Suelo(p) + 0.2f;
            var s = Prim(PrimitiveType.Cube, g, p, new Vector3(0.18f, R(0.4f, 1f), 0.18f), Mat(cols[i % 4], 2f));
            s.transform.rotation = Quaternion.Euler(R(-30, 30), R(0, 90), R(-30, 30));
        }
        Ambiente(g, new Vector3(c.x - 6f, Suelo(c) + 0.5f, c.z), new Vector3(30f, 1f, 11f), new Color(0.4f, 0.9f, 1f, 0.9f), new Color(1f, 0.6f, 1f, 0.9f), 8f, 0.12f, 0.5f, 6f, true);
        Zona(g, new Vector3(c.x - 6f, 0, c.z), 18f, "Cañón de cristal");
    }

    // ================= zona volcánica =================
    void ZonaVolcanica(Vector3 c)
    {
        var g = Grupo("Zona_Volcanica");
        var basalto = Mat(new Color(0.07f, 0.06f, 0.06f)); var basalto2 = Mat(new Color(0.14f, 0.1f, 0.09f));
        var lava = Mat(new Color(1f, 0.35f, 0.05f), 3.2f);
        for (int i = 0; i < 16; i++)
        {
            float a = R(0, 6.283f), r = Mathf.Sqrt(R(0f, 1f)) * 13f;
            Vector3 p = new Vector3(c.x + Mathf.Cos(a) * r, 0, c.z + Mathf.Sin(a) * r); p.y = Suelo(p) + 0.04f;
            Prim(PrimitiveType.Cylinder, g, p, new Vector3(R(3.5f, 7f), 0.015f, R(3.5f, 7f)), basalto);
        }
        // pozas de lava (dañan)
        Vector3[] pozas = { new Vector3(-5f, 0, 2f), new Vector3(4f, 0, -4f), new Vector3(6f, 0, 6f), new Vector3(-3f, 0, -7f) };
        float[] rad = { 3.0f, 2.4f, 2.0f, 2.6f };
        for (int i = 0; i < pozas.Length; i++)
        {
            Vector3 p = new Vector3(c.x + pozas[i].x, 0, c.z + pozas[i].z); p.y = Suelo(p) + 0.08f;
            Prim(PrimitiveType.Cylinder, g, p, new Vector3(rad[i] * 2f, 0.02f, rad[i] * 2f), lava);
            for (int k = 0; k < 8; k++)
            {
                float a = k / 8f * 6.283f; Vector3 q = p + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (rad[i] + 0.3f);
                var b = Prim(PrimitiveType.Cube, g, new Vector3(q.x, Suelo(q) + 0.25f, q.z), new Vector3(R(0.7f, 1.2f), R(0.4f, 0.8f), R(0.7f, 1.1f)), basalto2);
                b.transform.rotation = Quaternion.Euler(R(-12, 12), R(0, 360), R(-12, 12));
            }
            var zl = g.gameObject.AddComponent<ZonaLava>(); zl.centro = p; zl.radio = rad[i] - 0.1f;
        }
        // agujas de roca oscura
        for (int i = 0; i < 12; i++)
        {
            float a = R(0, 6.283f), r = R(8f, 14f); Vector3 p = new Vector3(c.x + Mathf.Cos(a) * r, 0, c.z + Mathf.Sin(a) * r);
            if (!EnemigosUtil.PuntoLibre(p)) continue; p.y = Suelo(p);
            float h = R(3f, 7f);
            var s = Prim(PrimitiveType.Cube, g, p + Vector3.up * (h * 0.5f - 0.3f), new Vector3(R(1f, 1.8f), h, R(1f, 1.8f)), i % 2 == 0 ? basalto : basalto2, true);
            s.transform.rotation = Quaternion.Euler(R(-8, 8), R(0, 90), R(-8, 8));
        }
        // humo y brasas
        Ambiente(g, new Vector3(c.x, Suelo(c) + 0.3f, c.z), new Vector3(18f, 1f, 18f), new Color(1f, 0.55f, 0.1f, 1f), new Color(1f, 0.25f, 0.05f, 1f), 7f, 0.12f, 2.0f, 2.5f, true);
        Luz(g, new Vector3(c.x, Suelo(c) + 2f, c.z), new Color(1f, 0.4f, 0.1f), 22f, 2.0f, 0.3f, true);
        Zona(g, c, 17f, "Zona volcánica");
    }
}

// ----- componentes auxiliares -----
public class ZonaIdentidad : MonoBehaviour
{
    public Vector3 centro; public float radio = 15f; public string nombre;
    Transform jug; bool dentro; float t;
    public static readonly System.Collections.Generic.List<ZonaIdentidad> Todas = new System.Collections.Generic.List<ZonaIdentidad>();
    void OnEnable() { Todas.Add(this); }
    void OnDisable() { Todas.Remove(this); }
    void Update()
    {
        t += Time.deltaTime; if (t < 0.4f) return; t = 0f;
        if (jug == null) { Vida v; jug = EnemigosUtil.BuscarJugador(out v); if (jug == null) return; }
        Vector3 d = jug.position - centro; d.y = 0;
        bool ahora = d.magnitude < radio;
        if (ahora && !dentro && EstadoJuego.misionAceptada && InventarioArmas.Instancia != null) InventarioArmas.Instancia.Mensaje(nombre, 2.8f);
        dentro = ahora || (dentro && d.magnitude < radio + 4f);
    }
}

public class NotaExpedicion : MonoBehaviour, IInteractuable
{
    public string[] textos; public float distancia = 2.8f; int i; Transform jug;
    void Update()
    {
        if (jug == null) { Vida v; jug = EnemigosUtil.BuscarJugador(out v); if (jug == null) return; }
        Vector3 d = jug.position - transform.position; if (Mathf.Abs(d.y) > 3f) return; d.y = 0;
        if (d.magnitude <= distancia) AvisoUI.Pedir(this, textos.Length > 1 ? "Pulsa E para leer (" + (i % textos.Length + 1) + "/" + textos.Length + ")" : "Pulsa E para leer", d.magnitude);
    }
    public void Interactuar()
    {
        if (textos == null || textos.Length == 0 || InventarioArmas.Instancia == null) return;
        InventarioArmas.Instancia.Mensaje(textos[i % textos.Length], 9f); i++;
    }
}

public class ZonaLava : MonoBehaviour
{
    public Vector3 centro; public float radio = 2.5f, danioPorSegundo = 8f; Transform jug; Vida vJug; float msg;
    void Update()
    {
        if (jug == null) { jug = EnemigosUtil.BuscarJugador(out vJug); if (jug == null) return; }
        Vector3 d = jug.position - centro; if (Mathf.Abs(d.y) > 1.3f) return; d.y = 0;
        if (d.magnitude > radio || vJug == null || vJug.Muerto) return;
        vJug.RecibirDanio(danioPorSegundo * Time.deltaTime);
        if (Time.time > msg && InventarioArmas.Instancia != null) { msg = Time.time + 2f; InventarioArmas.Instancia.Mensaje("¡La lava te quema!", 1.5f); }
    }
}

public class PulsoLuz : MonoBehaviour
{
    public float baseInt = 1f, fuerza = 0.2f; public bool parpadeoDuro; Light l; float fase;
    void Start() { l = GetComponent<Light>(); fase = Random.value * 10f; }
    void Update()
    {
        if (l == null) return;
        if (parpadeoDuro) l.intensity = baseInt * (Mathf.Repeat(Time.time * 0.8f + fase, 1f) < 0.12f ? 1f : 0.05f);
        else l.intensity = baseInt * (1f - fuerza + fuerza * Mathf.PerlinNoise(Time.time * 2.5f, fase));
    }
}
