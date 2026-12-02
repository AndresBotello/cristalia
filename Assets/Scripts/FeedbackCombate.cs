using System.Collections.Generic;
using UnityEngine;

// Feedback de combate: números de daño flotantes, 'punch' al golpear enemigos y barra de vida de jefes.
public class FeedbackCombate : MonoBehaviour
{
    struct Num { public Vector3 pos; public float t0; public string txt; public Color col; public bool grande; }
    struct Punch { public Transform tr; public Vector3 escala; public float t0; }
    readonly List<Num> nums = new List<Num>();
    readonly List<Punch> punches = new List<Punch>();
    Vida jefe; float tJefe; GUIStyle estNum, estJefe; Texture2D px;
    Camera cam;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Crear()
    {
        if (FindFirstObjectByType<FeedbackCombate>() != null) return;
        new GameObject("FeedbackCombate").AddComponent<FeedbackCombate>();
    }

    void OnEnable() { Vida.AlRecibirDanioGlobal += AlDanio; }
    void OnDisable() { Vida.AlRecibirDanioGlobal -= AlDanio; }

    static bool EsJefe(Vida v)
    {
        foreach (var mb in v.GetComponents<MonoBehaviour>())
        {
            if (mb == null) continue;
            string n = mb.GetType().Name;
            if (n.StartsWith("Guardian") || n.StartsWith("JefeSerpiente") || n.StartsWith("SerpienteCristal")) return true;
        }
        return false;
    }

    void AlDanio(Vida v, float d)
    {
        if (v == null) return;
        bool jug = v.esJugador;
        Vector3 p = v.transform.position;
        var col = v.GetComponentInChildren<Collider>();
        p = col != null ? col.bounds.center + Vector3.up * col.bounds.extents.y : p + Vector3.up * 1.8f;
        p += new Vector3(Random.Range(-0.4f, 0.4f), 0.2f, Random.Range(-0.4f, 0.4f));
        if (nums.Count > 40) nums.RemoveAt(0);
        nums.Add(new Num { pos = p, t0 = Time.time, txt = Mathf.Max(1, Mathf.RoundToInt(d)).ToString(),
            col = jug ? new Color(1f, 0.3f, 0.3f) : (d >= 50f ? new Color(1f, 0.85f, 0.2f) : Color.white), grande = d >= 50f });
        if (!jug)
        {
            if (EsJefe(v)) { jefe = v; tJefe = Time.time; }
            else
            {
                bool ya = false; foreach (var pu in punches) if (pu.tr == v.transform) { ya = true; break; }
                if (!ya) punches.Add(new Punch { tr = v.transform, escala = v.transform.localScale, t0 = Time.time });
            }
        }
    }

    void Update()
    {
        for (int i = punches.Count - 1; i >= 0; i--)
        {
            var pu = punches[i];
            if (pu.tr == null) { punches.RemoveAt(i); continue; }
            float k = (Time.time - pu.t0) / 0.14f;
            if (k >= 1f) { pu.tr.localScale = pu.escala; punches.RemoveAt(i); continue; }
            pu.tr.localScale = pu.escala * (1f + 0.12f * Mathf.Sin(k * Mathf.PI));
        }
        for (int i = nums.Count - 1; i >= 0; i--) if (Time.time - nums[i].t0 > 1.1f) nums.RemoveAt(i);
    }

    void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        if (cam == null) cam = Camera.main; if (cam == null) return;
        if (estNum == null)
        {
            estNum = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            estJefe = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            px = new Texture2D(1, 1); px.SetPixel(0, 0, Color.white); px.Apply();
        }
        float esc = Screen.height / 720f;
        foreach (var n in nums)
        {
            float k = (Time.time - n.t0) / 1.1f;
            Vector3 sp = cam.WorldToScreenPoint(n.pos + Vector3.up * k * 1.6f);
            if (sp.z <= 0f) continue;
            estNum.fontSize = Mathf.RoundToInt((n.grande ? 30 : 20) * esc);
            var c = n.col; c.a = 1f - k * k;
            var r = new Rect(sp.x - 60, Screen.height - sp.y - 20, 120, 40);
            GUI.color = new Color(0, 0, 0, c.a * 0.8f); var rs = r; rs.x += 1.5f; rs.y += 1.5f; GUI.Label(rs, n.txt, estNum);
            GUI.color = c; GUI.Label(r, n.txt, estNum);
        }
        GUI.color = Color.white;

        // barra de jefe
        if (jefe != null && !jefe.Muerto && Time.time - tJefe < 8f && jefe.vidaMax > 0f)
        {
            float w = Mathf.Min(Screen.width * 0.5f, 560f * esc), h = 16f * esc;
            float x = (Screen.width - w) * 0.5f, y = 54f * esc;
            GUI.color = new Color(0, 0, 0, 0.7f); GUI.DrawTexture(new Rect(x - 3, y - 3, w + 6, h + 6), px);
            GUI.color = new Color(0.25f, 0.05f, 0.05f, 1f); GUI.DrawTexture(new Rect(x, y, w, h), px);
            float f = Mathf.Clamp01(jefe.vida / jefe.vidaMax);
            GUI.color = Color.Lerp(new Color(0.9f, 0.15f, 0.15f), new Color(1f, 0.6f, 0.2f), f);
            GUI.DrawTexture(new Rect(x, y, w * f, h), px);
            estJefe.fontSize = Mathf.RoundToInt(15 * esc);
            string nombre = jefe.name.StartsWith("Guardian") ? "GUARDIÁN DE CRISTAL" : "SERPIENTE DE CRISTAL";
            GUI.color = Color.white; GUI.Label(new Rect(x, y - 24f * esc, w, 22f * esc), nombre, estJefe);
        }
        GUI.color = Color.white;
    }
}
