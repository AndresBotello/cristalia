using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class ContadorCristales : MonoBehaviour
{
    public static ContadorCristales Instancia;
    public static event System.Action AlcanzoDiez;

    public int total = 10;
    public int recogidos;
    public int extra;   // cristales de la tormenta: no cuentan para el total de 10
    public Text texto;
    bool disparado;

    void Awake()
    {
        Instancia = this;
        recogidos = Mathf.Min(EstadoJuego.cristales, total); extra = EstadoJuego.cristalesExtra;
        disparado = false;
        Actualizar();
    }

    void Start()
    {
        // al volver a la escena: si ya había 10 y el Guardián sigue vivo, se vuelve a invocar
        if (recogidos >= total)
        {
            if (EstadoJuego.guardianDerrotado) disparado = true;
            else StartCoroutine(Redisparar());
        }
    }

    IEnumerator Redisparar()
    {
        yield return null;
        if (disparado) yield break;
        disparado = true;
        if (AlcanzoDiez != null) AlcanzoDiez();
    }

    public void Sumar()
    {
        if (recogidos < total) recogidos++;
        Actualizar();
        if (!disparado && recogidos >= total)
        {
            disparado = true;
            if (AlcanzoDiez != null) AlcanzoDiez();
        }
    }

    public void SumarExtra() { extra++; Actualizar(); }

    public bool GastarExtra(int n)
    {
        if (extra < n) return false;
        extra -= n; Actualizar();
        return true;
    }

    void Actualizar()
    {
        EstadoJuego.cristales = recogidos; EstadoJuego.cristalesExtra = extra;
        if (texto != null) texto.text = "Cristales: " + recogidos + "/" + total + (extra > 0 ? " (+" + extra + ")" : "");
    }
}
