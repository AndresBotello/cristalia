using UnityEngine;

public class CristalVivo : MonoBehaviour
{
    public float distanciaActivacion = 6f;
    public float emisionCerca = 3f;
    public float amplitudPulso = 0.3f;
    public float velocidadPulso;
    public float fase;
    public float intensidadLuzBase = 0.4f;
    public float intensidadLuzCerca = 2.5f;
    public Transform jugador;
    Renderer[] rends;
    Light luz;
    MaterialPropertyBlock mpb;
    float cerca;

    void Start()
    {
        rends = GetComponentsInChildren<Renderer>();
        mpb = new MaterialPropertyBlock();
        if (velocidadPulso <= 0f) velocidadPulso = Random.Range(0.6f, 2.2f);
        if (fase == 0f) fase = Random.Range(0f, 6.283f);
        if (jugador == null) { var j = GameObject.Find("Jugador"); if (j != null) jugador = j.transform; }
        luz = GetComponentInChildren<Light>();
        if (luz == null)
        {
            var go = new GameObject("LuzCristal");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = Vector3.up * 0.8f;
            luz = go.AddComponent<Light>();
            luz.type = LightType.Point; luz.range = 5f; luz.shadows = LightShadows.None;
            var r0 = rends.Length > 0 ? rends[0].sharedMaterial : null;
            luz.color = r0 != null && r0.HasProperty("_BaseColor") ? r0.GetColor("_BaseColor") : Color.cyan;
        }
        luz.intensity = intensidadLuzBase;
    }

    void Update()
    {
        bool dentro = jugador != null && Vector3.Distance(jugador.position, transform.position) < distanciaActivacion;
        cerca = Mathf.MoveTowards(cerca, dentro ? 1f : 0f, Time.deltaTime * 4f);
        float pulso = 1f + Mathf.Sin(Time.time * velocidadPulso + fase) * amplitudPulso;
        foreach (var r in rends)
        {
            var m = r.sharedMaterial;
            if (m == null || !m.HasProperty("_EmissionColor")) continue;
            Color baseEm = m.GetColor("_EmissionColor") * pulso;
            Color tinte = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white;
            Color objetivo = tinte * emisionCerca;
            r.GetPropertyBlock(mpb);
            mpb.SetColor("_EmissionColor", Color.Lerp(baseEm, objetivo, cerca));
            r.SetPropertyBlock(mpb);
        }
        if (luz != null) luz.intensity = Mathf.Lerp(intensidadLuzBase * pulso, intensidadLuzCerca, cerca);
    }
}
