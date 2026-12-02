using UnityEngine;

// Vida generica para enemigos y Jugador.
public class Vida : MonoBehaviour
{
    public float vidaMax = 100f;
    public float vida = 100f;
    public bool esJugador = false;
    public float escudo;               // puntos que absorben daño antes que la vida
    public float escudoMax = 100f;
    public bool destruirAlMorir = true;
    public float regeneracionPorSegundo = 1f;
    public float esperaRegeneracion = 6f;
    [Header("Jefes")]
    public bool invulnerable;          // ignora todo el daño
    public float multiplicadorDanio = 1f;

    public event System.Action<float> AlRecibirDanio;
    public event System.Action<Vida> AlMorir;
    public static event System.Action<Vida, float> AlRecibirDanioGlobal;   // feedback de combate (números, barras de jefe)

    public bool Muerto { get; private set; }
    float ultimoDanio = -999f;
    int esEnem = -1;

    void Awake()
    {
        vida = vidaMax;
    }

    void Update()
    {
        if (esJugador && !Muerto && vida < vidaMax && Time.time - ultimoDanio >= esperaRegeneracion)
            vida = Mathf.Min(vidaMax, vida + regeneracionPorSegundo * Time.deltaTime);
    }

    public void RecibirDanio(float cantidad)
    {
        if (Muerto || cantidad <= 0f || invulnerable) return;
        cantidad *= multiplicadorDanio;
        if (esJugador) cantidad *= Dificultad.DanioRecibido;
        else { if (esEnem < 0) esEnem = EsEnemigo() ? 1 : 0; if (esEnem == 1) cantidad /= Dificultad.VidaEnemigos; }
        if (escudo > 0f)
        {
            float abs = Mathf.Min(escudo, cantidad);
            escudo -= abs; cantidad -= abs; ultimoDanio = Time.time;
            if (cantidad <= 0.001f) return;
        }
        vida = Mathf.Max(0f, vida - cantidad);
        ultimoDanio = Time.time;
        if (AlRecibirDanio != null) AlRecibirDanio(cantidad);
        if (AlRecibirDanioGlobal != null) AlRecibirDanioGlobal(this, cantidad);
        if (esJugador) Entrada.Vibrar(0.3f, 0.45f, Mathf.Lerp(0.12f, 0.3f, Mathf.Clamp01(cantidad / 30f)));
        if (vida <= 0f)
        {
            Muerto = true;
            if (!esJugador && EsEnemigo()) EstadoJuego.enemigosDerrotados++;
            if (AlMorir != null) AlMorir(this);
            if (destruirAlMorir && !esJugador) Destroy(gameObject);
        }
    }

    bool EsEnemigo()
    {
        foreach (var mb in GetComponents<MonoBehaviour>())
        {
            if (mb == null) continue;
            string n = mb.GetType().Name;
            if (n.StartsWith("Acechador") || n.StartsWith("Guardian") || n.StartsWith("JefeSerpiente") || n.StartsWith("SerpienteCristal") || n.StartsWith("Tentaculo") || n.StartsWith("Pirana") || n.StartsWith("Anguila") || n.StartsWith("Medusa") || n.StartsWith("Vigia") || n.StartsWith("Escupidor") || n.StartsWith("Nido")) return true;
        }
        return false;
    }

    public void Revivir()
    {
        Muerto = false;
        escudo = 0f;
        vida = vidaMax;
        ultimoDanio = -999f;
    }
}
