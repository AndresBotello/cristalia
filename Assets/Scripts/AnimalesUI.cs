using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class AnimalesUI : MonoBehaviour
{
    public GameObject panel;
    public TMP_Text texto;
    public float radio = 3f;
    public string mensaje = "Pulsa E para acariciar";
    Transform jugador;

    void Start()
    {
        if (texto != null) texto.text = mensaje;
        if (panel != null) panel.SetActive(false);
    }

    void Update()
    {
        if (Pausa.EnPausa) return;
        if (jugador == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) jugador = p.transform;
            else return;
        }
        Animal mejor = null; float md = radio;
        foreach (var a in Animal.todos)
        {
            Vector3 d = a.transform.position - jugador.position; d.y = 0;
            float m = d.magnitude;
            if (m < md) { md = m; mejor = a; }
        }
        bool mostrar = mejor != null && !mejor.EstaAcariciado;
        if (panel != null && panel.activeSelf != mostrar) panel.SetActive(mostrar);
        if (mostrar && Entrada.Interactuar) mejor.Acariciar();
    }
}
