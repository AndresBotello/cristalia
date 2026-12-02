using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class Peaton : MonoBehaviour
{
    public enum Rol { Caminante, Sentador, Grupo }
    public Rol rol;
    public bool nocheQuedar, saluda;
    public Transform modelo, cuerpo, torso, cabeza, hombroI, hombroD, codoI, codoD, musloI, musloD, rodI, rodD;
    public GameObject taza;
    public int grupoId, grupoSlot;
    public float velMin = 1.2f, velMax = 1.6f;

    enum Est { Caminar, Pausa, Sentado, GrupoQuieto, Fila, Pedir, Beber, Entrando, Dentro, Saliendo, Agachado }
    enum Act { Punto, Banca, Fila, Puerta, Animal, Grupo, PuertaNoche }
    Est est = Est.Pausa; Act act = Act.Punto;

    GestorPeatones G;
    Renderer[] rends; Material[] mats; Collider col;
    bool trans; float alfa = 1f;
    Vector3 destino, dirElegida; Transform puerta;
    float vel, velAct, timer, tDecidir, bloqueado, pref = 1f, fase, cuerpoY0, tiempoEstado;
    int idxBanca = -1, colaIdx = -1, slotIdx = -1;
    Animal animal; float proxAnimal;
    bool dentroNoche;
    // pesos de pose
    float wSit, wAgach, wSaludo, wBeber, wChat;
    float saludoT, proxSaludo, globoT; bool enRango;
    GameObject globo; Transform camT;
    float miradaYaw, miradaObj, tMirada, offsetFase;
    RaycastHit[] hits = new RaycastHit[8];
    static readonly float[] angulos = { 0, 30, -30, 60, -60, 90, -90, 135, -135, 180 };
    static List<Peaton> todos = new List<Peaton>();

    void OnEnable() { todos.Add(this); }
    void OnDisable() { todos.Remove(this); }

    void Start()
    {
        G = GestorPeatones.I;
        rends = GetComponentsInChildren<Renderer>(true);
        var lista = new List<Material>();
        foreach (var r in rends) { if (r is TMP_SubMeshUI) continue; foreach (var m in r.materials) lista.Add(m); }
        mats = lista.ToArray();
        col = GetComponent<Collider>();
        cuerpoY0 = cuerpo.localPosition.y;
        offsetFase = Random.value * 6.28f;
        vel = Random.Range(velMin, velMax);
        proxSaludo = Random.Range(0f, 5f);
        if (taza != null) taza.SetActive(false);
        timer = Random.Range(0.2f, 3f); est = Est.Pausa;
    }

    // ---------------- util ----------------
    void ModoTransparente(bool t)
    {
        foreach (var m in mats)
        {
            if (t)
            {
                m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetFloat("_SrcBlend", 5); m.SetFloat("_DstBlend", 10); m.SetFloat("_ZWrite", 0);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = 3000;
            }
            else
            {
                m.SetFloat("_Surface", 0); m.SetFloat("_SrcBlend", 1); m.SetFloat("_DstBlend", 0); m.SetFloat("_ZWrite", 1);
                m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Opaque"); m.renderQueue = -1;
            }
        }
        trans = t;
    }

    void AplicarAlfa(float a)
    {
        alfa = a;
        if (a >= 0.999f) { if (trans) ModoTransparente(false); return; }
        if (!trans) ModoTransparente(true);
        foreach (var m in mats) { var c = m.GetColor("_BaseColor"); c.a = a; m.SetColor("_BaseColor", c); }
    }

    void Visible(bool v) { foreach (var r in rends) r.enabled = v; if (col != null) col.enabled = v; }

    void Girar(Vector3 dir, float gradosSeg, float dt)
    {
        dir.y = 0; if (dir.sqrMagnitude < 0.0001f) return;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir.normalized, Vector3.up), gradosSeg * dt);
    }

    bool Libre(Vector3 dir, float alcance)
    {
        Vector3 cand = transform.position + dir * 1.0f;
        if (G.EnZonaPortal(cand) && cand.sqrMagnitude < transform.position.sqrMagnitude) return false;
        if (Mathf.Abs(cand.x) > 94f || Mathf.Abs(cand.z) > 94f) return false;
        Vector3 p0 = transform.position + Vector3.up * 0.3f, p1 = transform.position + Vector3.up * 1.4f;
        int n = Physics.CapsuleCastNonAlloc(p0, p1, 0.28f, dir, hits, alcance, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var h = hits[i];
            if (h.collider.transform.IsChildOf(transform)) continue;
            if (h.collider.GetComponentInParent<Peaton>() != null) continue;
            if (h.distance <= 0.001f) continue;
            if (h.normal.y > 0.6f) continue;
            return false;
        }
        return true;
    }

    Vector3 Elegir(Vector3 dir)
    {
        for (int i = 0; i < angulos.Length; i++)
        {
            Vector3 d = Quaternion.Euler(0, angulos[i] * pref, 0) * dir;
            if (Libre(d, 1.3f)) { bloqueado = 0f; return d; }
        }
        bloqueado += 0.2f; return Vector3.zero;
    }

    // true si llegó
    bool Mover(Vector3 dest, float v, float dt, float tol, bool evitar)
    {
        Vector3 d = dest - transform.position; d.y = 0; float dist = d.magnitude;
        if (dist <= tol) return true;
        Vector3 dir = d / dist;
        if (evitar)
        {
            tDecidir -= dt;
            if (tDecidir <= 0f) { tDecidir = 0.15f + Random.value * 0.1f; dirElegida = Elegir(dir); }
            dir = dirElegida;
            if (dir == Vector3.zero)
            {
                if (bloqueado > 1.2f) { pref = -pref; bloqueado = 0f; if (est == Est.Caminar && (act == Act.Punto)) ElegirActividad(); }
                return false;
            }
        }
        if (G.jugador != null)
        {
            Vector3 aj = G.jugador.position - transform.position; aj.y = 0; float dj = aj.magnitude;
            if (dj < 2.2f && Vector3.Dot(dir, aj.normalized) > 0.2f) dir = (dir - aj.normalized * 1.0f).normalized;
        }
        Girar(dir, 420f, dt);
        float alin = Mathf.Clamp01(Vector3.Dot(transform.forward, dir) * 1.5f);
        Vector3 pos = transform.position + dir * (v * alin * dt);
        pos.x = Mathf.Clamp(pos.x, -95f, 95f); pos.z = Mathf.Clamp(pos.z, -95f, 95f); pos.y = 0f;
        transform.position = pos;
        velAct = v * alin;
        return false;
    }

    void Liberar()
    {
        if (idxBanca >= 0) { G.bancaOcupada[idxBanca] = false; idxBanca = -1; }
        if (colaIdx >= 0) { if (G.colas[colaIdx].slots[slotIdx] == this) G.colas[colaIdx].slots[slotIdx] = null; colaIdx = -1; slotIdx = -1; }
        animal = null;
        if (taza != null) taza.SetActive(false);
    }

    // ---------------- decisiones ----------------
    Vector3 PuntoAleatorio()
    {
        for (int i = 0; i < 8; i++)
        {
            var t = G.puntos[Random.Range(0, G.puntos.Length)].position;
            if ((t - transform.position).sqrMagnitude > 36f && !G.EnZonaPortal(t)) return t;
        }
        return G.puntos[0].position;
    }

    Transform PuertaAleatoria(Transform excepto)
    {
        for (int i = 0; i < 8; i++) { var p = G.puertas[Random.Range(0, G.puertas.Length)]; if (p != excepto) return p; }
        return G.puertas[0];
    }

    Transform PuertaCercana()
    {
        Transform mejor = null; float md = 1e9f;
        foreach (var p in G.puertas) { float d = (p.position - transform.position).sqrMagnitude; if (d < md) { md = d; mejor = p; } }
        return mejor;
    }

    void ElegirActividad()
    {
        Liberar();
        float v = vel * (G.noche && nocheQuedar ? 1.4f : 1f);
        if (G.noche && !nocheQuedar) { puerta = PuertaCercana(); destino = puerta.position; act = Act.PuertaNoche; est = Est.Caminar; return; }
        if (rol == Rol.Grupo) { destino = G.SlotGrupo(grupoId, grupoSlot); act = Act.Grupo; est = Est.Caminar; return; }
        float r = Random.value;
        if (rol == Rol.Sentador && r < 0.55f)
        {
            int b = G.BancaLibre();
            if (b >= 0) { idxBanca = b; G.bancaOcupada[b] = true; destino = G.bancas[b].position; act = Act.Banca; est = Est.Caminar; return; }
        }
        if (r < 0.2f)
        {
            int s; int c = G.ColaConHueco(out s);
            if (c >= 0) { colaIdx = c; slotIdx = s; G.colas[c].slots[s] = this; destino = G.PosSlot(c, s); act = Act.Fila; est = Est.Caminar; return; }
        }
        if (r < 0.34f) { puerta = PuertaAleatoria(null); destino = puerta.position; act = Act.Puerta; est = Est.Caminar; return; }
        if (r < 0.5f && Time.time > proxAnimal)
        {
            Animal mejor = null; float md = 14f * 14f;
            foreach (var a in Animal.todos) { if (a.EstaAcariciado || a.transform.position.sqrMagnitude < 90f) continue; float d = (a.transform.position - transform.position).sqrMagnitude; if (d < md) { md = d; mejor = a; } }
            if (mejor != null) { animal = mejor; destino = mejor.transform.position; act = Act.Animal; est = Est.Caminar; proxAnimal = Time.time + 45f; return; }
        }
        destino = PuntoAleatorio(); act = Act.Punto; est = Est.Caminar;
    }

    // ---------------- ciclo ----------------
    void Update()
    {
        if (G == null) { G = GestorPeatones.I; if (G == null) return; }
        float dt = Time.deltaTime; velAct = 0f; tiempoEstado += dt;
        float velAj = vel * ((G.noche && nocheQuedar) ? 1.4f : 1f);
        Vector3 aj = Vector3.zero; float dJ = 999f;
        if (G.jugador != null) { aj = G.jugador.position - transform.position; aj.y = 0; dJ = aj.magnitude; }

        if (est == Est.Dentro)
        {
            if (G.noche && !nocheQuedar) return;
            timer -= dt; if (timer <= 0f && (!dentroNoche || !G.noche)) Salir();
            return;
        }

        // noche: los que no se quedan se van a las puertas
        if (G.noche && !nocheQuedar && act != Act.PuertaNoche && est != Est.Entrando && est != Est.Saliendo)
        {
            ElegirActividad();
        }

        switch (est)
        {
            case Est.Pausa:
                timer -= dt;
                if (timer <= 0f) ElegirActividad();
                break;
            case Est.Caminar:
                {
                    if (act == Act.Animal) { if (animal == null || animal.EstaAcariciado) { ElegirActividad(); break; } destino = animal.transform.position; }
                    bool cerca = false; float tol = 0.7f; bool evitar = true;
                    Vector3 dd = destino - transform.position; dd.y = 0;
                    if (act == Act.Banca || act == Act.Fila || act == Act.Grupo) { tol = 0.12f; if (dd.magnitude < 2.2f) evitar = false; }
                    if (act == Act.Puerta || act == Act.PuertaNoche) tol = 0.9f;
                    if (act == Act.Animal) tol = 0.95f;
                    if (act == Act.Fila && colaIdx >= 0 && slotIdx > 0 && G.colas[colaIdx].slots[slotIdx - 1] == null) AvanzarCola();
                    if (act == Act.Fila && colaIdx >= 0) destino = G.PosSlot(colaIdx, slotIdx);
                    cerca = Mover(destino, velAj, dt, tol, evitar);
                    if (cerca) Llegar();
                    break;
                }
            case Est.Sentado:
                timer -= dt; Girar(G.DirBanca(idxBanca), 240f, dt);
                transform.position = Vector3.MoveTowards(transform.position, new Vector3(G.bancas[idxBanca].position.x, 0, G.bancas[idxBanca].position.z), 0.8f * dt);
                if (timer <= 0f) { Liberar(); est = Est.Pausa; timer = 0.3f; }
                break;
            case Est.GrupoQuieto:
                {
                    Girar(G.grupos[grupoId].position - transform.position, 200f, dt);
                    tMirada -= dt;
                    if (tMirada <= 0f)
                    {
                        tMirada = Random.Range(2f, 4.5f);
                        int s2 = (grupoSlot + 1 + Random.Range(0, 2)) % 3;
                        Vector3 otro = G.SlotGrupo(grupoId, s2) - transform.position; otro.y = 0;
                        miradaObj = Mathf.Clamp(Vector3.SignedAngle(transform.forward, otro, Vector3.up), -60f, 60f);
                    }
                    break;
                }
            case Est.Fila:
                {
                    if (slotIdx > 0 && G.colas[colaIdx].slots[slotIdx - 1] == null) AvanzarCola();
                    Vector3 sp = G.PosSlot(colaIdx, slotIdx);
                    Mover(sp, 0.8f, dt, 0.08f, false);
                    Girar(G.colas[colaIdx].mira, 240f, dt);
                    if (slotIdx == 0 && (sp - transform.position).sqrMagnitude < 0.04f) { est = Est.Pedir; timer = 2.2f; }
                    break;
                }
            case Est.Pedir:
                timer -= dt; Girar(G.colas[colaIdx].mira, 240f, dt);
                if (timer <= 0f) { est = Est.Beber; timer = 6f; if (taza != null) taza.SetActive(true); }
                break;
            case Est.Beber:
                timer -= dt; Girar(G.colas[colaIdx].mira, 240f, dt);
                if (timer <= 0f) { Liberar(); est = Est.Pausa; timer = 0.5f; }
                break;
            case Est.Entrando:
                timer -= dt; AplicarAlfa(Mathf.Clamp01(timer));
                if (timer <= 0f)
                {
                    Visible(false); est = Est.Dentro; timer = Random.Range(10f, 20f);
                    dentroNoche = G.noche && !nocheQuedar;
                    if (!dentroNoche) { }
                }
                break;
            case Est.Saliendo:
                timer -= dt; AplicarAlfa(1f - Mathf.Clamp01(timer));
                Mover(transform.position + transform.forward * 3f, vel * 0.6f, dt, 0.01f, false);
                if (timer <= 0f) { AplicarAlfa(1f); ElegirActividad(); }
                break;
            case Est.Agachado:
                timer -= dt;
                if (animal != null) Girar(animal.transform.position - transform.position, 300f, dt);
                if (timer <= 0f) { animal = null; est = Est.Pausa; timer = 0.4f; }
                break;
        }

        // el jugador: apartarse si está a menos de 1.5
        if (dJ < 1.5f && est != Est.Sentado && est != Est.Dentro && est != Est.Entrando)
        {
            Vector3 away = -aj.normalized; if (aj.sqrMagnitude < 0.0001f) away = transform.right;
            float f = Mathf.Lerp(2.4f, 0.4f, dJ / 1.5f);
            Vector3 np = transform.position + away * f * dt;
            if (!G.EnZonaPortal(np) || np.sqrMagnitude > transform.position.sqrMagnitude) { np.y = 0; transform.position = np; }
        }
        // separación entre personas
        for (int i = 0; i < todos.Count; i++)
        {
            var o = todos[i]; if (o == this || o.est == Est.Dentro) continue;
            Vector3 d = transform.position - o.transform.position; d.y = 0; float m = d.magnitude;
            if (m < 0.55f && m > 0.001f) transform.position += d / m * (0.55f - m) * 0.5f * Mathf.Min(1f, dt * 8f);
        }

        // saludo
        if (saluda && est != Est.Entrando && est != Est.Saliendo && est != Est.Agachado)
        {
            bool dentro = dJ < 3f;
            if (dentro && !enRango && Time.time > proxSaludo && Random.value < 0.75f) { saludoT = 2.2f; proxSaludo = Time.time + 30f; MostrarGlobo(); }
            enRango = dentro;
        }
        if (saludoT > 0f) saludoT -= dt;
        if (globoT > 0f) { globoT -= dt; if (globoT <= 0f && globo != null) globo.SetActive(false); }

        // estados con pose
        Animar(dt, dJ, aj);
    }

    void AvanzarCola()
    {
        var c = G.colas[colaIdx];
        if (slotIdx > 0 && c.slots[slotIdx - 1] == null) { c.slots[slotIdx] = null; slotIdx--; c.slots[slotIdx] = this; if (est != Est.Fila && est != Est.Caminar) est = Est.Fila; }
    }

    void Llegar()
    {
        switch (act)
        {
            case Act.Punto: est = Est.Pausa; timer = Random.Range(1f, 4f); break;
            case Act.Banca: est = Est.Sentado; timer = Random.Range(20f, 40f); break;
            case Act.Grupo: est = Est.GrupoQuieto; tMirada = 0.5f; break;
            case Act.Fila: est = Est.Fila; break;
            case Act.Puerta: case Act.PuertaNoche: est = Est.Entrando; timer = 1f; break;
            case Act.Animal:
                est = Est.Agachado; timer = 3f; proxAnimal = Time.time + 45f;
                if (animal != null) animal.Acariciar();
                break;
        }
        tiempoEstado = 0f;
    }

    void Salir()
    {
        var p = PuertaAleatoria(puerta); puerta = p;
        Vector3 pos = p.position; pos.y = 0;
        if (G.EnZonaPortal(pos)) pos = pos.normalized * 9f;
        transform.position = pos;
        Vector3 haciaCentro = -pos; haciaCentro.y = 0;
        transform.rotation = Quaternion.LookRotation(haciaCentro.normalized, Vector3.up);
        Visible(true); AplicarAlfa(0.01f); est = Est.Saliendo; timer = 1f; act = Act.Punto;
        if (rol == Rol.Grupo) act = Act.Grupo;
        dentroNoche = false;
    }

    // ---------------- globo ----------------
    void MostrarGlobo()
    {
        if (globo == null)
        {
            globo = new GameObject("Globo"); globo.transform.SetParent(cabeza, false); globo.transform.localPosition = new Vector3(0, 0.42f, 0);
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(q.GetComponent<Collider>()); q.transform.SetParent(globo.transform, false);
            q.transform.localScale = new Vector3(0.46f, 0.2f, 1f); q.transform.localPosition = new Vector3(0, 0, 0.004f);
            var mr = q.GetComponent<MeshRenderer>(); var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); m.SetColor("_BaseColor", new Color(0.75f, 0.75f, 0.77f)); mr.sharedMaterial = m;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var tg = new GameObject("Texto"); tg.transform.SetParent(globo.transform, false); tg.transform.localPosition = Vector3.zero;
            var t = tg.AddComponent<TextMeshPro>(); t.text = "Hola"; t.fontSize = 1.1f; t.alignment = TextAlignmentOptions.Center; t.color = new Color(0.1f, 0.1f, 0.12f);
            t.rectTransform.sizeDelta = new Vector2(0.46f, 0.2f);
        }
        globo.SetActive(true); globoT = 2.2f;
    }

    // ---------------- animación ----------------
    void Animar(float dt, float dJ, Vector3 aj)
    {
        bool sent = est == Est.Sentado;
        bool agach = est == Est.Agachado;
        bool beb = est == Est.Beber;
        bool chat = est == Est.GrupoQuieto;
        wSit = Mathf.MoveTowards(wSit, sent ? 1f : 0f, dt * 3f);
        wAgach = Mathf.MoveTowards(wAgach, agach ? 1f : 0f, dt * 3f);
        wBeber = Mathf.MoveTowards(wBeber, beb ? 1f : 0f, dt * 4f);
        wChat = Mathf.MoveTowards(wChat, chat ? 1f : 0f, dt * 3f);
        wSaludo = Mathf.MoveTowards(wSaludo, saludoT > 0f ? 1f : 0f, dt * 5f);

        float amp = Mathf.Clamp01(velAct / 1.2f);
        fase += velAct * dt * 2.6f;
        float t = Time.time + offsetFase;
        float sn = Mathf.Sin(fase), cs = Mathf.Cos(fase);
        // piernas
        float thI = -sn * 28f * amp, thD = sn * 28f * amp;
        float knI = amp * (Mathf.Max(0f, cs) * 45f + 4f), knD = amp * (Mathf.Max(0f, -cs) * 45f + 4f);
        // brazos
        float shI = sn * 22f * amp, shD = -sn * 22f * amp;
        float shIz = 3f, shDz = -3f; float elI = -(8f + 14f * amp), elD = -(8f + 14f * amp);
        shDz = 3f; shIz = -3f;
        float cuerpoY = cuerpoY0 + Mathf.Abs(sn) * 0.025f * amp;
        float torsoY = sn * 5f * amp, torsoX = 0f;
        float respira = Mathf.Sin(t * 1.6f) * 0.004f; cuerpoY += respira;

        // sentarse
        if (wSit > 0f)
        {
            thI = Mathf.Lerp(thI, -88f, wSit); thD = Mathf.Lerp(thD, -88f, wSit);
            knI = Mathf.Lerp(knI, 88f, wSit); knD = Mathf.Lerp(knD, 88f, wSit);
            cuerpoY -= 0.5f * wSit;
            shI = Mathf.Lerp(shI, -35f, wSit); shD = Mathf.Lerp(shD, -35f, wSit);
            elI = Mathf.Lerp(elI, -35f, wSit); elD = Mathf.Lerp(elD, -35f, wSit);
        }
        // agacharse a acariciar
        if (wAgach > 0f)
        {
            thI = Mathf.Lerp(thI, -105f, wAgach); thD = Mathf.Lerp(thD, -105f, wAgach);
            knI = Mathf.Lerp(knI, 125f, wAgach); knD = Mathf.Lerp(knD, 125f, wAgach);
            cuerpoY -= 0.42f * wAgach; torsoX += 25f * wAgach;
            shD = Mathf.Lerp(shD, -55f + Mathf.Sin(t * 5f) * 8f, wAgach); elD = Mathf.Lerp(elD, -25f, wAgach);
            shI = Mathf.Lerp(shI, -40f, wAgach); elI = Mathf.Lerp(elI, -40f, wAgach);
        }
        // conversación
        if (wChat > 0f)
        {
            shD = Mathf.Lerp(shD, -35f + Mathf.Sin(t * 2.3f) * 18f, wChat); elD = Mathf.Lerp(elD, -60f + Mathf.Sin(t * 3.1f) * 25f, wChat);
            float act2 = Mathf.Max(0f, Mathf.Sin(t * 0.9f + 1.5f));
            shI = Mathf.Lerp(shI, -20f - act2 * 25f, wChat); elI = Mathf.Lerp(elI, -40f - act2 * 30f, wChat);
            torsoY += Mathf.Sin(t * 0.7f) * 4f * wChat;
        }
        // beber
        if (wBeber > 0f)
        {
            float sorbo = 0.5f + 0.5f * Mathf.Sin(t * 1.3f);
            shD = Mathf.Lerp(shD, -40f, wBeber); elD = Mathf.Lerp(elD, -70f - 55f * sorbo, wBeber);
        }
        // saludo con la mano
        float shDzF = shDz;
        if (wSaludo > 0f)
        {
            shD = Mathf.Lerp(shD, -10f, wSaludo); shDzF = Mathf.Lerp(shDz, 150f, wSaludo);
            elD = Mathf.Lerp(elD, 0f, wSaludo);
        }
        float elDz = wSaludo * Mathf.Sin(Time.time * 12f) * 25f;

        cuerpo.localPosition = new Vector3(0, cuerpoY, 0);
        musloI.localRotation = Quaternion.Euler(thI, 0, 0); musloD.localRotation = Quaternion.Euler(thD, 0, 0);
        rodI.localRotation = Quaternion.Euler(knI, 0, 0); rodD.localRotation = Quaternion.Euler(knD, 0, 0);
        hombroI.localRotation = Quaternion.Euler(shI, 0, shIz); hombroD.localRotation = Quaternion.Euler(shD, 0, shDzF);
        codoI.localRotation = Quaternion.Euler(elI, 0, 0); codoD.localRotation = Quaternion.Euler(elD, 0, elDz);
        torso.localRotation = Quaternion.Euler(torsoX, torsoY, 0);

        // cabeza
        float yaw = 0f, pitch = 0f;
        if (wChat > 0f) { miradaYaw = Mathf.Lerp(miradaYaw, miradaObj, 1f - Mathf.Exp(-4f * dt)); yaw = miradaYaw * wChat; }
        if (saludoT > 0f && dJ < 6f) { yaw = Mathf.Clamp(Vector3.SignedAngle(transform.forward, aj, Vector3.up), -60f, 60f); }
        if (agach && animal != null) pitch = 25f;
        if (beb) pitch = -10f * wBeber;
        cabeza.localRotation = Quaternion.Slerp(cabeza.localRotation, Quaternion.Euler(pitch - torsoX * 0.5f, yaw, 0), 1f - Mathf.Exp(-8f * dt));
    }

    void LateUpdate()
    {
        if (globo != null && globo.activeSelf)
        {
            if (camT == null && Camera.main != null) camT = Camera.main.transform;
            if (camT != null) globo.transform.rotation = Quaternion.LookRotation(globo.transform.position - camT.position, Vector3.up);
        }
    }
}
