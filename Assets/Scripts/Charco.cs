using System.Collections.Generic;
using UnityEngine;

// Charco de ácido: daña solo al objeto con tag "Player". Los Acechadores lo evitan (Charco.Cerca).
public class Charco : MonoBehaviour
{
    public static readonly List<Charco> Todos = new List<Charco>();

    public float radio = 2f;
    public float danioPorSegundo = 5f;

    static float proxTick, proxMsg;
    static AudioClip siseo;

    Transform jug;
    Vida vida;
    AudioSource fuente;

    void OnEnable() { if (!Todos.Contains(this)) Todos.Add(this); }
    void OnDisable() { Todos.Remove(this); }

    void Awake()
    {
        fuente = gameObject.AddComponent<AudioSource>();
        fuente.playOnAwake = false;
        fuente.spatialBlend = 0f;
        fuente.volume = 0.5f;
        if (siseo == null) siseo = CrearSiseo();
    }

    public static bool Cerca(Vector3 p, float margen)
    {
        for (int i = 0; i < Todos.Count; i++)
        {
            var c = Todos[i]; if (c == null) continue;
            float dx = p.x - c.transform.position.x, dz = p.z - c.transform.position.z, r = c.radio + margen;
            if (dx * dx + dz * dz < r * r) return true;
        }
        return false;
    }

    void Update()
    {
        if (jug == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p == null) return;
            jug = p.transform; vida = p.GetComponent<Vida>();
        }
        if (vida == null || vida.Muerto) return;
        Vector3 d = jug.position - transform.position;
        if (d.y > 1.4f || d.y < -2.5f) return;   // saltando por encima no cuenta
        d.y = 0f;
        if (d.sqrMagnitude > radio * radio) return;

        if (Time.time >= proxTick)
        {
            proxTick = Time.time + 0.5f;
            vida.RecibirDanio(danioPorSegundo * 0.5f);
            if (fuente != null && siseo != null) fuente.PlayOneShot(siseo, 0.6f);
        }
        if (Time.time >= proxMsg && InventarioArmas.Instancia != null)
        {
            proxMsg = Time.time + 1.5f;
            InventarioArmas.Instancia.Mensaje("¡Ácido! Pierdes 5 de vida por segundo", 1.3f);
        }
    }

    static AudioClip CrearSiseo()
    {
        int sr = 22050, n = (int)(sr * 0.4f);
        var datos = new float[n];
        var rnd = new System.Random(7);
        float prev = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n;
            float ruido = (float)(rnd.NextDouble() * 2 - 1);
            prev = Mathf.Lerp(prev, ruido, 0.55f);                    // filtro suave
            float crepita = ((i / 90) % 3 == 0) ? 1f : 0.45f;          // burbujeo
            datos[i] = prev * crepita * Mathf.Pow(1f - t, 1.6f) * 0.7f;
        }
        var clip = AudioClip.Create("SiseoAcido", n, 1, sr, false);
        clip.SetData(datos, 0);
        return clip;
    }
}
