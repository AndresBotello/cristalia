using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ---------- zona del lago ----------
public class ZonaLago : MonoBehaviour
{
    public static ZonaLago Instancia;
    public static bool JugadorDentro;       // dentro de la zona (agua + orilla)
    public static bool JugadorEnAgua;       // en el agua o a menos de 'margenOrilla' de la orilla
    public static Transform Jugador;
    public static Vida VidaJugador;
    public static int CupoPeces = 999, PecesIniciados;
    public static readonly List<CriaturaLago> Pendientes = new List<CriaturaLago>();

    public float radioZona = 35f;
    public float nivelAgua = 2.2f;
    public float margenOrilla = 3f;
    public float distanciaAviso = 6f;
    public string textoAviso = "¡Peligro! El lago está lleno de criaturas";
    public int topeCriaturas = 30;

    static Terrain terr;
    float sig; bool avisado;

    public static float Nivel { get { return Instancia != null ? Instancia.nivelAgua : 2.2f; } }

    void Awake()
    {
        Instancia = this; terr = Terrain.activeTerrain;
        JugadorDentro = false; JugadorEnAgua = false; PecesIniciados = 0; Pendientes.Clear();
        var agua = GameObject.Find("Agua"); if (agua != null) nivelAgua = agua.transform.position.y;
        int otros = 0;
        foreach (var c in FindObjectsOfType<CriaturaLago>(true)) if (!(c is PiranaPez)) otros++;
        CupoPeces = Mathf.Max(0, topeCriaturas - otros);
    }

    void OnDestroy() { if (Instancia == this) Instancia = null; }

    // ----- consultas de agua -----
    public static float Suelo(Vector3 p)
    {
        if (terr == null) terr = Terrain.activeTerrain;
        return terr.SampleHeight(p) + terr.transform.position.y;
    }
    public static float Profundidad(Vector3 p) { return Nivel - Suelo(p); }
    public static bool EnAgua(Vector3 p) { return Profundidad(p) > 0.05f; }

    public static bool EnAguaOCerca(Vector3 p, float margen)
    {
        if (EnAgua(p)) return true;
        for (int k = 1; k <= 2; k++)
        {
            float r = margen * k * 0.5f;
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f * Mathf.Deg2Rad;
                if (EnAgua(p + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * r)) return true;
            }
        }
        return false;
    }

    // distancia aproximada hasta el agua (0 si ya esta en ella)
    public static float DistOrilla(Vector3 p, float max)
    {
        if (EnAgua(p)) return 0f;
        for (float r = 1f; r <= max; r += 1f)
            for (int i = 0; i < 16; i++)
            {
                float a = i * 22.5f * Mathf.Deg2Rad;
                if (EnAgua(p + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * r)) return r;
            }
        return float.MaxValue;
    }

    // punto de agua mas cercano con al menos 'minProf' de profundidad
    public static bool AguaCercana(Vector3 desde, float minProf, out Vector3 punto)
    {
        punto = desde;
        for (float r = 0f; r <= 40f; r += 1.5f)
            for (int i = 0; i < (r == 0f ? 1 : 24); i++)
            {
                float a = i * 15f * Mathf.Deg2Rad;
                var p = desde + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * r;
                if (Profundidad(p) >= minProf) { punto = p; return true; }
            }
        return false;
    }

    public static bool AguaAleatoria(Vector3 centro, float rMax, float minProf, out Vector3 punto)
    {
        for (int i = 0; i < 40; i++)
        {
            float a = Random.Range(0f, 360f) * Mathf.Deg2Rad, r = Random.Range(0f, rMax);
            var p = centro + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * r;
            if (Profundidad(p) >= minProf) { punto = p; return true; }
        }
        punto = centro; return false;
    }

    public static int Activas { get { return CriaturaLago.Todas.Count; } }

    // ----- reaparicion -----
    public void Programar(CriaturaLago c) { StartCoroutine(Reaparecer(c)); }

    IEnumerator Reaparecer(CriaturaLago c)
    {
        yield return new WaitForSeconds(c.tiempoReaparicion);
        while (c != null && Activas >= topeCriaturas) yield return new WaitForSeconds(2f);
        if (c != null) c.Reaparecer();
    }

    void Update()
    {
        if (Time.time < sig) return;
        sig = Time.time + 0.1f;
        if (Jugador == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p == null) return;
            Jugador = p.transform; VidaJugador = p.GetComponent<Vida>();
        }
        Vector3 d = Jugador.position - transform.position; d.y = 0;
        JugadorDentro = d.magnitude <= radioZona;
        JugadorEnAgua = JugadorDentro && EnAguaOCerca(Jugador.position, margenOrilla);
        if (!avisado && JugadorDentro && DistOrilla(Jugador.position, distanciaAviso) <= distanciaAviso)
        {
            avisado = true;
            if (InventarioArmas.Instancia != null) InventarioArmas.Instancia.Mensaje(textoAviso, 3.5f);
        }
        // criaturas recortadas por el tope: entran cuando hay hueco
        if (Pendientes.Count > 0 && Activas < topeCriaturas)
        {
            var c = Pendientes[0]; Pendientes.RemoveAt(0);
            if (c != null) c.gameObject.SetActive(true);
        }
    }

    void OnTriggerStay(Collider o) { }
}

