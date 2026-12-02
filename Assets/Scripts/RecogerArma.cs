using System.Collections;
using UnityEngine;

public class RecogerArma : MonoBehaviour, IInteractuable
{
    public Arma arma;
    public float distancia = 3f;
    public string aviso = "Pulsa E para recoger la pistola";
    public Vector3 posicionMano = new Vector3(0.28f, -0.24f, 0.5f);
    public Vector3 rotacionMano = new Vector3(2f, -6f, 3f);

    [Header("Caja (opcional)")]
    public Transform tapa;
    public string avisoAbrir = "Pulsa E para abrir la caja";
    public Vector3 tapaEulerAbierta = new Vector3(-110f, 0f, 0f);

    Transform jugador;
    bool recogida, abierta, abriendo;

    void Update()
    {
        if (recogida || abriendo) return;
        if (jugador == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p == null) return;
            jugador = p.transform;
        }
        float d = Vector3.Distance(jugador.position + Vector3.up * 1f, transform.position);
        if (d < distancia)
            AvisoUI.Pedir(this, (tapa != null && !abierta) ? avisoAbrir : aviso, d);
    }

    public void Interactuar()
    {
        if (recogida || abriendo) return;
        if (tapa != null && !abierta) { StartCoroutine(Abrir()); return; }
        Recoger();
    }

    IEnumerator Abrir()
    {
        abriendo = true;
        Quaternion a = tapa.localRotation, b = Quaternion.Euler(tapaEulerAbierta);
        float t = 0f;
        while (t < 0.7f)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / 0.7f);
            tapa.localRotation = Quaternion.Slerp(a, b, k * k * (3f - 2f * k));
            yield return null;
        }
        abierta = true;
        abriendo = false;
    }

    // Al volver a la escena: el arma ya obtenida pasa directamente al inventario.
    public void Restaurar()
    {
        if (recogida) return;
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p == null) return;
        jugador = p.transform;
        if (tapa != null) { abierta = true; tapa.localRotation = Quaternion.Euler(tapaEulerAbierta); }
        Recoger();
    }

    void Recoger()
    {
        AudioMundo.Recoger();
        recogida = true;
        var cam = jugador.GetComponentInChildren<Camera>();
        Transform padre = cam != null ? cam.transform : jugador;
        transform.SetParent(padre, false);
        transform.localPosition = posicionMano;
        transform.localRotation = Quaternion.Euler(rotacionMano);
        foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
        foreach (var r in GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        if (arma == null) arma = GetComponent<Arma>();
        if (arma != null)
        {
            arma.camara = padre;
            arma.GuardarBase();
            if (InventarioArmas.Instancia != null) InventarioArmas.Instancia.Desbloquear(arma);
        }
        enabled = false;
    }
}
