using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Camara del Jugador: primera y tercera persona (tecla V), orbital con el raton, con colision y transicion suave.
// Jerarquia esperada: Jugador > CamaraPivot > Main Camera. Aqui se mueve CamaraPivot; la Main Camera queda en local 0
// para que TemblorCamara (que mueve su localPosition) siga funcionando.
// Rendimiento: un solo SphereCastNonAlloc por fotograma, sin Find*/GetComponent en LateUpdate y sin asignaciones por fotograma.
[DefaultExecutionOrder(50)]
public class CamaraJugador : MonoBehaviour
{
    // La eleccion se recuerda al cambiar de escena (estatica; el Jugador no persiste entre escenas)
    public static bool TerceraPersona = true;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar() { TerceraPersona = true; }

    [Header("Referencias")]
    public Transform pivote;
    public Camera camara;
    public JugadorControl control;

    [Header("Primera persona")]
    public float alturaOjos = 1.29f;        // altura de los ojos del Funko
    public float adelanto = 0.2f;           // hacia delante (menos que el radio del CharacterController: no atraviesa paredes)
    public float nearPrimera = 0.05f;
    public float limiteArriba1P = 85f;
    public float limiteAbajo1P = 85f;

    [Header("Tercera persona")]
    public float distancia = 3.5f;
    public float alturaPivote = 1.5f;       // altura de hombros/cuello del orbitado
    public float desplazamientoHombro = 0.4f;
    public float radioColision = 0.25f;
    public float margenColision = 0.1f;
    public LayerMask capasColision = ~0;    // capas que bloquean la camara (triggers siempre ignorados)
    public float limiteArriba3P = 30f;
    public float limiteAbajo3P = 55f;
    public float nearTercera = 0.1f;

    [Header("Suavizado")]
    public float tiempoTransicion = 0.25f;
    public float velocidadDistancia = 10f;  // 1/s: cuanto tarda en alejarse tras salir de un obstaculo
    public float suavizadoAltura = 0.06f;   // s: absorbe escalones sin sacudir la camara
    public float maxDeltaRaton = 120f;      // px por fotograma (evita saltos bruscos)

    [Header("Piezas que se ocultan en primera persona")]
    public string[] piezasCabeza = { "Cabeza", "Ojo.L", "Ojo.R", "Ceja.L", "Ceja.R", "Nariz", "Cabello", "Gorra", "Pestanas.L", "Pestanas.R", "Arete" };
    public string[] piezasExtra = { };      // p. ej. "Capucha" si bloquea la vista

    public float Yaw { get; private set; }
    public float Pitch { get; private set; }
    public bool EnTercera { get { return TerceraPersona && !forzado1P; } }

    [Header("Apuntado (mantener clic derecho / LT con un arma de fuego, sin cambiar a primera persona)")]
    // (no serializados: los valores de aquí mandan, así no dependen de lo guardado en escenas / prefab)
    [System.NonSerialized] public float distanciaApuntando = 3.0f;
    [System.NonSerialized] public float hombroApuntando = 1.1f;
    [System.NonSerialized] public float fovApuntando = -10f;   // grados respecto al FOV normal
    [System.NonSerialized] public float tiempoApuntar = 0.12f;
    public bool Apuntando { get; private set; }
    public static bool ArmaFuegoEquipada { get; private set; }
    float apuntado, apuntadoVel, fovBase;

    [Header("Disparo")]
    public float esperaVolverTercera = 0.8f;   // s sin disparar para volver a tercera persona
    bool forzado1P; float ultimoDisparo = -99f;
    // true mientras se ve el arma colgada de la camara (primera persona); lo contrario: se ve la del socket de la mano
    public bool ArmaEnCamara { get { return mezcla < 0.5f; } }

    Renderer[] cabeza;
    bool cabezaOculta, cabezaAplicada;
    float mezcla, mezclaVel;
    float distActual, alturaSuave, alturaVel;
    bool iniciado;

    // Armas hijas de la camara (arma en mano): se vuelven a buscar solo cuando cambia el numero de hijos de la camara
    readonly List<Arma> armas = new List<Arma>(4);
    readonly List<MeshRenderer> rendersArmas = new List<MeshRenderer>(16);
    readonly List<Arma> tmpArmas = new List<Arma>(4);
    int hijosCamaraVistos = -1;
    bool armasVisibles = true, armasAplicadas;
    Transform tCamara;

    static readonly RaycastHit[] buffer = new RaycastHit[12];

    void Awake()
    {
        if (control == null) control = GetComponent<JugadorControl>();
        if (camara == null) camara = GetComponentInChildren<Camera>(true);
        if (pivote == null && camara != null) pivote = camara.transform.parent;
        tCamara = camara != null ? camara.transform : null;
        var nombres = new HashSet<string>(piezasCabeza);
        foreach (var n in piezasExtra) nombres.Add(n);
        var lista = new List<Renderer>();
        foreach (var r in GetComponentsInChildren<Renderer>(true)) if (nombres.Contains(r.name)) lista.Add(r);
        cabeza = lista.ToArray();
    }

    void Start()
    {
        if (!iniciado) { Yaw = transform.eulerAngles.y; iniciado = true; }
        Pitch = TerceraPersona ? 12f : 0f;
        mezcla = TerceraPersona ? 1f : 0f;
        distActual = distancia;
        if (camara != null) fovBase = camara.fieldOfView;
        alturaSuave = transform.position.y;
        Colocar(0f);
        AplicarVisibilidad(true);
    }

    public void FijarYaw(float yaw) { Yaw = Mathf.Repeat(yaw, 360f); iniciado = true; }
    public void AlternarVista() { TerceraPersona = !TerceraPersona; }

    void LateUpdate()
    {
        if (pivote == null || camara == null) return;
        float dtReal = Time.unscaledDeltaTime;
        float dt = Time.deltaTime;
        bool menu = Pausa.EnPausa || Pausa.InterfazAbierta || Time.timeScale <= 0f;

        if (!menu)
        {
            if (Entrada.CambiarVista) AlternarVista();

            bool activo = control == null || control.enabled;
            if (activo && (Cursor.lockState == CursorLockMode.Locked || EntradaTactil.Activa))
            {
                float sens = control != null ? control.sensibilidad : 0.1f;
                float sensMando = control != null ? control.sensibilidadMando : 160f;
                Vector2 d;
                Vector2 mi = Entrada.Mirar;
                if (Entrada.MirarEsMando)
                {
                    // stick derecho = velocidad angular (grados/s x deltaTime), con curva suave: mas lento al inicio del recorrido
                    float mag = Mathf.Clamp01(mi.magnitude);
                    float curva = control != null ? control.curvaMando : 1.7f;
                    d = mag > 0.0001f ? (mi / mag) * Mathf.Pow(mag, curva) * sensMando * dt : Vector2.zero;
                    if (control != null && control.invertirYMando) d.y = -d.y;
                }
                else d = Vector2.ClampMagnitude(mi, maxDeltaRaton) * sens;   // raton: delta directo, sin deltaTime
                Yaw = Mathf.Repeat(Yaw + d.x, 360f);
                Pitch -= d.y;
            }
        }

        // Al disparar (con un arma equipada) pasa a primera persona y vuelve a tercera al dejar de disparar.
        // Si el jugador ya eligió primera persona (V), no cambia nada.
        bool fuego = HayArmaFuego();
        ArmaFuegoEquipada = fuego;
        bool controlando = (control == null || control.enabled) && (Cursor.lockState == CursorLockMode.Locked || EntradaTactil.Activa);
        // Apuntar (clic derecho / LT) con un arma de fuego: se queda en tercera persona, camara al hombro con zoom
        Apuntando = !menu && TerceraPersona && fuego && controlando && Entrada.ApuntarMantenido;
        if (!menu && TerceraPersona && !Apuntando && Entrada.AtacarMantenido && Cursor.lockState == CursorLockMode.Locked && (control == null || control.enabled) && HayArmaEquipada()) ultimoDisparo = Time.time;
        if (Apuntando) ultimoDisparo = -99f;
        forzado1P = TerceraPersona && !Apuntando && Time.time - ultimoDisparo < esperaVolverTercera;
        apuntado = Mathf.SmoothDamp(apuntado, Apuntando ? 1f : 0f, ref apuntadoVel, tiempoApuntar, Mathf.Infinity, dtReal);
        if (camara != null && fovBase > 0f) camara.fieldOfView = Mathf.Lerp(fovBase, fovBase + fovApuntando, apuntado);

        mezcla = Mathf.SmoothDamp(mezcla, EnTercera ? 1f : 0f, ref mezclaVel, tiempoTransicion, Mathf.Infinity, dtReal);
        float lim = control != null ? control.limiteVertical : 85f;
        float arriba = Mathf.Lerp(Mathf.Min(limiteArriba1P, lim), limiteArriba3P, mezcla);
        float abajo = Mathf.Lerp(Mathf.Min(limiteAbajo1P, lim), limiteAbajo3P, mezcla);
        Pitch = Mathf.Clamp(Pitch, -arriba, abajo);

        Colocar(dt);
        AplicarVisibilidad(false);
    }

    void Colocar(float dt)
    {
        Quaternion rot = Quaternion.Euler(Pitch, Yaw, 0f);
        Quaternion giro = Quaternion.Euler(0f, Yaw, 0f);
        Vector3 raiz = transform.position;

        // Primera persona: a la altura de los ojos, un poco adelantada
        Vector3 ojos = raiz + Vector3.up * alturaOjos + giro * Vector3.forward * adelanto;

        // Tercera persona: un unico SphereCast desde los hombros hasta la posicion deseada de la camara
        // (incluye el desplazamiento lateral del hombro y la distancia orbital)
        alturaSuave = dt > 0f ? Mathf.SmoothDamp(alturaSuave, raiz.y, ref alturaVel, suavizadoAltura, Mathf.Infinity, dt) : raiz.y;
        if (Mathf.Abs(alturaSuave - raiz.y) > 1.5f) alturaSuave = raiz.y;   // teletransporte / caida grande
        Vector3 baseP = new Vector3(raiz.x, alturaSuave + alturaPivote, raiz.z);
        Vector3 deseada = baseP + giro * Vector3.right * Mathf.Lerp(desplazamientoHombro, hombroApuntando, apuntado) + rot * Vector3.back * Mathf.Lerp(distancia, distanciaApuntando, apuntado);
        Vector3 haciaCamara = deseada - baseP;
        float largo = haciaCamara.magnitude;
        float objetivo = largo;
        if (largo > 0.001f)
        {
            Vector3 dir = haciaCamara / largo;
            float dd;
            if (Obstaculo(baseP, dir, largo + margenColision, radioColision, out dd)) objetivo = Mathf.Clamp(dd - margenColision, 0.15f, largo);
            if (objetivo < distActual || dt <= 0f) distActual = objetivo;                                  // se acerca al instante: nunca atraviesa
            else distActual = Mathf.Lerp(distActual, objetivo, 1f - Mathf.Exp(-velocidadDistancia * dt));  // se aleja suave
            if (distActual > largo) distActual = largo;
            Vector3 pos3 = baseP + dir * distActual;
            pivote.SetPositionAndRotation(Vector3.Lerp(ojos, pos3, mezcla), rot);
        }
        else pivote.SetPositionAndRotation(ojos, rot);
        camara.nearClipPlane = mezcla > 0.5f ? nearTercera : nearPrimera;
    }

    // Primer obstaculo solido (no trigger, no el propio jugador) en la linea
    bool Obstaculo(Vector3 origen, Vector3 dir, float largo, float radio, out float distanciaHit)
    {
        distanciaHit = largo;
        int n = Physics.SphereCastNonAlloc(origen, radio, dir, buffer, largo, capasColision, QueryTriggerInteraction.Ignore);
        bool hay = false; float mejor = float.MaxValue;
        for (int i = 0; i < n; i++)
        {
            var c = buffer[i].collider;
            if (c == null || c.transform.IsChildOf(transform)) continue;
            if (buffer[i].distance <= 0f) continue;   // ya solapado al empezar: se ignora
            if (buffer[i].distance < mejor) { mejor = buffer[i].distance; hay = true; }
        }
        if (hay) distanciaHit = mejor;
        return hay;
    }

    // Cabeza oculta solo para la camara (siguen proyectando sombra) y arma de vista solo en primera persona
    void AplicarVisibilidad(bool forzar)
    {
        bool ocultar = mezcla < 0.2f;
        if (forzar || !cabezaAplicada || ocultar != cabezaOculta)
        {
            cabezaOculta = ocultar; cabezaAplicada = true;
            var modo = ocultar ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.On;
            foreach (var r in cabeza) if (r != null) r.shadowCastingMode = modo;
        }

        // El arma en mano se cuelga de la camara (RecogerArma): se re-escanea solo si cambia el numero de hijos de la camara
        if (tCamara != null && tCamara.childCount != hijosCamaraVistos)
        {
            hijosCamaraVistos = tCamara.childCount;
            RescanearArmas();
        }
        bool ver = mezcla < 0.5f;
        if (!armasAplicadas || ver != armasVisibles || rendersArmas.Count > 0 && rendersArmas[0] != null && rendersArmas[0].enabled != ver)
        {
            armasVisibles = ver; armasAplicadas = true;
            for (int i = 0; i < rendersArmas.Count; i++) if (rendersArmas[i] != null) rendersArmas[i].enabled = ver;
        }
    }

    // mirilla central mientras se apunta
    void OnGUI()
    {
        if (apuntado < 0.05f || Pausa.EnPausa || Event.current.type != EventType.Repaint) return;
        float cx = Screen.width * 0.5f, cy = Screen.height * 0.5f, k = Mathf.Max(1f, Screen.height / 1080f);
        float g = 7f * k, l = 11f * k, t = 2.5f * k;
        var viejo = GUI.color;
        var tex = Texture2D.whiteTexture;
        GUI.color = new Color(0f, 0f, 0f, 0.55f * apuntado);
        float s2 = t + 2f * k;
        GUI.DrawTexture(new Rect(cx - s2 * 0.5f, cy - s2 * 0.5f, s2, s2), tex);
        GUI.color = new Color(1f, 1f, 1f, 0.95f * apuntado);
        GUI.DrawTexture(new Rect(cx - t * 0.5f, cy - t * 0.5f, t, t), tex);
        GUI.DrawTexture(new Rect(cx - g - l, cy - t * 0.5f, l, t), tex);
        GUI.DrawTexture(new Rect(cx + g, cy - t * 0.5f, l, t), tex);
        GUI.DrawTexture(new Rect(cx - t * 0.5f, cy - g - l, t, l), tex);
        GUI.DrawTexture(new Rect(cx - t * 0.5f, cy + g, t, l), tex);
        GUI.color = viejo;
    }

    bool HayArmaFuego()
    {
        for (int i = 0; i < armas.Count; i++) if (armas[i] != null && armas[i].gameObject.activeInHierarchy && armas[i].tipo == TipoArma.Fuego) return true;
        return false;
    }

    bool HayArmaEquipada()
    {
        for (int i = 0; i < armas.Count; i++) if (armas[i] != null && armas[i].gameObject.activeInHierarchy) return true;
        return false;
    }

    void RescanearArmas()
    {
        armas.Clear(); rendersArmas.Clear();
        tCamara.GetComponentsInChildren(true, tmpArmas);
        for (int i = 0; i < tmpArmas.Count; i++)
        {
            armas.Add(tmpArmas[i]);
            var tmpR = tmpArmas[i].GetComponentsInChildren<MeshRenderer>(true);   // solo al cambiar la jerarquia, no por fotograma
            for (int k = 0; k < tmpR.Length; k++) rendersArmas.Add(tmpR[k]);
        }
        armasAplicadas = false;
    }
}
