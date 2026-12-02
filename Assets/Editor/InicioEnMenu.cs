using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Al pulsar Play en el editor, siempre se empieza en MenuPrincipal.
// Solo afecta al editor (esta carpeta Editor no entra en el build).
[InitializeOnLoad]
public static class InicioEnMenu
{
    // Pon esta variable en false para volver al comportamiento normal (Play desde la escena abierta).
    public static bool activo = true;
    const string RutaMenu = "Assets/Scenes/MenuPrincipal.unity";

    static InicioEnMenu()
    {
        Aplicar();
    }

    [MenuItem("Tools/Inicio en MenuPrincipal/Aplicar")]
    public static void Aplicar()
    {
        if (!activo) { EditorSceneManager.playModeStartScene = null; return; }
        var escena = AssetDatabase.LoadAssetAtPath<SceneAsset>(RutaMenu);
        if (escena == null) { Debug.LogWarning("InicioEnMenu: no se encontró " + RutaMenu); return; }
        EditorSceneManager.playModeStartScene = escena;
    }
}
