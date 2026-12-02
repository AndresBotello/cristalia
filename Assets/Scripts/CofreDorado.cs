using UnityEngine;

public class CofreDorado : MonoBehaviour, IInteractuable
{
    public Transform tapa;
    public Renderer[] dorados;
    public int rifle = 90;
    public float curaGrande = 80f;
    public float distancia = 3.5f;
    public float emisionMax = 0.5f;

    bool abierto, recogido; float apertura; Transform jugador; Material mat;

    void OnEnable() { ObeliscoMundo.Completo += Abrir; }
    void OnDisable() { ObeliscoMundo.Completo -= Abrir; }

    void Start()
    {
        if (dorados != null && dorados.Length > 0)
        {
            mat = new Material(dorados[0].sharedMaterial);
            foreach (var r in dorados) r.sharedMaterial = mat;
            mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor", Color.black);
        }
    }

    void Abrir()
    {
        if (abierto) return;
        abierto = true;
        var inv = InventarioArmas.Instancia; if (inv != null) inv.Mensaje("El planeta ha respondido a tu llamada", 5f);
    }

    void Update()
    {
        if (abierto)
        {
            apertura = Mathf.MoveTowards(apertura, 1f, Time.deltaTime / 1.8f);
            if (tapa != null) tapa.localRotation = Quaternion.Euler(-110f * Mathf.SmoothStep(0, 1, apertura), 0, 0);
            if (mat != null)
            {
                float k = recogido ? 0.15f : (0.6f + 0.4f * Mathf.Sin(Time.time * 2.2f) * 0.5f + 0.2f);
                mat.SetColor("_EmissionColor", new Color(1f, 0.78f, 0.25f) * emisionMax * Mathf.Clamp01(k) * apertura);
            }
        }
        if (!abierto || recogido || apertura < 0.95f) return;
        if (jugador == null) { var p = GameObject.FindGameObjectWithTag("Player"); if (p == null) return; jugador = p.transform; }
        float d = Vector3.Distance(jugador.position + Vector3.up, transform.position);
        if (d < distancia) AvisoUI.Pedir(this, "Pulsa E para abrir el cofre", d);
    }

    public void Interactuar()
    {
        if (recogido || !abierto) return;
        recogido = true;
        var inv = InventarioArmas.Instancia;
        if (inv != null && inv.armas[1] != null) inv.armas[1].AgregarReserva(rifle);
        if (jugador != null) { var v = jugador.GetComponent<Vida>(); if (v != null) v.vida = Mathf.Min(v.vidaMax, v.vida + curaGrande); }
        if (inv != null) inv.Mensaje("+" + rifle + " rifle  ·  +" + Mathf.RoundToInt(curaGrande) + " vida", 3f);
    }
}
