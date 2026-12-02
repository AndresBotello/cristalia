using UnityEngine;

// Núcleo de reparación de la nave: lo suelta la Serpiente de Cristal al morir. Se recoge con E.
// Sin él, la nave no puede repararse (EstadoNivel.Completo exige EstadoJuego.nucleoRecogido).
public class NucleoReparacion : MonoBehaviour, IInteractuable
{
    public float distancia = 3.4f;
    Transform jugador;
    Transform nucleo, anillo;
    Vector3 destino;
    float caida = 1f, t;
    bool recogido;

    public static NucleoReparacion Crear(Vector3 suelo)
    {
        var g = new GameObject("NucleoReparacion");
        var n = g.AddComponent<NucleoReparacion>();
        n.Construir(suelo);
        return n;
    }

    void Construir(Vector3 suelo)
    {
        destino = suelo + Vector3.up * 1.3f;
        transform.position = destino + Vector3.up * 7f;       // cae desde lo alto
        caida = 0f;

        var esfera = GameObject.CreatePrimitive(PrimitiveType.Sphere); var mEsfera = esfera.GetComponent<MeshFilter>().sharedMesh; Destroy(esfera);
        var cubo = GameObject.CreatePrimitive(PrimitiveType.Cube); var mCubo = cubo.GetComponent<MeshFilter>().sharedMesh; Destroy(cubo);
        var matNucleo = EfectosRuntime.MatLit(new Color(0.75f, 1f, 1f), 0.95f, 0.1f, new Color(0.3f, 0.95f, 1f), 3.2f);
        var matAnillo = EfectosRuntime.MatLit(new Color(0.15f, 0.2f, 0.25f), 0.8f, 0.8f, new Color(0.2f, 0.8f, 1f), 1.2f);

        var c = new GameObject("Centro"); c.transform.SetParent(transform, false); nucleo = c.transform;
        c.AddComponent<MeshFilter>().sharedMesh = mEsfera; c.AddComponent<MeshRenderer>().sharedMaterial = matNucleo;
        c.transform.localScale = Vector3.one * 0.75f;

        var a = new GameObject("Anillo"); a.transform.SetParent(transform, false); anillo = a.transform;
        for (int i = 0; i < 6; i++)
        {
            float ang = i / 6f * Mathf.PI * 2f;
            var p = new GameObject("Placa" + i); p.transform.SetParent(a.transform, false);
            p.transform.localPosition = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * 0.8f;
            p.transform.localRotation = Quaternion.Euler(0f, -ang * Mathf.Rad2Deg, 0f);
            p.transform.localScale = new Vector3(0.12f, 0.5f, 0.38f);
            p.AddComponent<MeshFilter>().sharedMesh = mCubo; p.AddComponent<MeshRenderer>().sharedMaterial = matAnillo;
        }

        var lg = new GameObject("Luz"); lg.transform.SetParent(transform, false);
        var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(0.4f, 0.95f, 1f); l.range = 14f; l.intensity = 3f; l.shadows = LightShadows.None;
        EfectosRuntime.Continuo(transform, Vector3.zero, new Color(0.4f, 0.95f, 1f, 0.9f), new Color(1f, 1f, 1f, 0.6f), 22f, 0.5f, 1.2f, 1.6f, true, 0.3f);
    }

    void Update()
    {
        if (recogido) return;
        t += Time.deltaTime;
        if (caida < 1f)
        {
            caida = Mathf.Min(1f, caida + Time.deltaTime / 1.3f);
            transform.position = Vector3.Lerp(destino + Vector3.up * 7f, destino, caida * caida);
            if (caida >= 1f) EfectosRuntime.Rafaga(destino - Vector3.up * 1.1f, new Color(0.5f, 0.45f, 0.4f, 0.7f), new Color(0.4f, 0.9f, 1f, 0.7f), 40, 1.6f, 6f, 1.0f, false);
        }
        else transform.position = destino + Vector3.up * (0.18f * Mathf.Sin(t * 2f));
        anillo.Rotate(Vector3.up, 70f * Time.deltaTime, Space.Self);
        anillo.Rotate(Vector3.right, 25f * Time.deltaTime, Space.Self);
        nucleo.localScale = Vector3.one * (0.75f + 0.06f * Mathf.Sin(t * 5f));

        if (caida < 1f) return;
        if (jugador == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p == null) return;
            jugador = p.transform;
        }
        Vector3 d = jugador.position - transform.position; d.y = 0f;
        if (d.magnitude <= distancia) AvisoUI.Pedir(this, "Pulsa E para recoger el núcleo de reparación", d.magnitude);
    }

    public void Interactuar()
    {
        if (recogido) return;
        recogido = true;
        AudioMundo.Cristal();
        EstadoJuego.nucleoRecogido = true;
        var inv = InventarioArmas.Instancia;
        if (inv != null) inv.Mensaje("Has recuperado el núcleo de reparación. Vuelve a la nave y pulsa E junto a la cabina para repararla.", 6f);
        EfectosRuntime.Rafaga(transform.position, new Color(0.4f, 0.95f, 1f, 0.9f), new Color(1f, 1f, 1f, 0.9f), 80, 1.4f, 10f, 1.2f, true);
        Destroy(gameObject);
    }
}
