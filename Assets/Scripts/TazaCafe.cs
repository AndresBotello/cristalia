using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class TazaCafe : MonoBehaviour
{
    public enum Est { Mostrador, Mano, Dejada, Desvaneciendo }
    public Est Estado { get; private set; }
    public Cafeteria Origen { get; private set; }
    public static TazaCafe EnMano;

    [Header("Partes")]
    public Transform cafe;
    public ParticleSystem vapor;
    public GameObject mano;
    public TMP_Text[] textos;
    public Renderer[] renders;

    [Header("Geometria")]
    public float altoTaza = 0.22f;
    public float rBase = 0.07f;
    public float rTope = 0.105f;
    public float grosor = 0.007f;

    [Header("Poses (camara)")]
    public Vector3 posMano = new Vector3(0.3f, -0.3f, 0.52f);
    public Vector3 rotMano = new Vector3(8f, -25f, 10f);
    public Vector3 posSorbo = new Vector3(0.04f, -0.18f, 0.3f);
    public Vector3 rotSorbo = new Vector3(-35f, -10f, 0f);

    int sorbos;
    float nivel = 1f;
    bool bebiendo, primerSorbo = true;
    Transform cam;

    static bool boostActivo;
    static float finBoost;

    public void IniciarEnMostrador(Cafeteria origen)
    {
        Origen = origen;
        Estado = Est.Mostrador;
        nivel = 1f; sorbos = 0;
        if (mano != null) mano.SetActive(false);
        ActualizarCafe();
        if (vapor != null) vapor.Play();
    }

    public void TomarEnMano(Transform camara)
    {
        if (EnMano != null) return;
        EnMano = this;
        Estado = Est.Mano;
        cam = camara;
        transform.SetParent(camara, false);
        transform.localPosition = posMano;
        transform.localRotation = Quaternion.Euler(rotMano);
        if (mano != null) mano.SetActive(true);
        foreach (var r in renders) if (r != null) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    public void DejarEn(Vector3 pos, Quaternion rot)
    {
        if (EnMano == this) EnMano = null;
        Estado = Est.Dejada;
        transform.SetParent(null, true);
        transform.position = pos;
        transform.rotation = rot;
        if (mano != null) mano.SetActive(false);
        foreach (var r in renders) if (r != null) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
    }

    void Update()
    {
        if (Pausa.EnPausa) return;
        if (Estado != Est.Mano) return;
        if (!bebiendo && Entrada.ApuntarPulsado && !CamaraJugador.ArmaFuegoEquipada)
        {
            if (nivel > 0.01f) StartCoroutine(Sorbo());
            else Cafeteria.Mensaje("Ya no queda tinto", 1.5f);
        }
        if (Entrada.Soltar && !bebiendo) Soltar();
    }

    IEnumerator Sorbo()
    {
        bebiendo = true;
        Cafeteria.Mensaje("Das un sorbo…", 0.9f);
        float dur = 0.6f, t = 0f;
        float n0 = nivel, n1 = Mathf.Max(0f, nivel - 0.25f);
        Quaternion q0 = Quaternion.Euler(rotMano), q1 = Quaternion.Euler(rotSorbo);
        bool emitido = false;
        while (t < dur)
        {
            t += Time.deltaTime;
            float p = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / dur));
            transform.localPosition = Vector3.Lerp(posMano, posSorbo, p);
            transform.localRotation = Quaternion.Slerp(q0, q1, p);
            nivel = Mathf.Lerp(n0, n1, Mathf.SmoothStep(0f, 1f, t / dur));
            ActualizarCafe();
            if (!emitido && t > dur * 0.5f) { emitido = true; if (vapor != null && n1 > 0.01f) vapor.Emit(6); }
            yield return null;
        }
        transform.localPosition = posMano;
        transform.localRotation = q0;
        nivel = n1; sorbos++;
        ActualizarCafe();

        if (primerSorbo)
        {
            primerSorbo = false;
            var jc = FindFirstObjectByType<JugadorControl>();
            if (jc != null) IniciarBoost(jc);
            Cafeteria.Mensaje("Energía del café", 2.5f);
        }
        if (sorbos >= 4 || nivel <= 0.01f)
        {
            nivel = 0f;
            ActualizarCafe();
            if (vapor != null) vapor.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            Cafeteria.Mensaje("Ya no queda tinto", 2.5f);
        }
        bebiendo = false;
    }

    void IniciarBoost(JugadorControl jc)
    {
        finBoost = Time.time + 20f;
        if (!boostActivo) jc.StartCoroutine(Boost(jc));
    }

    static IEnumerator Boost(JugadorControl jc)
    {
        boostActivo = true;
        float v0 = jc.velocidad, v1 = jc.velocidadCorrer;
        jc.velocidad = v0 * 1.15f; jc.velocidadCorrer = v1 * 1.15f;
        while (Time.time < finBoost && jc != null) yield return null;
        if (jc != null) { jc.velocidad = v0; jc.velocidadCorrer = v1; }
        boostActivo = false;
    }

    void ActualizarCafe()
    {
        if (cafe == null) return;
        if (nivel <= 0.001f) { cafe.gameObject.SetActive(false); return; }
        cafe.gameObject.SetActive(true);
        float y = 0.03f + (altoTaza - 0.055f) * nivel;
        float radio = rBase - grosor + (rTope - rBase) * (y / altoTaza) - 0.004f;
        cafe.localPosition = new Vector3(0f, y, 0f);
        cafe.localScale = new Vector3(radio * 2f, 0.0015f, radio * 2f);
    }

    void Soltar()
    {
        Vector3 pos; Quaternion rot;
        if (BuscarSuperficie(out pos, out rot)) DejarEn(pos, rot);
        else Desvanecer();
    }

    bool BuscarSuperficie(out Vector3 pos, out Quaternion rot)
    {
        pos = Vector3.zero; rot = Quaternion.identity;
        var jug = cam != null ? cam.root : null;
        if (jug == null) return false;
        Vector3 pj = jug.position;
        float mejor = 2.6f; bool hallado = false;
        Quaternion mirar = Quaternion.Euler(0, jug.eulerAngles.y + 180f, 0);
        foreach (var caf in FindObjectsByType<Cafeteria>(FindObjectsSortMode.None))
        {
            if (caf.mostrador != null)
            {
                var col = caf.mostrador.GetComponent<Collider>();
                if (col != null)
                {
                    float top = col.bounds.max.y;
                    Vector3 p = col.ClosestPoint(new Vector3(pj.x, top, pj.z)); p.y = top;
                    float d = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(pj.x, pj.z));
                    if (d < mejor)
                    {
                        mejor = d; hallado = true;
                        Vector3 c = col.bounds.center; c.y = top;
                        pos = Vector3.MoveTowards(p, c, 0.25f); pos.y = top;
                        rot = caf.transform.rotation;
                    }
                }
            }
            var mesas = caf.transform.Find("Mesas");
            if (mesas == null) continue;
            foreach (Transform m in mesas)
            {
                var tab = m.Find("Tablero"); if (tab == null) continue;
                var rend = tab.GetComponent<Renderer>(); if (rend == null) continue;
                Vector3 c = rend.bounds.center; float top = rend.bounds.max.y;
                float d = Vector2.Distance(new Vector2(c.x, c.z), new Vector2(pj.x, pj.z)) - rend.bounds.extents.x;
                if (d < mejor)
                {
                    mejor = d; hallado = true;
                    Vector3 h = new Vector3(pj.x - c.x, 0, pj.z - c.z);
                    pos = c + (h.sqrMagnitude > 0.001f ? h.normalized : Vector3.zero) * 0.25f; pos.y = top;
                    rot = mirar;
                }
            }
        }
        return hallado;
    }

    void Desvanecer()
    {
        if (EnMano == this) EnMano = null;
        Estado = Est.Desvaneciendo;
        Vector3 f = cam != null ? cam.forward : transform.forward; f.y = 0f; f.Normalize();
        Vector3 basePos = (cam != null ? cam.root.position : transform.position) + f * 0.9f;
        RaycastHit h;
        Vector3 pos = basePos;
        if (Physics.Raycast(basePos + Vector3.up * 2f, Vector3.down, out h, 5f, ~0, QueryTriggerInteraction.Ignore)) pos = h.point;
        transform.SetParent(null, true);
        transform.position = pos;
        transform.rotation = Quaternion.Euler(0, cam != null ? cam.root.eulerAngles.y + 180f : 0f, 0);
        if (mano != null) mano.SetActive(false);
        if (vapor != null) vapor.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        StartCoroutine(Fundir());
    }

    static void HacerTransparente(Material m)
    {
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
        m.SetFloat("_SrcBlend", 5f); m.SetFloat("_DstBlend", 10f); m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetOverrideTag("RenderType", "Transparent");
        m.renderQueue = 3000;
    }

    IEnumerator Fundir()
    {
        var mats = new System.Collections.Generic.List<Material>();
        foreach (var r in renders) if (r != null && r.gameObject.activeInHierarchy) foreach (var m in r.materials) { HacerTransparente(m); mats.Add(m); }
        var colores = new Color[mats.Count];
        for (int i = 0; i < mats.Count; i++) colores[i] = mats[i].HasProperty("_BaseColor") ? mats[i].GetColor("_BaseColor") : Color.white;
        float t = 0f;
        while (t < 2f)
        {
            t += Time.deltaTime;
            float a = 1f - Mathf.Clamp01(t / 2f);
            for (int i = 0; i < mats.Count; i++) { var c = colores[i]; c.a = a; mats[i].SetColor("_BaseColor", c); }
            if (textos != null) foreach (var tx in textos) if (tx != null) { var c = tx.color; c.a = a; tx.color = c; }
            yield return null;
        }
        Destroy(gameObject);
    }

    void OnDestroy()
    {
        if (EnMano == this) EnMano = null;
    }
}
