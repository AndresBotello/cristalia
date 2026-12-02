using UnityEngine;

public class Geiser : MonoBehaviour
{
    public ParticleSystem vapor;
    public float intervaloMin = 6f;
    public float intervaloMax = 10f;
    public float duracionChorro = 2f;
    public float alturaChorro = 10f;
    public float impulso = 12f;
    public float radioEmpuje = 1.6f;
    float proxEmpuje;
    Transform jug;
    float proximo;
    float finChorro;
    bool activo;

    void Start()
    {
        proximo = Time.time + Random.Range(0f, intervaloMax);
        Ajustar(false);
    }

    void Update()
    {
        if (activo) Empujar();
        if (!activo && Time.time >= proximo)
        {
            activo = true; finChorro = Time.time + duracionChorro; Ajustar(true);
        }
        else if (activo && Time.time >= finChorro)
        {
            activo = false; proximo = Time.time + Random.Range(intervaloMin, intervaloMax); Ajustar(false);
        }
    }

    void Empujar()
    {
        if (jug == null) { var p = GameObject.FindGameObjectWithTag("Player"); if (p == null) return; jug = p.transform; }
        Vector3 d = jug.position - transform.position; float h = new Vector2(d.x, d.z).magnitude;
        if (h < radioEmpuje && d.y > -0.6f && d.y < 3f && Time.time > proxEmpuje)
        {
            var c = jug.GetComponent<JugadorControl>(); if (c != null) { c.Lanzar(impulso); proxEmpuje = Time.time + 1.2f; }
        }
    }

    void Ajustar(bool chorro)
    {
        if (vapor == null) return;
        var main = vapor.main; main.maxParticles = 25;
        var em = vapor.emission;
        if (chorro)
        {
            float vida = 1.25f;
            main.startLifetime = vida;
            main.startSpeed = alturaChorro / vida;
            main.startSize = new ParticleSystem.MinMaxCurve(1.0f, 2.0f);
            em.rateOverTime = 20f;
            var sh = vapor.shape; sh.angle = 4f;
        }
        else
        {
            main.startLifetime = 2f;
            main.startSpeed = 0.8f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.5f, 1f);
            em.rateOverTime = 3f;
            var sh = vapor.shape; sh.angle = 12f;
        }
    }
}
