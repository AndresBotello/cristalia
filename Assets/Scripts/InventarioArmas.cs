using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class InventarioArmas : MonoBehaviour
{
    public static InventarioArmas Instancia;

    public Arma[] armas = new Arma[5];
    public bool[] tiene = new bool[5];
    public TMP_Text textoMunicion, textoNombre, textoCentro;
    public GameObject panelMunicion, mira;
    public int cargasPorCristal = 3;

    int actual = -1;
    string msg;
    float msgHasta;

    void Awake()
    {
        Instancia = this;
        actual = -1;
        for (int i = 0; i < tiene.Length; i++) tiene[i] = false;
        if (panelMunicion != null) panelMunicion.SetActive(false);
        if (textoNombre != null) textoNombre.gameObject.SetActive(false);
        if (mira != null) mira.SetActive(false);
        if (textoCentro != null) textoCentro.text = "";
    }

    void Start()
    {
        // restaura las armas obtenidas antes de salir de la escena
        for (int i = 0; i < armas.Length && i < EstadoJuego.armas.Length; i++)
        {
            if (!EstadoJuego.armas[i] || armas[i] == null) continue;
            foreach (var r in FindObjectsByType<RecogerArma>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var a = r.arma != null ? r.arma : r.GetComponent<Arma>();
                if (a == armas[i]) { r.Restaurar(); break; }
            }
        }
    }

    void OnEnable() { CristalRecogible.AlRecoger += PorCristal; }
    void OnDisable() { CristalRecogible.AlRecoger -= PorCristal; }

    void PorCristal()
    {
        if (armas.Length > 0 && armas[0] != null) armas[0].AgregarReserva(cargasPorCristal);
    }

    public void Mensaje(string s, float t = 2f) { msg = Entrada.Adaptar(s); msgHasta = Time.time + t; }

    public void Desbloquear(Arma a)
    {
        int i = System.Array.IndexOf(armas, a);
        if (i < 0) return;
        tiene[i] = true;
        if (i < EstadoJuego.armas.Length) EstadoJuego.armas[i] = true;
        Equipar(i);
        if (i == 0) Mensaje("Pistola de plasma equipada", 1.5f);
    }

    public void Equipar(int i)
    {
        if (i < 0 || i >= armas.Length || !tiene[i]) return;
        for (int k = 0; k < armas.Length; k++)
        {
            if (armas[k] == null || !tiene[k]) continue;
            bool on = k == i;
            armas[k].equipada = on;
            armas[k].gameObject.SetActive(on);
        }
        actual = i;
        if (panelMunicion != null) panelMunicion.SetActive(true);
        if (textoNombre != null) textoNombre.gameObject.SetActive(true);
        if (mira != null) mira.SetActive(true);
    }

    void Pedir(int i)
    {
        if (tiene[i]) { if (i != actual) Equipar(i); }
        else Mensaje("Todavía no has encontrado esa arma", 1.5f);
    }

    public void Siguiente() { Ciclar(1); }

    void Ciclar(int dir)
    {
        if (actual < 0) return;
        int n = armas.Length;
        for (int paso = 1; paso <= n; paso++)
        {
            int j = ((actual + dir * paso) % n + n) % n;
            if (tiene[j]) { if (j != actual) Equipar(j); return; }
        }
    }

    void Update()
    {
        if (Pausa.EnPausa) return;
        // teclas 1-5 / cruceta (arriba, derecha, abajo, izquierda = armas 1-4)
        if (Entrada.ArmaPulsada(0)) Pedir(0);
        if (Entrada.ArmaPulsada(1)) Pedir(1);
        if (Entrada.ArmaPulsada(2)) Pedir(2);
        if (Entrada.ArmaPulsada(3)) Pedir(3);
        if (Entrada.ArmaPulsada(4) && armas.Length > 4) Pedir(4);
        // rueda del raton / LB y RB: arma anterior y siguiente
        if (Cursor.lockState == CursorLockMode.Locked || EntradaTactil.Activa)
        {
            if (Entrada.ArmaAnterior) Ciclar(-1);
            else if (Entrada.ArmaSiguiente) Ciclar(1);
        }

        string centro = "";
        if (actual >= 0 && armas[actual] != null)
        {
            var a = armas[actual];
            if (textoMunicion != null)
            {
                if (a.tipo == TipoArma.Fuego)
                {
                    textoMunicion.text = a.cargas + " / " + a.reserva;
                    textoMunicion.color = a.cargas <= 0 ? new Color(1f, 0.3f, 0.3f) : Color.white;
                }
                else { textoMunicion.text = "—"; textoMunicion.color = Color.white; }
            }
            if (textoNombre != null) textoNombre.text = a.nombre.ToUpper();
            if (a.Recargando) centro = "Recargando...";
        }
        if (centro == "" && Time.time < msgHasta) centro = msg;
        if (textoCentro != null && textoCentro.text != centro) textoCentro.text = centro;
    }
}
