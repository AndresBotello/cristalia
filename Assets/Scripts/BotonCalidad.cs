using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Boton del menu: cambia Baja / Media / Alta.
public class BotonCalidad : MonoBehaviour
{
    void Start()
    {
        var b = GetComponent<Button>();
        if (b != null) b.onClick.AddListener(Ciclar);
        Refrescar();
    }
    void Ciclar() { CalidadJuego.Nivel = (CalidadJuego.Nivel + 1) % 3; Refrescar(); }
    void Refrescar()
    {
        var t = GetComponentInChildren<TMP_Text>(true);
        if (t != null) t.text = "Calidad: " + CalidadJuego.Nombres[CalidadJuego.Nivel];
    }
}
