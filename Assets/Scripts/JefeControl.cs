using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class JefeControl : MonoBehaviour
{
    public Guardian guardian;
    public Vida vidaGuardian;
    public GameObject panelBarra;
    public RectTransform relleno;
    public TMP_Text textoVida, textoAnuncio, textoVictoria, textoFase, textoCritico;
    public GameObject plantillaCristal, plantillaCaja, plantillaBotiquin;
    public float distanciaAparicion = 40f;
    public float distanciaPrueba = 25f;
    public int cristalesRecompensa = 5, cajasRecompensa = 3, botiquinesRecompensa = 2;

    bool aparecido, derrotado, esperandoEquipo;
    public const int ArmasMinimas = 2;   // el Guardián no aparece hasta tener al menos 2 armas

    public static bool EquipoListo()
    {
        int n = 0;
        for (int i = 0; i < EstadoJuego.armas.Length; i++) if (EstadoJuego.armas[i]) n++;
        return n >= ArmasMinimas;
    }
    Transform jugador;
    Coroutine corCritico, corFase;

    void Awake()
    {
        Acechador.detenerReaparicion = false;
        aparecido = false; derrotado = false;
        if (guardian != null) guardian.jefe = this;
        if (panelBarra != null) panelBarra.SetActive(false);
        if (textoAnuncio != null) textoAnuncio.gameObject.SetActive(false);
        if (textoVictoria != null) textoVictoria.gameObject.SetActive(false);
        if (textoFase != null) textoFase.gameObject.SetActive(false);
        if (textoCritico != null) textoCritico.gameObject.SetActive(false);
        // Guardián ya derrotado en una visita anterior: no reaparece
        if (EstadoJuego.guardianDerrotado)
        {
            derrotado = true; aparecido = true;
            Acechador.detenerReaparicion = true;
            if (guardian != null) guardian.gameObject.SetActive(false);
        }
    }

    void OnEnable()
    {
        ContadorCristales.AlcanzoDiez += Aparecer;
        Guardian.AlMorirGuardian += AlDerrotar;
        Guardian.AlCambiarFase += AlCambiarFase;
        PuntoDebil.AlGolpear += AlPuntoDebil;
    }

    void OnDisable()
    {
        ContadorCristales.AlcanzoDiez -= Aparecer;
        Guardian.AlMorirGuardian -= AlDerrotar;
        Guardian.AlCambiarFase -= AlCambiarFase;
        PuntoDebil.AlGolpear -= AlPuntoDebil;
    }

    float Suelo(float x, float z)
    {
        var t = Terrain.activeTerrain;
        return t.SampleHeight(new Vector3(x, 0, z)) + t.transform.position.y;
    }

    bool PosicionValida(Vector3 p)
    {
        if (Mathf.Abs(p.x) > 92f || Mathf.Abs(p.z) > 92f) return false;
        float g = Suelo(p.x, p.z);
        if (g < 2.8f) return false;
        var t = Terrain.activeTerrain; var td = t.terrainData; var tp = t.transform.position;
        if (td.GetSteepness((p.x - tp.x) / td.size.x, (p.z - tp.z) / td.size.z) > 25f) return false;
        foreach (var c in Physics.OverlapBox(new Vector3(p.x, g + 2.2f, p.z), new Vector3(3f, 2f, 4f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
        {
            if (c is TerrainCollider) continue;
            if (jugador != null && c.transform.IsChildOf(jugador)) continue;
            if (guardian != null && c.transform.IsChildOf(guardian.transform)) continue;
            return false;
        }
        return true;
    }

    void BuscarJugador()
    {
        var j = GameObject.FindGameObjectWithTag("Player");
        if (j != null) jugador = j.transform;
    }

    void Colocar(Vector3 pos, Vector3 mirarA)
    {
        pos.y = Suelo(pos.x, pos.z);
        guardian.transform.position = pos;
        Vector3 hacia = mirarA - pos; hacia.y = 0;
        if (hacia.sqrMagnitude > 0.01f) guardian.transform.rotation = Quaternion.LookRotation(hacia.normalized, Vector3.up);
    }

    void Aparecer()
    {
        if (aparecido || guardian == null) return;
        if (!EquipoListo()) { esperandoEquipo = true; return; }   // con 10 cristales pero sin equipo: espera a tener las armas
        esperandoEquipo = false;
        aparecido = true;
        BuscarJugador();
        Vector3 origen = jugador != null ? jugador.position : Vector3.zero;
        Colocar(PuntoLejano(origen), origen);
        Activar();
        StartCoroutine(Mostrar(textoAnuncio, 3.5f));
    }

    Vector3 PuntoLejano(Vector3 origen)
    {
        Vector3 pos = origen; bool ok = false;
        for (int i = 0; i < 300 && !ok; i++)
        {
            float a = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float d = i < 200 ? distanciaAparicion : distanciaAparicion + Random.Range(-4f, 4f);
            Vector3 p = origen + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * d;
            if (PosicionValida(p)) { pos = p; ok = true; }
        }
        if (!ok)
        {
            float a = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            pos = origen + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * distanciaAparicion;
            pos.x = Mathf.Clamp(pos.x, -92f, 92f); pos.z = Mathf.Clamp(pos.z, -92f, 92f);
        }
        return pos;
    }

    void Activar()
    {
        guardian.gameObject.SetActive(true);
        if (!guardian.Activo) guardian.Iniciar();
        if (panelBarra != null) panelBarra.SetActive(true);
    }

    // El Guardian lo llama tras reiniciarse (el Jugador murio): lo reubica lejos del Jugador.
    public void Reubicar(Guardian g)
    {
        BuscarJugador();
        Vector3 origen = jugador != null ? jugador.position : Vector3.zero;
        Colocar(PuntoLejano(origen), origen);
    }

    IEnumerator Mostrar(TMP_Text txt, float dur)
    {
        if (txt == null) yield break;
        txt.gameObject.SetActive(true);
        var c = txt.color; c.a = 1f; txt.color = c;
        float t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            float rest = dur - t;
            c.a = Mathf.Clamp01(rest / 0.8f);
            txt.color = c;
            yield return null;
        }
        txt.gameObject.SetActive(false);
    }

    void AlCambiarFase(int fase)
    {
        if (textoFase == null) return;
        textoFase.text = fase == 2 ? "FASE 2: ¡LAVA Y FUEGO!" : "FASE 3: ¡FURIA!";
        if (corFase != null) StopCoroutine(corFase);
        corFase = StartCoroutine(Mostrar(textoFase, 2.8f));
    }

    void AlPuntoDebil(Vector3 p)
    {
        if (textoCritico == null) return;
        if (corCritico != null) StopCoroutine(corCritico);
        corCritico = StartCoroutine(Mostrar(textoCritico, 0.7f));
    }

    void Update()
    {
        if (esperandoEquipo && !aparecido && EquipoListo()) Aparecer();
        if (!aparecido || vidaGuardian == null) return;
        if (vidaGuardian.Muerto)
        {
            if (panelBarra != null && panelBarra.activeSelf) panelBarra.SetActive(false);
            return;
        }
        float r = Mathf.Clamp01(vidaGuardian.vida / vidaGuardian.vidaMax);
        if (relleno != null) relleno.anchorMax = new Vector2(r, 1f);
        if (textoVida != null) textoVida.text = "GUARDIÁN  " + Mathf.CeilToInt(vidaGuardian.vida) + "/" + Mathf.CeilToInt(vidaGuardian.vidaMax);
    }

    void AlDerrotar(Vector3 pos)
    {
        if (derrotado) return;
        derrotado = true;
        EstadoJuego.guardianDerrotado = true;
        Acechador.detenerReaparicion = true;
        if (panelBarra != null) panelBarra.SetActive(false);
        Soltar(pos);
        StartCoroutine(Mostrar(textoVictoria, 5f));
    }

    void Soltar(Vector3 pos)
    {
        for (int i = 0; i < cristalesRecompensa && plantillaCristal != null; i++)
        {
            float a = (i * 360f / Mathf.Max(1, cristalesRecompensa) + 20f) * Mathf.Deg2Rad;
            Colocar(Instanciar(plantillaCristal), pos + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 5f, false);
        }
        for (int i = 0; i < cajasRecompensa && plantillaCaja != null; i++)
        {
            float a = (i * 360f / Mathf.Max(1, cajasRecompensa) + 100f) * Mathf.Deg2Rad;
            Colocar(Instanciar(plantillaCaja), pos + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 7.5f, true);
        }
        for (int i = 0; i < botiquinesRecompensa && plantillaBotiquin != null; i++)
        {
            float a = (i * 360f / Mathf.Max(1, botiquinesRecompensa) + 45f) * Mathf.Deg2Rad;
            Colocar(Instanciar(plantillaBotiquin), pos + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * 10f, true);
        }
    }

    GameObject Instanciar(GameObject plantilla)
    {
        var g = Instantiate(plantilla);
        g.SetActive(true);
        return g;
    }

    void Colocar(GameObject g, Vector3 destino, bool caja)
    {
        float suelo = Suelo(destino.x, destino.z);
        var rs = g.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) { g.transform.position = new Vector3(destino.x, suelo, destino.z); return; }
        Bounds b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        g.transform.position += new Vector3(destino.x - b.center.x, suelo - b.min.y + (caja ? 0.02f : 0f), destino.z - b.center.z);
    }
}
