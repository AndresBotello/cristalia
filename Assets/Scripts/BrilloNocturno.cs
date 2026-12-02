using System.Collections.Generic;
using UnityEngine;

// Los objetos emisivos brillan más de noche (sin pasar el tope de cada material).
public class BrilloNocturno : MonoBehaviour
{
    public Renderer[] renderers;
    public float fraccionDia = 0.35f;

    CicloDiaNoche ciclo;
    List<Material> mats = new List<Material>(); List<Color> orig = new List<Color>();

    void Start()
    {
        ciclo = FindObjectOfType<CicloDiaNoche>();
        var mapa = new Dictionary<Material, Material>();
        foreach (var r in renderers)
        {
            if (r == null) continue;
            var m = r.sharedMaterial; if (m == null || !m.IsKeywordEnabled("_EMISSION")) continue;
            Material c;
            if (!mapa.TryGetValue(m, out c)) { c = new Material(m); mapa[m] = c; mats.Add(c); orig.Add(m.GetColor("_EmissionColor")); }
            r.sharedMaterial = c;
        }
    }

    void Update()
    {
        float f = 0f;
        if (ciclo != null) f = Mathf.Clamp01(ciclo.factorNoche.Evaluate(Mathf.Repeat(0.25f + EstadoMundo.Hora, 1f)));
        float k = Mathf.Lerp(fraccionDia, 1f, f);
        for (int i = 0; i < mats.Count; i++) mats[i].SetColor("_EmissionColor", orig[i] * k);
    }
}
