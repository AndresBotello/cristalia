using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class JugadorSalud : MonoBehaviour
{
    public Vida vida;
    public RectTransform relleno;
    public Image rellenoImagen;
    public Image destello;
    public Image corazon;
    public TMP_Text textoVida;
    public TMP_Text textoCaido;
    public Transform spawn;
    public float tiempoRespawn = 3f;
    public float alfaDestello = 0.4f;
    public float duracionDestello = 0.35f;
    public float umbralBajo = 30f;
    public Color colorBarra = new Color32(200, 30, 50, 255);

    float alfa;
    Vector3 posInicial;
    Quaternion rotInicial;

    void Start()
    {
        if (vida != null)
        {
            vida.AlRecibirDanio += AlDanio;
            vida.AlMorir += AlMorir;
            posInicial = vida.transform.position;
            rotInicial = vida.transform.rotation;
        }
        if (textoCaido != null) textoCaido.gameObject.SetActive(false);
        if (destello != null) destello.color = new Color(1, 0, 0, 0);
    }

    void OnDestroy()
    {
        if (vida != null)
        {
            vida.AlRecibirDanio -= AlDanio;
            vida.AlMorir -= AlMorir;
        }
    }

    void AlDanio(float d) { alfa = alfaDestello; }

    void AlMorir(Vida v) { StartCoroutine(Respawn()); }

    IEnumerator Respawn()
    {
        var control = vida.GetComponent<JugadorControl>();
        if (control != null) control.enabled = false;
        if (textoCaido != null) { textoCaido.text = PuntoControl.TieneActual ? "Has caído\nVuelves al último punto de control" : "Has caído"; textoCaido.gameObject.SetActive(true); }
        yield return new WaitForSeconds(tiempoRespawn);

        Vector3 destino = spawn != null ? spawn.position : posInicial;
        float yaw = spawn != null ? spawn.eulerAngles.y : rotInicial.eulerAngles.y;
        if (PuntoControl.TieneActual) { destino = PuntoControl.Pos; yaw = PuntoControl.Yaw; }
        if (control != null) control.Teletransportar(destino, yaw);
        else
        {
            var cc = vida.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            vida.transform.SetPositionAndRotation(destino, Quaternion.Euler(0, yaw, 0));
            if (cc != null) cc.enabled = true;
        }
        vida.Revivir();
        if (control != null) control.enabled = true;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        if (textoCaido != null) textoCaido.gameObject.SetActive(false);
    }

    void Update()
    {
        if (vida == null) return;
        float r = Mathf.Clamp01(vida.vida / vida.vidaMax);
        if (relleno != null) relleno.anchorMax = new Vector2(r, 1f);
        if (textoVida != null) textoVida.text = "VIDA " + Mathf.CeilToInt(vida.vida) + "/" + Mathf.CeilToInt(vida.vidaMax);

        bool bajo = vida.vida < umbralBajo && !vida.Muerto;
        float p = bajo ? (Mathf.Sin(Time.unscaledTime * 8f) * 0.5f + 0.5f) : 0f;
        Color baja = Color.Lerp(colorBarra, new Color(1f, 0.55f, 0.55f, 1f), p);
        if (rellenoImagen != null) rellenoImagen.color = baja;
        if (corazon != null)
        {
            corazon.color = bajo ? Color.Lerp(colorBarra, new Color(1f, 0.7f, 0.7f, 1f), p) : colorBarra;
            corazon.rectTransform.localScale = Vector3.one * (1f + 0.25f * p);
        }
        if (textoVida != null) textoVida.color = bajo ? Color.Lerp(Color.white, new Color(1f, 0.3f, 0.3f), p) : Color.white;

        if (destello != null)
        {
            alfa = Mathf.MoveTowards(alfa, 0f, alfaDestello / duracionDestello * Time.deltaTime);
            destello.color = new Color(1, 0, 0, alfa);
        }
    }
}
