using System.Collections.Generic;
using UnityEngine;

// Datos compartidos de los peatones: puntos de interés, puertas, bancas, grupos, colas de cafetería y estado día/noche.
public class GestorPeatones : MonoBehaviour
{
    public static GestorPeatones I;
    public Transform[] puntos, puertas, bancas, grupos, mostradores;
    public float radioPortal = 7.5f;
    public Transform jugador;
    public bool noche;

    public class Cola { public Transform mostrador; public Vector3 pos0, paso, mira; public Peaton[] slots = new Peaton[3]; }
    public List<Cola> colas = new List<Cola>();
    [HideInInspector] public bool[] bancaOcupada;
    float tNoche;

    void Awake()
    {
        I = this;
        bancaOcupada = new bool[bancas.Length];
        foreach (var m in mostradores)
        {
            var c = new Cola(); c.mostrador = m;
            Vector3 f = m.parent != null ? m.parent.forward : Vector3.forward; f.y = 0; f.Normalize();
            c.mira = f;
            c.pos0 = m.position - f * 1.6f + Vector3.Cross(Vector3.up, f) * 1.5f; c.pos0.y = 0;
            c.paso = -f * 1.0f;
            colas.Add(c);
        }
    }

    void Update()
    {
        if (jugador == null) { var p = GameObject.FindGameObjectWithTag("Player"); if (p != null) jugador = p.transform; }
        tNoche -= Time.deltaTime;
        if (tNoche <= 0f)
        {
            tNoche = 0.5f;
            float c = Mathf.Cos(EstadoMundo.Hora * Mathf.PI * 2f);
            if (!noche && c < -0.15f) noche = true;
            else if (noche && c > 0.05f) noche = false;
        }
    }

    public bool EnZonaPortal(Vector3 p) { return p.x * p.x + p.z * p.z < radioPortal * radioPortal; }

    public Vector3 SlotGrupo(int g, int s)
    {
        Vector3 c = grupos[g].position; float a = (90f + s * 120f) * Mathf.Deg2Rad;
        return c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.85f;
    }

    public int BancaLibre()
    {
        var libres = new List<int>();
        for (int i = 0; i < bancas.Length; i++) if (!bancaOcupada[i]) libres.Add(i);
        if (libres.Count == 0) return -1;
        return libres[Random.Range(0, libres.Count)];
    }

    public Vector3 DirBanca(int i)
    {
        Vector3 d = -bancas[i].position; d.y = 0; if (d.sqrMagnitude < 0.01f) d = Vector3.forward; return d.normalized;
    }

    public int ColaConHueco(out int slot)
    {
        var orden = new List<int>(); for (int i = 0; i < colas.Count; i++) orden.Add(i);
        for (int i = orden.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); int t = orden[i]; orden[i] = orden[j]; orden[j] = t; }
        foreach (int i in orden)
            for (int s = 0; s < 3; s++) if (colas[i].slots[s] == null) { slot = s; return i; }
        slot = -1; return -1;
    }

    public Vector3 PosSlot(int cola, int slot) { var c = colas[cola]; return c.pos0 + c.paso * slot; }
}
