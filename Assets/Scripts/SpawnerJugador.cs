using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Pone en la escena al personaje elegido en el menu (SeleccionPersonaje): instancia el prefab (Jugador = Jesus, Jugador2 = Betsy, Jugador3 = Andres)
// y elimina el Jugador colocado a mano, para que nunca haya dos. Se ejecuta antes que todo lo demas.
//  - El nuevo Jugador se coloca solo: AparicionJugador (en el prefab) lo lleva a Spawn_Inicio o Spawn_Portal; si la escena no
//    tiene puntos de aparicion se usa la posicion del Jugador colocado a mano.
//  - Lo que el Jugador de la escena tenia de mas que los prefabs (p. ej. Vida o la Linterna de SampleScene) pasa al nuevo.
//  - Las referencias guardadas en la escena hacia el Jugador antiguo (cristales, criaturas, UI...) se redirigen al nuevo.
[DefaultExecutionOrder(-10000)]
public class SpawnerJugador : MonoBehaviour
{
    public GameObject prefabJesus;
    public GameObject prefabBetsy;
    public GameObject prefabAndres;
    [Tooltip("Jugador colocado a mano en la escena. Si se deja vacio se busca el que tenga JugadorControl.")]
    public GameObject jugadorColocado;

    public static GameObject Actual { get; private set; }

    static readonly Dictionary<Type, FieldInfo[]> cacheCampos = new Dictionary<Type, FieldInfo[]>();

    void Awake()
    {
        int sel = SeleccionPersonaje.Indice;
        var elegido = sel == 2 ? prefabAndres : (sel == 1 ? prefabBetsy : prefabJesus);
        if (elegido == null) elegido = prefabJesus != null ? prefabJesus : prefabBetsy;

        GameObject viejo = jugadorColocado;
        if (viejo == null)
        {
            foreach (var c in FindObjectsByType<JugadorControl>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (c.gameObject.scene == gameObject.scene) { viejo = c.gameObject; break; }
        }

        if (elegido == null) { Debug.LogWarning("SpawnerJugador: faltan los prefabs del jugador; se deja el Jugador de la escena."); return; }

        Vector3 pos = viejo != null ? viejo.transform.position : Vector3.zero;
        Quaternion rot = viejo != null ? viejo.transform.rotation : Quaternion.identity;
        if (viejo != null) viejo.SetActive(false);     // antes de que se despierte (evita su camara, su AudioListener y su AparicionJugador)

        var nuevo = Instantiate(elegido, pos, rot);
        nuevo.name = "Jugador";
        if (nuevo.scene != gameObject.scene) SceneManager.MoveGameObjectToScene(nuevo, gameObject.scene);
        Actual = nuevo;

        if (viejo != null)
        {
            var mapa = new Dictionary<Object, Object>();
            TraspasarExtras(viejo, nuevo);
            ConstruirMapa(viejo.transform, nuevo.transform, mapa);
            RedirigirReferencias(viejo, mapa);
            Destroy(viejo);
        }
    }

    // ---- Lo que tenia el Jugador de la escena y no esta en el prefab (componentes e hijos) ----
    static void TraspasarExtras(GameObject viejo, GameObject nuevo)
    {
        foreach (var c in viejo.GetComponents<Component>())
        {
            if (c == null || c is Transform) continue;
            var tipo = c.GetType();
            if (nuevo.GetComponent(tipo) != null) continue;
            var copia = nuevo.AddComponent(tipo);
            if (c is MonoBehaviour) JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(c), copia);
        }
        MoverHijosNuevos(viejo.transform, nuevo.transform, viejo.transform, nuevo.transform);
    }

    static void MoverHijosNuevos(Transform viejoRaiz, Transform nuevoRaiz, Transform pv, Transform pn)
    {
        for (int i = pv.childCount - 1; i >= 0; i--)
        {
            var hv = pv.GetChild(i);
            if (hv.name == "Personaje") continue;                      // el modelo es distinto en cada personaje
            var hn = pn.Find(hv.name);
            if (hn == null)
            {
                Vector3 lp = hv.localPosition; Quaternion lr = hv.localRotation; Vector3 ls = hv.localScale;
                hv.SetParent(pn, false);
                hv.localPosition = lp; hv.localRotation = lr; hv.localScale = ls;
            }
            else MoverHijosNuevos(viejoRaiz, nuevoRaiz, hv, hn);
        }
    }

    // ---- Correspondencia viejo -> nuevo (por ruta y tipo) ----
    static void ConstruirMapa(Transform viejo, Transform nuevo, Dictionary<Object, Object> mapa)
    {
        mapa[viejo] = nuevo; mapa[viejo.gameObject] = nuevo.gameObject;
        foreach (var c in viejo.GetComponents<Component>())
        {
            if (c == null || c is Transform) continue;
            var cn = nuevo.GetComponent(c.GetType());
            if (cn != null) mapa[c] = cn;
        }
        for (int i = 0; i < viejo.childCount; i++)
        {
            var hv = viejo.GetChild(i);
            var hn = nuevo.Find(hv.name);
            if (hn != null && hn.parent == nuevo) ConstruirMapa(hv, hn, mapa);
        }
    }

    // ---- Corrige referencias serializadas (publicas o [SerializeField]) que apuntaban al Jugador antiguo ----
    static void RedirigirReferencias(GameObject viejo, Dictionary<Object, Object> mapa)
    {
        var ensamblado = typeof(SpawnerJugador).Assembly;
        foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (mb == null || mb.GetType().Assembly != ensamblado) continue;
            if (mb.transform.IsChildOf(viejo.transform)) continue;
            foreach (var f in CamposObjeto(mb.GetType()))
            {
                var valor = f.GetValue(mb);
                if (valor == null) continue;
                var uo = valor as Object;
                if (uo != null)
                {
                    Object nv;
                    if (mapa.TryGetValue(uo, out nv) && f.FieldType.IsAssignableFrom(nv.GetType())) f.SetValue(mb, nv);
                }
                else if (valor is IList)
                {
                    var lista = (IList)valor;
                    for (int i = 0; i < lista.Count; i++)
                    {
                        var e = lista[i] as Object; Object nv;
                        if (e != null && mapa.TryGetValue(e, out nv)) { try { lista[i] = nv; } catch (ArrayTypeMismatchException) { } catch (InvalidCastException) { } }
                    }
                }
            }
        }
    }

    static FieldInfo[] CamposObjeto(Type tipo)
    {
        FieldInfo[] r;
        if (cacheCampos.TryGetValue(tipo, out r)) return r;
        var lista = new List<FieldInfo>();
        for (var t = tipo; t != null && t != typeof(MonoBehaviour) && t != typeof(object); t = t.BaseType)
        {
            foreach (var f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            {
                if (f.IsNotSerialized || f.IsStatic) continue;
                if (!f.IsPublic && f.GetCustomAttribute<SerializeField>() == null) continue;
                var ft = f.FieldType;
                bool objeto = typeof(Object).IsAssignableFrom(ft);
                bool coleccion = false;
                if (ft.IsArray) coleccion = typeof(Object).IsAssignableFrom(ft.GetElementType());
                else if (ft.IsGenericType && ft.GetGenericTypeDefinition() == typeof(List<>)) coleccion = typeof(Object).IsAssignableFrom(ft.GetGenericArguments()[0]);
                if (objeto || coleccion) lista.Add(f);
            }
        }
        r = lista.ToArray();
        cacheCampos[tipo] = r;
        return r;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar() { Actual = null; cacheCampos.Clear(); }
}
