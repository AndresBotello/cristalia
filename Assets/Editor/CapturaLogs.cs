using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

// Herramienta de pruebas: guarda en Temp/log_pruebas.txt los errores y excepciones de la consola durante Play
// (sobrevive a cerrar Play y a los reinicios de dominio). Se puede borrar sin afectar al juego.
[InitializeOnLoad]
public static class CapturaLogs
{
    const string Ruta = "Temp/log_pruebas.txt";
    static CapturaLogs()
    {
        Application.logMessageReceived -= Al;
        Application.logMessageReceived += Al;
    }
    static void Al(string msg, string stack, LogType t)
    {
        if (t == LogType.Log) return;
        if (msg.StartsWith("The project path contains spaces")) return;
        try { File.AppendAllText(Ruta, "[" + System.DateTime.Now.ToString("HH:mm:ss") + "] " + t + ": " + msg.Replace("\n", " | ") + (t == LogType.Warning ? "" : " @ " + stack.Replace("\n", " | ")) + "\n"); } catch { }
    }
    public static string Leer() { return File.Exists(Ruta) ? File.ReadAllText(Ruta) : "(vacio)"; }
    public static void Borrar() { if (File.Exists(Ruta)) File.Delete(Ruta); }
}
