using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Resalta el elemento de menu seleccionado con mando/teclado: escala un poco mayor y borde cian
// (ademas del color de resaltado del raton). Lo anade GestorEntrada a cada Selectable de los menus.
public class ResaltadoMando : MonoBehaviour, ISelectHandler, IDeselectHandler
{
    public float escalaSeleccion = 1.07f;
    Vector3 escala0; bool guardada;
    Outline borde;

    void Guardar() { if (!guardada) { escala0 = transform.localScale; guardada = true; } }

    public void OnSelect(BaseEventData e)
    {
        Guardar();
        transform.localScale = escala0 * escalaSeleccion;
        if (borde == null)
        {
            var g = GetComponent<Graphic>();
            if (g is Image || g is RawImage) { borde = GetComponent<Outline>(); if (borde == null) borde = gameObject.AddComponent<Outline>(); borde.effectColor = new Color(0.4f, 1f, 1f, 0.95f); borde.effectDistance = new Vector2(4f, -4f); }
        }
        if (borde != null) borde.enabled = true;
    }

    public void OnDeselect(BaseEventData e) { Restaurar(); }
    void OnDisable() { Restaurar(); }

    void Restaurar()
    {
        if (guardada) transform.localScale = escala0;
        if (borde != null) borde.enabled = false;
    }
}
