using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

[RequireComponent(typeof(SphereCollider))]
public class Cafeteria : MonoBehaviour
{
    public float radio = 6f;
    public ParticleSystem vapor;
    public GameObject panel;
    public TMP_Text texto;
    public float duracionVapor = 3f;
    public string mensajePedir = "Pulsa E para pedir un tinto";
    public string mensajeListo = "¡Aquí tienes tu tinto!";
    public string mensajeTomar = "Pulsa E para tomar tu café";
    public string mensajeDejar = "Pulsa E para dejar la taza";
    public string mensajeOcupado = "Ya tienes un tinto en la mano";

    [Header("Taza")]
    public GameObject prefabTaza;
    public Transform mostrador;
    public Transform puntoTaza;
    public float distanciaMostrador = 3f;
    public TMP_Text textoEstado;

    static Cafeteria actual;
    static TMP_Text txtEstado;
    static float finEstado;

    bool dentro;
    Transform jugador;
    TazaCafe taza;
    Collider colMostrador;

    public static void Mensaje(string s, float dur)
    {
        if (txtEstado == null) return;
        txtEstado.text = s;
        finEstado = Time.time + dur;
        txtEstado.gameObject.SetActive(true);
    }

    void Reset()
    {
        var s = GetComponent<SphereCollider>();
        s.isTrigger = true;
        s.radius = radio;
    }

    void OnValidate()
    {
        var s = GetComponent<SphereCollider>();
        if (s != null) { s.isTrigger = true; s.radius = radio; }
    }

    void Start()
    {
        if (panel != null && actual == null) panel.SetActive(false);
        if (vapor != null) vapor.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (mostrador != null) colMostrador = mostrador.GetComponent<Collider>();
        if (textoEstado != null) { txtEstado = textoEstado; txtEstado.gameObject.SetActive(false); }
    }

    static bool EsJugador(Collider c)
    {
        return c.CompareTag("Player");
    }

    void OnTriggerEnter(Collider other)
    {
        if (!EsJugador(other)) return;
        dentro = true;
        actual = this;
        jugador = other.transform;
    }

    void OnTriggerExit(Collider other)
    {
        if (!EsJugador(other)) return;
        dentro = false;
        if (actual == this)
        {
            actual = null;
            if (panel != null) panel.SetActive(false);
        }
    }

    float DistanciaMostrador()
    {
        if (jugador == null) return 999f;
        Vector3 p = jugador.position;
        if (colMostrador == null) return Vector2.Distance(new Vector2(p.x, p.z), new Vector2(transform.position.x, transform.position.z));
        Vector3 c = colMostrador.ClosestPoint(new Vector3(p.x, colMostrador.bounds.center.y, p.z));
        return Vector2.Distance(new Vector2(c.x, c.z), new Vector2(p.x, p.z));
    }

    void Update()
    {
        if (Pausa.EnPausa) return;
        if (txtEstado != null && txtEstado.gameObject.activeSelf && Time.time >= finEstado)
            txtEstado.gameObject.SetActive(false);
        if (!dentro) return;

        bool cerca = DistanciaMostrador() < distanciaMostrador;
        string msg;
        bool tazaMia = taza != null;
        if (tazaMia && taza.Estado == TazaCafe.Est.Mostrador) msg = mensajeTomar;
        else if (TazaCafe.EnMano != null && TazaCafe.EnMano.Origen == this) msg = mensajeDejar;
        else if (TazaCafe.EnMano != null) msg = mensajeOcupado;
        else msg = mensajePedir;

        if (panel != null)
        {
            bool ver = cerca && actual == this;
            if (panel.activeSelf != ver) panel.SetActive(ver);
            if (ver && texto != null) texto.text = Entrada.Adaptar(msg);
        }

        if (!cerca || !Entrada.Interactuar) return;

        if (tazaMia && taza.Estado == TazaCafe.Est.Mostrador)
        {
            var cam = jugador.GetComponentInChildren<Camera>();
            if (cam != null) taza.TomarEnMano(cam.transform);
        }
        else if (TazaCafe.EnMano != null && TazaCafe.EnMano.Origen == this)
        {
            taza.DejarEn(puntoTaza.position, transform.rotation);
        }
        else if (TazaCafe.EnMano == null)
        {
            Pedir();
        }
    }

    void Pedir()
    {
        if (prefabTaza == null || puntoTaza == null) return;
        if (taza != null) Destroy(taza.gameObject);      // reemplaza una taza vacia dejada antes
        var go = Instantiate(prefabTaza, puntoTaza.position, transform.rotation);
        go.name = "TazaCafe";
        taza = go.GetComponent<TazaCafe>();
        taza.IniciarEnMostrador(this);
    }
}
