using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Estado de la misión del nivel: cristales (10), armas (4), Guardián, Serpiente de Cristal y núcleo de reparación.
public class EstadoNivel : MonoBehaviour
{
    public static EstadoNivel Instancia;
    public static event System.Action NivelCompleto;

    public int cristalesTotal = 10;
    public int armasTotal = 4;
    public Text textoMision;
    public Transform nave;
    public float distanciaAviso = 10f;
    public float esperaAviso = 15f;

    public int Cristales { get; private set; }
    public int Armas { get; private set; }
    public bool GuardianDerrotado { get; private set; }
    public bool SerpienteDerrotada { get { return EstadoJuego.serpienteDerrotada; } }
    public bool NucleoRecogido { get { return EstadoJuego.nucleoRecogido; } }

    bool disparado, cerca;
    float sigAviso;
    Transform jugador;
    int ultC = -1, ultA = -1, ultOb = -1; bool ultG, ultS, ultN, ultO, primera = true;

    void Awake()
    {
        Instancia = this;
        Cristales = 0; Armas = 0; GuardianDerrotado = EstadoJuego.guardianDerrotado; disparado = false;
        if (textoMision != null)
        {
            // el panel crece hacia abajo para que quepan las seis líneas de objetivos
            var rt = textoMision.transform.parent as RectTransform;
            if (rt != null && rt.sizeDelta.y < 240f) rt.sizeDelta = new Vector2(Mathf.Max(rt.sizeDelta.x, 450f), 240f);
            textoMision.verticalOverflow = VerticalWrapMode.Overflow;
        }
    }

    void OnEnable() { Guardian.AlMorirGuardian += AlMorirGuardian; }
    void OnDisable() { Guardian.AlMorirGuardian -= AlMorirGuardian; }
    void OnDestroy() { if (Instancia == this) Instancia = null; }

    void AlMorirGuardian(Vector3 p) { GuardianDerrotado = true; EstadoJuego.guardianDerrotado = true; }

    public bool Completo()
    {
        return Cristales >= cristalesTotal && GuardianDerrotado && Armas >= armasTotal && SerpienteDerrotada && NucleoRecogido;
    }

    void Update()
    {
        // cristales: contador existente (tope 10)
        var cc = ContadorCristales.Instancia;
        Cristales = cc != null ? Mathf.Min(cc.recogidos, cristalesTotal) : 0;
        // armas: las que ya se han recogido (pistola, rifle, cuchillo, machete)
        var inv = InventarioArmas.Instancia;
        int n = 0;
        if (inv != null) for (int i = 0; i < inv.tiene.Length && i < armasTotal; i++) if (inv.tiene[i]) n++;
        Armas = n;

        if (primera || Cristales != ultC || Armas != ultA || GuardianDerrotado != ultG || SerpienteDerrotada != ultS || NucleoRecogido != ultN || EstadoJuego.ofrendaHecha != ultO || ObeliscoMundo.activados != ultOb)
        {
            primera = false; ultO = EstadoJuego.ofrendaHecha; ultOb = ObeliscoMundo.activados; ultC = Cristales; ultA = Armas; ultG = GuardianDerrotado; ultS = SerpienteDerrotada; ultN = NucleoRecogido;
            Refrescar();
        }

        if (!disparado && Completo())
        {
            disparado = true;
            var inv2 = InventarioArmas.Instancia;
            if (inv2 != null) inv2.Mensaje("¡Todo listo! Vuelve a la nave y pulsa E para repararla y despegar.", 5f);
            if (NivelCompleto != null) NivelCompleto();
        }
        AvisoNave();
    }

    static string Linea(string txt, bool ok)
    {
        return ok ? "<color=#7CFC7C>√ " + txt + "</color>" : "<color=#E6E6E6>- " + txt + "</color>";
    }

    // Lista de objetivos que se ve en pantalla (también la usa el cartel de misión).
    public static string TextoObjetivos(int cristales, int cristalesTotal, int armas, int armasTotal, bool guardian, bool serpiente, bool nucleo, bool completo)
    {
        return TextoObjetivos(cristales, cristalesTotal, armas, armasTotal, guardian, EstadoJuego.ofrendaHecha || serpiente, ObeliscoMundo.activados, serpiente, nucleo, completo);
    }

    public static string TextoObjetivos(int cristales, int cristalesTotal, int armas, int armasTotal, bool guardian, bool ofrenda, int obeliscos, bool serpiente, bool nucleo, bool completo)
    {
        return
            Linea("Recoger cristales: " + cristales + "/" + cristalesTotal, cristales >= cristalesTotal) + "\n" +
            Linea("Conseguir las armas: " + armas + "/" + armasTotal, armas >= armasTotal) + "\n" +
            Linea("Derrotar al Guardián", guardian) + "\n" +
            Linea("Ofrenda en el altar (obeliscos " + obeliscos + "/" + ObeliscoMundo.Total + ")", ofrenda) + "\n" +
            Linea("Derrotar a la Serpiente de Cristal", serpiente) + "\n" +
            Linea("Recuperar el núcleo de reparación", nucleo) + "\n" +
            Linea("Reparar la nave y despegar", false && completo);
    }

    void Refrescar()
    {
        if (textoMision == null) return;
        textoMision.text = TextoObjetivos(Cristales, cristalesTotal, Armas, armasTotal, GuardianDerrotado, EstadoJuego.ofrendaHecha, ObeliscoMundo.activados, SerpienteDerrotada, NucleoRecogido, Completo());
    }

    // "Aún te falta: recoger 6 cristales, derrotar al Guardián y conseguir 2 armas."
    public string TextoFalta()
    {
        var partes = new List<string>();
        int fc = cristalesTotal - Cristales, fa = armasTotal - Armas;
        if (fc > 0) partes.Add("recoger " + fc + (fc == 1 ? " cristal" : " cristales"));
        if (fa > 0) partes.Add("conseguir " + fa + (fa == 1 ? " arma" : " armas"));
        if (!GuardianDerrotado) partes.Add("derrotar al Guardián");
        if (GuardianDerrotado && !EstadoJuego.ofrendaHecha) partes.Add("activar los obeliscos y poner la llave en el altar");
        if (!SerpienteDerrotada) partes.Add("derrotar a la Serpiente de Cristal");
        else if (!NucleoRecogido) partes.Add("recoger el núcleo de reparación");
        if (partes.Count == 0) return "";
        string s = partes[0];
        for (int i = 1; i < partes.Count; i++) s += (i == partes.Count - 1 ? " y " : ", ") + partes[i];
        return "Aún te falta: " + s + ".";
    }

    void AvisoNave()
    {
        if (nave == null) return;
        if (jugador == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p == null) return;
            jugador = p.transform;
        }
        Vector3 d = jugador.position - nave.position; d.y = 0;
        bool ahora = d.magnitude < distanciaAviso;
        if (ahora && !cerca && Time.time >= sigAviso && !Completo())
        {
            var inv = InventarioArmas.Instancia;
            if (inv != null) inv.Mensaje(TextoFalta(), 4f);
            sigAviso = Time.time + esperaAviso;
        }
        cerca = ahora;
    }
}
