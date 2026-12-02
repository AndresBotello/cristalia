using UnityEngine;

public class CajaMunicion : MonoBehaviour, IInteractuable
{
    public int pistola = 24;
    public int rifle = 60;
    public int obuses = 1;
    public float distancia = 3f;

    Transform jugador;
    bool usada;

    void Update()
    {
        if (usada) return;
        if (jugador == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p == null) return;
            jugador = p.transform;
        }
        float d = Vector3.Distance(jugador.position + Vector3.up * 1f, transform.position);
        if (d < distancia) AvisoUI.Pedir(this, "Pulsa E para recoger la munición", d);
    }

    public void Interactuar()
    {
        if (usada) return;
        usada = true;
        var inv = InventarioArmas.Instancia;
        if (inv != null)
        {
            if (inv.armas[0] != null) inv.armas[0].AgregarReserva(pistola);
            if (inv.armas[1] != null) inv.armas[1].AgregarReserva(rifle);
            bool conCanon = inv.armas.Length > 4 && inv.armas[4] != null && inv.tiene[4];
            if (conCanon) inv.armas[4].AgregarReserva(obuses);
            inv.Mensaje("+" + pistola + " pistola  ·  +" + rifle + " rifle" + (conCanon ? "  ·  +" + obuses + " obús" : ""), 2f);
        }
        var luz = new GameObject("DestelloCaja");
        luz.transform.position = transform.position + Vector3.up * 0.5f;
        var l = luz.AddComponent<Light>();
        l.type = LightType.Point; l.color = new Color(0.2f, 0.9f, 1f); l.intensity = 1.2f; l.range = 4f;
        AudioMundo.Recoger();
        Destroy(luz, 0.2f);
        Destroy(gameObject);
    }
}
