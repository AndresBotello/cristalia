using System.Collections.Generic;
using UnityEngine;

// Une el sistema de armas existente (InventarioArmas/Arma/RecogerArma) con el avatar del Jugador, sin cambiar su logica:
//  - Tercera persona: copia solo la MALLA del arma equipada al socket de la mano derecha (Socket_Arma_R) y activa la capa "Arma"
//    del Animator (mascara de brazos) para que el avatar la sostenga; el disparo/tajo (evento Arma.AlAtacar) lanza el trigger "Atacar".
//  - Primera persona: se ve el arma colgada de la camara tal como estaba (la gestiona CamaraJugador) y aqui se oculta la copia del
//    socket y los brazos del avatar (siguen proyectando sombra), asi no hay arma duplicada ni brazos delante de la camara.
// Cambiar/desequipar oculta la copia anterior; las copias son hijas del socket (no quedan huerfanas al cambiar de escena).
// Rendimiento: sin Find* ni asignaciones por fotograma (solo recorre las 4 ranuras del inventario).
[DefaultExecutionOrder(60)]
public class ArmaEnMano : MonoBehaviour
{
    [System.Serializable]
    public class Ajuste
    {
        public string clave;            // parte del nombre del arma: Pistola, Rifle, Cuchillo, Machete
        public int tipoAnimador;        // 0 pistola, 1 rifle, 2 cuerpo a cuerpo (parametro TipoArma)
        public Vector3 posicion;        // ajuste respecto al socket (m)
        public Vector3 rotacion;        // grados
        public float escala = 1f;
    }

    public Animator animator;
    public CamaraJugador camara;
    public Transform socket;                      // Socket_Arma_R (hijo de Hand.R)
    public string nombreSocket = "Socket_Arma_R";
    public string[] piezasBrazo = { "Brazo.L", "Brazo.R", "Manga.L", "Manga.R", "Mano.L", "Mano.R" };
    public float velocidadCapa = 8f;
    public Ajuste[] ajustes = new Ajuste[]
    {
        // posicion/rotacion del arma respecto al socket (Hand.R): agarre en la mano, canon hacia el frente del avatar
        new Ajuste { clave = "Pistola", tipoAnimador = 0, posicion = new Vector3(0.052f, 0.121f, -0.107f), rotacion = new Vector3(272f, 46f, 290f) },
        new Ajuste { clave = "Rifle", tipoAnimador = 1, posicion = new Vector3(0.059f, 0.18f, -0.035f), rotacion = new Vector3(309f, 19f, 326f) },
        new Ajuste { clave = "Cuchillo", tipoAnimador = 2, posicion = new Vector3(0f, 0.04f, 0f), rotacion = new Vector3(305f, 34f, 315f) },
        new Ajuste { clave = "Machete", tipoAnimador = 2, posicion = new Vector3(0f, 0.04f, 0f), rotacion = new Vector3(300f, 46f, 305f) },
    };

    static readonly int pTipo = Animator.StringToHash("TipoArma");
    static readonly int pAtacar = Animator.StringToHash("Atacar");

    readonly Dictionary<Arma, GameObject> visuales = new Dictionary<Arma, GameObject>(4);
    readonly List<Arma> tmpMuertas = new List<Arma>(4);
    Renderer[] brazos;
    Arma actual;
    GameObject visualActual;
    int capa = -1; bool tieneTipo, tieneAtacar;
    float peso;
    bool brazosOcultos, brazosAplicados;
    bool visualVisible;

    public Arma Equipada { get { return actual; } }

    void Awake()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (camara == null) camara = GetComponent<CamaraJugador>();
        if (socket == null) socket = BuscarSocket();
        if (animator != null)
        {
            capa = animator.GetLayerIndex("Arma");
            foreach (var p in animator.parameters) { if (p.nameHash == pTipo) tieneTipo = true; else if (p.nameHash == pAtacar) tieneAtacar = true; }
        }
        var nombres = new HashSet<string>(piezasBrazo);
        var lista = new List<Renderer>();
        foreach (var r in GetComponentsInChildren<Renderer>(true)) if (nombres.Contains(r.name)) lista.Add(r);
        brazos = lista.ToArray();
        // limpia copias que hubieran quedado guardadas en el socket (el socket solo debe tener lo que crea este componente)
        if (socket != null) for (int i = socket.childCount - 1; i >= 0; i--) if (socket.GetChild(i).name.StartsWith("Visual_")) Destroy(socket.GetChild(i).gameObject);
    }

    Transform BuscarSocket()
    {
        foreach (var t in GetComponentsInChildren<Transform>(true)) if (t.name == nombreSocket) return t;
        // respaldo: si el socket no existe lo crea bajo Hand.R
        foreach (var t in GetComponentsInChildren<Transform>(true))
            if (t.name == "Hand.R") { var go = new GameObject(nombreSocket); go.transform.SetParent(t, false); return go.transform; }
        return null;
    }

    void OnDisable() { Soltar(); }
    void OnDestroy() { Soltar(); }

    void Soltar()
    {
        if (actual != null) actual.AlAtacar -= AlAtacar;
        actual = null;
        if (visualActual != null) visualActual.SetActive(false);
        visualActual = null; visualVisible = false;
    }

    void AlAtacar()
    {
        if (animator != null && tieneAtacar && capa >= 0) animator.SetTrigger(pAtacar);
    }

    Ajuste BuscarAjuste(Arma a)
    {
        foreach (var x in ajustes) if (!string.IsNullOrEmpty(x.clave) && a.name.IndexOf(x.clave, System.StringComparison.OrdinalIgnoreCase) >= 0) return x;
        return null;
    }

    GameObject CrearVisual(Arma a)
    {
        if (socket == null) return null;
        var aj = BuscarAjuste(a);
        var cont = new GameObject("Visual_" + a.name).transform;
        cont.SetParent(socket, false);
        if (aj != null) { cont.localPosition = aj.posicion; cont.localRotation = Quaternion.Euler(aj.rotacion); }
        float esc = aj != null ? aj.escala : 1f;
        Vector3 ls = a.transform.lossyScale, ss = socket.lossyScale;
        cont.localScale = new Vector3(esc * ls.x / Mathf.Max(1e-4f, ss.x), esc * ls.y / Mathf.Max(1e-4f, ss.y), esc * ls.z / Mathf.Max(1e-4f, ss.z));
        Matrix4x4 aLocal = a.transform.worldToLocalMatrix;
        foreach (var mr in a.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (!mr.gameObject.activeSelf) continue;
            if (mr.name.StartsWith("Mano") || mr.name.StartsWith("Brazo")) continue;   // manos/brazos de la vista en primera persona: el avatar pone los suyos
            var mf = mr.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;
            var go = new GameObject(mr.name);
            go.transform.SetParent(cont, false);
            Matrix4x4 m = aLocal * mr.transform.localToWorldMatrix;
            go.transform.localPosition = m.GetColumn(3);
            go.transform.localRotation = m.rotation;
            go.transform.localScale = m.lossyScale;
            go.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
            var nr = go.AddComponent<MeshRenderer>();
            nr.sharedMaterials = mr.sharedMaterials;
            nr.shadowCastingMode = mr.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
        }
        cont.gameObject.SetActive(false);
        return cont.gameObject;
    }

    void Cambiar(Arma nueva)
    {
        if (actual != null) actual.AlAtacar -= AlAtacar;
        if (visualActual != null) visualActual.SetActive(false);
        visualActual = null; visualVisible = false;
        // purga entradas de armas destruidas
        tmpMuertas.Clear(); foreach (var kv in visuales) if (kv.Key == null) tmpMuertas.Add(kv.Key);
        foreach (var k in tmpMuertas) { if (visuales[k] != null) Destroy(visuales[k]); visuales.Remove(k); }
        actual = nueva;
        if (nueva == null) return;
        GameObject v;
        if (!visuales.TryGetValue(nueva, out v) || v == null) { v = CrearVisual(nueva); visuales[nueva] = v; }
        visualActual = v;
        nueva.AlAtacar += AlAtacar;
        var aj = BuscarAjuste(nueva);
        int tipoAnim = aj != null ? aj.tipoAnimador : (nueva.tipo == TipoArma.Cuerpo ? 2 : (nueva.automatica ? 1 : 0));
        if (animator != null && tieneTipo) animator.SetInteger(pTipo, tipoAnim);
    }

    void LateUpdate()
    {
        if (animator == null) return;
        var inv = InventarioArmas.Instancia;
        Arma eq = null;
        if (inv != null && inv.armas != null)
            for (int i = 0; i < inv.armas.Length; i++) { var a = inv.armas[i]; if (a != null && a.equipada && a.gameObject.activeInHierarchy) { eq = a; break; } }
        if (eq != actual) Cambiar(eq);

        bool enCamara = camara == null || camara.ArmaEnCamara;
        bool ver = actual != null && !enCamara && visualActual != null;
        if (ver != visualVisible) { visualVisible = ver; if (visualActual != null) visualActual.SetActive(ver); }

        bool ocultarBrazos = actual != null && enCamara;
        if (!brazosAplicados || ocultarBrazos != brazosOcultos)
        {
            brazosAplicados = true; brazosOcultos = ocultarBrazos;
            var modo = ocultarBrazos ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.On;
            for (int i = 0; i < brazos.Length; i++) if (brazos[i] != null) brazos[i].shadowCastingMode = modo;
        }

        if (capa >= 0)
        {
            peso = Mathf.MoveTowards(peso, actual != null ? 1f : 0f, velocidadCapa * Time.deltaTime);
            animator.SetLayerWeight(capa, peso);
        }
    }
}
