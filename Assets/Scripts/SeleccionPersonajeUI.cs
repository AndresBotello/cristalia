using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Pantalla "Elige tu personaje" del menu principal: dos tarjetas (Jesús y Betsy) con vista previa 3D.
// Mouse: pasar el cursor gira el modelo, clic elige. Teclado: flechas izquierda/derecha o A/D cambian, Enter juega, Esc vuelve.
// Mando: stick o cruceta cambian, boton sur (A) juega, boton este (B) vuelve. La eleccion se guarda en SeleccionPersonaje (+PlayerPrefs).
public class SeleccionPersonajeUI : MonoBehaviour
{
    public MenuPrincipal menu;
    public TarjetaPersonaje[] tarjetas;
    public VistaPreviaPersonaje[] vistas;
    public Color colorBordeSeleccion = new Color(0.30f, 0.80f, 1f, 1f);
    public Color colorBordeNormal = new Color(1f, 1f, 1f, 0f);
    public float escalaSeleccion = 1.07f;

    int indice;
    int hover = -1;
    bool stickLibre = true;

    void OnEnable()
    {
        indice = SeleccionPersonaje.Indice;
        hover = -1;
        for (int i = 0; i < vistas.Length; i++) if (vistas[i] != null) vistas[i].Activar(true);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        AplicarVisual(true);
    }

    void OnDisable()
    {
        for (int i = 0; i < vistas.Length; i++) if (vistas[i] != null) { vistas[i].girar = false; vistas[i].Activar(false); }
    }

    public void Elegir(int i)
    {
        indice = Mathf.Clamp(i, 0, SeleccionPersonaje.Cantidad - 1);
        SeleccionPersonaje.Indice = indice;
    }

    public void Hover(int i, bool dentro)
    {
        if (dentro) hover = i; else if (hover == i) hover = -1;
    }

    void Update()
    {
        int paso = 0; bool jugar = false, volver = false;
        // flechas / A-D / cruceta / stick izquierdo (accion Navegar) y LB / RB; Enter / A elige; Esc / B vuelve
        float sx = Entrada.Navegacion.x;
        if (stickLibre && sx < -0.6f) { paso = -1; stickLibre = false; }
        else if (stickLibre && sx > 0.6f) { paso = 1; stickLibre = false; }
        else if (Mathf.Abs(sx) < 0.3f) stickLibre = true;
        if (Entrada.PestanaAnterior) paso = -1;
        if (Entrada.PestanaSiguiente) paso = 1;
        if (Entrada.Enviar) jugar = true;
        if (Entrada.Cancelar) volver = true;

        if (paso != 0) Elegir(indice + paso);
        if (volver) { if (menu != null) menu.MostrarSeleccion(false); return; }
        if (jugar)
        {
            // si hay un boton seleccionado en el EventSystem, su propio "Enviar" ya lo acciona
            var sel = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (sel == null || sel.GetComponent<Button>() == null) { if (menu != null) menu.Jugar(); }
        }
        AplicarVisual(false);
    }

    void AplicarVisual(bool inmediato)
    {
        float k = inmediato ? 1f : Mathf.Clamp01(Time.unscaledDeltaTime * 12f);
        for (int i = 0; i < tarjetas.Length; i++)
        {
            bool sel = i == indice;
            var t = tarjetas[i];
            if (t == null) continue;
            if (t.borde != null) t.borde.effectColor = Color.Lerp(t.borde.effectColor, sel ? colorBordeSeleccion : (i == hover ? new Color(1f, 1f, 1f, 0.35f) : colorBordeNormal), k);
            float esc = sel ? escalaSeleccion : (i == hover ? 1.03f : 1f);
            t.transform.localScale = Vector3.Lerp(t.transform.localScale, new Vector3(esc, esc, 1f), k);
            if (t.nombre != null) t.nombre.color = Color.Lerp(t.nombre.color, sel ? Color.white : new Color(1f, 1f, 1f, 0.7f), k);
            if (i < vistas.Length && vistas[i] != null) vistas[i].girar = sel || i == hover;
        }
    }
}
