using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Botones extra del menu principal: Continuar partida, Dificultad y Vibracion del mando.
public class BotonMenuAccion : MonoBehaviour
{
    public enum Tipo { Continuar, Dificultad, Vibracion }
    public Tipo tipo;
    TMP_Text texto;

    void Awake()
    {
        texto = GetComponentInChildren<TMP_Text>(true);
        var b = GetComponent<Button>();
        if (b != null) b.onClick.AddListener(Pulsar);
    }

    public bool DebeVerse()
    {
        switch (tipo)
        {
            case Tipo.Continuar: return Guardado.Hay;
            case Tipo.Vibracion: return Gamepad.current != null;
            default: return true;
        }
    }

    void Pulsar()
    {
        switch (tipo)
        {
            case Tipo.Continuar: if (Guardado.Cargar()) { Time.timeScale = 1f; SceneManager.LoadScene("SampleScene"); } break;
            case Tipo.Dificultad: Dificultad.Siguiente(); break;
            case Tipo.Vibracion: Entrada.Vibracion = !Entrada.Vibracion; break;
        }
        Refrescar();
    }

    public void Refrescar()
    {
        if (texto == null) texto = GetComponentInChildren<TMP_Text>(true);
        if (texto == null) return;
        switch (tipo)
        {
            case Tipo.Continuar: texto.text = "Continuar partida"; break;
            case Tipo.Dificultad: texto.text = "Dificultad: " + Dificultad.Nombre; break;
            case Tipo.Vibracion: texto.text = "Vibración: " + (Entrada.Vibracion ? "Sí" : "No"); break;
        }
    }
}
