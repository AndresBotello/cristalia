using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

// Ambiente del menu principal: paralaje suave de la camara con el raton, particulas de polvo luminoso y brillo animado del titulo.
public class MenuAmbiente : MonoBehaviour
{
    public Camera camara;
    public TMP_Text titulo;
    public float fuerza = 0.7f;
    Vector3 pos0; Vector2 suave;

    void Start()
    {
        if (camara == null) camara = Camera.main;
        if (camara != null) pos0 = camara.transform.position;
        var go = new GameObject("PolvoMenu");
        go.transform.position = new Vector3(0f, 0f, 14f);
        var ps = EfectosRuntime.Continuo(go.transform, Vector3.zero, new Color(0.5f, 0.9f, 1f, 0.8f), new Color(0.8f, 0.6f, 1f, 0.7f), 14f, 0.16f, 0.35f, 9f, true, 1f);
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(30f, 18f, 12f);
        var m = ps.main; m.gravityModifier = -0.01f; m.maxParticles = 160; m.simulationSpace = ParticleSystemSimulationSpace.Local;
        var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.Local;
        vel.x = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f); vel.y = new ParticleSystem.MinMaxCurve(0.1f, 0.35f); vel.z = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
        ps.Simulate(8f, true, true); ps.Play();
    }

    void Update()
    {
        if (camara != null && Mouse.current != null)
        {
            Vector2 p = Mouse.current.position.ReadValue();
            Vector2 n = new Vector2(p.x / Screen.width - 0.5f, p.y / Screen.height - 0.5f) * 2f;
            suave = Vector2.Lerp(suave, n, 1f - Mathf.Exp(-3f * Time.unscaledDeltaTime));
            camara.transform.position = pos0 + new Vector3(suave.x, suave.y * 0.6f, 0f) * fuerza;
        }
        if (titulo != null)
        {
            float t = Time.unscaledTime * 0.5f;
            Color a = Color.Lerp(new Color(0.75f, 1f, 1f), new Color(0.85f, 0.75f, 1f), 0.5f + 0.5f * Mathf.Sin(t));
            Color b = Color.Lerp(new Color(0.25f, 0.8f, 1f), new Color(0.6f, 0.4f, 1f), 0.5f + 0.5f * Mathf.Sin(t + 1.5f));
            titulo.enableVertexGradient = true;
            titulo.colorGradient = new VertexGradient(a, a, b, b);
        }
    }
}
