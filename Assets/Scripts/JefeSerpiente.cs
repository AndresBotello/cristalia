using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Segundo jefe: la Serpiente de Cristal. Aparece cuando cae el Guardián (ver GestorSerpiente) y, al morir, deja caer el núcleo de reparación.
// Todo el cuerpo se construye por código: cabeza, 22 segmentos que siguen el rastro de la cabeza, cristales en el lomo y luz propia.
// Ataques: mordisco (cuerpo a cuerpo), embestida, escupitajo de veneno en abanico y aplastamiento con onda de choque.
// En la fase 2 (por debajo de la mitad de vida) es más rápida, escupe más veneno y ataca con menos pausa.
[RequireComponent(typeof(Vida))]
public class JefeSerpiente : MonoBehaviour
{
    public static event System.Action<Vector3> AlMorirSerpiente;
    public static event System.Action<int> AlCambiarFase;
    public static JefeSerpiente Actual { get; private set; }

    [Header("Vida")]
    public float vidaMaxima = 1100f;
    [Range(0f, 1f)] public float umbralFase2 = 0.5f;
    public float multiplicadorPuntoDebil = 1.6f;

    [Header("Cuerpo")]
    public int segmentos = 22;
    public float espaciado = 1.05f;
    public float radioCabeza = 1.1f;
    public float radioCuello = 0.9f;
    public float radioCola = 0.22f;

    [Header("Movimiento")]
    public float velocidad = 8f;
    public float giro = 170f;
    public float limiteMapa = 92f;
    public float velocidadEmbestida = 22f;

    [Header("Daño")]
    public float danioMordisco = 15f;
    public float danioEmbestida = 30f;
    public float danioAplastamiento = 25f;
    public float danioVeneno = 14f;
    public float radioOnda = 7.5f;

    enum Estado { Emerger, Perseguir, PrepararEmbestida, Embestir, Recuperar, PrepararEscupitajo, PrepararAplastar, Aplastar, Muerto }
    Estado estado = Estado.Emerger;

    class Proy { public Transform t; public Vector3 v; public float vida; }

    public Vida Vida { get { return vida; } }
    public Transform Cabeza { get { return cabeza; } }
    public int Fase { get { return fase; } }
    public bool Activa { get { return estado != Estado.Muerto && estado != Estado.Emerger; } }
    public Vector3 PosicionCabeza { get { return cabeza != null ? cabeza.position : headPos; } }

    Vida vida;
    Transform jugador; Vida vidaJ; JugadorControl controlJ;
    Transform cabeza; Transform[] seg; float[] radio; float[] escala;
    Material matCuerpo, matCabeza, matCristal, matOjo, matVeneno, matAnillo, matNegro, matInterior;
    Transform mandibula, capucha; readonly Transform[] lenguas = new Transform[2]; readonly List<Transform> cascabel = new List<Transform>();
    float retro, fase2k, mandAng, flare, vMov;
    Light luz; AudioSource fuente;
    Terrain terreno;
    readonly List<Vector3> rastro = new List<Vector3>(800);
    readonly List<Proy> proys = new List<Proy>(16);
    Vector3 headPos;
    float yaw, alzar, alzarObj, hundido = -4.5f, mordida, tEstado, sigHabilidad, sigMordida, brillo;
    Color brilloObj = Color.black;
    int fase = 1;
    bool golpeo, disparado, onda, muriendo, construido;
    Vector3 ultRastro;

    // ---------- Creación ----------
    public static JefeSerpiente Crear(Vector3 pos, Vector3 mirarA)
    {
        var go = new GameObject("SerpienteCristal");
        var s = go.AddComponent<JefeSerpiente>();
        s.Iniciar(pos, mirarA);
        return s;
    }

    void Awake()
    {
        vida = GetComponent<Vida>();
        vida.destruirAlMorir = false;
        vida.vidaMax = vidaMaxima; vida.vida = vidaMaxima;
        vida.invulnerable = true;                                   // mientras sale del suelo
        var rb = gameObject.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
        fuente = gameObject.AddComponent<AudioSource>();
        fuente.playOnAwake = false; fuente.spatialBlend = 0.7f; fuente.minDistance = 12f; fuente.volume = 0.9f;
        Actual = this;
    }

    void OnEnable() { vida.AlMorir += AlMorir; }
    void OnDisable() { vida.AlMorir -= AlMorir; }
    void OnDestroy()
    {
        if (Actual == this) Actual = null;
        foreach (var p in proys) if (p.t != null) Destroy(p.t.gameObject);
    }

    void Iniciar(Vector3 pos, Vector3 mirarA)
    {
        terreno = Terrain.activeTerrain;
        Construir();
        Vector3 h = mirarA - pos; h.y = 0f;
        yaw = h.sqrMagnitude > 0.01f ? Mathf.Atan2(h.x, h.z) * Mathf.Rad2Deg : 0f;
        headPos = pos; headPos.y = Suelo(pos.x, pos.z);
        // cuerpo recto detrás de la cabeza
        rastro.Clear();
        Vector3 atras = -Adelante(yaw);
        for (int i = 0; i <= (int)((segmentos + 4) * espaciado / 0.2f); i++) rastro.Add(headPos + atras * (0.2f * (i + 1)));
        ultRastro = headPos;
        Posicionar();
        sigHabilidad = Time.time + 4f; sigMordida = Time.time + 2f;
        if (fuente != null) { fuente.PlayOneShot(EfectosRuntime.RugidoGrave()); }
        EfectosRuntime.Rafaga(headPos + Vector3.up * 0.5f, new Color(0.45f, 0.38f, 0.3f, 0.8f), new Color(0.3f, 0.26f, 0.22f, 0.6f), 90, 4.5f, 9f, 2.2f, false, -0.05f, 2.5f);
        TemblorCamara.Temblar(2.4f, 0.07f);
        construido = true;
    }

    static Vector3 Adelante(float y) { float r = y * Mathf.Deg2Rad; return new Vector3(Mathf.Sin(r), 0f, Mathf.Cos(r)); }

    // ---------- Modelo ----------
    static Mesh MallaPrimitiva(PrimitiveType t)
    {
        var g = GameObject.CreatePrimitive(t);
        var m = g.GetComponent<MeshFilter>().sharedMesh;
        Destroy(g);
        return m;
    }

    static GameObject Pieza(string nombre, Mesh malla, Material mat, Transform padre, Vector3 pos, Vector3 escalaLocal, Vector3 rot)
    {
        var g = new GameObject(nombre);
        g.transform.SetParent(padre, false);
        g.transform.localPosition = pos; g.transform.localScale = escalaLocal; g.transform.localEulerAngles = rot;
        g.AddComponent<MeshFilter>().sharedMesh = malla;
        var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
        return g;
    }

    void Construir()
    {
        var esfera = MallaPrimitiva(PrimitiveType.Sphere);
        var cubo = MallaPrimitiva(PrimitiveType.Cube);
        var capsula = MallaPrimitiva(PrimitiveType.Capsule);
        matCuerpo = EfectosRuntime.MatLit(new Color(0.06f, 0.24f, 0.30f), 0.55f, 0.15f, Color.black, 0f);
        matCabeza = EfectosRuntime.MatLit(new Color(0.08f, 0.20f, 0.30f), 0.6f, 0.2f, Color.black, 1f);
        matCabeza.EnableKeyword("_EMISSION"); matCabeza.SetColor("_EmissionColor", Color.black);
        matCristal = EfectosRuntime.MatLit(new Color(0.35f, 0.95f, 1f), 0.9f, 0f, new Color(0.2f, 0.9f, 1f), 2.2f);
        matOjo = EfectosRuntime.MatLit(new Color(1f, 0.85f, 0.2f), 0.9f, 0f, new Color(1f, 0.75f, 0.1f), 3f);
        matVeneno = EfectosRuntime.MatLit(new Color(0.4f, 1f, 0.3f), 0.8f, 0f, new Color(0.3f, 1f, 0.2f), 3f);

        // cabeza
        var c = new GameObject("Cabeza"); c.transform.SetParent(transform, false); cabeza = c.transform;
        float rc = radioCabeza;
        matAnillo = EfectosRuntime.MatLit(new Color(0.08f, 0.3f, 0.4f), 0.6f, 0.2f, new Color(0.1f, 0.7f, 0.9f), 1.3f);
        matNegro = EfectosRuntime.MatLit(new Color(0.02f, 0.03f, 0.04f), 0.4f, 0.1f, Color.black, 0f);
        matInterior = EfectosRuntime.MatLit(new Color(0.5f, 0.05f, 0.02f), 0.4f, 0f, new Color(1f, 0.12f, 0.04f), 1.5f);
        var blanco = EfectosRuntime.MatLit(new Color(0.95f, 0.93f, 0.85f), 0.5f, 0f, new Color(0.55f, 0.52f, 0.45f), 1f);
        capucha = Pieza("Capucha", esfera, matCuerpo, cabeza, new Vector3(0f, 0.05f, -1.0f) * rc, new Vector3(2.9f, 2.1f, 0.3f) * rc, Vector3.zero).transform;
        Pieza("Craneo", esfera, matCabeza, cabeza, Vector3.zero, new Vector3(1.75f, 1.0f, 2.7f) * rc, Vector3.zero);
        Pieza("Hocico", esfera, matCabeza, cabeza, new Vector3(0f, -0.1f, 1.45f) * rc, new Vector3(1.05f, 0.5f, 1.9f) * rc, Vector3.zero);
        var mp = new GameObject("MandibulaPivote"); mp.transform.SetParent(cabeza, false); mp.transform.localPosition = new Vector3(0f, -0.35f, 0.6f) * rc; mandibula = mp.transform;
        Pieza("Mandibula", esfera, matCabeza, mandibula, new Vector3(0f, -0.1f, 0.75f) * rc, new Vector3(1.05f, 0.35f, 1.5f) * rc, Vector3.zero);
        Pieza("Interior", esfera, matInterior, mandibula, new Vector3(0f, 0.08f, 0.75f) * rc, new Vector3(0.85f, 0.2f, 1.3f) * rc, Vector3.zero);
        foreach (int sd in new[] { -1, 1 })
        {
            string n = sd < 0 ? ".L" : ".R";
            Pieza("Ojo" + n, esfera, matOjo, cabeza, new Vector3(sd * 0.62f, 0.38f, 0.82f) * rc, new Vector3(0.38f, 0.3f, 0.45f) * rc, Vector3.zero);
            Pieza("Pupila" + n, cubo, matNegro, cabeza, new Vector3(sd * 0.7f, 0.38f, 1.05f) * rc, new Vector3(0.05f, 0.34f, 0.08f) * rc, new Vector3(0f, sd * 12f, 0f));
            Pieza("Ceja" + n, cubo, matCabeza, cabeza, new Vector3(sd * 0.62f, 0.62f, 0.95f) * rc, new Vector3(0.85f, 0.14f, 0.35f) * rc, new Vector3(0f, 0f, -sd * 30f));
            Pieza("Colmillo" + n, capsula, blanco, cabeza, new Vector3(sd * 0.36f, -0.85f, 1.75f) * rc, new Vector3(0.17f, 0.65f, 0.17f) * rc, new Vector3(-8f, 0f, sd * 6f));
            Pieza("Cuerno" + n, capsula, matCristal, cabeza, new Vector3(sd * 0.8f, 0.75f, 0.1f) * rc, new Vector3(0.17f, 0.75f, 0.17f) * rc, new Vector3(-35f, 0f, -sd * 35f));
            for (int k = 0; k < 5; k++)
            {
                Pieza("Diente" + n + k, capsula, blanco, cabeza, new Vector3(sd * (0.46f - 0.03f * k), -0.5f, 1.0f + 0.3f * k) * rc, new Vector3(0.08f, 0.22f + 0.04f * (k % 2), 0.08f) * rc, Vector3.zero);
                Pieza("DienteInf" + n + k, capsula, blanco, mandibula, new Vector3(sd * (0.42f - 0.03f * k), 0.12f, 0.65f + 0.3f * k) * rc, new Vector3(0.07f, 0.2f, 0.07f) * rc, Vector3.zero);
            }
            lenguas[sd < 0 ? 0 : 1] = Pieza("Lengua" + n, capsula, matInterior, cabeza, new Vector3(sd * 0.07f, -0.3f, 2.0f) * rc, new Vector3(0.035f, 0.05f, 0.035f) * rc, new Vector3(90f, 0f, sd * 14f)).transform;
        }
        for (int i = 0; i < 5; i++)
            Pieza("Cresta" + i, cubo, matCristal, cabeza, new Vector3(0f, 0.55f + 0.05f * i, 0.2f - 0.5f * i) * rc, new Vector3(0.2f, 0.85f - 0.1f * i, 0.2f) * rc, new Vector3(-20f - 8f * i, 45f, 0f));
        var cc = c.AddComponent<SphereCollider>(); cc.radius = 0.95f * rc; cc.center = new Vector3(0f, 0f, 0.35f * rc);
        var pd = c.AddComponent<PuntoDebil>(); pd.multiplicador = multiplicadorPuntoDebil;
        var lg = new GameObject("Luz"); lg.transform.SetParent(cabeza, false); lg.transform.localPosition = new Vector3(0f, 1.2f, 0.5f);
        luz = lg.AddComponent<Light>(); luz.type = LightType.Point; luz.color = new Color(0.3f, 0.9f, 1f); luz.range = 9f; luz.intensity = 1.6f; luz.shadows = LightShadows.None;

        // cuerpo
        seg = new Transform[segmentos]; radio = new float[segmentos]; escala = new float[segmentos];
        for (int k = 0; k < segmentos; k++)
        {
            float f = k / (float)Mathf.Max(1, segmentos - 1);
            float r = Mathf.Lerp(radioCuello, radioCola, Mathf.Pow(f, 0.85f));
            radio[k] = r; escala[k] = 1f;
            var g = new GameObject("Segmento" + k); g.transform.SetParent(transform, false);
            g.transform.localScale = Vector3.one * 2f * r;
            g.AddComponent<MeshFilter>().sharedMesh = esfera;
            g.AddComponent<MeshRenderer>().sharedMaterial = matCuerpo;
            var col = g.AddComponent<SphereCollider>(); col.radius = 0.5f;
            if (k < segmentos - 1) Pieza("Anillo", esfera, k % 2 == 0 ? matAnillo : matNegro, g.transform, Vector3.zero, new Vector3(1.12f, 1.12f, 0.3f), Vector3.zero);
            if (k < segmentos - 2)
            {
                float sz = (k % 2 == 0 ? 1f : 0.65f) * Mathf.Lerp(1.2f, 0.7f, k / (float)segmentos);
                Pieza("Cristal", cubo, matCristal, g.transform, new Vector3(0f, 0.5f, 0f), new Vector3(0.25f, 0.95f * sz, 0.25f), new Vector3(12f, 45f, 8f));
            }
            if (k % 3 == 1 && k < segmentos - 3)
                foreach (int sd in new[] { -1, 1 }) Pieza("Pua", capsula, matCristal, g.transform, new Vector3(sd * 0.5f, 0.2f, 0f), new Vector3(0.12f, 0.38f, 0.12f), new Vector3(0f, 0f, -sd * 65f));
            seg[k] = g.transform;
        }
        for (int i = 0; i < 3; i++)
            cascabel.Add(Pieza("Cascabel" + i, cubo, matCristal, seg[segmentos - 1], new Vector3((i - 1) * 0.45f, 0.55f, -0.4f * i), new Vector3(0.9f, 3.2f - 0.5f * i, 0.9f), new Vector3(20f * (i - 1), 45f, 10f * (1 - i))).transform);
    }

    // ---------- Terreno ----------
    float Suelo(float x, float z)
    {
        if (terreno == null) terreno = Terrain.activeTerrain;
        if (terreno == null) return 0f;
        return Mathf.Max(2.6f, terreno.SampleHeight(new Vector3(x, 0f, z)) + terreno.transform.position.y);
    }

    void BuscarJugador()
    {
        if (jugador != null) return;
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) { jugador = p.transform; vidaJ = p.GetComponent<Vida>(); controlJ = p.GetComponent<JugadorControl>(); }
    }

    Vector3 CentroJugador() { return jugador.position + Vector3.up * 0.9f; }

    void Cambiar(Estado e) { estado = e; tEstado = 0f; golpeo = false; disparado = false; onda = false; }

    void AlMorir(Vida v) { if (!muriendo) StartCoroutine(Morir()); }

    // ---------- Lógica ----------
    void Update()
    {
        if (!construido || estado == Estado.Muerto) return;
        float dt = Time.deltaTime;
        BuscarJugador();
        tEstado += dt;
        ActualizarProyectiles(dt);

        bool vivoJ = jugador != null && (vidaJ == null || !vidaJ.Muerto);
        Vector3 aj = vivoJ ? jugador.position - headPos : Vector3.zero; aj.y = 0f;
        float dist = aj.magnitude;
        float objetivoYaw = vivoJ ? Mathf.Atan2(aj.x, aj.z) * Mathf.Rad2Deg : yaw;
        float mv = fase >= 2 ? 1.25f : 1f;

        if (fase == 1 && vida.vida / vida.vidaMax < umbralFase2) CambiarAFase2();

        mordida = Mathf.MoveTowards(mordida, 0f, dt * 3.5f);
        vMov = Mathf.Lerp(vMov, 0f, dt * 3f);
        float retroObj = (estado == Estado.PrepararEmbestida || estado == Estado.PrepararAplastar || estado == Estado.PrepararEscupitajo) ? 1.6f : 0f;
        retro = Mathf.Lerp(retro, retroObj, 1f - Mathf.Exp(-10f * dt));
        brillo = Mathf.MoveTowards(brillo, 1f, dt * 4f);
        alzar = Mathf.Lerp(alzar, alzarObj, 1f - Mathf.Exp(-8f * dt));
        luz.intensity = 1.4f + 0.4f * Mathf.Sin(Time.time * 4f) + (fase >= 2 ? 0.8f : 0f);

        switch (estado)
        {
            case Estado.Emerger:
                hundido = Mathf.Lerp(-4.5f, 0f, Mathf.SmoothStep(0f, 1f, tEstado / 2.6f));
                alzarObj = 0.4f;
                if (tEstado >= 2.6f) { vida.invulnerable = false; Cambiar(Estado.Perseguir); sigHabilidad = Time.time + 2.5f; }
                break;

            case Estado.Perseguir:
                {
                    alzarObj = dist < 14f ? 0.9f : 0.4f;
                    float onda2 = Mathf.Sin(Time.time * 3f) * (dist > 8f ? 32f : 10f);
                    yaw = Mathf.MoveTowardsAngle(yaw, objetivoYaw + onda2, giro * dt);
                    Avanzar(dt, velocidad * mv * (dist < 3f ? 0.25f : 1f));
                    brilloObj = Color.black;
                    if (vivoJ)
                    {
                        if (dist < 3.6f && Time.time >= sigMordida) Morder();
                        if (Time.time >= sigHabilidad) ElegirHabilidad(dist);
                    }
                    break;
                }

            case Estado.PrepararEmbestida:
                alzarObj = 2.4f; brilloObj = new Color(1f, 0.15f, 0.1f) * 2.2f;
                yaw = Mathf.MoveTowardsAngle(yaw, objetivoYaw, giro * 2f * dt);
                if (tEstado >= 0.6f) { fuente.PlayOneShot(EfectosRuntime.Siseo()); Cambiar(Estado.Embestir); }
                break;

            case Estado.Embestir:
                alzarObj = 0.2f; brilloObj = new Color(1f, 0.15f, 0.1f) * 2.2f;
                yaw = Mathf.MoveTowardsAngle(yaw, objetivoYaw, 28f * dt);
                Avanzar(dt, velocidadEmbestida * mv);
                if (vivoJ && !golpeo && Vector3.Distance(PosicionCabeza, CentroJugador()) < 2.7f)
                {
                    golpeo = true; Danar(danioEmbestida, 0.5f);
                    TemblorCamara.Temblar(0.4f, 0.06f);
                }
                if (tEstado >= 0.95f) Cambiar(Estado.Recuperar);
                break;

            case Estado.Recuperar:
                alzarObj = -0.2f; brilloObj = Color.black;
                vida.multiplicadorDanio = 1.35f;                     // agotada tras la embestida o el aplastamiento: recibe más daño
                if (tEstado >= 1.2f) { vida.multiplicadorDanio = 1f; Cambiar(Estado.Perseguir); sigHabilidad = Time.time + Random.Range(3f, 4.8f) * (fase >= 2 ? 0.7f : 1f); }
                break;

            case Estado.PrepararEscupitajo:
                alzarObj = 2.8f; brilloObj = new Color(0.3f, 1f, 0.2f) * 2.2f;
                yaw = Mathf.MoveTowardsAngle(yaw, objetivoYaw, giro * 2f * dt);
                if (!disparado && tEstado >= 0.55f) { disparado = true; Escupir(); }
                if (tEstado >= 1.05f) { Cambiar(Estado.Perseguir); sigHabilidad = Time.time + Random.Range(3f, 4.5f) * (fase >= 2 ? 0.7f : 1f); }
                break;

            case Estado.PrepararAplastar:
                alzarObj = 5f; brilloObj = new Color(1f, 0.55f, 0.1f) * 2.2f;
                yaw = Mathf.MoveTowardsAngle(yaw, objetivoYaw, giro * dt);
                if (tEstado >= 0.75f) Cambiar(Estado.Aplastar);
                break;

            case Estado.Aplastar:
                alzarObj = -0.4f; brilloObj = Color.black;
                if (!onda && tEstado >= 0.14f) { onda = true; OndaDeChoque(); }
                if (tEstado >= 0.5f) Cambiar(Estado.Recuperar);
                break;
        }
    }

    void CambiarAFase2()
    {
        fase = 2;
        fuente.PlayOneShot(EfectosRuntime.RugidoGrave());
        TemblorCamara.Temblar(1.6f, 0.07f);
        EfectosRuntime.Rafaga(PosicionCabeza, new Color(0.3f, 0.9f, 1f, 0.9f), new Color(1f, 1f, 1f, 0.8f), 60, 1.6f, 12f, 1.4f, true);
        if (AlCambiarFase != null) AlCambiarFase(2);
    }

    void ElegirHabilidad(float dist)
    {
        float r = Random.value;
        if (dist < 10f && r < 0.45f) Cambiar(Estado.PrepararAplastar);
        else if (dist > 8f && r < 0.75f) Cambiar(Estado.PrepararEmbestida);
        else Cambiar(Estado.PrepararEscupitajo);
        fuente.PlayOneShot(EfectosRuntime.Siseo());
    }

    void Avanzar(float dt, float vel)
    {
        Vector3 np = headPos + Adelante(yaw) * (vel * dt);
        np.x = Mathf.Clamp(np.x, -limiteMapa, limiteMapa); np.z = Mathf.Clamp(np.z, -limiteMapa, limiteMapa);
        headPos = np;
        vMov = Mathf.Lerp(vMov, Mathf.Clamp(vel / velocidad, 0f, 2.5f), 0.25f);
    }

    void Morder()
    {
        sigMordida = Time.time + 1.1f;
        mordida = 1f;
        fuente.PlayOneShot(EfectosRuntime.Siseo(), 0.8f);
        if (Vector3.Distance(PosicionCabeza + Adelante(yaw) * 1.2f, CentroJugador()) < 4f) Danar(danioMordisco, 0.2f);
    }

    void Danar(float cantidad, float aturdir)
    {
        if (vidaJ == null) return;
        vidaJ.RecibirDanio(cantidad);
        if (controlJ != null && aturdir > 0f) controlJ.Aturdir(aturdir);
    }

    void Escupir()
    {
        if (jugador == null) return;
        fuente.PlayOneShot(EfectosRuntime.Siseo());
        int n = fase >= 2 ? 5 : 3;
        Vector3 origen = PosicionCabeza + Vector3.up * 0.8f + Adelante(yaw) * 1.8f;
        Vector3 objetivo = CentroJugador();
        Vector3 baseDir = (objetivo - origen).normalized;
        for (int i = 0; i < n; i++)
        {
            float ang = (i - (n - 1) * 0.5f) * 13f;
            Vector3 dir = Quaternion.AngleAxis(ang, Vector3.up) * baseDir;
            var g = new GameObject("Veneno");
            g.transform.position = origen; g.transform.localScale = Vector3.one * 0.7f;
            g.AddComponent<MeshFilter>().sharedMesh = MallaPrimitiva(PrimitiveType.Sphere);
            g.AddComponent<MeshRenderer>().sharedMaterial = matVeneno;
            var l = new GameObject("Luz"); l.transform.SetParent(g.transform, false);
            var lz = l.AddComponent<Light>(); lz.color = new Color(0.4f, 1f, 0.3f); lz.range = 5f; lz.intensity = 1.2f; lz.shadows = LightShadows.None;
            proys.Add(new Proy { t = g.transform, v = dir * 17f + Vector3.up * 2.5f, vida = 4f });
        }
    }

    void ActualizarProyectiles(float dt)
    {
        for (int i = proys.Count - 1; i >= 0; i--)
        {
            var p = proys[i];
            if (p.t == null) { proys.RemoveAt(i); continue; }
            p.vida -= dt; p.v.y -= 7f * dt;
            p.t.position += p.v * dt;
            Vector3 pos = p.t.position;
            bool impacto = p.vida <= 0f || pos.y <= Suelo(pos.x, pos.z) + 0.15f;
            if (!impacto && jugador != null && vidaJ != null && !vidaJ.Muerto && Vector3.Distance(pos, CentroJugador()) < 1.15f)
            {
                impacto = true; Danar(danioVeneno, 0f);
            }
            if (impacto)
            {
                EfectosRuntime.Rafaga(pos, new Color(0.4f, 1f, 0.3f, 0.9f), new Color(0.2f, 0.7f, 0.2f, 0.7f), 18, 0.9f, 5f, 0.8f, true, 0.3f);
                Destroy(p.t.gameObject);
                proys.RemoveAt(i);
            }
        }
    }

    void OndaDeChoque()
    {
        Vector3 c = headPos;
        EfectosRuntime.Rafaga(c + Vector3.up * 0.3f, new Color(0.5f, 0.42f, 0.34f, 0.8f), new Color(0.35f, 0.3f, 0.25f, 0.6f), 70, 3.4f, 12f, 1.6f, false, -0.02f, 1.5f);
        TemblorCamara.Temblar(0.7f, 0.1f);
        fuente.PlayOneShot(EfectosRuntime.Estruendo(), 0.8f);
        StartCoroutine(Anillo(c));
        if (jugador != null && vidaJ != null && !vidaJ.Muerto)
        {
            Vector3 d = jugador.position - c; float dy = d.y; d.y = 0f;
            if (d.magnitude < radioOnda && dy < 2.2f) Danar(danioAplastamiento, 0.6f);
        }
    }

    IEnumerator Anillo(Vector3 centro)
    {
        var g = new GameObject("OndaChoque");
        var lr = g.AddComponent<LineRenderer>();
        lr.useWorldSpace = true; lr.loop = true; lr.positionCount = 48; lr.widthMultiplier = 0.6f;
        lr.sharedMaterial = EfectosRuntime.MatParticula(true); lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        float t = 0f, dur = 0.5f;
        while (t < dur)
        {
            t += Time.deltaTime;
            float k = t / dur, r = Mathf.Lerp(0.5f, radioOnda, k);
            var col = new Color(1f, 0.7f, 0.3f, 1f - k); lr.startColor = lr.endColor = col;
            for (int i = 0; i < 48; i++)
            {
                float a = i / 48f * Mathf.PI * 2f;
                float x = centro.x + Mathf.Cos(a) * r, z = centro.z + Mathf.Sin(a) * r;
                lr.SetPosition(i, new Vector3(x, Suelo(x, z) + 0.25f, z));
            }
            yield return null;
        }
        Destroy(g);
    }

    // ---------- Cuerpo ----------
    void LateUpdate()
    {
        if (!construido) return;
        Posicionar();
    }

    void Posicionar()
    {
        headPos.y = Suelo(headPos.x, headPos.z);
        if (estado != Estado.Muerto)
        {
            Vector3 a = new Vector3(headPos.x, 0f, headPos.z), b = new Vector3(ultRastro.x, 0f, ultRastro.z);
            if ((a - b).sqrMagnitude > 0.04f)
            {
                rastro.Insert(0, headPos); ultRastro = headPos;
                if (rastro.Count > 800) rastro.RemoveRange(800, rastro.Count - 800);
            }
        }

        Vector3 fw = Adelante(yaw);
        float pitch = Mathf.Clamp(alzar * 9f, -8f, 38f);
        Vector3 hp = headPos + Vector3.up * (radioCabeza * 0.8f + Mathf.Max(alzar, 0f) + hundido) + fw * (mordida * 1.3f - retro);
        cabeza.position = hp;
        float peso = estado == Estado.Perseguir ? 7f : 2f;
        cabeza.rotation = Quaternion.Euler(pitch, yaw + Mathf.Sin(Time.time * 2.2f) * peso, Mathf.Sin(Time.time * 1.7f) * 4f);
        AnimarCabeza(Time.deltaTime);
        // brillo de la cabeza
        if (matCabeza != null) matCabeza.SetColor("_EmissionColor", Color.Lerp(matCabeza.GetColor("_EmissionColor"), brilloObj, 0.15f));

        float acc = 0f; Vector3 prev = headPos; int ti = 0;
        Vector3 anterior = hp;
        for (int k = 0; k < seg.Length; k++)
        {
            float objetivo = (k + 1) * espaciado;
            Vector3 p = rastro.Count > 0 ? rastro[rastro.Count - 1] : headPos;
            bool hallado = false;
            while (ti < rastro.Count)
            {
                Vector3 n = rastro[ti];
                float paso = Vector3.Distance(new Vector3(prev.x, 0f, prev.z), new Vector3(n.x, 0f, n.z));
                if (paso > 0.0001f && acc + paso >= objetivo)
                {
                    float f = (objetivo - acc) / paso;
                    p = Vector3.Lerp(prev, n, f); hallado = true;
                    acc = objetivo; prev = p;
                    break;
                }
                acc += paso; prev = n; ti++;
            }
            if (!hallado) { /* rastro agotado: queda al final */ }
            float lift = Mathf.Max(alzar, 0f) * Mathf.Pow(Mathf.Clamp01(1f - k / 5f), 1.5f);
            float ondul = Mathf.Sin(Time.time * 3f - k * 0.55f) * 0.12f;
            float y = Suelo(p.x, p.z) + radio[k] * 0.8f * escala[k] + lift + hundido + ondul;
            Vector3 pos = new Vector3(p.x, y, p.z);
            var t = seg[k];
            Vector3 d0 = anterior - pos; d0.y = 0f;
            if (d0.sqrMagnitude > 0.0001f)
            {
                float amp = (0.12f + 0.45f * Mathf.Clamp01(vMov)) * Mathf.Lerp(0.3f, 1.2f, k / (float)seg.Length);
                pos += Vector3.Cross(Vector3.up, d0.normalized) * (Mathf.Sin(Time.time * (2.5f + 2f * vMov) - k * 0.6f) * amp);
            }
            t.position = pos;
            Vector3 dir = anterior - pos;
            if (dir.sqrMagnitude > 0.0001f) t.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
            t.localScale = Vector3.one * (2f * radio[k] * escala[k]);
            anterior = pos;
        }
    }

    // Mandibula, capucha de cobra, lengua, cascabel y brillo de los anillos.
    void AnimarCabeza(float dt)
    {
        float ang = 8f + mordida * 42f;
        if (estado == Estado.Embestir) ang = 40f;
        else if (estado == Estado.PrepararEmbestida || estado == Estado.PrepararAplastar) ang = 30f;
        else if (estado == Estado.PrepararEscupitajo) ang = 46f;
        else if (estado == Estado.Muerto) ang = 25f;
        mandAng = Mathf.Lerp(mandAng, ang, 1f - Mathf.Exp(-14f * dt));
        if (mandibula != null) mandibula.localRotation = Quaternion.Euler(mandAng, 0f, 0f);

        float fo = Mathf.Clamp01(alzar / 2.5f);
        if (estado == Estado.PrepararEmbestida || estado == Estado.PrepararAplastar || estado == Estado.PrepararEscupitajo) fo = 1f;
        flare = Mathf.Lerp(flare, fo, 1f - Mathf.Exp(-9f * dt));
        float rc = radioCabeza;
        if (capucha != null) capucha.localScale = new Vector3(2.9f, 2.1f, 0.3f) * rc * Mathf.Lerp(0.35f, 1f, flare);

        float fl = Mathf.Clamp01(Mathf.Sin(Time.time * 2.3f) * 2f - 0.9f);
        float len = (0.05f + 0.7f * fl) * rc;
        for (int i = 0; i < 2; i++)
            if (lenguas[i] != null)
            {
                float sd = i == 0 ? -1f : 1f;
                lenguas[i].localPosition = new Vector3(sd * 0.07f, -0.3f, 1.95f) * rc + new Vector3(0f, 0f, len);
                lenguas[i].localScale = new Vector3(0.035f * rc, len, 0.035f * rc);
            }

        float f2 = fase >= 2 ? 1f : 0f;
        fase2k = Mathf.MoveTowards(fase2k, f2, dt * 0.7f);
        if (matAnillo != null)
        {
            Color c = Color.Lerp(new Color(0.1f, 0.7f, 0.9f) * 1.3f, new Color(1f, 0.2f, 0.1f) * 1.6f, fase2k) * (0.85f + 0.15f * Mathf.Sin(Time.time * 3f));
            matAnillo.SetColor("_EmissionColor", c);
        }
        for (int i = 0; i < cascabel.Count; i++)
            if (cascabel[i] != null) cascabel[i].localRotation = Quaternion.Euler(20f * (i - 1), 45f, 10f * (1 - i) + Mathf.Sin(Time.time * 35f + i) * (fase >= 2 ? 14f : 5f));
    }

    // ---------- Muerte ----------
    IEnumerator Morir()
    {
        muriendo = true; estado = Estado.Muerto;
        foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
        foreach (var p in proys) if (p.t != null) Destroy(p.t.gameObject);
        proys.Clear();
        brilloObj = new Color(0.6f, 0.95f, 1f) * 3f;
        fuente.PlayOneShot(EfectosRuntime.RugidoGrave());
        TemblorCamara.Temblar(2.5f, 0.09f);
        float t = 0f; bool solto = false;
        while (t < 4f)
        {
            t += Time.deltaTime;
            alzarObj = 2.2f; alzar = Mathf.Lerp(alzar, alzarObj, 0.08f);
            hundido = -Mathf.Max(0f, t - 1.6f) * 1.1f;
            for (int k = 0; k < seg.Length; k++)
            {
                float d = 0.4f + k * 0.06f;
                escala[k] = 1f - Mathf.SmoothStep(0f, 1f, (t - d) / 1.3f);
                if (Mathf.Abs(t - d) < 0.03f) EfectosRuntime.Rafaga(seg[k].position, new Color(0.4f, 0.95f, 1f, 0.9f), new Color(1f, 1f, 1f, 0.8f), 14, 1.0f, 6f, 0.9f, true);
            }
            float sc = 1f - Mathf.SmoothStep(0f, 1f, (t - 2.4f) / 1.2f);
            cabeza.localScale = Vector3.one * Mathf.Max(0.001f, sc);
            if (!solto && t >= 2.2f)
            {
                solto = true;
                EfectosRuntime.Rafaga(PosicionCabeza, new Color(0.4f, 0.95f, 1f, 0.9f), new Color(1f, 1f, 1f, 0.9f), 120, 2.4f, 14f, 1.8f, true);
                if (AlMorirSerpiente != null) AlMorirSerpiente(new Vector3(headPos.x, Suelo(headPos.x, headPos.z), headPos.z));
            }
            yield return null;
        }
        Destroy(gameObject);
    }
}
