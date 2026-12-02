using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ---------- mallas procedurales (se guardan como assets desde el constructor) ----------
public static class LagoMallas
{
    static Mesh Fin(string n, List<Vector3> v, List<int> t)
    {
        var m = new Mesh { name = n };
        m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }

    public static Mesh Elipsoide(float rx, float ry, float rz, int lon = 14, int lat = 9)
    {
        var v = new List<Vector3>(); var t = new List<int>();
        for (int y = 0; y <= lat; y++)
        {
            float pol = Mathf.PI * y / lat;
            for (int x = 0; x <= lon; x++)
            {
                float az = 2f * Mathf.PI * x / lon;
                v.Add(new Vector3(Mathf.Sin(pol) * Mathf.Cos(az) * rx, Mathf.Cos(pol) * ry, Mathf.Sin(pol) * Mathf.Sin(az) * rz));
            }
        }
        for (int y = 0; y < lat; y++)
            for (int x = 0; x < lon; x++)
            {
                int a = y * (lon + 1) + x, b = a + lon + 1;
                t.Add(a); t.Add(a + 1); t.Add(b); t.Add(b); t.Add(a + 1); t.Add(b + 1);
            }
        // la esfera usa el eje Y como polo; el pez/anguila lo necesitan en Z
        return Fin("Elipsoide", v, t);
    }

    // Cono/piramide de base circular en z=0 y punta en z=largo.
    public static Mesh Cono(float radio, float largo, int lados = 4)
    {
        var v = new List<Vector3>(); var t = new List<int>();
        v.Add(new Vector3(0, 0, largo)); v.Add(Vector3.zero);
        for (int i = 0; i < lados; i++) { float a = i * Mathf.PI * 2f / lados; v.Add(new Vector3(Mathf.Cos(a) * radio, Mathf.Sin(a) * radio, 0)); }
        for (int i = 0; i < lados; i++)
        {
            int a = 2 + i, b = 2 + (i + 1) % lados;
            t.Add(0); t.Add(b); t.Add(a);
            t.Add(1); t.Add(a); t.Add(b);
        }
        return Fin("Cono", v, t);
    }

    // Triangulo de doble cara.
    public static Mesh Triangulo(Vector3 a, Vector3 b, Vector3 c)
    {
        var v = new List<Vector3> { a, b, c };
        var t = new List<int> { 0, 1, 2, 0, 2, 1 };
        return Fin("Triangulo", v, t);
    }

    // Cuadrilatero de doble cara en el plano XZ (cola de pez): cola en forma de V.
    public static Mesh ColaPez()
    {
        var v = new List<Vector3> { new Vector3(0, 0, 0), new Vector3(0, 0.16f, -0.16f), new Vector3(0, 0.0f, -0.09f), new Vector3(0, -0.16f, -0.16f) };
        var t = new List<int> { 0, 1, 2, 0, 2, 1, 0, 2, 3, 0, 3, 2 };
        return Fin("ColaPez", v, t);
    }

    // Tronco de cono abierto a lo largo de +Z (z 0..largo) con radios r0 -> r1.
    public static Mesh Tronco(float r0, float r1, float largo, int lados = 8)
    {
        var v = new List<Vector3>(); var t = new List<int>();
        for (int i = 0; i <= lados; i++)
        {
            float a = i * Mathf.PI * 2f / lados;
            v.Add(new Vector3(Mathf.Cos(a) * r0, Mathf.Sin(a) * r0, 0));
            v.Add(new Vector3(Mathf.Cos(a) * r1, Mathf.Sin(a) * r1, largo));
        }
        for (int i = 0; i < lados; i++)
        {
            int a = i * 2;
            t.Add(a); t.Add(a + 1); t.Add(a + 2); t.Add(a + 2); t.Add(a + 1); t.Add(a + 3);
        }
        return Fin("Tronco", v, t);
    }

    // Anillo plano en XZ (radio exterior 1, interior = fraccion).
    public static Mesh Anillo(float interior = 0.92f, int seg = 48)
    {
        var v = new List<Vector3>(); var t = new List<int>();
        for (int i = 0; i <= seg; i++)
        {
            float a = i * Mathf.PI * 2f / seg;
            v.Add(new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a))); v.Add(new Vector3(Mathf.Sin(a) * interior, 0, Mathf.Cos(a) * interior));
        }
        for (int i = 0; i < seg; i++)
        {
            int a = i * 2;
            t.Add(a); t.Add(a + 1); t.Add(a + 2); t.Add(a + 2); t.Add(a + 1); t.Add(a + 3);
            t.Add(a); t.Add(a + 2); t.Add(a + 1); t.Add(a + 2); t.Add(a + 3); t.Add(a + 1);
        }
        return Fin("Anillo", v, t);
    }

    // Domo de medusa: media esfera (radio 0.5) con borde ondulado, doble cara.
    public static Mesh Domo(int lon = 16, int lat = 6)
    {
        var v = new List<Vector3>(); var t = new List<int>();
        for (int y = 0; y <= lat; y++)
        {
            float pol = (Mathf.PI * 0.5f) * y / lat;
            for (int x = 0; x <= lon; x++)
            {
                float az = 2f * Mathf.PI * x / lon;
                float ond = y == lat ? 1f + 0.06f * Mathf.Sin(az * 4f) : 1f;
                v.Add(new Vector3(Mathf.Sin(pol) * Mathf.Cos(az) * 0.5f * ond, Mathf.Cos(pol) * 0.42f, Mathf.Sin(pol) * Mathf.Sin(az) * 0.5f * ond));
            }
        }
        for (int y = 0; y < lat; y++)
            for (int x = 0; x < lon; x++)
            {
                int a = y * (lon + 1) + x, b = a + lon + 1;
                t.Add(a); t.Add(a + 1); t.Add(b); t.Add(b); t.Add(a + 1); t.Add(b + 1);
                t.Add(a); t.Add(b); t.Add(a + 1); t.Add(b); t.Add(b + 1); t.Add(a + 1);
            }
        return Fin("Domo", v, t);
    }
}

