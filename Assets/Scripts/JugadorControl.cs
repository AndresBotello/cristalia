using UnityEngine;
using UnityEngine.InputSystem;

// Movimiento del Jugador (primera y tercera persona). La mirada y la camara las gestiona CamaraJugador;
// aqui se mueve el CharacterController relativo a la direccion de la camara.
// Mantiene la API que usan otros scripts: Aturdir, Ralentizar, Lanzar, Aturdido, velocidad, velocidadCorrer, enabled.
[RequireComponent(typeof(CharacterController))]
public class JugadorControl : MonoBehaviour
{
    [Header("Movimiento")]
    public float velocidad = 2.5f;          // caminar (m/s)
    public float velocidadCorrer = 5f;      // correr (m/s)
    public float alturaSalto = 1.2f;        // metros
    public float gravedad = -20f;
    public float aceleracion = 30f;         // m/s2: arranque y frenado suaves (0 = instantaneo)
    public float giroTercera = 540f;        // grados/s maximos al orientarse hacia donde camina (tercera persona)

    [Header("Suelo")]
    public float distanciaPegado = 0.35f;   // se pega al suelo al bajar rampas (sin rebotes ni caidas al borde)
    public float tiempoCoyote = 0.1f;       // margen para saltar justo despues de dejar el suelo

    [Header("Mirada (la aplica CamaraJugador)")]
    public Transform camara;
    public float sensibilidad = 0.1f;       // grados por pixel del raton
    public float sensibilidadMando = 160f;  // grados por segundo con el stick derecho
    public float limiteVertical = 85f;
    public bool invertirYMando = false;      // invierte el eje Y del stick derecho
    [Range(1f, 3f)] public float curvaMando = 1.7f;   // 1 = lineal; mayor = mas lento al inicio del recorrido del stick

    [Header("Mando")]
    public float inclinacionCaminar = 0.6f;  // inclinacion del stick a la que se alcanza la velocidad de caminar
    public bool correrConInclinacion = true; // con el stick casi a fondo se pasa de caminar a correr (sin pulsar L3)

    [System.NonSerialized] public float DashVelocidad = 12f, DashDuracion = 0.2f, DashEspera = 1.4f;
    bool dashPedido, dashActivo;
    public void PedirEsquive() { dashPedido = true; }
    float dashHasta, dashListoEn, dashInvulnerableHasta; Vector3 dashDir;
    public float DashRecarga01 { get { return Mathf.Clamp01(1f - (dashListoEn - Time.time) / DashEspera); } }
    CharacterController controlador;
    CamaraJugador vista;
    float velocidadVertical;
    Vector3 velHorizontal;
    float aturdidoHasta, lentoHasta, lentoFactor = 1f;
    float ultimoSuelo = -10f, ultimoSalto = -10f, giroVel;
    static readonly RaycastHit[] buffer = new RaycastHit[12];

    public bool Aturdido { get { return Time.time < aturdidoHasta; } }
    public void Aturdir(float seg) { aturdidoHasta = Mathf.Max(aturdidoHasta, Time.time + seg); }
    public void Ralentizar(float factor, float seg) { lentoFactor = factor; lentoHasta = Time.time + seg; }

    // estado para animacion y camara
    public bool EnSuelo { get; private set; }
    public bool Corriendo { get; private set; }
    public float VelocidadPlana { get; private set; }   // m/s reales (0 si choca contra una pared)
    public event System.Action AlSaltar;

    void Awake()
    {
        controlador = GetComponent<CharacterController>();
        vista = GetComponent<CamaraJugador>();
        if (camara == null)
        {
            var cam = GetComponentInChildren<Camera>();
            if (cam != null) camara = cam.transform;
        }
    }

    void Start()
    {
        BloquearCursor(true);
    }

    void OnDisable()
    {
        BloquearCursor(false);
        velHorizontal = Vector3.zero;
    }

    void Update()
    {
        float dt = Time.deltaTime;

        // Menus / pausa: el cursor se libera y no hay movimiento
        if (Pausa.EnPausa || Pausa.InterfazAbierta || Time.timeScale <= 0f)
        {
            if (!EntradaTactil.Activa && Cursor.lockState != CursorLockMode.None) BloquearCursor(false);
            return;
        }
        // Clic izquierdo / gatillo: vuelve a bloquear el cursor (con mando se bloquea solo al jugar)
        if (!EntradaTactil.Activa && Cursor.lockState != CursorLockMode.Locked && (Entrada.AtacarPulsado || Entrada.UsaMando)) BloquearCursor(true);

        // Entrada (acciones Mover / Correr / Saltar): WASD o stick izquierdo, Shift o L3, Espacio o A
        Vector2 mov = Entrada.Mover;
        bool movMando = Entrada.MoverEsMando;
        bool correr = Entrada.Correr;
        bool saltar = Entrada.Saltar;

        // Direccion relativa a la camara
        float yaw = vista != null ? vista.Yaw : transform.eulerAngles.y;
        Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * new Vector3(mov.x, 0f, mov.y);
        bool aturdido = Time.time < aturdidoHasta;
        if (aturdido) dir = Vector3.zero;
        bool hayMov = dir.sqrMagnitude > 0.0001f;
        float rapidez = (correr && hayMov) ? velocidadCorrer : velocidad;
        bool correrEf = correr;
        if (movMando && hayMov)
        {
            // stick analogico: la inclinacion regula la velocidad entre quieto, caminar y correr
            float inc = Mathf.Clamp01(dir.magnitude);
            dir = dir / Mathf.Max(0.0001f, dir.magnitude);
            float cam = Mathf.Clamp01(inc / Mathf.Max(0.05f, inclinacionCaminar));
            rapidez = velocidad * cam;
            if (correr) rapidez = velocidadCorrer * cam;
            else if (correrConInclinacion && inc > inclinacionCaminar) rapidez = Mathf.Lerp(velocidad, velocidadCorrer, Mathf.InverseLerp(inclinacionCaminar, 0.95f, inc));
            correrEf = rapidez > velocidad * 1.05f;
        }
        if (Time.time < lentoHasta) rapidez *= lentoFactor;
        Vector3 objetivo = dir * rapidez;
        velHorizontal = aceleracion > 0f ? Vector3.MoveTowards(velHorizontal, objetivo, aceleracion * dt) : objetivo;

        // Esquive (Ctrl izquierdo): impulso corto con invulnerabilidad breve
        bool pideDash = dashPedido || (Keyboard.current != null && Keyboard.current.leftCtrlKey.wasPressedThisFrame);
        dashPedido = false;
        if (pideDash && !aturdido && Time.time >= dashListoEn && controlador.enabled)
        {
            Vector3 dd = hayMov ? dir.normalized : transform.forward;
            dd.y = 0f; dashDir = dd.normalized;
            AudioMundo.Esquive();
            dashHasta = Time.time + DashDuracion; dashListoEn = Time.time + DashEspera;
            var vj = GetComponent<Vida>(); if (vj != null) { vj.invulnerable = true; dashInvulnerableHasta = Time.time + DashDuracion + 0.1f; }
            if (!(vista != null && vista.EnTercera)) { }
        }
        if (Time.time < dashHasta) { velHorizontal = dashDir * DashVelocidad; dashActivo = true; }
        else if (dashActivo) { dashActivo = false; velHorizontal = objetivo; }
        else if (dashInvulnerableHasta > 0f && Time.time >= dashInvulnerableHasta) { dashInvulnerableHasta = 0f; var vj2 = GetComponent<Vida>(); if (vj2 != null) vj2.invulnerable = false; }

        // Orientacion del cuerpo: primera persona = la de la camara; tercera = hacia donde camina
        if (vista == null || !vista.EnTercera || vista.Apuntando)
        {
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }
        else if (hayMov)
        {
            float objY = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            float y = Mathf.SmoothDampAngle(transform.eulerAngles.y, objY, ref giroVel, 0.08f, giroTercera, dt);
            transform.rotation = Quaternion.Euler(0f, y, 0f);
        }

        // Gravedad y salto (con margen "coyote" para que el borde de una rampa no impida saltar)
        bool estabaEnSuelo = controlador.isGrounded;
        bool suelo = estabaEnSuelo || BuscarSuelo(0.1f, out _, out _);
        if (suelo) ultimoSuelo = Time.time;
        if (suelo && velocidadVertical < 0f) velocidadVertical = -2f;
        if (saltar && !aturdido && Time.time - ultimoSuelo <= tiempoCoyote && Time.time - ultimoSalto > 0.2f)
        {
            velocidadVertical = Mathf.Sqrt(alturaSalto * -2f * gravedad);
            ultimoSalto = Time.time; ultimoSuelo = -10f;
            if (AlSaltar != null) AlSaltar();
        }
        velocidadVertical = Mathf.Max(velocidadVertical + gravedad * dt, -50f);

        if (controlador.enabled)
        {
            controlador.Move((velHorizontal + Vector3.up * velocidadVertical) * dt);

            // pegado al suelo: si se acaba de perder el contacto bajando una rampa o escalon, se baja el hueco
            if (!controlador.isGrounded && estabaEnSuelo && velocidadVertical <= 0f && Time.time - ultimoSalto > 0.25f)
            {
                float h; Vector3 n;
                if (BuscarSuelo(distanciaPegado, out h, out n) && h > 0.005f && n.y > 0.5f) controlador.Move(Vector3.down * h);
            }
        }

        EnSuelo = controlador.isGrounded || BuscarSuelo(0.12f, out _, out _);
        Vector3 vReal = controlador.velocity; vReal.y = 0f;
        VelocidadPlana = Mathf.Lerp(VelocidadPlana, vReal.magnitude, 1f - Mathf.Exp(-15f * dt));
        Corriendo = correrEf && hayMov && VelocidadPlana > velocidad * 0.9f;
    }

    // Distancia (h) entre los pies y el suelo que hay debajo, si esta a menos de 'alcance'
    bool BuscarSuelo(float alcance, out float h, out Vector3 normal)
    {
        h = 0f; normal = Vector3.up;
        float r = Mathf.Max(0.05f, controlador.radius * 0.9f);
        const float elevar = 0.05f;
        Vector3 origen = transform.position + Vector3.up * (r + elevar);
        int n = Physics.SphereCastNonAlloc(origen, r, Vector3.down, buffer, elevar + alcance, ~0, QueryTriggerInteraction.Ignore);
        float mejor = float.MaxValue; bool hay = false;
        for (int i = 0; i < n; i++)
        {
            var c = buffer[i].collider;
            if (c == null || c == controlador || c.transform.IsChildOf(transform)) continue;
            if (buffer[i].distance < mejor) { mejor = buffer[i].distance; normal = buffer[i].normal; hay = true; }
        }
        if (hay) h = Mathf.Max(0f, mejor - elevar);
        return hay;
    }

    // Impulso vertical externo (geiseres, hongos trampolin)
    public void Lanzar(float v) { velocidadVertical = Mathf.Max(velocidadVertical, v); ultimoSalto = Time.time; }

    // Coloca al jugador (desactiva el CharacterController, mueve el Transform y lo reactiva; si no, Unity ignora el cambio)
    public void Teletransportar(Vector3 posicion, float yaw)
    {
        var cc = controlador != null ? controlador : GetComponent<CharacterController>();
        bool estaba = cc != null && cc.enabled;
        if (cc != null) cc.enabled = false;
        transform.SetPositionAndRotation(posicion, Quaternion.Euler(0f, yaw, 0f));
        if (cc != null && estaba) cc.enabled = true;
        Physics.SyncTransforms();
        velocidadVertical = 0f; velHorizontal = Vector3.zero; ultimoSuelo = Time.time;
        var v = vista != null ? vista : GetComponent<CamaraJugador>();
        if (v != null) v.FijarYaw(yaw);
    }

    static void BloquearCursor(bool bloquear)
    {
        Cursor.lockState = bloquear ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !bloquear;
    }
}
