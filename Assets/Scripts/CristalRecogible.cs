using UnityEngine;

public class CristalRecogible : MonoBehaviour
{
    public GameObject raiz;
    public Color color = Color.cyan;
    public static System.Action AlRecoger;
    bool recogido;
    string id;

    GameObject Raiz() { return raiz != null ? raiz : transform.parent.gameObject; }

    void Start()
    {
        var g = Raiz(); var p = g.transform.position;
        id = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name + "|" + g.name + "|" + p.x.ToString("F1") + "|" + p.y.ToString("F1") + "|" + p.z.ToString("F1");
        if (EstadoJuego.cristalesRecogidos.Contains(id)) { recogido = true; Destroy(g); }
    }

    void OnTriggerEnter(Collider otro)
    {
        if (recogido) return;
        if (!otro.CompareTag("Player")) return;
        recogido = true;
        AudioMundo.Cristal();
        Entrada.Vibrar(0.1f, 0.5f, 0.12f);
        if (id != null) EstadoJuego.cristalesRecogidos.Add(id);
        if (AlRecoger != null) AlRecoger();
        CrearEfecto(transform.position);
        if (ContadorCristales.Instancia != null) ContadorCristales.Instancia.Sumar();
        Destroy(raiz != null ? raiz : transform.parent.gameObject);
    }

    void CrearEfecto(Vector3 pos)
    {
        var go = new GameObject("EfectoCristal");
        go.transform.position = pos;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop();
        var main = ps.main;
        main.duration = 1f; main.loop = false;
        main.startLifetime = 0.8f; main.startSpeed = 4f; main.startSize = 0.18f;
        main.startColor = color; main.gravityModifier = 0.3f;
        var em = ps.emission; em.rateOverTime = 0;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, 30) });
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.3f;
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var rend = go.GetComponent<ParticleSystemRenderer>();
        var sombra = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (sombra == null) sombra = Shader.Find("Sprites/Default");
        var m = new Material(sombra);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color * 2f);
        m.color = color * 2f;
        rend.material = m;
        ps.Play();
        var luz = new GameObject("DestelloLuz"); luz.transform.position = pos;
        var l = luz.AddComponent<Light>(); l.type = LightType.Point; l.color = color; l.intensity = 3f; l.range = 6f;
        Destroy(luz, 0.2f);
        Destroy(go, 2f);
    }
}
