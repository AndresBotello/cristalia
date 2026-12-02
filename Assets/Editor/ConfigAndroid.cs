using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

// Menu de ayuda para Android: modo tactil en el editor y ajustes de exportacion.
public static class ConfigAndroid
{
    const string Pref = "Cristalia_Tactil";

    [MenuItem("Cristalia/Modo táctil en Editor (probar controles)")]
    static void AlternarTactil() { EditorPrefs.SetBool(Pref, !EditorPrefs.GetBool(Pref, false)); }

    [MenuItem("Cristalia/Modo táctil en Editor (probar controles)", true)]
    static bool AlternarTactilMarca() { Menu.SetChecked("Cristalia/Modo táctil en Editor (probar controles)", EditorPrefs.GetBool(Pref, false)); return true; }

    [MenuItem("Cristalia/Configurar proyecto para Android")]
    public static string Configurar()
    {
        var an = NamedBuildTarget.Android;
        PlayerSettings.SetApplicationIdentifier(an, "com.grupoxd.cristalia");
        PlayerSettings.SetScriptingBackend(an, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
        PlayerSettings.SetManagedStrippingLevel(an, ManagedStrippingLevel.Low);
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.Vulkan, UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.Android.androidIsGame = true;
        PlayerSettings.Android.startInFullscreen = true;
        PlayerSettings.Android.renderOutsideSafeArea = true;
        EditorUserBuildSettings.buildAppBundle = false;                // APK directo
        AssetDatabase.SaveAssets();
        return "Android configurado";
    }
}
