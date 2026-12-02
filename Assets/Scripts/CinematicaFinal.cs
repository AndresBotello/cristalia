using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using TMPro;

// Cinematica de despegue: plano cercano de la cabina, despegue con polvo y propulsores, plano general,
// persecucion con tunel de luz y destello final. Termina con fundido a negro y el texto de cierre.
public static class CinematicaFinal
{
    static float Suave(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

    public static IEnumerator Ejecutar(Transform nave, Image fundido, TMP_Text txtFinal, Action mantener, float textoFinal)
    {
        var principal = Camera.main;
        var go = new GameObject("CamFinal");
        var cam = go.AddComponent<Camera>();
        if (principal != null)
        {
            cam.CopyFrom(principal);
            var dp = principal.GetUniversalAdditionalCameraData(); var dn = go.AddComponent<UniversalAdditionalCameraData>();
            if (dp != null && dn != null) { dn.renderPostProcessing = dp.renderPostProcessing; dn.antialiasing = dp.antialiasing; }
            var ap = principal.GetComponent<AudioListener>(); if (ap != null) ap.enabled = false;
            principal.enabled = false;
        }
        cam.depth = 50f; go.AddComponent<AudioListener>();
        OptimizadorDistancia.Pausado = true;

        // la interfaz del juego se oculta; solo queda la de la salida
        var ocultos = new List<Canvas>();
        foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            if (c.enabled && c.renderMode == RenderMode.ScreenSpaceOverlay && c.name != "CanvasSalida") { c.enabled = false; ocultos.Add(c); }

        Vector3 up = Vector3.up, p0 = nave.position, fw = nave.forward; fw.y = 0f; fw.Normalize();
        Vector3 der = Vector3.Cross(up, fw);
        Quaternion r0 = nave.rotation;

        // propulsores y luz
        var fuego = EfectosRuntime.Continuo(nave, new Vector3(0f, 0f, -5.5f), new Color(1f, 0.85f, 0.5f, 1f), new Color(0.4f, 0.8f, 1f, 1f), 0f, 2.4f, 14f, 1.1f, true, 0.6f);
        var humoP = EfectosRuntime.Continuo(nave, new Vector3(0f, 0f, -6.5f), new Color(0.5f, 0.5f, 0.55f, 0.6f), new Color(0.25f, 0.25f, 0.3f, 0.4f), 0f, 3.2f, 6f, 3f, false, 2.4f);
        var lgo = new GameObject("LuzDespegue"); lgo.transform.SetParent(nave, false); lgo.transform.localPosition = new Vector3(0f, -1f, -4f);
        var luz = lgo.AddComponent<Light>(); luz.type = LightType.Point; luz.color = new Color(0.7f, 0.95f, 1f); luz.range = 14f; luz.intensity = 0f;

        // tunel de anillos de luz
        var anillos = new List<LineRenderer>(); int nAn = 26; float sep = 16f;
        var matLinea = new Material(Shader.Find("Sprites/Default"));
        Color[] cols = { new Color(0.5f, 0.95f, 1f), new Color(0.75f, 0.6f, 1f), new Color(1f, 1f, 1f) };
        var contAn = new GameObject("TunelLuz");
        for (int i = 0; i < nAn; i++)
        {
            var o = new GameObject("Anillo" + i); o.transform.SetParent(contAn.transform, false);
            var lr = o.AddComponent<LineRenderer>(); lr.loop = true; lr.useWorldSpace = true; lr.positionCount = 36;
            lr.sharedMaterial = matLinea; lr.widthMultiplier = 0.35f; lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var cc = cols[i % cols.Length]; lr.startColor = lr.endColor = cc; o.SetActive(false);
            anillos.Add(lr);
        }

        float T1 = 3.5f, T2 = 7.5f, T3 = 11.5f, T4 = 12.6f, T5 = 13.6f;
        float t = 0f, h = 0f, vel = 0f, inclina = 0f, polvoT = 0f;
        Vector3 posCamC = cam.transform.position; bool tunel = false; Vector3 dirVuelo = up;
        Vector3 camB = p0 + der * 26f - fw * 14f + up * 1.2f;
        float total = T5 + textoFinal;
        Color blanco = new Color(1f, 1f, 1f, 0f);

        while (t < total)
        {
            t += Time.deltaTime; if (mantener != null) mantener();
            float dt = Time.deltaTime;

            // fisica del despegue: sube lento, acelera, se inclina hacia delante
            float acel = t < 1.5f ? 0.8f : (t < T2 ? 5f : 14f);
            vel += acel * dt; h += vel * dt;
            inclina = Mathf.MoveTowards(inclina, t < 2.5f ? 0f : Mathf.Clamp01((t - 2.5f) / 5f), dt);
            dirVuelo = Vector3.Slerp(up, (up * 0.55f + fw * 0.85f).normalized, Suave(inclina));
            nave.position = p0 + up * (h * 0.0f) + dirVuelo * h * 1f;
            nave.rotation = r0 * Quaternion.Euler(-50f * Suave(inclina), 0f, Mathf.Sin(t * 3f) * 1.5f * (1f - inclina));
            Vector3 centro = nave.position + up * 1.2f;

            // propulsores
            float pot = Suave(t / 1.5f);
            var e1 = fuego.emission; e1.rateOverTime = 120f * pot; var e2 = humoP.emission; e2.rateOverTime = (t < 7f ? 40f : 10f) * pot;
            luz.intensity = 1.5f * pot * (0.9f + 0.1f * Mathf.PerlinNoise(t * 9f, 0f));
            // polvo en el suelo mientras esta cerca
            polvoT -= dt;
            if (polvoT <= 0f && h < 22f && t < 6f)
            {
                polvoT = 0.22f;
                EfectosRuntime.Rafaga(p0 + up * 0.4f, new Color(0.62f, 0.55f, 0.48f, 0.7f), new Color(0.4f, 0.38f, 0.36f, 0.5f), 28, 3.2f, 11f, 2.6f, false, -0.02f, 2.2f);
            }
            if (t < T3) TemblorCamara.Temblar(0.1f, 0.012f + 0.01f * pot);

            Vector3 pos; Quaternion rot; float fov;
            if (t < T1)
            {   // plano 1: cercano a la cabina, rodeandola
                float k = t / T1;
                Vector3 dir = Quaternion.AngleAxis(Mathf.Lerp(55f, 100f, k), up) * fw;
                pos = centro + dir * Mathf.Lerp(10f, 13f, k) + up * Mathf.Lerp(0.8f, 2.5f, k);
                fov = Mathf.Lerp(50f, 42f, k);
                rot = Quaternion.LookRotation(centro - pos, up);
            }
            else if (t < T2)
            {   // plano 2: general desde el suelo, la nave se aleja hacia arriba
                float k = (t - T1) / (T2 - T1);
                pos = camB + der * Mathf.Lerp(0f, 6f, k);
                fov = Mathf.Lerp(55f, 38f, k);
                rot = Quaternion.Slerp(cam.transform.rotation, Quaternion.LookRotation(centro - pos, up), Mathf.Clamp01(dt * 7f));
            }
            else
            {   // plano 3: persecucion por detras con FOV creciente
                float k = Suave((t - T2) / (T3 - T2));
                Vector3 atras = -nave.forward;
                Vector3 objetivo = centro + atras * Mathf.Lerp(20f, 14f, k) + up * Mathf.Lerp(5f, 3f, k);
                if (t - dt < T2) posCamC = cam.transform.position;
                posCamC = Vector3.Lerp(posCamC, objetivo, Mathf.Clamp01(dt * 4f));
                pos = posCamC;
                fov = Mathf.Lerp(55f, 95f, k);
                rot = Quaternion.LookRotation(centro + nave.forward * 12f - pos, up);
                if (!tunel && t > T2 + 1.2f) { tunel = true; foreach (var a in anillos) a.gameObject.SetActive(true); for (int i = 0; i < nAn; i++) Colocar(anillos[i], centro + dirVuelo * (30f + i * sep), dirVuelo, 13f); }
            }
            cam.transform.position = pos; cam.transform.rotation = rot; cam.fieldOfView = fov;

            if (tunel)
                for (int i = 0; i < nAn; i++)
                {
                    var a = anillos[i];
                    Vector3 c = a.GetPosition(0); // referencia: el centro se guarda en el transform del objeto
                    Vector3 cen = a.transform.position;
                    if (Vector3.Dot(cen - centro, dirVuelo) < -20f) Colocar(a, cen + dirVuelo * (nAn * sep), dirVuelo, 13f + Mathf.Sin(t + i) * 2f);
                }

            // fundidos: destello blanco, luego negro y texto
            if (fundido != null)
            {
                if (t < T3) fundido.color = new Color(0f, 0f, 0f, 0f);
                else if (t < T4) fundido.color = new Color(1f, 1f, 1f, Suave((t - T3) / (T4 - T3)));
                else if (t < T5) fundido.color = Color.Lerp(Color.white, Color.black, Suave((t - T4) / (T5 - T4)));
                else fundido.color = Color.black;
            }
            if (txtFinal != null) txtFinal.color = new Color(1f, 1f, 1f, Mathf.Clamp01((t - T5 - 0.2f) / 0.8f));
            yield return null;
        }
        foreach (var c in ocultos) if (c != null) c.enabled = true;
        UnityEngine.Object.Destroy(contAn); UnityEngine.Object.Destroy(go);
    }

    static void Colocar(LineRenderer lr, Vector3 centro, Vector3 eje, float radio)
    {
        lr.transform.position = centro;
        Vector3 u = Vector3.Cross(eje, Vector3.up); if (u.sqrMagnitude < 0.01f) u = Vector3.right; u.Normalize();
        Vector3 v = Vector3.Cross(eje, u).normalized;
        for (int i = 0; i < lr.positionCount; i++)
        {
            float a = i / (float)lr.positionCount * Mathf.PI * 2f;
            lr.SetPosition(i, centro + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * radio);
        }
    }
}
