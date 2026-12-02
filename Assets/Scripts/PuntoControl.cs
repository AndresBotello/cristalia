using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Baliza de punto de control: al acercarte guarda el progreso, te cura y será tu punto de reaparición.
public class PuntoControl : MonoBehaviour
{
    public static bool TieneActual;
    public static Vector3 Pos;
    public static float Yaw;
    public static bool moverAlCargar;
    static PuntoControl activo;

    Transform jug; Vida vJug; Material mat;
    static readonly Color apagado = new Color(0.1f, 0.5f, 0.55f), encendido = new Color(0.4f, 1f, 0.5f);

    public static void Fijar(Vector3 p, float yaw) { TieneActual = true; Pos = p; Yaw = yaw; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar() { TieneActual = false; moverAlCargar = false; activo = null; }

    public static PuntoControl Crear(Vector3 pos, string nombre)
    {
        var g = new GameObject(nombre);
        g.transform.position = pos;
        var pc = g.AddComponent<PuntoControl>();
        pc.Construir();
        return pc;
    }

    void Construir()
    {
        mat = EfectosRuntime.MatLit(apagado, 0.3f, 0f, apagado, 1.5f);
        var disco = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Destroy(disco.GetComponent<Collider>());
        disco.transform.SetParent(transform, false); disco.transform.localPosition = new Vector3(0, 0.05f, 0); disco.transform.localScale = new Vector3(2.4f, 0.05f, 2.4f);
        disco.GetComponent<Renderer>().sharedMaterial = mat;
        var pilar = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(pilar.GetComponent<Collider>());
        pilar.transform.SetParent(transform, false); pilar.transform.localPosition = new Vector3(0, 0.9f, 0); pilar.transform.localScale = new Vector3(0.25f, 1.8f, 0.25f);
        pilar.GetComponent<Renderer>().sharedMaterial = mat;
        pilar.transform.localScale = new Vector3(0.3f, 3.2f, 0.3f); pilar.transform.localPosition = new Vector3(0, 1.6f, 0);
        Poner(false);
    }

    void Poner(bool on)
    {
        Color c = on ? encendido : apagado;
        mat.SetColor("_BaseColor", c); mat.SetColor("_EmissionColor", c * (on ? 2.5f : 1.2f));
    }

    void Update()
    {
        if (jug == null) { jug = EnemigosUtil.BuscarJugador(out vJug); if (jug == null) return; }
        if (vJug != null && vJug.Muerto) return;
        Vector3 d = jug.position - transform.position;
        if (new Vector2(d.x, d.z).magnitude < 3.3f && Mathf.Abs(d.y) < 3f && activo != this) Activar();
    }

    void Activar()
    {
        if (activo != null) activo.Poner(false);
        activo = this; Poner(true);
        Vector3 p = transform.position + Vector3.up * 0.2f;
        Fijar(p, jug.eulerAngles.y);
        if (vJug != null) { vJug.vida = vJug.vidaMax; }
        Guardado.Guardar();
        EfectosRuntime.Rafaga(transform.position + Vector3.up * 1f, encendido, new Color(1, 1, 1, 0), 30, 0.2f, 4f, 0.8f, true);
        if (InventarioArmas.Instancia != null) InventarioArmas.Instancia.Mensaje("Punto de control guardado. Vida restaurada.", 3f);
    }
}

// Crea las balizas en SampleScene (junto a la nave y a cada obelisco) y, si se cargó una partida, coloca al Jugador.
public class PuntosControlMundo : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Iniciar() { SceneManager.sceneLoaded -= AlCargar; SceneManager.sceneLoaded += AlCargar; Crear(SceneManager.GetActiveScene()); }
    static void AlCargar(Scene s, LoadSceneMode m) { Crear(s); }
    static void Crear(Scene s)
    {
        if (s.name != "SampleScene") return;
        if (FindFirstObjectByType<PuntosControlMundo>() != null) return;
        new GameObject("PuntosControl").AddComponent<PuntosControlMundo>();
    }

    IEnumerator Start()
    {
        yield return null; yield return null;
        var t = Terrain.activeTerrain;
        float Suelo(Vector3 p) { return t != null ? t.SampleHeight(p) + t.transform.position.y : p.y; }
        int n = 0;
        foreach (var s in FindObjectsOfType<SalidaNivel>())
        {
            Vector3 p = s.transform.position + new Vector3(4f, 0, 2f); p.y = Suelo(p);
            PuntoControl.Crear(p, "PuntoControl_Nave").transform.SetParent(transform, true); n++;
        }
        foreach (var o in FindObjectsOfType<Obelisco>())
        {
            Vector3 hacia = (Vector3.zero - o.transform.position); hacia.y = 0; hacia.Normalize();
            Vector3 p = o.transform.position + hacia * 5f; p.y = Suelo(p);
            PuntoControl.Crear(p, "PuntoControl_" + o.name).transform.SetParent(transform, true); n++;
        }
        var altar = FindFirstObjectByType<AltarOfrenda>();
        if (altar != null)
        {
            Vector3 hacia = Vector3.zero - altar.transform.position; hacia.y = 0; hacia.Normalize();
            Vector3 p = altar.transform.position + hacia * 7f; p.y = Suelo(p);
            PuntoControl.Crear(p, "PuntoControl_Altar").transform.SetParent(transform, true); n++;
        }
        if (PuntoControl.moverAlCargar)
        {
            PuntoControl.moverAlCargar = false;
            yield return null;
            var jug = GameObject.FindGameObjectWithTag("Player");
            if (jug != null)
            {
                var c = jug.GetComponent<JugadorControl>();
                if (c != null) c.Teletransportar(PuntoControl.Pos, PuntoControl.Yaw);
                else jug.transform.SetPositionAndRotation(PuntoControl.Pos, Quaternion.Euler(0, PuntoControl.Yaw, 0));
            }
        }
    }
}
