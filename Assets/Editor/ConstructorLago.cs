using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ConstructorLago
{
    const string Dir = "Assets/Lago";
    const float Nivel = 2.2f;
    static Dictionary<string, Mesh> mallas = new Dictionary<string, Mesh>();
    static Dictionary<string, Material> mats = new Dictionary<string, Material>();

    static Color C(float r, float g, float b, float a = 1f) { return new Color(r / 255f, g / 255f, b / 255f, a); }

    static Mesh M(string n, Mesh m)
    {
        string path = Dir + "/Mallas/" + n + ".asset";
        AssetDatabase.DeleteAsset(path);
        m.name = n; AssetDatabase.CreateAsset(m, path);
        mallas[n] = m; return m;
    }

    static Material Lit(string n, Color baseC, Color emi, float emiMax, float smooth = 0.5f, bool transp = false)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = n };
        m.SetColor("_BaseColor", baseC); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", 0f);
        if (emiMax > 0f)
        {
            float mx = Mathf.Max(emi.r, Mathf.Max(emi.g, emi.b)); if (mx > 0f) emi = new Color(emi.r / mx, emi.g / mx, emi.b / mx);
            m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            m.SetColor("_EmissionColor", emi * emiMax);
        }
        if (transp) Transparente(m, true);
        string path = Dir + "/Materiales/" + n + ".mat"; AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path); mats[n] = m; return m;
    }

    static void Transparente(Material m, bool lit)
    {
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetFloat("_SrcBlend", 5f); m.SetFloat("_DstBlend", 10f);
        m.SetFloat("_ZWrite", 0f); m.SetFloat("_Cull", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = 3000;
    }

    static Material Unlit(string n, Color c, bool transp = true)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = n };
        m.SetColor("_BaseColor", c);
        if (transp) Transparente(m, false);
        string path = Dir + "/Materiales/" + n + ".mat"; AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path); mats[n] = m; return m;
    }

    static Material Particula(string n, Color c)
    {
        var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit"); if (sh == null) sh = Shader.Find("Universal Render Pipeline/Unlit");
        var m = new Material(sh) { name = n };
        m.SetColor("_BaseColor", c); Transparente(m, false);
        string path = Dir + "/Materiales/" + n + ".mat"; AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path); mats[n] = m; return m;
    }

    static GameObject Parte(string nombre, Transform padre, Mesh mesh, Material mat, Vector3 pos, Vector3 escala, Vector3? euler = null)
    {
        var g = new GameObject(nombre); g.transform.SetParent(padre, false);
        g.transform.localPosition = pos; g.transform.localScale = escala;
        if (euler.HasValue) g.transform.localEulerAngles = euler.Value;
        g.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return g;
    }

    static float Suelo(Terrain t, float x, float z) { return t.SampleHeight(new Vector3(x, 0, z)) + t.transform.position.y; }

    // busca un punto de agua con la profundidad pedida a lo largo de un rayo desde el centro
    static Vector3 PuntoAgua(Terrain t, Vector3 c, float angDeg, float rMax, float rMin, float prof)
    {
        float a = angDeg * Mathf.Deg2Rad;
        for (float p = prof; p >= 0.5f; p -= 0.2f)
            for (float r = rMax; r >= rMin; r -= 1f)
            {
                var q = c + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * r;
                if (Nivel - Suelo(t, q.x, q.z) >= p) return q;
            }
        return c;
    }

    static Vector3 PuntoOrilla(Terrain t, Vector3 c, float angDeg)
    {
        float a = angDeg * Mathf.Deg2Rad;
        Vector3 dir = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
        bool vistoAgua = false;
        for (float r = 5f; r < 55f; r += 0.5f)
        {
            var q = c + dir * r; float h = Suelo(t, q.x, q.z);
            if (h < Nivel - 0.05f) vistoAgua = true;
            else if (vistoAgua && h >= Nivel + 0.2f) return q + dir * 0.8f;
        }
        return c + dir * 33f;
    }

    public static string Construir()
    {
        if (EditorApplication.isPlaying) return "Play activo";
        var sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (sc.name != "SampleScene") return "Escena activa: " + sc.name;
        var t = Terrain.activeTerrain;
        var agua = GameObject.Find("Agua");
        if (agua == null) return "Sin Agua";
        var viejo = GameObject.Find("Lago_Peligros"); if (viejo != null) Object.DestroyImmediate(viejo);

        foreach (var d in new[] { Dir, Dir + "/Mallas", Dir + "/Materiales" })
            if (!AssetDatabase.IsValidFolder(d)) { var p = System.IO.Path.GetDirectoryName(d).Replace("\\", "/"); AssetDatabase.CreateFolder(p, System.IO.Path.GetFileName(d)); }

        // ---------- mallas ----------
        var mCuerpoPez = M("PezCuerpo", LagoMallas.Elipsoide(0.075f, 0.1f, 0.17f));
        var mFranjaPez = M("PezFranja", LagoMallas.Elipsoide(0.079f, 0.104f, 0.012f));
        var mColaPez = M("PezCola", LagoMallas.ColaPez());
        var mAletaPez = M("PezAletaDorsal", LagoMallas.Triangulo(new Vector3(0, 0.09f, 0.07f), new Vector3(0, 0.09f, -0.07f), new Vector3(0, 0.19f, -0.09f)));
        var mDiente = M("PezDiente", LagoMallas.Cono(0.011f, 0.04f, 4));
        var mOjoPez = M("PezOjo", LagoMallas.Elipsoide(0.02f, 0.02f, 0.02f, 8, 6));
        var mEsfera = M("EsferaUnidad", LagoMallas.Elipsoide(0.5f, 0.5f, 0.5f, 14, 9));
        var mEsferaCorta = M("EsferaBaja", LagoMallas.Elipsoide(0.5f, 0.5f, 0.5f, 8, 6));
        var mFranjaAng = M("AnguilaFranja", LagoMallas.Elipsoide(0.52f, 0.52f, 0.08f, 14, 5));
        var mTronco = M("TentaculoTronco", LagoMallas.Tronco(1f, 0.87f, 1f, 8));
        var mDomo = M("MedusaDomo", LagoMallas.Domo());
        var mTiraMed = M("MedusaTira", LagoMallas.Tronco(0.035f, 0.01f, 0.95f, 5));
        var mAletaBanco = M("AletaBanco", LagoMallas.Triangulo(new Vector3(0, 0, -0.35f), new Vector3(0, 0, 0.35f), new Vector3(0, 0.5f, -0.15f)));
        var mAnillo = M("AnilloLago", LagoMallas.Anillo(0.9f, 40));

        // ---------- materiales ----------
        var matPez = Lit("PezCuerpoMat", C(60, 70, 150), Color.black, 0f, 0.6f);
        var matFranja = Lit("PezFranjaMat", C(60, 200, 230), C(60, 215, 255), 0.4f, 0.3f);
        var matDiente = Lit("PezDienteMat", C(210, 205, 180), Color.black, 0f, 0.7f);
        var matOjoPez = Lit("PezOjoMat", C(255, 230, 60), C(255, 230, 60), 0.4f, 0.5f);
        var matAletaBanco = Lit("AletaBancoMat", C(45, 40, 105), Color.black, 0f, 0.4f); matAletaBanco.SetFloat("_Cull", 0f);
        var matAng = Lit("AnguilaMat", C(30, 40, 60), Color.black, 0f, 0.55f);
        var matAngF = Lit("AnguilaFranjaMat", C(30, 190, 230), C(40, 220, 255), 0.7f, 0.3f);
        var matOjoAng = Lit("AnguilaOjoMat", C(120, 240, 255), C(120, 240, 255), 0.7f, 0.4f);
        var matTent = Lit("TentaculoMat", C(40, 60, 70), Color.black, 0f, 0.35f);
        var matVentosa = Lit("VentosaMat", C(140, 115, 165), Color.black, 0f, 0.5f);
        var matMed = Lit("MedusaMat", C(80, 230, 120, 0.67f), C(80, 230, 120), 0.6f, 0.6f, true);
        var matMedTira = Lit("MedusaTiraMat", C(80, 230, 120, 0.55f), C(80, 230, 120), 0.5f, 0.5f, true);
        var matOnda = Unlit("OndaAguaMat", new Color(0.7f, 0.95f, 1f, 0.4f));
        var matAro = Unlit("AroElectricoMat", new Color(0.14f, 0.63f, 0.7f, 0.5f));
        var matRayo = Unlit("RayoElectricoMat", new Color(0.21f, 0.63f, 0.7f, 1f));
        var matBurbuja = Particula("BurbujaMat", new Color(0.8f, 0.95f, 1f, 0.4f));
        var matChispa = Particula("ChispaElectricaMat", new Color(0.2f, 0.7f, 0.8f, 0.4f));

        // ---------- jerarquia ----------
        var raiz = new GameObject("Lago_Peligros");
        Vector3 centro = new Vector3(0.17f, Nivel, -1.0f);
        var zg = new GameObject("ZonaLago"); zg.transform.SetParent(raiz.transform, false); zg.transform.position = centro;
        var sph = zg.AddComponent<SphereCollider>(); sph.isTrigger = true; sph.radius = 35f;
        var zona = zg.AddComponent<ZonaLago>(); zona.radioZona = 35f; zona.nivelAgua = Nivel;
        var rb = zg.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;

        var gPir = new GameObject("Pirañas"); gPir.transform.SetParent(raiz.transform, false);
        var gAng = new GameObject("Anguilas"); gAng.transform.SetParent(raiz.transform, false);
        var gTen = new GameObject("Tentaculos"); gTen.transform.SetParent(raiz.transform, false);
        var gMed = new GameObject("Medusas"); gMed.transform.SetParent(raiz.transform, false);
        int nPez = 0, nAng = 0, nTen = 0, nMed = 0;

        // ----- pirañas -----
        float[] angBancos = { 30f, 150f, 270f };
        for (int b = 0; b < 3; b++)
        {
            Vector3 cb = PuntoAgua(t, centro, angBancos[b], 18f, 8f, 1.4f);
            var banco = new GameObject("BancoPiranas_" + (b + 1)); banco.transform.SetParent(gPir.transform, false);
            banco.transform.position = new Vector3(cb.x, Nivel, cb.z);
            var comp = banco.AddComponent<PiranaBanco>();
            comp.mallaOnda = mAnillo; comp.matOnda = matOnda;
            var aleta = Parte("AletaSuperficie", banco.transform, mAletaBanco, matAletaBanco, new Vector3(0, 0.03f, 0), Vector3.one);
            aleta.SetActive(false); comp.aleta = aleta.transform;
            var bur = new GameObject("Burbujas"); bur.transform.SetParent(banco.transform, false); bur.transform.localPosition = new Vector3(0, -1.5f, 0); bur.transform.localEulerAngles = new Vector3(-90, 0, 0);
            var ps = bur.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = true; main.playOnAwake = true; main.startLifetime = 1.6f; main.startSpeed = 0.9f; main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.13f); main.maxParticles = 15;
            main.startColor = new Color(0.8f, 0.95f, 1f, 0.4f); main.simulationSpace = ParticleSystemSimulationSpace.World; main.gravityModifier = 0f;
            var em = ps.emission; em.rateOverTime = 6f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 4f; sh.radius = 0.9f;
            var pr = bur.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = matBurbuja; pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            comp.burbujas = ps;

            for (int f = 0; f < 8; f++)
            {
                float a = f * 45f * Mathf.Deg2Rad;
                var pez = new GameObject("Piraña_" + (b + 1) + "_" + (f + 1)); pez.transform.SetParent(banco.transform, false);
                pez.transform.position = new Vector3(cb.x + Mathf.Cos(a) * 2f, Nivel - 0.6f, cb.z + Mathf.Sin(a) * 2f);
                pez.transform.rotation = Quaternion.Euler(0, a * Mathf.Rad2Deg + 90f, 0);
                Parte("Cuerpo", pez.transform, mCuerpoPez, matPez, Vector3.zero, Vector3.one);
                for (int s = -1; s <= 1; s++) Parte("Franja", pez.transform, mFranjaPez, matFranja, new Vector3(0, 0, s * 0.07f), Vector3.one);
                var cola = new GameObject("Cola"); cola.transform.SetParent(pez.transform, false); cola.transform.localPosition = new Vector3(0, 0, -0.16f);
                Parte("ColaMalla", cola.transform, mColaPez, matPez, Vector3.zero, new Vector3(1f, 0.8f, 0.5f));
                Parte("AletaDorsal", pez.transform, mAletaPez, matPez, Vector3.zero, Vector3.one);
                for (int d = 0; d < 7; d++)
                {
                    float ad = (d / 7f) * Mathf.PI * 2f;
                    Parte("Diente", pez.transform, mDiente, matDiente, new Vector3(Mathf.Cos(ad) * 0.05f, Mathf.Sin(ad) * 0.065f, 0.15f), Vector3.one, new Vector3(-Mathf.Sin(ad) * 18f, Mathf.Cos(ad) * 18f, 0));
                }
                Parte("OjoI", pez.transform, mOjoPez, matOjoPez, new Vector3(-0.065f, 0.045f, 0.1f), Vector3.one);
                Parte("OjoD", pez.transform, mOjoPez, matOjoPez, new Vector3(0.065f, 0.045f, 0.1f), Vector3.one);
                var col = pez.AddComponent<SphereCollider>(); col.radius = 0.22f; col.isTrigger = false;
                var v = pez.AddComponent<Vida>(); v.vidaMax = 20f; v.vida = 20f; v.destruirAlMorir = false; v.regeneracionPorSegundo = 0f;
                var pp = pez.AddComponent<PiranaPez>(); pp.banco = comp; pp.cola = cola.transform; pp.probDrop = 0.4f; pp.tiempoReaparicion = 40f;
                nPez++;
            }
        }

        // ----- anguilas -----
        float[] angAng = { 90f, 210f };
        for (int e = 0; e < 2; e++)
        {
            Vector3 pe = PuntoAgua(t, centro, angAng[e], 20f, 6f, 1.2f);
            var raizE = new GameObject("Anguila_" + (e + 1)); raizE.transform.SetParent(gAng.transform, false);
            raizE.transform.position = new Vector3(pe.x, Nivel - 0.55f, pe.z); raizE.transform.rotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
            const int N = 14; const float esp = 0.29f;
            var segs = new Transform[N];
            for (int k = 0; k < N; k++)
            {
                var sg = new GameObject("Seg_" + k); sg.transform.SetParent(raizE.transform, false); sg.transform.localPosition = new Vector3(0, 0, -esp * k);
                float r = Mathf.Lerp(0.19f, 0.045f, Mathf.Pow(k / (float)(N - 1), 0.8f));
                Parte("Cuerpo", sg.transform, mEsfera, matAng, Vector3.zero, new Vector3(r * 2f, r * 2f, esp * 1.7f));
                if (k % 2 == 1) Parte("Franja", sg.transform, mFranjaAng, matAngF, Vector3.zero, new Vector3(r * 2f, r * 2f, 0.5f));
                if (k % 2 == 0) { var c = sg.AddComponent<SphereCollider>(); c.radius = Mathf.Max(0.12f, r * 1.1f); c.isTrigger = false; }
                if (k == 0)
                {
                    Parte("OjoI", sg.transform, mOjoPez, matOjoAng, new Vector3(-0.1f, 0.08f, 0.2f), Vector3.one * 1.6f);
                    Parte("OjoD", sg.transform, mOjoPez, matOjoAng, new Vector3(0.1f, 0.08f, 0.2f), Vector3.one * 1.6f);
                }
                segs[k] = sg.transform;
            }
            var v = raizE.AddComponent<Vida>(); v.vidaMax = 120f; v.vida = 120f; v.destruirAlMorir = false; v.regeneracionPorSegundo = 0f;
            var an = raizE.AddComponent<AnguilaElectrica>(); an.segmentos = segs; an.mallaAro = mAnillo; an.matAro = matAro; an.probDrop = 0.4f; an.tiempoReaparicion = 40f;
            // chispas
            var chg = new GameObject("Chispas"); chg.transform.SetParent(raizE.transform, false);
            var ps = chg.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.playOnAwake = false; main.loop = false; main.duration = 1f; main.startLifetime = 0.35f; main.startSpeed = 2.5f; main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.1f);
            main.startColor = new Color(0.4f, 0.9f, 1f, 0.4f); main.maxParticles = 15; main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.enabled = false; var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.3f;
            chg.GetComponent<ParticleSystemRenderer>().sharedMaterial = matChispa;
            an.chispas = ps;
            var lg = new GameObject("LuzDescarga"); lg.transform.SetParent(raizE.transform, false); lg.transform.localPosition = new Vector3(0, 0.4f, 0);
            var luz = lg.AddComponent<Light>(); luz.type = LightType.Point; luz.color = new Color(0.3f, 0.9f, 1f); luz.intensity = 0f; luz.range = 6f; luz.shadows = LightShadows.None; luz.enabled = false;
            an.luz = luz;
            var rayos = new LineRenderer[3];
            for (int r = 0; r < 3; r++)
            {
                var rg = new GameObject("Rayo_" + r); rg.transform.SetParent(raizE.transform, false);
                var lr = rg.AddComponent<LineRenderer>(); lr.useWorldSpace = true; lr.positionCount = 9; lr.widthMultiplier = 0.07f; lr.sharedMaterial = matRayo; lr.enabled = false;
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; rayos[r] = lr;
            }
            an.rayos = rayos;
            nAng++;
        }

        // ----- tentáculos -----
        float[] angTen = { 60f, 180f, 300f };
        for (int i = 0; i < 3; i++)
        {
            Vector3 po = PuntoOrilla(t, centro, angTen[i]);
            po.y = Suelo(t, po.x, po.z);
            var raizT = new GameObject("Tentaculo_" + (i + 1)); raizT.transform.SetParent(gTen.transform, false);
            raizT.transform.position = po;
            Vector3 haciaAgua = centro - po; haciaAgua.y = 0;
            raizT.transform.rotation = Quaternion.LookRotation(haciaAgua.normalized, Vector3.up);
            const int N = 9;
            var segs = new Transform[N]; var gol = new Transform[N]; var ven = new Transform[N * 2];
            for (int k = 0; k < N; k++)
            {
                segs[k] = Parte("Seg_" + k, raizT.transform, mTronco, matTent, new Vector3(0, 0.2f * k, 0), new Vector3(0.3f, 0.3f, 0.4f)).transform;
                var gg = new GameObject("Golpe_" + k); gg.transform.SetParent(raizT.transform, false);
                var c = gg.AddComponent<SphereCollider>(); c.radius = 0.3f; c.isTrigger = false; gol[k] = gg.transform;
                for (int q = 0; q < 2; q++) ven[k * 2 + q] = Parte("Ventosa_" + k + "_" + q, raizT.transform, mEsferaCorta, matVentosa, Vector3.zero, Vector3.one * 0.1f).transform;
            }
            var v = raizT.AddComponent<Vida>(); v.vidaMax = 150f; v.vida = 150f; v.destruirAlMorir = false; v.regeneracionPorSegundo = 0f;
            var tg = raizT.AddComponent<TentaculoGuardian>(); tg.segmentos = segs; tg.golpes = gol; tg.ventosas = ven; tg.probDrop = 0.4f; tg.tiempoReaparicion = 40f;
            nTen++;
        }

        // ----- medusas -----
        float[] angMed = { 45f, 135f, 225f, 315f };
        for (int i = 0; i < 4; i++)
        {
            Vector3 pm = PuntoAgua(t, centro, angMed[i], 22f, 8f, 0.8f);
            var raizM = new GameObject("MedusaVenenosa_" + (i + 1)); raizM.transform.SetParent(gMed.transform, false);
            raizM.transform.position = new Vector3(pm.x, Nivel + 1.25f, pm.z);
            var domo = Parte("Domo", raizM.transform, mDomo, matMed, Vector3.zero, Vector3.one * 1.5f);
            var tents = new Transform[8];
            for (int k = 0; k < 8; k++)
            {
                float a = k * 45f * Mathf.Deg2Rad;
                var piv = new GameObject("TentMed_" + k); piv.transform.SetParent(raizM.transform, false); piv.transform.localPosition = new Vector3(Mathf.Cos(a) * 0.36f, -0.02f, Mathf.Sin(a) * 0.36f);
                Parte("Tira", piv.transform, mTiraMed, matMedTira, Vector3.zero, Vector3.one, new Vector3(90, 0, 0));
                tents[k] = piv.transform;
            }
            var lg = new GameObject("LuzMedusa"); lg.transform.SetParent(raizM.transform, false); lg.transform.localPosition = new Vector3(0, -0.2f, 0);
            var luz = lg.AddComponent<Light>(); luz.type = LightType.Point; luz.color = new Color(0.31f, 0.9f, 0.47f); luz.intensity = 0.7f; luz.range = 4f; luz.shadows = LightShadows.None;
            var col = raizM.AddComponent<SphereCollider>(); col.radius = 0.75f; col.center = new Vector3(0, -0.1f, 0); col.isTrigger = false;
            var v = raizM.AddComponent<Vida>(); v.vidaMax = 30f; v.vida = 30f; v.destruirAlMorir = false; v.regeneracionPorSegundo = 0f;
            var mv = raizM.AddComponent<MedusaVenenosa>(); mv.domo = domo.transform; mv.tentaculos = tents; mv.probDrop = 0.4f; mv.tiempoReaparicion = 40f;
            nMed++;
        }

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(sc);
        EditorSceneManager.SaveScene(sc);
        return "ok peces=" + nPez + " anguilas=" + nAng + " tentaculos=" + nTen + " medusas=" + nMed;
    }
}
