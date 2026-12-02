using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ---------- efecto de veneno sobre el Jugador ----------
public class Envenenado : MonoBehaviour
{
    float hasta, dps; Vida vida; float msg;

    public static void Aplicar(Transform jugador, float segundos, float danioPorSegundo)
    {
        if (jugador == null) return;
        var e = jugador.GetComponent<Envenenado>();
        if (e == null) e = jugador.gameObject.AddComponent<Envenenado>();
        if (e.vida == null) e.vida = jugador.GetComponent<Vida>();
        bool nuevo = Time.time >= e.hasta;
        e.hasta = Time.time + segundos; e.dps = danioPorSegundo;
        if (nuevo && InventarioArmas.Instancia != null) InventarioArmas.Instancia.Mensaje("¡Envenenado! -" + Mathf.RoundToInt(danioPorSegundo) + "/s", 2.5f);
    }

    public bool Activo { get { return Time.time < hasta; } }

    void Update()
    {
        if (Time.time >= hasta) return;
        if (vida == null) vida = GetComponent<Vida>();
        if (vida == null || vida.Muerto) { hasta = 0f; return; }
        vida.RecibirDanio(dps * Time.deltaTime);
    }
}

