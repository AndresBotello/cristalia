using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ConstructorCriaturas
{
    static Bounds LocalBounds(Transform root)
    {
        Bounds b = new Bounds(Vector3.zero, Vector3.zero); bool f = false;
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer)) continue;
            var lb = r.localBounds;
            for (int i = 0; i < 8; i++)
            {
                Vector3 s = new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1);
                Vector3 w = r.transform.TransformPoint(lb.center + Vector3.Scale(lb.extents, s));
                Vector3 l = root.InverseTransformPoint(w);
                if (!f) { b = new Bounds(l, Vector3.zero); f = true; } else b.Encapsulate(l);
            }
        }
        return b;
    }

    static void Preparar(GameObject go, CriaturaVida.Tipo tipo, float vidaMax, bool capsula, List<string> log)
    {
        var b = LocalBounds(go.transform);
        // quita colliders propios previos para no duplicar
        foreach (var c in go.GetComponents<Collider>()) Object.DestroyImmediate(c);
        if (capsula)
        {
            var c = go.AddComponent<CapsuleCollider>(); c.direction = 1;
            c.center = b.center; c.height = b.size.y; c.radius = Mathf.Min(b.size.x, b.size.z) * 0.5f * 0.85f; c.isTrigger = false;
        }
        else
        {
            var c = go.AddComponent<BoxCollider>(); c.center = b.center; c.size = b.size * 0.95f; c.isTrigger = false;
        }
        var v = go.GetComponent<Vida>(); if (v == null) v = go.AddComponent<Vida>();
        v.vidaMax = vidaMax; v.vida = vidaMax; v.esJugador = false; v.destruirAlMorir = false;
        var cv = go.GetComponent<CriaturaVida>(); if (cv == null) cv = go.AddComponent<CriaturaVida>();
        cv.tipo = tipo; cv.tiempoReaparicion = 30f; cv.distMinReaparicion = 30f; cv.probDrop = 0.3f;
        EditorUtility.SetDirty(go);
    }

    public static string Construir()
    {
        if (Application.isPlaying) return "Play activo";
        var log = new List<string>();
        int nm = 0, ng = 0, nb = 0;
        foreach (var m in Object.FindObjectsOfType<Medusa>(true)) { Preparar(m.gameObject, CriaturaVida.Tipo.Medusa, 30f, true, log); nm++; }
        foreach (var m in Object.FindObjectsOfType<MedusaFlotante>(true)) { Preparar(m.gameObject, CriaturaVida.Tipo.MedusaGrande, 30f, true, log); ng++; }
        foreach (var c in Object.FindObjectsOfType<Criatura>(true))
        {
            var b = LocalBounds(c.transform); float mayor = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            bool pequeno = mayor < 1.6f;   // bicho pequeño 40 / criatura mediana 60
            Preparar(c.gameObject, CriaturaVida.Tipo.Bicho, pequeno ? 40f : 60f, false, log);
            c.velocidadHuida = 6f; nb++;
        }

        // gestor + plantilla de botiquín pequeño (+15)
        GameObject g;
        while ((g = GameObject.Find("GestorCriaturas")) != null) Object.DestroyImmediate(g);
        var gest = new GameObject("GestorCriaturas"); var gc = gest.AddComponent<GestorCriaturas>();
        var bots = GameObject.Find("Botiquines"); Botiquin src = null;
        if (bots != null) foreach (Transform t in bots.transform) { src = t.GetComponent<Botiquin>(); if (src != null) break; }
        if (src != null)
        {
            var copia = Object.Instantiate(src.gameObject); copia.name = "PlantillaBotiquinChico"; copia.transform.SetParent(gest.transform, false);
            copia.transform.localScale = Vector3.one * 0.7f;
            var bq = copia.GetComponent<Botiquin>(); bq.cura = 15f; bq.textoAviso = "Presiona E para recoger botiquín pequeño";
            bq.visual = copia.transform.Find("Visual");
            copia.SetActive(false); gc.plantillaBotiquin = copia;
        }

        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        return "medusas=" + nm + " medusasFlotantes=" + ng + " bichos=" + nb + " plantillaBotiquin=" + (gc.plantillaBotiquin != null);
    }
}
