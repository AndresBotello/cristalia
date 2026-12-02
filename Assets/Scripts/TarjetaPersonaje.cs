using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

// Tarjeta de un personaje en la pantalla de seleccion: reacciona al mouse (hover gira el modelo, clic elige).
public class TarjetaPersonaje : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    public SeleccionPersonajeUI ui;
    public int indice;
    public Outline borde;      // contorno que se enciende en la tarjeta elegida
    public TMP_Text nombre;

    public void OnPointerEnter(PointerEventData e) { if (ui != null) ui.Hover(indice, true); }
    public void OnPointerExit(PointerEventData e) { if (ui != null) ui.Hover(indice, false); }
    public void OnPointerClick(PointerEventData e) { if (ui != null) ui.Elegir(indice); }
}
