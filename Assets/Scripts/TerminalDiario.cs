using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Terminal de la cabina: pantalla parpadeante; E abre el diario (Canvas), E cambia de entrada, Esc cierra.
public class TerminalDiario : MonoBehaviour, IInteractuable
{
    public Renderer pantalla;
    public Transform cursor;
    public GameObject panel;
    public Text titulo, cuerpo, pie;
    public float distancia = 2.6f;
    public float emisionMax = 0.6f;

    static readonly string[] entradas =
    {
        "Registro 1. Aterrizaje forzoso.\nEl núcleo de reparación se destruyó en el impacto.\nSin él, la nave no podrá volver a despegar.",
        "Registro 2. Los cristales de la zona contienen energía,\npero los Acechadores salen a cazar de noche.\nLo más prudente es recogerlos de día.",
        "Registro 3. Los sensores detectan un Guardián\nque despierta al reunir diez cristales.\nHay una segunda señal, enterrada y mucho mayor: una serpiente de cristal.\nSi sobrevivo a ambas, quizá recupere el núcleo.\n— Cap. Ibarra",
        "Registro 4. Los cristales no son rocas: son una red viva\nque almacena energía del planeta. El Guardián\nlos custodia desde hace siglos. No es un monstruo, es un centinela.",
        "Registro 5. La serpiente apareció cuando la red empezó a\ndebilitarse. Se alimenta de los cristales sueltos.\nSi el Guardián cae, nada la detendrá… salvo nosotros.",
        "Registro 6. Hay un portal sellado al otro lado del valle.\nNo sé quién lo cerró, pero no está pensado para abrirse.\nMejor dejar ese mundo en paz y volver a casa."
    };

    int idx, frameAbierto = -1;
    string[] lista = entradas;

    // ---- taller de mejoras (se pagan con los cristales extra de la tormenta)
    static readonly int[] costes = { 5, 4, 4 };
    static readonly string[] nombresMej = { "Núcleos de plasma: +25% de daño con todas las armas", "Cargadores ampliados: +25% de cargas y +50% de reserva", "Recarga rápida: recargas un 35% más rápido" };
    static bool Tiene(int k) { return k == 0 ? EstadoJuego.mejDanio : (k == 1 ? EstadoJuego.mejMunicion : EstadoJuego.mejRecarga); }
    static int Extras() { var c = ContadorCristales.Instancia; return c != null ? c.extra : EstadoJuego.cristalesExtra; }
    static bool HayMejoraPosible() { for (int k = 0; k < 3; k++) if (!Tiene(k) && Extras() >= costes[k]) return true; return false; }

    void Comprar(int k)
    {
        var inv = InventarioArmas.Instancia;
        if (Tiene(k)) { if (inv != null) inv.Mensaje("Ya tienes esa mejora", 2f); return; }
        var cc = ContadorCristales.Instancia;
        if (cc == null || !cc.GastarExtra(costes[k])) { if (inv != null) inv.Mensaje("Te faltan cristales extra (" + Extras() + "/" + costes[k] + ")", 2.5f); return; }
        if (k == 0) EstadoJuego.mejDanio = true; else if (k == 1) { EstadoJuego.mejMunicion = true; Arma.MejorarMunicionTodas(); } else EstadoJuego.mejRecarga = true;
        AudioMundo.Cristal();
        if (inv != null) inv.Mensaje("Mejora instalada", 2.5f);
    }

    void MostrarTaller()
    {
        if (titulo != null) titulo.text = "TALLER DE MEJORAS   Cristales extra: " + Extras();
        if (cuerpo != null)
        {
            string s = "";
            for (int k = 0; k < 3; k++)
            {
                string est = Tiene(k) ? "INSTALADA" : (Extras() >= costes[k] ? costes[k] + " cristales" : "faltan " + (costes[k] - Extras()));
                s += "[" + (k + 1) + "] " + nombresMej[k] + "  (" + est + ")\n";
            }
            cuerpo.text = s + "\nLos cristales extra salen de la tormenta de los obeliscos.";
        }
        if (pie != null) pie.text = Entrada.Adaptar("[1] [2] [3] Comprar      [E] Siguiente      [Esc] Cerrar");
    }

    // las entradas 7-9 aparecen con el progreso de la historia
    static string[] Armar()
    {
        var l = new System.Collections.Generic.List<string>(entradas);
        if (EstadoJuego.guardianDerrotado)
        {
            l.Add(@"Registro 7. Al caer, el Guardián soltó una llave de cristal.\nNo es un arma: es el sello de un altar al este del valle,\ndonde la red guarda su memoria. Sin la llave, el altar no responde.");
            l.Add(@"Registro 8. Los tres obeliscos son los anclajes de la red.\nEncendidos los tres, el altar acepta la llave y su luz llama\na todo lo que se alimenta de cristal. La serpiente se tragó\nlos restos del núcleo al estrellarnos: si sale, el núcleo sale con ella.");
        }
        if (EstadoJuego.ofrendaHecha) l.Add(@"Registro 9. El altar está encendido y algo enorme sube del lago.\nSi no vuelvo a escribir, el núcleo está dentro de ella.\nNo hay otra forma de volver a casa.");
        return l.ToArray();
    }
    bool abierto;
    public static bool TallerAbierto;   // el movil muestra los botones de compra mientras esta la pagina de mejoras
    Transform jug;
    JugadorControl jc;
    Material m;
    Color baseN;
    CicloDiaNoche ciclo;

    void Start()
    {
        if (pantalla != null)
        {
            m = pantalla.material;
            Color c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.cyan;
            float mx = Mathf.Max(c.r, Mathf.Max(c.g, c.b)); baseN = mx > 0 ? new Color(c.r / mx, c.g / mx, c.b / mx) : c;
        }
        if (panel != null) panel.SetActive(false);
        ciclo = FindObjectOfType<CicloDiaNoche>();
    }

    void OnDisable() { if (abierto) Cerrar(); }

    float Noche()
    {
        if (ciclo == null) ciclo = FindObjectOfType<CicloDiaNoche>();
        if (ciclo != null && ciclo.factorNoche != null && ciclo.factorNoche.length > 0)
            return Mathf.Clamp01(ciclo.factorNoche.Evaluate(Mathf.Repeat(0.25f + EstadoMundo.Hora, 1f)));
        return 0f;
    }

    void Update()
    {
        // parpadeo de pantalla
        if (m != null)
        {
            float v = 0.6f + 0.4f * Mathf.PerlinNoise(Time.time * 18f, 3f);
            if (Mathf.PerlinNoise(Time.time * 2.3f, 9f) > 0.8f) v *= 0.15f;
            m.SetColor("_EmissionColor", baseN * Mathf.Min(emisionMax, emisionMax * v * Mathf.Lerp(0.75f, 1f, Noche())));
        }
        if (cursor != null) cursor.gameObject.SetActive(Mathf.Repeat(Time.time, 0.9f) < 0.5f);

        TallerAbierto = abierto && lista != null && idx == lista.Length;
        if (abierto)
        {
            if (Entrada.Pausar || (Entrada.UsaMando && Entrada.Recargar)) { Cerrar(); return; }   // Esc / Start / B
            if (idx == lista.Length) { for (int k = 0; k < 3; k++) if (Entrada.ArmaPulsada(k)) { Comprar(k); MostrarTaller(); } }
            if (Entrada.Interactuar && Time.frameCount != frameAbierto) { idx = (idx + 1) % (lista.Length + 1); Mostrar(); }
            return;
        }

        if (jug == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p == null) return;
            jug = p.transform; jc = p.GetComponent<JugadorControl>();
        }
        Vector3 d = jug.position - transform.position;
        if (Mathf.Abs(d.y) > 3f) return;
        d.y = 0;
        if (d.magnitude <= distancia) AvisoUI.Pedir(this, "Pulsa E para usar el terminal (diario y mejoras de armas)", d.magnitude);
    }

    public void Interactuar()
    {
        if (abierto) return;
        abierto = true; idx = 0; frameAbierto = Time.frameCount; lista = Armar(); if (HayMejoraPosible()) idx = lista.Length;
        if (jc != null) jc.enabled = false;          // libera el cursor
        Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        if (panel != null) panel.SetActive(true);
        Mostrar();
    }

    void Mostrar()
    {
        if (idx == lista.Length) { MostrarTaller(); return; }
        if (titulo != null) titulo.text = "DIARIO DE LA TRIPULACIÓN   " + (idx + 1) + "/" + lista.Length;
        if (cuerpo != null) cuerpo.text = lista[idx];
        if (pie != null) pie.text = Entrada.Adaptar("[E] Siguiente entrada      [Esc] Cerrar");
    }

    void Cerrar()
    {
        abierto = false; TallerAbierto = false;
        if (panel != null) panel.SetActive(false);
        if (jc != null) jc.enabled = true;
        Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
    }
}
