using UnityEngine;

public class Botiquin : MonoBehaviour, IInteractuable
{
    public float cura = 40f;
    public float distancia = 3f;
    public string textoAviso = "Pulsa E para recoger el botiquín";
    public Transform visual;

    Transform jugador; Vida vida; bool usado; float fase, y0;

    void Start() { fase = Random.Range(0f, 6.28f); if (visual != null) y0 = visual.localPosition.y; }

    void Update()
    {
        if (usado) return;
        if (visual != null)
        {
            visual.Rotate(0, 40f * Time.deltaTime, 0, Space.World);
            var p = visual.localPosition; p.y = y0 + Mathf.Sin(Time.time * 1.6f + fase) * 0.06f; visual.localPosition = p;
        }
        if (jugador == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player"); if (p == null) return;
            jugador = p.transform; vida = p.GetComponent<Vida>();
        }
        float d = Vector3.Distance(jugador.position + Vector3.up * 1f, transform.position);
        if (d < distancia) AvisoUI.Pedir(this, textoAviso, d);
    }

    public void Interactuar()
    {
        if (usado || vida == null) return;
        var inv = InventarioArmas.Instancia;
        if (vida.vida >= vida.vidaMax - 0.5f) { if (inv != null) inv.Mensaje("Tu salud ya está completa", 1.5f); return; }
        usado = true;
        vida.vida = Mathf.Min(vida.vidaMax, vida.vida + cura);
        if (inv != null) inv.Mensaje("+" + Mathf.RoundToInt(cura) + " vida", 2f);
        AudioMundo.Curar();
        Destroy(gameObject);
    }
}
