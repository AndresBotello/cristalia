using UnityEngine;

public class TemblorCamara : MonoBehaviour
{
    Vector3 baseLocal;
    float fin, dur, amp;
    bool activo;

    public static void Temblar(float duracion, float amplitud)
    {
        var cam = Camera.main;
        if (cam == null) return;
        var t = cam.GetComponent<TemblorCamara>();
        if (t == null) t = cam.gameObject.AddComponent<TemblorCamara>();
        t.Iniciar(duracion, amplitud);
    }

    void Iniciar(float duracion, float amplitud)
    {
        if (!activo) baseLocal = transform.localPosition;
        activo = true;
        dur = Mathf.Max(0.05f, duracion);
        amp = Mathf.Max(amp * Mathf.Clamp01((fin - Time.time) / dur), amplitud);
        fin = Time.time + dur;
    }

    void LateUpdate()
    {
        if (!activo) return;
        float k = (fin - Time.time) / dur;
        if (k <= 0f)
        {
            transform.localPosition = baseLocal;
            activo = false;
            amp = 0f;
            return;
        }
        transform.localPosition = baseLocal + Random.insideUnitSphere * amp * k;
    }
}
