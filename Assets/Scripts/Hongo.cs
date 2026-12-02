using UnityEngine;

public class Hongo : MonoBehaviour
{
    public Transform sombrero;
    public Renderer rendSombrero;
    public ParticleSystem esporas;
    public Color emision = Color.black;
    public float radioEsporas = 6f;

    Vector3 escBase; float vel, fase; MaterialPropertyBlock mpb; Transform jug;

    void Start()
    {
        escBase = sombrero.localScale; vel = Random.Range(0.5f, 1.4f); fase = Random.Range(0f, 6.28f);
        mpb = new MaterialPropertyBlock();
    }

    void Update()
    {
        float s = Mathf.Sin(Time.time * vel + fase);
        sombrero.localScale = new Vector3(escBase.x * (1f + 0.05f * s), escBase.y * (1f - 0.08f * s), escBase.z * (1f + 0.05f * s));
        if (rendSombrero != null)
        {
            rendSombrero.GetPropertyBlock(mpb);
            mpb.SetColor("_EmissionColor", emision * (0.75f + 0.25f * s));
            rendSombrero.SetPropertyBlock(mpb);
        }
        if (jug == null) { var p = GameObject.FindGameObjectWithTag("Player"); if (p != null) jug = p.transform; return; }
        bool cerca = (jug.position - transform.position).sqrMagnitude < radioEsporas * radioEsporas;
        if (esporas != null)
        {
            var em = esporas.emission; em.enabled = cerca;
            if (cerca && !esporas.isPlaying) esporas.Play();
        }
    }
}
