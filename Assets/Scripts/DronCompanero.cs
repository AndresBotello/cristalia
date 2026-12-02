using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

// Dron compañero: sigue al Jugador (tag "Player"), esquiva obstáculos, linterna de noche.
// T alterna modo. Tras Mejorar() (recompensa de los obeliscos) dispara a Acechadores y Guardián.
public class DronCompanero : MonoBehaviour
{
    public enum Modo { Escolta, Luz, Descanso }
    public Modo modo = Modo.Luz;
    public bool mejorado;

    public float altura = 2f;
    public float distancia = 3f;
    public float suavidad = 0.35f;
    public float radio = 0.25f;

    public Transform cuerpo;
    public Light foco;
    public float intensidadMax = 1.2f;
    public Renderer ojo, aro;
    public float emisionOjoMax = 0.6f, emisionAroMax = 0.4f;

    [Header("Mejora")]
    public Transform alas;
    public Light destello;                 // máx 1.5 / rango 6
    public ParticleSystem chispas;         // máx 20 partículas
    public LineRenderer rayo;
    public Text hud;
    public float rangoDisparo = 25f, cadencia = 0.8f, danio = 10f;
    public float volumenEfectos = 1f;
    AudioSource fuente;

    Transform jug;
    Vida vidaJ;
    Vector3 vel;
    Material mOjo, mAro;
    Color nOjo, nAro;
    float yaw, pitchS, rollS, intensidad;
    Terrain terr;
    CicloDiaNoche ciclo;
    readonly RaycastHit[] hits = new RaycastHit[16];
    readonly Collider[] buf = new Collider[16];
    SphereCollider mio;
    bool iniciado, apagado, suscrito;
    bool hitoC10, avisoEquipo, hitoListo, hitoLlave, hitoOb1, hitoOb3, hitoOfrenda, hitoNucleo, hitosInit;
    float tMejora = -1f, sigDisparo, rayoHasta, objetivoHasta;
    Vector3 puntoObjetivo;
    readonly Dictionary<Vida, float> atacantes = new Dictionary<Vida, float>();

    static Color Norm(Color c) { float m = Mathf.Max(c.r, Mathf.Max(c.g, c.b)); return m > 0f ? new Color(c.r / m, c.g / m, c.b / m) : c; }

    void Start()
    {
        terr = Terrain.activeTerrain;
        ciclo = FindObjectOfType<CicloDiaNoche>();
        mio = GetComponent<SphereCollider>();
        fuente = GetComponent<AudioSource>(); if (fuente == null) fuente = gameObject.AddComponent<AudioSource>();
        fuente.playOnAwake = false; fuente.loop = false; fuente.spatialBlend = 1f; fuente.minDistance = 4f; fuente.maxDistance = 40f;
        if (ojo != null) { mOjo = ojo.material; nOjo = Norm(mOjo.HasProperty("_BaseColor") ? mOjo.GetColor("_BaseColor") : Color.cyan); }
        if (aro != null) { mAro = aro.material; nAro = Norm(mAro.HasProperty("_BaseColor") ? mAro.GetColor("_BaseColor") : Color.cyan); }
        if (foco != null) { foco.intensity = 0f; foco.enabled = false; }
        if (destello != null) destello.enabled = false;
        if (rayo != null) rayo.enabled = false;
        if (alas != null) alas.gameObject.SetActive(false);
        ActualizarHud();
    }

    void OnDestroy() { if (vidaJ != null) vidaJ.AlRecibirDanio -= AlDanioJugador; }

    // ---------- mejora ----------
    public void Mejorar()
    {
        if (mejorado) return;
        mejorado = true;
        modo = Modo.Escolta;
        emisionOjoMax = 1f; emisionAroMax = 1f;
        var cian = new Color(0f, 1f, 1f, 1f);
        if (mOjo != null) { mOjo.SetColor("_BaseColor", cian); nOjo = Norm(cian); }
        if (mAro != null) { mAro.SetColor("_BaseColor", cian); nAro = Norm(cian); }
        if (alas != null) { alas.gameObject.SetActive(true); alas.localScale = Vector3.zero; }
        tMejora = 0f;
        if (destello != null) { destello.enabled = true; destello.range = 6f; destello.intensity = 1.5f; }
        if (chispas != null) chispas.Play();
        ActualizarHud();
    }

    void OnEnable() { Entrada.AlCambiarDispositivo += ActualizarHud; }
    void OnDisable() { Entrada.AlCambiarDispositivo -= ActualizarHud; }

    void ActualizarHud()
    {
        if (hud == null) return;
        string n = modo == Modo.Escolta ? (mejorado ? "escolta (dispara)" : "escolta") : (modo == Modo.Luz ? "luz" : "descanso");
        hud.text = Entrada.Adaptar("Dron: modo " + n + "  [T]");
    }

    // ---------- utilidades ----------
    float Noche()
    {
        if (ciclo == null) ciclo = FindObjectOfType<CicloDiaNoche>();
        if (ciclo != null && ciclo.factorNoche != null && ciclo.factorNoche.length > 0)
            return Mathf.Clamp01(ciclo.factorNoche.Evaluate(Mathf.Repeat(0.25f + EstadoMundo.Hora, 1f)));
        return 0f;
    }

    float Suelo(Vector3 p)
    {
        if (terr == null) return 0f;
        return terr.SampleHeight(p) + terr.transform.position.y;
    }

    Vector3 Objetivo()
    {
        Vector3 f = jug.forward; f.y = 0; f.Normalize();
        Vector3 r = jug.right; r.y = 0; r.Normalize();
        Vector3 obj;
        if (modo == Modo.Descanso)
        {
            obj = jug.position + r * 0.55f - f * 0.15f; obj.y = jug.position.y + 1.4f;
            obj.y = Mathf.Max(obj.y, Suelo(obj) + 1.0f);
            return obj;
        }
        Vector3 off = modo == Modo.Luz ? (-f * 2.4f + r * 1.8f) : (r * 2.9f + f * 0.7f);
        obj = jug.position + off.normalized * distancia;
        obj.y = jug.position.y + altura;
        obj.y = Mathf.Max(obj.y, Suelo(obj) + 1.2f);
        obj.y += Mathf.Sin(Time.time * 1.7f) * 0.12f;
        return obj;
    }

    bool Propio(Collider c)
    {
        return c.transform.IsChildOf(transform) || (jug != null && c.transform.IsChildOf(jug)) || c is TerrainCollider;
    }

    Vector3 Esquivar(Vector3 de, Vector3 a)
    {
        Vector3 d = a - de; float dist = d.magnitude;
        if (dist < 0.01f) return a;
        d /= dist;
        int n = Physics.SphereCastNonAlloc(de, radio, d, hits, dist, ~0, QueryTriggerInteraction.Ignore);
        float mejor = float.MaxValue; RaycastHit hb = default; bool hay = false;
        for (int i = 0; i < n; i++)
        {
            var h = hits[i];
            if (Propio(h.collider) || h.distance <= 0.001f) continue;
            if (h.distance < mejor) { mejor = h.distance; hb = h; hay = true; }
        }
        if (!hay) return a;
        return de + d * Mathf.Max(0f, hb.distance - 0.1f) + hb.normal * 1.0f + Vector3.up * 0.9f;
    }

    void Empujar()
    {
        if (mio == null) return;
        int n = Physics.OverlapSphereNonAlloc(transform.position, radio, buf, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var c = buf[i];
            if (Propio(c)) continue;
            Vector3 dir; float dis;
            if (Physics.ComputePenetration(mio, transform.position, transform.rotation, c, c.transform.position, c.transform.rotation, out dir, out dis))
                transform.position += dir * (dis + 0.02f);
        }
    }

    // ---------- combate ----------
    void AlDanioJugador(float d)
    {
        // marca como atacantes a los enemigos pegados al Jugador
        foreach (var t in Objetivos()) if (t != null) Marcar(t.GetComponent<Vida>(), t, 9f);
    }

    readonly List<Transform> cacheObj = new List<Transform>(); float tCacheObj = -99f;
    List<Transform> Objetivos()
    {
        if (Time.time - tCacheObj < 1.2f) return cacheObj;
        tCacheObj = Time.time; cacheObj.Clear();
        foreach (var a in FindObjectsOfType<Acechador>()) cacheObj.Add(a.transform);
        foreach (var a in FindObjectsOfType<VigiaAlado>()) cacheObj.Add(a.transform);
        foreach (var a in FindObjectsOfType<EscupidorAcido>()) cacheObj.Add(a.transform);
        if (JefeSerpiente.Actual != null) cacheObj.Add(JefeSerpiente.Actual.transform);
        foreach (var g in FindObjectsOfType<Guardian>()) cacheObj.Add(g.transform);
        foreach (var c in CriaturaLago.Todas) if (c != null) cacheObj.Add(c.transform);
        return cacheObj;
    }

    void Marcar(Vida v, Transform t, float alcance)
    {
        if (v == null || v.Muerto || jug == null) return;
        Vector3 d = t.position - jug.position; d.y = 0;
        if (d.magnitude <= alcance) atacantes[v] = Time.time + 3f;
    }

    Vector3 Centro(Transform t)
    {
        var c = t.GetComponentInChildren<Collider>();
        return c != null ? c.bounds.center : t.position + Vector3.up * 0.8f;
    }

    bool Vision(Vector3 desde, Vector3 a, Transform enemigo)
    {
        Vector3 d = a - desde; float dist = d.magnitude;
        if (dist < 0.01f) return true;
        int n = Physics.RaycastNonAlloc(desde, d / dist, hits, dist, ~0, QueryTriggerInteraction.Ignore);
        float mejor = float.MaxValue; Collider quien = null;
        for (int i = 0; i < n; i++)
        {
            var h = hits[i];
            if (h.collider.transform.IsChildOf(transform) || (jug != null && h.collider.transform.IsChildOf(jug))) continue;
            if (h.distance < mejor) { mejor = h.distance; quien = h.collider; }
        }
        return quien == null || quien.transform.IsChildOf(enemigo);
    }

    void Disparar()
    {
        Vida mejorV = null; Vector3 mejorP = Vector3.zero; float mejorScore = float.MaxValue;
        Vector3 o = transform.position;
        foreach (var t in Objetivos())
        {
            if (t == null || !t.gameObject.activeInHierarchy) continue;
            var v = t.GetComponent<Vida>();
            if (v == null || v.Muerto) continue;
            Vector3 c = Centro(t);
            float d = Vector3.Distance(o, c);
            if (d > rangoDisparo) continue;
            if (!Vision(o, c, t)) continue;
            float score = d;
            float hasta;
            if (atacantes.TryGetValue(v, out hasta) && Time.time < hasta) score -= 1000f;   // prioridad: quien ataca al Jugador
            if (score < mejorScore) { mejorScore = score; mejorV = v; mejorP = c; }
        }
        if (mejorV == null) return;
        sigDisparo = Time.time + cadencia;
        puntoObjetivo = mejorP; objetivoHasta = Time.time + 1.2f;
        if (rayo != null)
        {
            rayo.SetPosition(0, o + (mejorP - o).normalized * 0.2f);
            rayo.SetPosition(1, mejorP);
            rayo.enabled = true; rayoHasta = Time.time + 0.05f;
        }
        mejorV.RecibirDanio(danio);
        if (fuente != null) { fuente.pitch = Random.Range(0.95f, 1.05f); fuente.PlayOneShot(SonidosArmas.DronPew, 0.25f * volumenEfectos); }
    }

    // ---------- diálogo del dron (panel propio, grande y legible) ----------
    bool hitoC5, hitoG, hitoS;
    CanvasGroup dGrupo; TMP_Text dTexto; float dHasta;

    void ConstruirDialogo()
    {
        if (dGrupo != null) return;
        var go = new GameObject("DialogoDron");
        var cv = go.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 30;
        var cs = go.AddComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; cs.referenceResolution = new Vector2(1920, 1080); cs.matchWidthOrHeight = 0.5f;
        dGrupo = go.AddComponent<CanvasGroup>(); dGrupo.alpha = 0f; dGrupo.interactable = false; dGrupo.blocksRaycasts = false;
        var panel = new GameObject("Panel", typeof(RectTransform)); panel.transform.SetParent(go.transform, false);
        var rt = panel.GetComponent<RectTransform>(); rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f);
        rt.sizeDelta = new Vector2(1250, 150); rt.anchoredPosition = new Vector2(0, 150);
        var bg = panel.AddComponent<Image>(); bg.color = new Color(0.02f, 0.08f, 0.1f, 0.88f); bg.raycastTarget = false;
        var barra = new GameObject("Barra", typeof(RectTransform)); barra.transform.SetParent(panel.transform, false);
        var br = barra.GetComponent<RectTransform>(); br.anchorMin = new Vector2(0, 0); br.anchorMax = new Vector2(0, 1); br.pivot = new Vector2(0, 0.5f); br.sizeDelta = new Vector2(10, 0); br.anchoredPosition = Vector2.zero;
        var bi = barra.AddComponent<Image>(); bi.color = new Color(0.2f, 0.95f, 1f); bi.raycastTarget = false;
        var et = new GameObject("Etiqueta", typeof(RectTransform)); et.transform.SetParent(panel.transform, false);
        var er = et.GetComponent<RectTransform>(); er.anchorMin = new Vector2(0, 1); er.anchorMax = new Vector2(1, 1); er.pivot = new Vector2(0, 1); er.sizeDelta = new Vector2(-50, 36); er.anchoredPosition = new Vector2(30, -8);
        var ett = et.AddComponent<TextMeshProUGUI>(); ett.text = "DRON"; ett.fontSize = 26; ett.fontStyle = FontStyles.Bold; ett.color = new Color(0.2f, 0.95f, 1f); ett.raycastTarget = false;
        var tx = new GameObject("Texto", typeof(RectTransform)); tx.transform.SetParent(panel.transform, false);
        var tr = tx.GetComponent<RectTransform>(); tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = new Vector2(30, 10); tr.offsetMax = new Vector2(-24, -44);
        dTexto = tx.AddComponent<TextMeshProUGUI>(); dTexto.enableAutoSizing = true; dTexto.fontSizeMin = 26; dTexto.fontSizeMax = 40;
        dTexto.color = Color.white; dTexto.alignment = TextAlignmentOptions.Left; dTexto.raycastTarget = false;
    }

    // voz del dron: serie de pitidos electronicos cortos mientras aparece el texto
    static AudioClip clipBip;
    AudioSource vozSrc;
    static AudioClip Bip()
    {
        if (clipBip != null) return clipBip;
        int sr = 22050, n = (int)(sr * 0.07f); var d = new float[n];
        for (int i = 0; i < n; i++) { float t = i / (float)sr; float env = Mathf.Sin(Mathf.PI * i / n); d[i] = (Mathf.Sin(2f * Mathf.PI * 820f * t) * 0.7f + Mathf.Sin(2f * Mathf.PI * 1230f * t) * 0.3f) * env * 0.5f; }
        clipBip = AudioClip.Create("DronBip", n, 1, sr, false); clipBip.SetData(d, 0); return clipBip;
    }
    System.Collections.IEnumerator Voz(int letras)
    {
        if (vozSrc == null) { vozSrc = gameObject.AddComponent<AudioSource>(); vozSrc.spatialBlend = 0f; vozSrc.volume = 0.35f; vozSrc.playOnAwake = false; }
        int n = Mathf.Clamp(letras / 3, 4, 18);
        for (int i = 0; i < n; i++)
        {
            vozSrc.pitch = Random.Range(0.8f, 1.7f);
            vozSrc.PlayOneShot(Bip());
            yield return new WaitForSecondsRealtime(Random.Range(0.06f, 0.12f));
        }
    }

    public float HablandoHasta;   // momento (tiempo real) en que terminan sus pitidos

    public void Dialogo(string t)
    {
        ConstruirDialogo();
        HablandoHasta = Time.unscaledTime + Mathf.Clamp(t.Length / 3, 4, 18) * 0.09f + 0.2f;
        StartCoroutine(Voz(t.Length));
        if (t.StartsWith("Dron: ")) t = t.Substring(6);
        dTexto.text = Entrada.Adaptar(t);
        dHasta = Time.unscaledTime + Mathf.Max(5f, 3f + t.Length * 0.06f);
    }

    void ActualizarDialogo()
    {
        if (dGrupo == null) return;
        float objetivo = (Time.unscaledTime < dHasta && !Pausa.EnPausa) ? 1f : 0f;
        dGrupo.alpha = Mathf.MoveTowards(dGrupo.alpha, objetivo, 4f * Time.unscaledDeltaTime);
    }

    // ---------- pistas ----------
    float sigPista = 6f; int nPista;
    static bool TieneAlgunaArma() { for (int i = 0; i < EstadoJuego.armas.Length; i++) if (EstadoJuego.armas[i]) return true; return false; }
    static bool TieneLas4Armas() { for (int i = 0; i < 4; i++) if (!EstadoJuego.armas[i]) return false; return true; }

    static string Rumbo(Vector3 d)
    {
        string[] n = { "norte", "noreste", "este", "sureste", "sur", "suroeste", "oeste", "noroeste" };
        float a = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; if (a < 0) a += 360f;
        return n[Mathf.RoundToInt(a / 45f) % 8];
    }

    string Hacia(string que, Transform t)
    {
        Vector3 d = t.position - jug.position; d.y = 0;
        return "Dron: " + que + " a " + Mathf.RoundToInt(d.magnitude) + " m al " + Rumbo(d) + "."; 
    }

    Transform Cercano<T>(System.Func<T, Transform> raiz) where T : Component
    {
        Transform mejor = null; float md = float.MaxValue;
        foreach (var c in FindObjectsOfType<T>())
        {
            var t = raiz(c); if (t == null || !t.gameObject.activeInHierarchy) continue;
            float d = (t.position - jug.position).sqrMagnitude;
            if (d < md) { md = d; mejor = t; }
        }
        return mejor;
    }

    void Pistas()
    {
        if (Time.time < sigPista || InventarioArmas.Instancia == null || jug == null) return;
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "SampleScene") return;
        if (!EstadoJuego.misionAceptada) { sigPista = Time.time + 2f; return; }
        foreach (var kv in atacantes) if (Time.time < kv.Value) { sigPista = Time.time + 8f; return; }   // en combate no molesta
        string txt = null;
        if (nPista == 0) txt = "Dron: sistemas en línea. Pulsa M para abrir el mapa.";
        else if (!TieneLas4Armas())
        {
            var t = Cercano<RecogerArma>(c => c.name.Contains("Canon") ? null : c.transform);
            txt = t != null ? Hacia("Arma detectada", t) : null;
            if (txt != null && nPista % 3 == 2) txt += " Cuantas más armas tengas, mejor.";
        }
        else if (EstadoJuego.cristales < 10)
        {
            var t = Cercano<CristalRecogible>(c => c.raiz != null ? c.raiz.transform : c.transform.parent);
            txt = t != null ? Hacia("Cristal", t) + " ("+ EstadoJuego.cristales + "/10)" : null;
        }
        else if (!EstadoJuego.guardianDerrotado)
        {
            var g = FindObjectOfType<Guardian>();
            txt = g != null ? Hacia("El Guardián despertó. Lo detecto", g.transform) : "Dron: con 10 cristales el Guardián despertará.";
        }
        else if (!EstadoJuego.ofrendaHecha && JefeSerpiente.Actual == null)
        {
            if (!EstadoJuego.llaveRecogida) { var t = Cercano<LlaveCristal>(c => c.transform); txt = t != null ? Hacia("La llave de cristal del Guardián brilla", t) : "Dron: el Guardián dejó caer algo. Busca un resplandor violeta."; }
            else if (ObeliscoMundo.activados < ObeliscoMundo.Total) { var t = Cercano<Obelisco>(c => c.Encendido ? null : c.transform); txt = t != null ? Hacia("Obelisco apagado (" + ObeliscoMundo.activados + "/" + ObeliscoMundo.Total + ")", t) : null; }
            else { var t = Cercano<AltarOfrenda>(c => c.transform); txt = t != null ? Hacia("Los obeliscos están activos. Coloca la llave en el altar", t) : null; }
        }
        else if (!EstadoJuego.serpienteDerrotada)
        {
            txt = JefeSerpiente.Actual != null ? Hacia("La Serpiente de Cristal está", JefeSerpiente.Actual.transform) : "Dron: otra señal enorme se acerca. Prepárate.";
        }
        else if (!EstadoJuego.nucleoRecogido)
        {
            var t = Cercano<NucleoReparacion>(c => c.transform);
            txt = t != null ? Hacia("Núcleo de reparación", t) : null;
        }
        else
        {
            var t = Cercano<SalidaNivel>(c => c.transform);
            txt = t != null ? Hacia("Nave lista para reparar", t) : null;
        }
        nPista++;
        sigPista = Time.time + (txt != null ? (EntradaTactil.Activa ? 28f : 50f) : 10f);
        if (txt != null) Dialogo(txt);
    }

    // ---------- bucle ----------
    void Update()
    {
        ActualizarDialogo();
        if (Pausa.EnPausa) return;
        float dt = Time.deltaTime;
        if (jug == null)
        {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p == null) return;
            jug = p.transform; vidaJ = p.GetComponent<Vida>();
        }
        if (vidaJ != null && !suscrito) { vidaJ.AlRecibirDanio += AlDanioJugador; suscrito = true; }
        if (!mejorado && TieneAlgunaArma())
        {
            Mejorar();
            Dialogo("Ya tienes un arma. Activo mi modo de combate: yo me encargo de los que se acerquen.");
        }
        if (!hitoC5 && EstadoJuego.cristales >= 5) { hitoC5 = true; Dialogo("Cinco cristales. La red de energía responde a ti; sigue así."); }
        if (!hitosInit)
        {
            hitosInit = true;   // partida cargada: no repite lo que ya ocurrió
            hitoC10 = EstadoJuego.cristales >= 10 || EstadoJuego.guardianDerrotado;
            hitoLlave = EstadoJuego.llaveRecogida || EstadoJuego.ofrendaHecha;
            hitoOb1 = ObeliscoMundo.activados >= 1; hitoOb3 = ObeliscoMundo.activados >= 3;
            hitoOfrenda = EstadoJuego.ofrendaHecha; hitoNucleo = EstadoJuego.nucleoRecogido;
        }
        if (!hitoC10 && EstadoJuego.cristales >= 10)
        {
            hitoC10 = true;
            if (JefeControl.EquipoListo()) Dialogo("Diez cristales. La red despertó a su centinela: custodia estos cristales desde hace siglos. No quiere matarte, pero no te dejará llevártelos.");
            else { avisoEquipo = true; Dialogo("Diez cristales. La red va a despertar a su centinela y así no sobrevivirás. Consigue al menos " + JefeControl.ArmasMinimas + " armas: el centinela no aparecerá hasta que estés listo."); }
        }
        if (avisoEquipo && !hitoListo && JefeControl.EquipoListo() && !EstadoJuego.guardianDerrotado) { hitoListo = true; Dialogo("Con ese equipo ya puedes enfrentarlo. El centinela despierta."); }
        if (!hitoG && EstadoJuego.guardianDerrotado) { hitoG = true; Dialogo("El Guardián ha caído. Sentía que solo protegía… Dejó caer una llave de cristal: es el sello de un altar. Recógela."); }
        if (!hitoLlave && EstadoJuego.llaveRecogida) { hitoLlave = true; Dialogo("El altar está al este del valle y los tres obeliscos lo alimentan: enciéndelos primero. La serpiente se aferró al núcleo roto de la nave; el altar la hará salir."); }
        if (!hitoOb1 && ObeliscoMundo.activados >= 1) { hitoOb1 = true; Dialogo("Primer obelisco encendido. Siento vibrar la red bajo el suelo."); }
        if (!hitoOb3 && ObeliscoMundo.activados >= 3) { hitoOb3 = true; Dialogo("Los tres obeliscos están activos. El altar ya puede aceptar la llave."); }
        if (!hitoOfrenda && EstadoJuego.ofrendaHecha) { hitoOfrenda = true; Dialogo("El altar ha hablado. Algo enorme sube desde el lago… prepárate."); }
        if (!hitoNucleo && EstadoJuego.nucleoRecogido) { hitoNucleo = true; Dialogo("Núcleo recuperado. Vuelve a la nave y repárala; yo te cubro."); }
        if (!hitoS && EstadoJuego.serpienteDerrotada) { hitoS = true; Dialogo("La serpiente ya no está. Solo falta el núcleo para volver a casa."); }
        Pistas();

        // si el Jugador cae, el dron se apaga; reaparece con él
        if (vidaJ != null && vidaJ.Muerto)
        {
            if (!apagado)
            {
                apagado = true;
                if (cuerpo != null) cuerpo.gameObject.SetActive(false);
                if (foco != null) foco.enabled = false;
                if (destello != null) destello.enabled = false;
                if (rayo != null) rayo.enabled = false;
            }
            return;
        }
        if (apagado)
        {
            apagado = false; iniciado = false; vel = Vector3.zero;
            if (cuerpo != null) cuerpo.gameObject.SetActive(true);
            if (mejorado && destello != null) { destello.enabled = true; tMejora = 0.25f; }
        }
        if (!iniciado) { transform.position = Objetivo(); yaw = jug.eulerAngles.y; iniciado = true; }

        if (Entrada.Dron)
        {
            if (mejorado) modo = modo == Modo.Escolta ? Modo.Luz : (modo == Modo.Luz ? Modo.Descanso : Modo.Escolta);
            else modo = modo == Modo.Luz ? Modo.Escolta : Modo.Luz;
            ActualizarHud();
        }

        Vector3 obj = Esquivar(transform.position, Objetivo());
        float suav = modo == Modo.Descanso ? 0.12f : suavidad;
        Vector3 nueva = Vector3.SmoothDamp(transform.position, obj, ref vel, suav);
        nueva.y = Mathf.Max(nueva.y, Suelo(nueva) + 1.0f);
        transform.position = nueva;
        Empujar();

        // disparo
        if (rayo != null && rayo.enabled && Time.time >= rayoHasta) rayo.enabled = false;
        if (mejorado && modo == Modo.Escolta && Time.time >= sigDisparo) { sigDisparo = Time.time + 0.2f; Disparar(); }

        // orientación y balanceo
        float yawObj = jug.eulerAngles.y;
        if (Time.time < objetivoHasta && modo == Modo.Escolta)
        {
            Vector3 dd = puntoObjetivo - transform.position; dd.y = 0;
            if (dd.sqrMagnitude > 0.01f) yawObj = Quaternion.LookRotation(dd).eulerAngles.y;
        }
        yaw = Mathf.LerpAngle(yaw, yawObj, 1f - Mathf.Exp(-5f * dt));
        transform.rotation = Quaternion.Euler(0, yaw, 0);
        Vector3 vl = Quaternion.Inverse(transform.rotation) * vel;
        float pitchObj = Mathf.Clamp(vl.z * 4f, -18f, 18f), rollObj = Mathf.Clamp(-vl.x * 5f, -22f, 22f);
        pitchS = Mathf.Lerp(pitchS, pitchObj, 1f - Mathf.Exp(-6f * dt));
        rollS = Mathf.Lerp(rollS, rollObj, 1f - Mathf.Exp(-6f * dt));
        if (cuerpo != null)
            cuerpo.localRotation = Quaternion.Euler(pitchS + Mathf.Sin(Time.time * 1.3f) * 2f, 0, rollS + Mathf.Sin(Time.time * 1.1f + 1f) * 3f);

        // animación de la transformación
        if (tMejora >= 0f)
        {
            tMejora += dt;
            float a = Mathf.Clamp01(tMejora / 0.6f);
            if (alas != null) alas.localScale = Vector3.one * (a * a * (3f - 2f * a));
            if (destello != null)
            {
                float f = Mathf.Clamp01(1f - tMejora / 0.5f);
                destello.intensity = Mathf.Min(1.5f, 1.5f * f); destello.range = 6f;
                if (f <= 0f) destello.enabled = false;
            }
            if (tMejora > 0.7f) tMejora = -1f;
        }
        if (mejorado && alas != null && alas.gameObject.activeSelf && tMejora < 0f)
        {
            float aleteo = Mathf.Sin(Time.time * 9f) * 10f;
            for (int i = 0; i < alas.childCount; i++) { var al = alas.GetChild(i); float s = i == 0 ? 1f : -1f; al.localRotation = Quaternion.Euler(0, 0, s * (18f + aleteo)); }
        }

        // luz y brillos (siempre dentro de los topes)
        float noche = Noche();
        float objetivoLuz = modo == Modo.Luz ? intensidadMax * noche : 0f;
        intensidad = Mathf.MoveTowards(intensidad, objetivoLuz, 2f * dt);
        if (foco != null)
        {
            foco.intensity = Mathf.Min(intensidad, intensidadMax);
            foco.range = 12f;
            foco.enabled = intensidad > 0.02f;
            Vector3 f = jug.forward; f.y = 0; f.Normalize();
            Vector3 punto = jug.position + f * 7f; punto.y = Suelo(punto);
            foco.transform.rotation = Quaternion.LookRotation((punto - foco.transform.position).normalized, Vector3.up);
        }
        float pulso = 0.88f + 0.12f * Mathf.Sin(Time.time * 3f);
        float atenua = modo == Modo.Descanso ? 0.5f : 1f;
        float baseDia = mejorado ? 0.85f : 0.7f;
        if (mOjo != null) mOjo.SetColor("_EmissionColor", nOjo * Mathf.Min(emisionOjoMax, emisionOjoMax * Mathf.Lerp(baseDia, 1f, noche) * pulso * atenua));
        if (mAro != null) mAro.SetColor("_EmissionColor", nAro * Mathf.Min(emisionAroMax, emisionAroMax * (modo == Modo.Luz || mejorado ? 1f : 0.5f) * Mathf.Lerp(baseDia, 1f, noche) * atenua));
    }
}
