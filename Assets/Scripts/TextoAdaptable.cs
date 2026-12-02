using TMPro;
using UnityEngine;

// Muestra en un texto las indicaciones del dispositivo activo ([T] con teclado, [Y] con mando...) y cambia al instante
// cuando cambia el dispositivo. Guarda el texto original (teclado) y reaplica la conversion de Entrada.Adaptar.
[DisallowMultipleComponent]
public class TextoAdaptable : MonoBehaviour
{
    TMP_Text t;
    string original, aplicado;

    void OnEnable()
    {
        t = GetComponent<TMP_Text>();
        Entrada.AlCambiarDispositivo += Refrescar;
        original = t != null ? t.text : null; aplicado = null;
        Refrescar();
    }

    void OnDisable() { Entrada.AlCambiarDispositivo -= Refrescar; }

    void LateUpdate()
    {
        // otro script cambio el texto: ese es el nuevo original
        if (t != null && aplicado != null && t.text != aplicado) { original = t.text; Refrescar(); }
    }

    void Refrescar()
    {
        if (t == null) return;
        if (original == null) original = t.text;
        aplicado = Entrada.Adaptar(original);
        if (t.text != aplicado) t.text = aplicado;
    }
}
