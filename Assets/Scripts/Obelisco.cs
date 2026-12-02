using System;
using UnityEngine;
using UnityEngine.UI;

public static class ObeliscoMundo
{
    public static int activados;
    public const int Total = 3;
    public static event Action Cambio;
    public static event Action Completo;
    public static void Reiniciar() { activados = 0; }
    public static void Sumar()
    {
        activados++;
        if (Cambio != null) Cambio();
        if (activados >= Total && Completo != null) Completo();
    }
}

public class Obelisco : MonoBehaviour, IInteractuable
{
    public Renderer[] runas;
    public float distancia = 3.5f;
    public float emisionMax = 0.8f;
    public Color colorRuna = new Color(0.2f, 0.8f, 0.85f);

    public bool Encendido { get { return encendido; } }
    Material mat; bool encendido; float tPulso = -1f; Transform jugador;
    Vector3 escBase;

    void Start()
    {
        mat = new Material(runas[0].sharedMaterial);
        foreach (var r in runas) r.sharedMaterial = mat;
        escBase = transform.localScale;
        Poner(0.12f);
    }

    void Poner(float k) { float mx = Mathf.Max(colorRuna.r, Mathf.Max(colorRuna.g, colorRuna.b)); mat.SetColor("_EmissionColor", colorRuna / mx * Mathf.Min(k, emisionMax)); }

    void Update()
    {
        float f = 0f;
        var ciclo = FindCiclo();
        if (ciclo != null) f = Mathf.Clamp01(ciclo.factorNoche.Evaluate(Mathf.Repeat(0.25f + EstadoMundo.Hora, 1f)));
        if (tPulso >= 0f)
        {
            tPulso += Time.deltaTime;
            float p = Mathf.Clamp01(tPulso / 1.6f);
            float onda = Mathf.Sin(p * Mathf.PI * 4f) * (1f - p);
            Poner(0.5f + 0.3f * Mathf.Abs(onda) + 0.3f * (1f - p));
            transform.localScale = escBase * (1f + 0.025f * onda);
            if (p >= 1f) tPulso = -1f;
        }
        else if (encendido) Poner(0.6f + 0.2f * (0.5f + 0.5f * Mathf.Sin(Time.time * 1.8f)));
        else Poner(Mathf.Lerp(0.1f, 0.2f, f));

        if (encendido) return;
        if (jugador == null) { var p = GameObject.FindGameObjectWithTag("Player"); if (p == null) return; jugador = p.transform; }
        float d = Vector3.Distance(jugador.position, transform.position + Vector3.up * 1.5f);
        float dh = new Vector2(jugador.position.x - transform.position.x, jugador.position.z - transform.position.z).magnitude;
        if (dh < distancia) AvisoUI.Pedir(this, "Pulsa E para activar el obelisco", dh);
    }

    static CicloDiaNoche cache;
    static CicloDiaNoche FindCiclo() { if (cache == null) cache = UnityEngine.Object.FindObjectOfType<CicloDiaNoche>(); return cache; }

    public void Interactuar()
    {
        if (encendido) return;
        encendido = true; tPulso = 0f;
        ObeliscoMundo.Sumar();
        var inv = InventarioArmas.Instancia;
        if (inv != null && ObeliscoMundo.activados < ObeliscoMundo.Total) inv.Mensaje("Obelisco activado", 2f);
    }
}
