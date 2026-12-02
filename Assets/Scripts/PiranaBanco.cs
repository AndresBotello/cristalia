using System.Collections.Generic;
using UnityEngine;

// Banco de pirañas alienígenas: gestiona el centro del banco, la aleta, las burbujas y las ondas.
public class PiranaBanco : MonoBehaviour
{
    public Transform aleta;
    public ParticleSystem burbujas;            // máx 15 partículas
    public Mesh mallaOnda; public Material matOnda;
    public float velocidadCentro = 0.9f;
    public float radioPaseo = 16f;
    public float distanciaAlerta = 25f;
    public float distanciaAleta = 32f;

    public Vector3 Centro { get; private set; }
    public bool Alertado { get; private set; }

    Vector3 home, destino; float sigDestino, faseAleta, sigOnda; int idxOnda;
    Transform[] ondas; float[] ondaT; MaterialPropertyBlock mpb;
    Vector3 ultimaAleta;

    void Start()
    {
        home = transform.position; Centro = home; destino = home;
        mpb = new MaterialPropertyBlock();
        if (mallaOnda != null && matOnda != null)
        {
            ondas = new Transform[4]; ondaT = new float[4];
            for (int i = 0; i < ondas.Length; i++)
            {
                var g = new GameObject("OndaAgua"); g.transform.SetParent(transform, false);
                g.AddComponent<MeshFilter>().sharedMesh = mallaOnda;
                var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = matOnda; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
                g.SetActive(false); ondas[i] = g.transform; ondaT[i] = -1f;
            }
        }
        if (burbujas != null)
        {
            var m = burbujas.main; m.maxParticles = 15; m.simulationSpace = ParticleSystemSimulationSpace.World;
        }
        if (aleta != null) aleta.SetParent(null, true);
    }

    void OnDestroy() { if (aleta != null) Destroy(aleta.gameObject); }

    void Update()
    {
        float dt = Time.deltaTime;
        var jug = ZonaLago.Jugador;
        // el centro del banco pasea por zonas profundas
        if (Time.time >= sigDestino)
        {
            sigDestino = Time.time + Random.Range(4f, 8f);
            Vector3 p; if (ZonaLago.AguaAleatoria(home, radioPaseo, 1.3f, out p)) destino = p;
        }
        Vector3 d = destino - Centro; d.y = 0;
        Vector3 nuevo = Centro + d.normalized * Mathf.Min(d.magnitude, velocidadCentro * dt);
        if (ZonaLago.Profundidad(nuevo) >= 1.0f) Centro = nuevo;
        Alertado = jug != null && ZonaLago.JugadorEnAgua && Vector3.Distance(new Vector3(jug.position.x, 0, jug.position.z), new Vector3(Centro.x, 0, Centro.z)) < distanciaAlerta;

        bool cerca = jug != null && ZonaLago.JugadorDentro && Vector3.Distance(jug.position, Centro) < distanciaAleta;
        float nivel = ZonaLago.Nivel;

        // aleta que asoma
        faseAleta += dt * 0.9f;
        Vector3 pa = Centro + new Vector3(Mathf.Cos(faseAleta), 0, Mathf.Sin(faseAleta)) * 1.8f; pa.y = nivel + 0.03f;
        if (aleta != null)
        {
            bool ver = cerca && ZonaLago.EnAgua(pa);
            if (aleta.gameObject.activeSelf != ver) aleta.gameObject.SetActive(ver);
            if (ver)
            {
                Vector3 mov = pa - ultimaAleta; mov.y = 0;
                aleta.position = pa;
                if (mov.sqrMagnitude > 1e-6f) aleta.rotation = Quaternion.Slerp(aleta.rotation, Quaternion.LookRotation(mov.normalized), 6f * dt);
                aleta.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(Time.time * 6f));
            }
            ultimaAleta = pa;
        }

        // burbujas
        if (burbujas != null)
        {
            burbujas.transform.position = new Vector3(Centro.x, ZonaLago.Suelo(Centro) + 0.15f, Centro.z);
            var em = burbujas.emission; em.enabled = cerca;
            var m = burbujas.main; m.startLifetime = Mathf.Clamp((nivel - ZonaLago.Suelo(Centro)) / 0.8f, 0.8f, 2.6f);
        }

        // ondas en el agua
        if (ondas != null)
        {
            if (cerca && Time.time >= sigOnda && ZonaLago.EnAgua(pa))
            {
                sigOnda = Time.time + 1.1f;
                int i = idxOnda; idxOnda = (idxOnda + 1) % ondas.Length;
                ondas[i].position = new Vector3(pa.x, nivel + 0.04f, pa.z); ondaT[i] = 0f; ondas[i].gameObject.SetActive(true);
            }
            for (int i = 0; i < ondas.Length; i++)
            {
                if (ondaT[i] < 0f) continue;
                ondaT[i] += dt;
                float k = ondaT[i] / 1.6f;
                if (k >= 1f) { ondaT[i] = -1f; ondas[i].gameObject.SetActive(false); continue; }
                float r = Mathf.Lerp(0.3f, 1.8f, k);
                ondas[i].localScale = new Vector3(r, 1f, r);
                var rd = ondas[i].GetComponent<Renderer>(); rd.GetPropertyBlock(mpb);
                mpb.SetColor("_BaseColor", new Color(0.7f, 0.95f, 1f, 0.45f * (1f - k))); rd.SetPropertyBlock(mpb);
            }
        }
    }
}

