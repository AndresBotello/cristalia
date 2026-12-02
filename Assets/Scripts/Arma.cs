using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public enum TipoArma { Fuego, Cuerpo }

public class Arma : MonoBehaviour
{
    public string nombre = "Pistola";
    public TipoArma tipo = TipoArma.Fuego;
    public bool automatica;
    public float dispersion;

    [Header("Artillería")]
    public float radioExplosion;              // > 0: el proyectil explota y daña en área
    public float multiplicadorJefes = 1f;     // daño extra contra el Guardián y la Serpiente
    public float temblor;                     // sacudida de cámara al disparar

    [Header("Disparo / golpe")]
    public Transform camara;
    public Transform boca;
    public float alcance = 40f;
    public float cadencia = 0.3f;
    public float danio = 25f;

    [Header("Municion")]
    public int maxCargas = 12;
    public int cargas = 12;
    public int reserva = 48;
    public int reservaMax = 120;
    public float tiempoRecarga = 1.5f;
    public float retardoAutoRecarga = 0.4f;

    [Header("Efectos")]
    public Light destello;
    public LineRenderer rayo;
    public float duracionEfecto = 0.05f;
    public float retroceso = 0.06f;
    public float retrocesoAngulo = 5f;
    public float intensidadDestello = 1.5f;

    [Header("Sonido")]
    public float volumenEfectos = 1f;
    AudioSource fuente;
    int perfil;   // 0 pistola, 1 rifle, 2 cuerpo a cuerpo

    [Header("Cuerpo a cuerpo")]
    public float duracionGolpe = 0.3f;
    public float radioGolpe = 0.45f;
    public Vector3 vientoEuler, vientoPos, golpeEuler, golpePos;

    [HideInInspector] public bool equipada;
    public bool Recargando { get; private set; }
    // Aviso (sin efecto en la logica): el arma acaba de disparar o dar un tajo. Lo usa ArmaEnMano para animar al avatar.
    public event System.Action AlAtacar;

    float siguiente, finEfecto, kick, reloadT, golpeT, vacioT;
    bool munMejorada;

    // mejoras compradas en el terminal (EstadoJuego.mej*)
    public float DanioEf { get { return danio * (EstadoJuego.mejDanio ? 1.25f : 1f); } }
    float TRecarga { get { return tiempoRecarga * (EstadoJuego.mejRecarga ? 0.65f : 1f); } }

    public void MejorarMunicion(bool premio)
    {
        if (munMejorada || tipo != TipoArma.Fuego) return;
        munMejorada = true;
        bool lleno = cargas >= maxCargas;
        maxCargas = Mathf.CeilToInt(maxCargas * 1.25f); reservaMax = Mathf.CeilToInt(reservaMax * 1.5f);
        if (lleno) cargas = maxCargas;
        if (premio) reserva = Mathf.Min(reservaMax, reserva + reservaMax / 4);
    }

    public static void MejorarMunicionTodas() { foreach (var a in FindObjectsByType<Arma>(FindObjectsInactive.Include, FindObjectsSortMode.None)) a.MejorarMunicion(true); }
    bool golpeando, baseGuardada;
    Vector3 posBase;
    Quaternion rotBase;

    void Awake()
    {
        fuente = GetComponent<AudioSource>(); if (fuente == null) fuente = gameObject.AddComponent<AudioSource>();
        fuente.playOnAwake = false; fuente.loop = false; fuente.spatialBlend = 0f;
        perfil = tipo == TipoArma.Cuerpo ? 2 : (name.Contains("Canon") ? 3 : ((automatica || name.Contains("Rifle")) ? 1 : 0));
        if (EstadoJuego.mejMunicion) MejorarMunicion(false);
    }

    void Sonar(AudioClip c, float vol)
    {
        if (fuente == null || c == null) return;
        fuente.pitch = Random.Range(0.95f, 1.05f);
        fuente.PlayOneShot(c, vol * volumenEfectos);
    }

    public void GuardarBase()
    {
        posBase = transform.localPosition;
        rotBase = transform.localRotation;
        baseGuardada = true;
    }

    public void AgregarReserva(int n)
    {
        reserva = Mathf.Min(reservaMax, reserva + n);
    }

    void OnEnable()
    {
        ApagarEfectos();
    }

    void OnDisable()
    {
        Recargando = false;
        golpeando = false;
        kick = 0f;
        ApagarEfectos();
        if (baseGuardada) { transform.localPosition = posBase; transform.localRotation = rotBase; }
    }

    void ApagarEfectos()
    {
        finEfecto = 0f;
        if (destello != null) { destello.intensity = 0f; destello.enabled = false; }
        if (rayo != null) rayo.enabled = false;
    }

    void Update()
    {
        if (Pausa.EnPausa) return;
        if (!equipada || !baseGuardada) return;
        if (camara == null && Camera.main != null) camara = Camera.main.transform;
        float dt = Time.deltaTime;

        if (camara != null && (Cursor.lockState == CursorLockMode.Locked || EntradaTactil.Activa))
        {
            bool quiere = (tipo == TipoArma.Cuerpo || automatica) ? Entrada.AtacarMantenido : Entrada.AtacarPulsado;
            if (quiere && Time.time >= siguiente && !Recargando)
            {
                if (tipo == TipoArma.Fuego) { if (cargas > 0) Disparar(); else { siguiente = Time.time + 0.25f; Sonar(SonidosArmas.ClicVacio, 0.5f); } }
                else Tajo();
            }
            if (tipo == TipoArma.Fuego && Entrada.Recargar) IniciarRecarga();
        }

        if (tipo == TipoArma.Fuego && !Recargando && cargas <= 0 && reserva > 0)
        {
            vacioT += dt;
            if (vacioT >= retardoAutoRecarga) { vacioT = 0f; IniciarRecarga(); }
        }
        else vacioT = 0f;

        Animar(dt);

        if (finEfecto > 0f && Time.time >= finEfecto) ApagarEfectos();
    }

    static float Suave(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

    void Animar(float dt)
    {
        kick = Mathf.MoveTowards(kick, 0f, dt * 8f);
        Vector3 p = posBase;
        Quaternion r = rotBase;
        p += new Vector3(0, 0, -retroceso * kick);
        r *= Quaternion.Euler(-retrocesoAngulo * kick, 0, 0);

        if (Recargando)
        {
            float s = Mathf.Clamp01(Mathf.Sin(Mathf.PI * Mathf.Clamp01(reloadT / TRecarga)) * 1.8f);
            p += new Vector3(0.04f * s, -0.3f * s, 0f);
            r *= Quaternion.Euler(40f * s, 0f, -20f * s);
        }

        if (golpeando)
        {
            golpeT += dt / duracionGolpe;
            float t = golpeT;
            const float fw = 0.25f, fs = 0.6f;
            Quaternion qw = Quaternion.Euler(vientoEuler), qs = Quaternion.Euler(golpeEuler);
            Vector3 po; Quaternion ro;
            if (t < fw) { float k = Suave(t / fw); po = Vector3.Lerp(Vector3.zero, vientoPos, k); ro = Quaternion.Slerp(Quaternion.identity, qw, k); }
            else if (t < fs) { float k = Suave((t - fw) / (fs - fw)); po = Vector3.Lerp(vientoPos, golpePos, k); ro = Quaternion.Slerp(qw, qs, k); }
            else { float k = Suave((t - fs) / (1f - fs)); po = Vector3.Lerp(golpePos, Vector3.zero, k); ro = Quaternion.Slerp(qs, Quaternion.identity, k); }
            p += po; r *= ro;
            if (t >= 1f) golpeando = false;
        }

        transform.localPosition = p;
        transform.localRotation = r;
    }

    void Flash(float dur)
    {
        if (destello != null) { destello.enabled = true; destello.intensity = Mathf.Min(intensidadDestello, 1.5f); destello.range = Mathf.Min(destello.range, 5f); }
        finEfecto = Time.time + dur;
    }

    void Disparar()
    {
        siguiente = Time.time + cadencia;
        cargas--;
        Entrada.Vibrar(0.15f, 0.3f, 0.07f);
        if (AlAtacar != null) AlAtacar();
        kick = 1f;
        if (perfil == 3) Sonar(SonidosArmas.DisparoCanon, 1f);
        else Sonar(perfil == 1 ? SonidosArmas.DisparoRifle : SonidosArmas.DisparoPistola, perfil == 1 ? 0.7f : 0.8f);
        if (temblor > 0f) TemblorCamara.Temblar(0.25f, temblor);

        Vector3 origen = camara.position;
        Vector3 dir = camara.forward;
        if (dispersion > 0f)
        {
            Vector2 c = UnityEngine.Random.insideUnitCircle * Mathf.Tan(dispersion * Mathf.Deg2Rad);
            dir = (dir + camara.right * c.x + camara.up * c.y).normalized;
        }
        Vector3 fin = origen + dir * alcance;
        RaycastHit h;
        if (RaycastJugador(origen, dir, out h))
        {
            fin = h.point;
            var v = h.collider.GetComponentInParent<Vida>();
            if (v != null) v.RecibirDanio(DanioEf * PuntoDebil.Multiplicador(h.collider, h.point) * (EsJefe(v) ? multiplicadorJefes : 1f));
            if (radioExplosion > 0f) Explotar(h.point, v);
            else Sonar(v != null ? SonidosArmas.GolpeSordo : SonidosArmas.Tic, 0.4f);
        }

        Vector3 inicio = boca != null ? boca.position : origen;
        var cj = camara != null ? camara.GetComponentInParent<CamaraJugador>() : null;
        if (cj != null && !cj.ArmaEnCamara) { var am = cj.GetComponent<ArmaEnMano>(); if (am != null && am.socket != null) inicio = am.socket.position; }
        if (rayo != null)
        {
            rayo.positionCount = 2;
            rayo.SetPosition(0, inicio);
            rayo.SetPosition(1, fin);
            rayo.enabled = true;
        }
        Flash(duracionEfecto);
    }

    static bool EsJefe(Vida v) { return v != null && (v.GetComponentInParent<Guardian>() != null || v.GetComponentInParent<JefeSerpiente>() != null); }

    // explosión del cañón: daño en área (hasta 60 % en el borde) a todo lo que tenga Vida, salvo el jugador
    void Explotar(Vector3 punto, Vida directo)
    {
        Sonar(SonidosArmas.Explosion, 0.9f);
        EfectosRuntime.Rafaga(punto, new Color(1f, 0.75f, 0.3f, 1f), new Color(0.4f, 0.9f, 1f, 0.8f), 70, 1.6f, radioExplosion * 4f, 0.8f, true, 0f, 0.4f);
        EfectosRuntime.Rafaga(punto, new Color(0.45f, 0.4f, 0.38f, 0.8f), new Color(0.25f, 0.25f, 0.28f, 0.5f), 40, 2.4f, radioExplosion * 2f, 1.6f, false, -0.2f, radioExplosion * 0.5f);
        var luz = new GameObject("ExplosionLuz"); luz.transform.position = punto + Vector3.up * 0.5f;
        var l = luz.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.7f, 0.35f); l.intensity = 3f; l.range = radioExplosion * 3f; Destroy(luz, 0.15f);
        var cc = camara != null ? camara.GetComponentInParent<CharacterController>() : null;
        var vistos = new System.Collections.Generic.HashSet<Vida>(); if (directo != null) vistos.Add(directo);
        foreach (var c in Physics.OverlapSphere(punto, radioExplosion, ~0, QueryTriggerInteraction.Ignore))
        {
            if (cc != null && c.transform.IsChildOf(cc.transform)) continue;
            var v = c.GetComponentInParent<Vida>();
            if (v == null || v.Muerto || v.esJugador || !vistos.Add(v)) continue;
            float k = 1f - 0.4f * Mathf.Clamp01(Vector3.Distance(punto, c.ClosestPoint(punto)) / radioExplosion);
            v.RecibirDanio(DanioEf * 0.6f * k * (EsJefe(v) ? multiplicadorJefes : 1f));
        }
    }

    // primer collider normal (no trigger) en el camino; solo se ignora al Jugador y al propio arma
    bool RaycastJugador(Vector3 origen, Vector3 dir, out RaycastHit mejor)
    {
        mejor = default;
        var cc = camara != null ? camara.GetComponentInParent<CharacterController>() : null;
        Transform yo = cc != null ? cc.transform : null;
        var hs = Physics.RaycastAll(origen, dir, alcance, ~0, QueryTriggerInteraction.Ignore);
        float d = float.MaxValue; bool hay = false;
        foreach (var x in hs)
        {
            if (yo != null && x.collider.transform.IsChildOf(yo)) continue;
            if (x.collider.transform.IsChildOf(transform)) continue;
            if (x.distance < d) { d = x.distance; mejor = x; hay = true; }
        }
        return hay;
    }

    void Tajo()
    {
        siguiente = Time.time + cadencia;
        golpeando = true;
        Entrada.Vibrar(0.25f, 0.1f, 0.08f);
        if (AlAtacar != null) AlAtacar();
        golpeT = 0f;
        Sonar(SonidosArmas.Swish, 0.5f);
        StartCoroutine(AplicarGolpe());
    }

    IEnumerator AplicarGolpe()
    {
        yield return new WaitForSeconds(duracionGolpe * 0.425f);
        if (camara == null) yield break;
        var cc = camara.GetComponentInParent<CharacterController>();
        Transform yo = cc != null ? cc.transform : null;
        var hits = Physics.SphereCastAll(camara.position, radioGolpe, camara.forward, alcance, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        Vida objetivo = null; float multi = 1f;
        foreach (var h in hits)
        {
            if (yo != null && h.collider.transform.IsChildOf(yo)) continue;
            if (h.collider.transform.IsChildOf(transform)) continue;
            var v = h.collider.GetComponentInParent<Vida>();
            if (v != null && !v.Muerto) { objetivo = v; multi = PuntoDebil.Multiplicador(h.collider, h.point); break; }
        }
        if (objetivo != null) { objetivo.RecibirDanio(DanioEf * multi); Sonar(SonidosArmas.GolpeSordo, 0.4f); }
        else
        {
            foreach (var hh in hits)
            {
                if ((yo != null && hh.collider.transform.IsChildOf(yo)) || hh.collider.transform.IsChildOf(transform)) continue;
                Sonar(SonidosArmas.Tic, 0.4f); break;
            }
        }
        Flash(0.12f);
    }

    void IniciarRecarga()
    {
        if (Recargando || tipo != TipoArma.Fuego || cargas >= maxCargas || reserva <= 0) return;
        StartCoroutine(Recargar());
    }

    IEnumerator Recargar()
    {
        Recargando = true;
        reloadT = 0f;
        var clipRec = perfil == 3 ? SonidosArmas.RecargaPesada : SonidosArmas.Recarga;
        bool sono = false; float lead = Mathf.Min(clipRec.length, TRecarga);
        while (reloadT < TRecarga)
        {
            reloadT += Time.deltaTime;
            if (!sono && reloadT >= TRecarga - lead) { sono = true; Sonar(clipRec, 0.5f); }
            yield return null;
        }
        int n = Mathf.Min(maxCargas - cargas, reserva);
        cargas += n;
        reserva -= n;
        Recargando = false;
    }
}
