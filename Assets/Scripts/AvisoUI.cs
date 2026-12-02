using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public interface IInteractuable
{
    void Interactuar();
}

// Aviso unico de interaccion: gana el objeto interactuable mas cercano en cada frame.
public class AvisoUI : MonoBehaviour
{
    public GameObject panel;
    public TMP_Text texto;

    static IInteractuable mejor;
    static string txt;
    static float dist = float.MaxValue;

    void Awake()
    {
        mejor = null;
        dist = float.MaxValue;
        if (panel != null) panel.SetActive(false);
    }

    public static void Pedir(IInteractuable quien, string t, float d)
    {
        if (d < dist) { mejor = quien; txt = t; dist = d; }
    }

    void LateUpdate()
    {
        bool hay = mejor != null;
        if (panel != null && panel.activeSelf != hay) panel.SetActive(hay);
        if (hay)
        {
            if (texto != null) texto.text = Entrada.Adaptar(txt);
            if (Entrada.Interactuar) mejor.Interactuar();
        }
        mejor = null;
        dist = float.MaxValue;
    }
}
