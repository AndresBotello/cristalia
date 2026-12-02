using System.Collections.Generic;
using UnityEngine;

// Columna de luz barata (un cubo fino con material compartido) sobre un cristal sin recoger.
public class HazCristal : MonoBehaviour
{
    public Renderer rend;
    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();

    public static HazCristal Poner(Transform raiz, Color color)
    {
        if (raiz == null) return null;
        var ex = raiz.GetComponent<HazCristal>();
        if (ex != null) return ex;
        var h = raiz.gameObject.AddComponent<HazCristal>();
        string k = color.ToString("F1");
        Material m;
        if (!mats.TryGetValue(k, out m) || m == null)
        {
            m = new Material(EfectosRuntime.MatParticula(true));
            Color c = color; c.a = 0.22f;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            m.color = c;
            mats[k] = m;
        }
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(go.GetComponent<Collider>());
        go.name = "HazLuz";
        go.transform.SetParent(raiz, false);
        go.transform.position = raiz.position + Vector3.up * 8f;
        go.transform.localScale = new Vector3(0.12f, 16f, 0.12f);
        var r = go.GetComponent<Renderer>();
        r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        h.rend = r;
        return h;
    }
}
