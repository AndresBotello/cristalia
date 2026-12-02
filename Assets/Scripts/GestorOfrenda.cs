using UnityEngine;

// Coloca el altar en el mapa y hace caer la llave de cristal cuando muere el Guardián.
public class GestorOfrenda : MonoBehaviour
{
    public Vector2 posicionAltar = new Vector2(66f, 10f);
    AltarOfrenda altar;

    void OnEnable() { Guardian.AlMorirGuardian += AlMorirGuardian; }
    void OnDisable() { Guardian.AlMorirGuardian -= AlMorirGuardian; }

    static float Suelo(float x, float z)
    {
        var t = Terrain.activeTerrain;
        return t == null ? 0f : t.SampleHeight(new Vector3(x, 0f, z)) + t.transform.position.y;
    }

    void Start()
    {
        Vector3 pa = new Vector3(posicionAltar.x, Suelo(posicionAltar.x, posicionAltar.y), posicionAltar.y);
        altar = AltarOfrenda.Crear(pa);
        // partida anterior sin llave (Guardián ya derrotado): la deja junto al altar
        if (EstadoJuego.guardianDerrotado && !EstadoJuego.llaveSoltada)
        {
            Vector3 q = pa + new Vector3(-4.2f, 0f, 0f); q.y = Suelo(q.x, q.z);
            EstadoJuego.llaveSoltada = true; EstadoJuego.posLlave = q;
        }
        if (EstadoJuego.guardianDerrotado && EstadoJuego.llaveSoltada && !EstadoJuego.llaveRecogida && !EstadoJuego.ofrendaHecha)
            LlaveCristal.Crear(EstadoJuego.posLlave, false);
    }

    void AlMorirGuardian(Vector3 p)
    {
        if (EstadoJuego.llaveSoltada) return;
        Vector3 s = new Vector3(p.x, Mathf.Max(Suelo(p.x, p.z), 2.6f), p.z);
        EstadoJuego.llaveSoltada = true; EstadoJuego.posLlave = s;
        LlaveCristal.Crear(s, true);
        var gs = GetComponent<GestorSerpiente>();
        if (gs != null) gs.Anunciar("¡EL GUARDIÁN HA CAÍDO!", "Recoge la llave de cristal, activa los 3 obeliscos y colócala en el altar.", 7f);
        var inv = InventarioArmas.Instancia;
        if (inv != null) inv.Mensaje("El Guardián ha soltado una llave de cristal. Recógela.", 5f);
    }
}
