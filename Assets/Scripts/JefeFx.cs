using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Utilidades visuales del jefe: mallas y materiales creados por codigo, disco de aviso.
public static class JefeFx
{
    public static int Activos;                 // proyectiles + charcos de fuego vivos (tope 30)
    public const int TopeActivos = 30;
    public const float EmisionMax = 1.2f;

    static Shader shUnlit, shLit;
    static Mesh mDisco, mBanda, mEsfera, mCristal;

    public static float Suelo(Vector3 p)
    {
        var t = Terrain.activeTerrain;
        return t == null ? p.y : t.SampleHeight(p) + t.transform.position.y;
    }

    public static Material MatTransparente(Color c, float emision = 0f)
    {
        if (shUnlit == null) shUnlit = Shader.Find("Universal Render Pipeline/Unlit");
        var m = new Material(shUnlit);
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
        m.SetFloat("_SrcBlend", 5f); m.SetFloat("_DstBlend", 10f); m.SetFloat("_ZWrite", 0f); m.SetFloat("_Cull", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetOverrideTag("RenderType", "Transparent");
        m.renderQueue = 3000;
        if (emision > 0f) { c.r = Mathf.Min(1f, c.r * emision); c.g = Mathf.Min(1f, c.g * emision); c.b = Mathf.Min(1f, c.b * emision); }
        m.SetColor("_BaseColor", c); m.color = c;
        return m;
    }

    public static Material MatBrillo(Color baseC, Color emi, float intensidad)
    {
        if (shLit == null) shLit = Shader.Find("Universal Render Pipeline/Lit");
        var m = new Material(shLit);
        m.SetColor("_BaseColor", baseC);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", emi * Mathf.Min(intensidad, EmisionMax));
        return m;
    }

    public static void Color(Material m, Color c)
    {
        m.SetColor("_BaseColor", c); m.color = c;
    }

    // Disco o sector (arco en grados) de radio 1 que sigue el relieve. Se escala en XZ.
    public static Mesh Disco()
    {
        if (mDisco != null) return mDisco;
        mDisco = Sector(1f, 360f, 36);
        return mDisco;
    }

    // Sector plano (centro en el origen, +Z adelante) de radio dado, repartido en celdas para seguir el suelo.
    public static Mesh Sector(float radio, float arco, int seg)
    {
        int anillos = 6;
        var v = new List<Vector3>(); var tri = new List<int>();
        v.Add(Vector3.zero);
        for (int a = 0; a <= seg; a++)
        {
            float ang = (-arco * 0.5f + arco * a / seg) * Mathf.Deg2Rad;
            for (int r = 1; r <= anillos; r++)
            {
                float rr = radio * r / anillos;
                v.Add(new Vector3(Mathf.Sin(ang) * rr, 0, Mathf.Cos(ang) * rr));
            }
        }
        for (int a = 0; a < seg; a++)
        {
            int i0 = 1 + a * anillos, i1 = 1 + (a + 1) * anillos;
            tri.Add(0); tri.Add(i0); tri.Add(i1);
            for (int r = 0; r < anillos - 1; r++)
            {
                tri.Add(i0 + r); tri.Add(i0 + r + 1); tri.Add(i1 + r);
                tri.Add(i1 + r); tri.Add(i0 + r + 1); tri.Add(i1 + r + 1);
            }
        }
        var m = new Mesh { name = "SectorJefe" };
        m.SetVertices(v); m.SetTriangles(tri, 0); m.RecalculateBounds(); m.RecalculateNormals();
        return m;
    }

    // Banda cilindrica abierta (radio 1, alto 1, doble cara) para la onda de choque.
    public static Mesh Banda()
    {
        if (mBanda != null) return mBanda;
        int seg = 48; var v = new List<Vector3>(); var t = new List<int>();
        for (int i = 0; i <= seg; i++)
        {
            float a = i * Mathf.PI * 2f / seg;
            v.Add(new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a))); v.Add(new Vector3(Mathf.Sin(a), 1, Mathf.Cos(a)));
        }
        for (int i = 0; i < seg; i++)
        {
            int a = i * 2;
            t.Add(a); t.Add(a + 1); t.Add(a + 2); t.Add(a + 2); t.Add(a + 1); t.Add(a + 3);
        }
        mBanda = new Mesh { name = "BandaJefe" };
        mBanda.SetVertices(v); mBanda.SetTriangles(t, 0); mBanda.RecalculateBounds(); mBanda.RecalculateNormals();
        return mBanda;
    }

    public static Mesh Esfera()
    {
        if (mEsfera != null) return mEsfera;
        int lon = 16, lat = 10; var v = new List<Vector3>(); var t = new List<int>();
        for (int y = 0; y <= lat; y++)
        {
            float pol = Mathf.PI * y / lat;
            for (int x = 0; x <= lon; x++)
            {
                float az = 2f * Mathf.PI * x / lon;
                v.Add(new Vector3(Mathf.Sin(pol) * Mathf.Cos(az), Mathf.Cos(pol), Mathf.Sin(pol) * Mathf.Sin(az)) * 0.5f);
            }
        }
        for (int y = 0; y < lat; y++)
            for (int x = 0; x < lon; x++)
            {
                int a = y * (lon + 1) + x, b = a + lon + 1;
                t.Add(a); t.Add(a + 1); t.Add(b); t.Add(b); t.Add(a + 1); t.Add(b + 1);
            }
        mEsfera = new Mesh { name = "EsferaJefe" };
        mEsfera.SetVertices(v); mEsfera.SetTriangles(t, 0); mEsfera.RecalculateBounds(); mEsfera.RecalculateNormals();
        return mEsfera;
    }

    // Cristal alargado: bipiramide hexagonal de alto 1 centrada en la base (y 0..1).
    public static Mesh Cristal()
    {
        if (mCristal != null) return mCristal;
        var v = new List<Vector3>(); var t = new List<int>();
        v.Add(new Vector3(0, 0, 0)); v.Add(new Vector3(0, 1, 0));
        int n = 6;
        for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2f / n; v.Add(new Vector3(Mathf.Sin(a) * 0.28f, 0.28f, Mathf.Cos(a) * 0.28f)); }
        for (int i = 0; i < n; i++)
        {
            int a = 2 + i, b = 2 + (i + 1) % n;
            t.Add(0); t.Add(b); t.Add(a);
            t.Add(1); t.Add(a); t.Add(b);
        }
        mCristal = new Mesh { name = "CristalJefe" };
        mCristal.SetVertices(v); mCristal.SetTriangles(t, 0); mCristal.RecalculateBounds(); mCristal.RecalculateNormals();
        return mCristal;
    }

    // Ajusta los vertices de un mesh plano al relieve (copia con alturas del terreno).
    public static void AjustarARelieve(Mesh m, Vector3 centro, Quaternion rot, Vector3 escala, float alto)
    {
        var src = m.vertices; var dst = new Vector3[src.Length];
        for (int i = 0; i < src.Length; i++)
        {
            Vector3 w = centro + rot * Vector3.Scale(src[i], escala);
            dst[i] = new Vector3(src[i].x, Suelo(w) + alto - centro.y, src[i].z);
        }
        m.vertices = dst; m.RecalculateBounds();
    }

    public static GameObject Visual(string nombre, Mesh mesh, Material mat, Transform padre = null)
    {
        var g = new GameObject(nombre);
        if (padre != null) g.transform.SetParent(padre, false);
        g.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        return g;
    }

    // Disco rojo semitransparente en el suelo que avisa de un ataque. radio/arco/duracion configurables.
    public static GameObject Aviso(Vector3 centro, float radio, float duracion, float arco = 360f, float yaw = 0f)
    {
        var mesh = Sector(1f, arco, arco >= 360f ? 36 : 24);
        var mat = MatTransparente(new Color(1f, 0.06f, 0.04f, 0.3f));
        var g = Visual("AvisoJefe", mesh, mat);
        g.transform.position = new Vector3(centro.x, 0f, centro.z);
        g.transform.rotation = Quaternion.Euler(0, yaw, 0);
        g.transform.localScale = new Vector3(radio, 1f, radio);
        var vac = g.GetComponent<MeshFilter>().sharedMesh;
        AjustarARelieve(vac, g.transform.position, g.transform.rotation, g.transform.localScale, 0.2f);
        g.AddComponent<AvisoJefe>().Iniciar(duracion, mat);
        return g;
    }
}

public class AvisoJefe : MonoBehaviour
{
    float dur, t; Material mat;
    public void Iniciar(float d, Material m) { dur = Mathf.Max(0.1f, d); mat = m; }
    void Update()
    {
        t += Time.deltaTime;
        float k = Mathf.Clamp01(t / dur);
        float a = Mathf.Lerp(0.18f, 0.5f, k) * (0.85f + 0.15f * Mathf.Sin(t * 22f));
        JefeFx.Color(mat, new Color(1f, 0.06f, 0.04f, a));
        if (t >= dur) Destroy(gameObject);
    }
    void OnDestroy()
    {
        var mf = GetComponent<MeshFilter>();
        if (mf != null && mf.sharedMesh != null) Destroy(mf.sharedMesh);
        if (mat != null) Destroy(mat);
    }
}
