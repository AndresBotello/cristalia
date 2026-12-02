using UnityEngine;

// Zona de collider aparte (grietas del lomo): multiplica el daño recibido.
public class PuntoDebil : MonoBehaviour
{
    public float multiplicador = 1.5f;
    public static event System.Action<Vector3> AlGolpear;

    // Devuelve el multiplicador a aplicar al daño de un impacto sobre 'c'.
    public static float Multiplicador(Collider c, Vector3 punto)
    {
        if (c == null) return 1f;
        var p = c.GetComponent<PuntoDebil>();
        if (p == null) return 1f;
        if (AlGolpear != null) AlGolpear(punto);
        return p.multiplicador;
    }
}
