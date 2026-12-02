using System;
using System.Collections;
using UnityEngine;

// Altar de la ofrenda: con el Guardián derrotado, la llave de cristal en la mano y los 3 obeliscos activos, se coloca
// la llave y despierta la Serpiente de Cristal (GestorSerpiente escucha AlOfrendar).
public class AltarOfrenda : MonoBehaviour, IInteractuable
{
    public static event Action AlOfrendar;
    public float distancia = 4.8f;

    static readonly Color Violeta = new Color(0.7f, 0.4f, 1f);
    Transform jugador, anillo, zocalo;
    readonly Material[] runas = new Material[3];
    Material matAnillo, matZocalo;
    Light luz; ParticleSystem polvo;
    float energia; bool haciendo;

    public bool Listo { get { return EstadoJuego.guardianDerrotado && EstadoJuego.llaveRecogida && ObeliscoMundo.activados >= ObeliscoMundo.Total && !EstadoJuego.ofrendaHecha; } }

    public static AltarOfrenda Crear(Vector3 suelo)
    {
        var g = new GameObject("AltarOfrenda"); g.transform.position = suelo;
        var a = g.AddComponent<AltarOfrenda>(); a.Construir();
        return a;
    }

    Transform Pieza(PrimitiveType tipo, string nombre, Transform padre, Vector3 pos, Vector3 esc, Material mat, bool colision)
    {
        var g = GameObject.CreatePrimitive(tipo); g.name = nombre; g.transform.SetParent(padre, false);
        g.transform.localPosition = pos; g.transform.localScale = esc;
        g.GetComponent<Renderer>().sharedMaterial = mat;
        if (!colision) Destroy(g.GetComponent<Collider>());
        return g.transform;
    }

    void Construir()
    {
        var piedra = EfectosRuntime.MatLit(new Color(0.27f, 0.29f, 0.34f), 0.25f, 0.05f, Color.black, 0f);
        var piedra2 = EfectosRuntime.MatLit(new Color(0.18f, 0.2f, 0.25f), 0.35f, 0.1f, Color.black, 0f);
        matZocalo = EfectosRuntime.MatLit(new Color(0.1f, 0.06f, 0.18f), 0.8f, 0.6f, Violeta, 0.1f);
        matAnillo = EfectosRuntime.MatLit(new Color(0.8f, 0.7f, 1f), 0.9f, 0.2f, Violeta, 0.1f);

        Pieza(PrimitiveType.Cylinder, "Base", transform, new Vector3(0f, 0.03f, 0f), new Vector3(7.2f, 0.25f, 7.2f), piedra2, true);
        Pieza(PrimitiveType.Cylinder, "Escalon", transform, new Vector3(0f, 0.375f, 0f), new Vector3(4.8f, 0.125f, 4.8f), piedra, false);
        Pieza(PrimitiveType.Cylinder, "Pedestal", transform, new Vector3(0f, 1.1f, 0f), new Vector3(1.3f, 0.6f, 1.3f), piedra, true);
        zocalo = Pieza(PrimitiveType.Cube, "Zocalo", transform, new Vector3(0f, 1.72f, 0f), new Vector3(0.55f, 0.1f, 0.55f), matZocalo, false);

        for (int i = 0; i < 3; i++)
        {
            float ang = (90f + i * 120f) * Mathf.Deg2Rad;
            Vector3 p = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * 2.8f;
            var pil = Pieza(PrimitiveType.Cube, "Pilar" + i, transform, p + Vector3.up * 1.2f, new Vector3(0.6f, 2.8f, 0.6f), piedra, true);
            pil.rotation = Quaternion.LookRotation(-new Vector3(p.x, 0f, p.z).normalized, Vector3.up);
            runas[i] = EfectosRuntime.MatLit(new Color(0.1f, 0.08f, 0.16f), 0.6f, 0.2f, Violeta, 0.1f);
            Pieza(PrimitiveType.Cube, "Runa", pil, new Vector3(0f, 0.12f, 0.52f), new Vector3(0.45f, 0.5f, 0.06f), runas[i], false);
            Pieza(PrimitiveType.Cube, "RunaAlta", pil, new Vector3(0f, 0.36f, 0.52f), new Vector3(0.14f, 0.22f, 0.06f), runas[i], false);
            Pieza(PrimitiveType.Cube, "Punta", pil, new Vector3(0f, 0.6f, 0f), new Vector3(0.5f, 0.5f, 0.5f), runas[i], false).localRotation = Quaternion.Euler(45f, 0f, 45f);
        }

        var an = new GameObject("Anillo"); an.transform.SetParent(transform, false); an.transform.localPosition = new Vector3(0f, 2.5f, 0f); anillo = an.transform;
        for (int i = 0; i < 8; i++)
        {
            float ang = i / 8f * Mathf.PI * 2f;
            var c = Pieza(PrimitiveType.Cube, "Placa" + i, anillo, new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * 1.15f, new Vector3(0.12f, 0.42f, 0.2f), matAnillo, false);
            c.localRotation = Quaternion.Euler(0f, -ang * Mathf.Rad2Deg, 20f);
        }
        var lg = new GameObject("Luz"); lg.transform.SetParent(transform, false); lg.transform.localPosition = new Vector3(0f, 2.3f, 0f);
        luz = lg.AddComponent<Light>(); luz.type = LightType.Point; luz.color = Violeta; luz.range = 16f; luz.intensity = 0f; luz.shadows = LightShadows.None;
        if (EstadoJuego.ofrendaHecha) EncajarLlave();
    }

    void EncajarLlave()
    {
        var k = LlaveCristal.CrearModelo(transform); k.name = "LlaveEncajada";
        k.localPosition = new Vector3(0f, 2.35f, 0f); k.localScale = Vector3.one * 1.1f;
    }

    static void Emision(Material m, Color c, float k)
    {
        float mx = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
        m.SetColor("_EmissionColor", c / mx * k);
    }

    void Update()
    {
        bool hecha = EstadoJuego.ofrendaHecha;
        float objetivo = hecha ? 1f : (Listo ? 0.85f : 0.12f + 0.1f * ObeliscoMundo.activados);
        energia = Mathf.MoveTowards(energia, objetivo, Time.deltaTime * 0.8f);
        for (int i = 0; i < 3; i++)
        {
            bool on = hecha || i < ObeliscoMundo.activados;
            Emision(runas[i], Violeta, on ? 1.4f + 0.4f * Mathf.Sin(Time.time * 2f + i) : 0.12f);
        }
        Emision(matAnillo, Violeta, 0.15f + 2.5f * energia);
        Emision(matZocalo, Violeta, 0.1f + 1.2f * energia);
        luz.intensity = 4f * energia;
        float giro = haciendo ? 420f : (30f + 160f * energia);
        anillo.Rotate(Vector3.up, giro * Time.deltaTime, Space.Self);
        anillo.localPosition = new Vector3(0f, 2.5f + 0.08f * Mathf.Sin(Time.time * 1.6f), 0f);

        if ((Listo || hecha) && polvo == null)
            polvo = EfectosRuntime.Continuo(transform, new Vector3(0f, 1.8f, 0f), new Color(0.75f, 0.5f, 1f, 0.9f), new Color(1f, 1f, 1f, 0.6f), 16f, 0.35f, 1.6f, 1.2f, true, 0.35f);

        if (hecha || haciendo) return;
        if (jugador == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p == null) return;
            jugador = p.transform;
        }
        Vector3 d = jugador.position - transform.position; d.y = 0f;
        if (d.magnitude <= distancia) AvisoUI.Pedir(this, Listo ? "Pulsa E para colocar la llave de cristal" : "Pulsa E para examinar el altar", d.magnitude);
    }

    public void Interactuar()
    {
        if (haciendo || EstadoJuego.ofrendaHecha) return;
        var inv = InventarioArmas.Instancia;
        if (Listo) { StartCoroutine(Ofrenda()); return; }
        if (inv == null) return;
        if (!EstadoJuego.guardianDerrotado) inv.Mensaje("Un antiguo altar de cristal. Permanece dormido... algo guarda su llave.", 4.5f);
        else if (!EstadoJuego.llaveRecogida) inv.Mensaje("El altar espera la llave de cristal que dejó el Guardián.", 4.5f);
        else inv.Mensaje("Las runas están apagadas. Activa los obeliscos (" + ObeliscoMundo.activados + "/" + ObeliscoMundo.Total + ").", 4.5f);
    }

    IEnumerator Ofrenda()
    {
        haciendo = true;
        EstadoJuego.ofrendaHecha = true;
        Vector3 meta = transform.position + Vector3.up * 2.35f;
        Vector3 ini = (jugador != null ? jugador.position : transform.position) + Vector3.up * 1.3f;
        var k = LlaveCristal.CrearModelo(null); k.localScale = Vector3.one * 1.1f; k.position = ini;
        AudioMundo.Cristal();
        for (float t = 0f; t < 1.4f; t += Time.deltaTime)
        {
            float s = t / 1.4f; s = s * s * (3f - 2f * s);
            k.position = Vector3.Lerp(ini, meta, s) + Vector3.up * (0.8f * Mathf.Sin(s * Mathf.PI));
            k.Rotate(Vector3.up, 360f * Time.deltaTime, Space.World);
            yield return null;
        }
        k.SetParent(transform, true); k.localPosition = new Vector3(0f, 2.35f, 0f); k.name = "LlaveEncajada";
        EfectosRuntime.Rafaga(meta, new Color(0.75f, 0.5f, 1f, 1f), new Color(1f, 1f, 1f, 0.9f), 120, 2.2f, 14f, 1.4f, true);
        TemblorCamara.Temblar(2.6f, 0.1f);
        energia = 1f;

        var haz = GameObject.CreatePrimitive(PrimitiveType.Cylinder); haz.name = "HazAltar"; Destroy(haz.GetComponent<Collider>());
        haz.GetComponent<Renderer>().sharedMaterial = EfectosRuntime.MatLit(new Color(0.9f, 0.8f, 1f), 0.5f, 0f, new Color(0.7f, 0.4f, 1f), 5f);
        Vector3 b = transform.position + Vector3.up * 1.7f;
        for (float t = 0f; t < 1.4f; t += Time.deltaTime)
        {
            float h = Mathf.Lerp(0.1f, 45f, t / 1.4f);
            haz.transform.localScale = new Vector3(0.7f, h, 0.7f); haz.transform.position = b + Vector3.up * h;
            yield return null;
        }
        var inv = InventarioArmas.Instancia;
        if (inv != null) inv.Mensaje("El altar acepta la llave... algo emerge de las profundidades.", 5f);
        if (AlOfrendar != null) AlOfrendar();
        yield return new WaitForSeconds(2.2f);
        for (float t = 0f; t < 2.5f; t += Time.deltaTime)
        {
            float w = Mathf.Lerp(0.7f, 0f, t / 2.5f);
            haz.transform.localScale = new Vector3(w, 45f, w); haz.transform.position = b + Vector3.up * 45f;
            yield return null;
        }
        Destroy(haz);
        haciendo = false;
    }
}
