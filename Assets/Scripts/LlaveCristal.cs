using UnityEngine;

// Llave de cristal: la suelta el Guardián al morir. Se recoge con E y se coloca en el altar (AltarOfrenda).
public class LlaveCristal : MonoBehaviour, IInteractuable
{
    public float distancia = 3.4f;
    Transform jugador, giro;
    Vector3 destino;
    float caida = 1f, t;
    bool recogida;

    public static LlaveCristal Crear(Vector3 suelo, bool cae)
    {
        var g = new GameObject("LlaveCristal");
        var k = g.AddComponent<LlaveCristal>();
        k.Construir(suelo, cae);
        return k;
    }

    // modelo de la llave (lo reutiliza el altar durante la ofrenda)
    public static Transform CrearModelo(Transform padre)
    {
        var cubo = GameObject.CreatePrimitive(PrimitiveType.Cube); var mCubo = cubo.GetComponent<MeshFilter>().sharedMesh; Destroy(cubo);
        var cristal = EfectosRuntime.MatLit(new Color(0.88f, 0.72f, 1f), 0.95f, 0.1f, new Color(0.75f, 0.45f, 1f), 3f);
        var metal = EfectosRuntime.MatLit(new Color(0.16f, 0.13f, 0.26f), 0.8f, 0.8f, new Color(0.45f, 0.3f, 1f), 0.8f);
        var raiz = new GameObject("Modelo").transform; raiz.SetParent(padre, false);
        Pieza(raiz, mCubo, cristal, new Vector3(0f, 0.62f, 0f), new Vector3(0.46f, 0.46f, 0.12f), new Vector3(0f, 0f, 45f));   // arco en rombo
        Pieza(raiz, mCubo, metal, new Vector3(0f, 0.62f, 0f), new Vector3(0.14f, 0.14f, 0.16f), new Vector3(0f, 0f, 45f));
        Pieza(raiz, mCubo, cristal, new Vector3(0f, 0f, 0f), new Vector3(0.11f, 1.0f, 0.11f), Vector3.zero);                   // vástago
        Pieza(raiz, mCubo, cristal, new Vector3(0.12f, -0.34f, 0f), new Vector3(0.22f, 0.09f, 0.09f), Vector3.zero);           // dientes
        Pieza(raiz, mCubo, cristal, new Vector3(0.10f, -0.5f, 0f), new Vector3(0.18f, 0.09f, 0.09f), Vector3.zero);
        return raiz;
    }

    static void Pieza(Transform p, Mesh m, Material mat, Vector3 pos, Vector3 esc, Vector3 rot)
    {
        var g = new GameObject("Pieza"); g.transform.SetParent(p, false);
        g.transform.localPosition = pos; g.transform.localScale = esc; g.transform.localRotation = Quaternion.Euler(rot);
        g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterial = mat;
    }

    void Construir(Vector3 suelo, bool cae)
    {
        destino = suelo + Vector3.up * 1.2f;
        transform.position = cae ? destino + Vector3.up * 8f : destino;
        caida = cae ? 0f : 1f;
        var m = CrearModelo(transform); giro = m;
        m.localScale = Vector3.one * 1.5f;
        var lg = new GameObject("Luz"); lg.transform.SetParent(transform, false);
        var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(0.75f, 0.5f, 1f); l.range = 13f; l.intensity = 3f; l.shadows = LightShadows.None;
        EfectosRuntime.Continuo(transform, Vector3.zero, new Color(0.75f, 0.5f, 1f, 0.9f), new Color(1f, 1f, 1f, 0.6f), 20f, 0.45f, 1.2f, 1.6f, true, 0.3f);
    }

    void Update()
    {
        if (recogida) return;
        t += Time.deltaTime;
        if (caida < 1f)
        {
            caida = Mathf.Min(1f, caida + Time.deltaTime / 1.4f);
            transform.position = Vector3.Lerp(destino + Vector3.up * 8f, destino, caida * caida);
            if (caida >= 1f) EfectosRuntime.Rafaga(destino - Vector3.up * 1.1f, new Color(0.5f, 0.45f, 0.4f, 0.7f), new Color(0.75f, 0.5f, 1f, 0.7f), 40, 1.6f, 6f, 1.0f, false);
        }
        else transform.position = destino + Vector3.up * (0.2f * Mathf.Sin(t * 2f));
        giro.Rotate(Vector3.up, 90f * Time.deltaTime, Space.World);

        if (caida < 1f) return;
        if (jugador == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p == null) return;
            jugador = p.transform;
        }
        Vector3 d = jugador.position - transform.position; d.y = 0f;
        if (d.magnitude <= distancia) AvisoUI.Pedir(this, "Pulsa E para recoger la llave de cristal", d.magnitude);
    }

    public void Interactuar()
    {
        if (recogida) return;
        recogida = true;
        AudioMundo.Cristal();
        EstadoJuego.llaveRecogida = true;
        var inv = InventarioArmas.Instancia;
        if (inv != null)
        {
            if (ObeliscoMundo.activados >= ObeliscoMundo.Total) inv.Mensaje("Has recogido la llave de cristal. Llévala al altar.", 5f);
            else inv.Mensaje("Has recogido la llave de cristal. Activa los obeliscos (" + ObeliscoMundo.activados + "/" + ObeliscoMundo.Total + ") y llévala al altar.", 6f);
        }
        EfectosRuntime.Rafaga(transform.position, new Color(0.75f, 0.5f, 1f, 0.9f), new Color(1f, 1f, 1f, 0.9f), 70, 1.4f, 9f, 1.1f, true);
        Destroy(gameObject);
    }
}
