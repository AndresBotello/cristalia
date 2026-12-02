using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class InvestigarNave : MonoBehaviour
{
    public float distancia = 4f;
    public GameObject panelAviso;
    public TMP_Text textoAviso;
    public GameObject panelMensaje;
    public TMP_Text textoMensaje;
    public float duracionMensaje = 4f;
    public string aviso = "Pulsa E para inspeccionar la nave";
    public string mensaje = "La nave está vacía... algo se la llevó.";
    public AudioClip sonido;

    Transform jugador;
    float tMensaje;
    AudioSource fuente;

    void Start()
    {
        if (textoAviso != null) textoAviso.text = aviso;
        if (textoMensaje != null) textoMensaje.text = mensaje;
        if (panelAviso != null) panelAviso.SetActive(false);
        if (panelMensaje != null) panelMensaje.SetActive(false);
        fuente = gameObject.AddComponent<AudioSource>();
        fuente.playOnAwake = false;
        fuente.spatialBlend = 0f;
        fuente.volume = 0.6f;
        fuente.clip = sonido != null ? sonido : CrearEco();
    }

    // Eco simple generado por código: golpe grave con rebotes que se apagan.
    static AudioClip CrearEco()
    {
        int sr = 22050;
        float dur = 3f;
        var datos = new float[(int)(sr * dur)];
        float[] retardos = { 0f, 0.45f, 0.9f, 1.35f, 1.8f };
        float[] amps = { 1f, 0.55f, 0.3f, 0.16f, 0.08f };
        for (int e = 0; e < retardos.Length; e++)
        {
            int ini = (int)(retardos[e] * sr);
            int largo = (int)(0.4f * sr);
            for (int i = 0; i < largo && ini + i < datos.Length; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Exp(-t * 9f);
                float f = 140f - 70f * (t / 0.4f);
                datos[ini + i] += Mathf.Sin(2f * Mathf.PI * f * t) * env * amps[e] * 0.5f;
            }
        }
        var clip = AudioClip.Create("EcoNave", datos.Length, 1, sr, false);
        clip.SetData(datos, 0);
        return clip;
    }

    void Update()
    {
        if (jugador == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p == null) return;
            jugador = p.transform;
        }

        Vector3 d = jugador.position - transform.position; d.y = 0f;
        float dist = d.magnitude;
        bool cerca = dist < distancia;

        if (tMensaje > 0f)
        {
            tMensaje -= Time.deltaTime;
            if (tMensaje <= 0f && panelMensaje != null) panelMensaje.SetActive(false);
        }

        bool mostrarAviso = cerca && tMensaje <= 0f;
        if (panelAviso != null && panelAviso.activeSelf != mostrarAviso) panelAviso.SetActive(mostrarAviso);

        if (cerca && tMensaje <= 0f && Entrada.Interactuar)
        {
            tMensaje = duracionMensaje;
            if (panelMensaje != null) panelMensaje.SetActive(true);
            if (fuente != null && fuente.clip != null) fuente.Play();
        }
    }
}
