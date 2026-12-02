using System.Linq;
using UnityEngine;

// Guardado simple en PlayerPrefs. Se guarda al activar un punto de control.
public static class Guardado
{
    const string P = "Guardado_";
    public static bool Hay { get { return PlayerPrefs.GetInt(P + "ok", 0) == 1; } }

    public static void Guardar()
    {
        int armas = 0; for (int i = 0; i < EstadoJuego.armas.Length; i++) if (EstadoJuego.armas[i]) armas |= 1 << i;
        PlayerPrefs.SetInt(P + "cristales", EstadoJuego.cristales);
        PlayerPrefs.SetInt(P + "extra", EstadoJuego.cristalesExtra);
        PlayerPrefs.SetInt(P + "armas", armas);
        PlayerPrefs.SetInt(P + "guardian", EstadoJuego.guardianDerrotado ? 1 : 0);
        PlayerPrefs.SetInt(P + "serpiente", EstadoJuego.serpienteDerrotada ? 1 : 0);
        PlayerPrefs.SetInt(P + "nucleoS", EstadoJuego.nucleoSoltado ? 1 : 0);
        PlayerPrefs.SetInt(P + "nucleoR", EstadoJuego.nucleoRecogido ? 1 : 0);
        PlayerPrefs.SetInt(P + "llaveS", EstadoJuego.llaveSoltada ? 1 : 0); PlayerPrefs.SetInt(P + "llaveR", EstadoJuego.llaveRecogida ? 1 : 0); PlayerPrefs.SetInt(P + "ofrenda", EstadoJuego.ofrendaHecha ? 1 : 0);
        PlayerPrefs.SetInt(P + "mejD", EstadoJuego.mejDanio ? 1 : 0); PlayerPrefs.SetInt(P + "mejM", EstadoJuego.mejMunicion ? 1 : 0); PlayerPrefs.SetInt(P + "mejR", EstadoJuego.mejRecarga ? 1 : 0);
        PlayerPrefs.SetFloat(P + "lx", EstadoJuego.posLlave.x); PlayerPrefs.SetFloat(P + "ly", EstadoJuego.posLlave.y); PlayerPrefs.SetFloat(P + "lz", EstadoJuego.posLlave.z);
        PlayerPrefs.SetFloat(P + "nx", EstadoJuego.posNucleo.x); PlayerPrefs.SetFloat(P + "ny", EstadoJuego.posNucleo.y); PlayerPrefs.SetFloat(P + "nz", EstadoJuego.posNucleo.z);
        PlayerPrefs.SetFloat(P + "tiempo", EstadoJuego.tiempoJugado);
        PlayerPrefs.SetInt(P + "enemigos", EstadoJuego.enemigosDerrotados);
        PlayerPrefs.SetString(P + "ids", string.Join("\n", EstadoJuego.cristalesRecogidos.ToArray()));
        PlayerPrefs.SetInt(P + "cp", PuntoControl.TieneActual ? 1 : 0);
        PlayerPrefs.SetFloat(P + "cx", PuntoControl.Pos.x); PlayerPrefs.SetFloat(P + "cy", PuntoControl.Pos.y); PlayerPrefs.SetFloat(P + "cz", PuntoControl.Pos.z);
        PlayerPrefs.SetFloat(P + "cyaw", PuntoControl.Yaw);
        PlayerPrefs.SetInt(P + "ok", 1);
        PlayerPrefs.Save();
    }

    // Devuelve true si cargó. Después hay que cargar SampleScene.
    public static bool Cargar()
    {
        if (!Hay) return false;
        EstadoJuego.Reiniciar();
        EstadoJuego.cristales = PlayerPrefs.GetInt(P + "cristales", 0);
        EstadoJuego.cristalesExtra = PlayerPrefs.GetInt(P + "extra", 0);
        int armas = PlayerPrefs.GetInt(P + "armas", 0);
        for (int i = 0; i < EstadoJuego.armas.Length; i++) EstadoJuego.armas[i] = (armas & (1 << i)) != 0;
        EstadoJuego.guardianDerrotado = PlayerPrefs.GetInt(P + "guardian", 0) == 1;
        EstadoJuego.serpienteDerrotada = PlayerPrefs.GetInt(P + "serpiente", 0) == 1;
        EstadoJuego.nucleoSoltado = PlayerPrefs.GetInt(P + "nucleoS", 0) == 1;
        EstadoJuego.nucleoRecogido = PlayerPrefs.GetInt(P + "nucleoR", 0) == 1;
        EstadoJuego.llaveSoltada = PlayerPrefs.GetInt(P + "llaveS", 0) == 1; EstadoJuego.llaveRecogida = PlayerPrefs.GetInt(P + "llaveR", 0) == 1; EstadoJuego.ofrendaHecha = PlayerPrefs.GetInt(P + "ofrenda", 0) == 1;
        EstadoJuego.mejDanio = PlayerPrefs.GetInt(P + "mejD", 0) == 1; EstadoJuego.mejMunicion = PlayerPrefs.GetInt(P + "mejM", 0) == 1; EstadoJuego.mejRecarga = PlayerPrefs.GetInt(P + "mejR", 0) == 1;
        EstadoJuego.posLlave = new Vector3(PlayerPrefs.GetFloat(P + "lx"), PlayerPrefs.GetFloat(P + "ly"), PlayerPrefs.GetFloat(P + "lz"));
        EstadoJuego.posNucleo = new Vector3(PlayerPrefs.GetFloat(P + "nx"), PlayerPrefs.GetFloat(P + "ny"), PlayerPrefs.GetFloat(P + "nz"));
        EstadoJuego.tiempoJugado = PlayerPrefs.GetFloat(P + "tiempo", 0f);
        EstadoJuego.enemigosDerrotados = PlayerPrefs.GetInt(P + "enemigos", 0);
        foreach (var id in PlayerPrefs.GetString(P + "ids", "").Split('\n')) if (id.Length > 0) EstadoJuego.cristalesRecogidos.Add(id);
        EstadoJuego.introPendiente = false; EstadoJuego.misionAceptada = true;
        if (PlayerPrefs.GetInt(P + "cp", 0) == 1)
            PuntoControl.Fijar(new Vector3(PlayerPrefs.GetFloat(P + "cx"), PlayerPrefs.GetFloat(P + "cy"), PlayerPrefs.GetFloat(P + "cz")), PlayerPrefs.GetFloat(P + "cyaw"));
        PuntoControl.moverAlCargar = PuntoControl.TieneActual;
        return true;
    }

    public static void Borrar() { PlayerPrefs.SetInt(P + "ok", 0); PlayerPrefs.Save(); }
}
