using UnityEngine;
using UnityEngine.UI;

public class ContadorObeliscos : MonoBehaviour
{
    public Text texto;

    void Awake() { ObeliscoMundo.Reiniciar(); Actualizar(); }
    void OnEnable() { ObeliscoMundo.Cambio += Actualizar; }
    void OnDisable() { ObeliscoMundo.Cambio -= Actualizar; }
    void Actualizar() { if (texto != null) texto.text = "Obeliscos: " + ObeliscoMundo.activados + "/" + ObeliscoMundo.Total; }
}
