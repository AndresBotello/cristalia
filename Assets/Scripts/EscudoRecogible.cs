using UnityEngine;
using UnityEngine.UI;

// Escudo recogible con E (como el botiquín): absorbe daño antes que la vida.
public class EscudoRecogible : MonoBehaviour, IInteractuable
{
    public float valor = 50f;
    public float distancia = 3f;
    public string textoAviso = "Pulsa E para recoger el escudo";
    public Transform visual;

    Transform jugador; Vida vida; bool usado; float fase, y0;

    void Start() { fase = Random.Range(0f, 6.28f); if (visual != null) y0 = visual.localPosition.y; }

    void Update()
    {
        if (usado) return;
        if (visual != null)
        {
            visual.Rotate(0, 45f * Time.deltaTime, 0, Space.World);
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
        if (vida.escudo >= vida.escudoMax - 0.5f) { if (inv != null) inv.Mensaje("Tu escudo ya está al máximo", 1.5f); return; }
        usado = true;
        vida.escudo = Mathf.Min(vida.escudoMax, vida.escudo + valor);
        if (inv != null) inv.Mensaje("+" + Mathf.RoundToInt(valor) + " escudo", 2f);
        AudioMundo.Recoger();
        Destroy(gameObject);
    }
}

// Texto pequeño con el escudo actual del Jugador (solo si tiene).
public class EscudoHUD : MonoBehaviour
{
    public Text texto;
    Vida vj;

    void Update()
    {
        if (texto == null) return;
        if (vj == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player"); if (p != null) vj = p.GetComponent<Vida>();
            if (vj == null) return;
        }
        bool hay = vj.escudo > 0.5f;
        if (texto.gameObject.activeSelf != hay) texto.gameObject.SetActive(hay);
        if (hay) texto.text = "Escudo: " + Mathf.CeilToInt(vj.escudo);
    }
}
