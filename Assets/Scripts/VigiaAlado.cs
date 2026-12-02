using UnityEngine;

// Enemigo volador: patrulla sobre su nido y se lanza en picado contra el jugador.
public class VigiaAlado : MonoBehaviour
{
    public Vector3 hogar;
    public float radioHogar = 13f, alturaVuelo = 7f, rangoDeteccion = 36f, danio = 14f;
    public float velPatrulla = 6f, velPicado = 17f;

    enum E { Patrulla, Apuntar, Picar, Retirada }
    E estado = E.Patrulla;
    Transform jugador; Vida vJug, vida;
    Transform alaI, alaD; Material matOjo;
    float ang, tEstado, enfriamiento = 2f, fase;
    Vector3 vel;
    Color colorOjo = new Color(1f, 0.3f, 1f);

    public static GameObject Crear(Vector3 pos, Vector3 hogar)
    {
        var g = new GameObject("Vigia");
        g.transform.position = pos;
        var cuerpo = EnemigosUtil.Mat(new Color(0.14f, 0.07f, 0.2f));
        var ala = EnemigosUtil.Mat(new Color(0.25f, 0.1f, 0.35f));
        var ojo = EnemigosUtil.MatUnico(new Color(1f, 0.3f, 1f), 3f);
        EnemigosUtil.Prim(PrimitiveType.Sphere, g.transform, Vector3.zero, new Vector3(0.6f, 0.5f, 0.95f), cuerpo);
        EnemigosUtil.Prim(PrimitiveType.Sphere, g.transform, new Vector3(0, 0.05f, 0.5f), new Vector3(0.38f, 0.34f, 0.4f), cuerpo);
        var o1 = EnemigosUtil.Prim(PrimitiveType.Sphere, g.transform, new Vector3(0.12f, 0.1f, 0.68f), Vector3.one * 0.11f, ojo);
        var o2 = EnemigosUtil.Prim(PrimitiveType.Sphere, g.transform, new Vector3(-0.12f, 0.1f, 0.68f), Vector3.one * 0.11f, ojo);
        EnemigosUtil.Prim(PrimitiveType.Cube, g.transform, new Vector3(0, 0, -0.65f), new Vector3(0.08f, 0.05f, 0.7f), cuerpo);
        var pI = new GameObject("AlaI").transform; pI.SetParent(g.transform, false); pI.localPosition = new Vector3(-0.2f, 0.1f, 0.05f);
        var pD = new GameObject("AlaD").transform; pD.SetParent(g.transform, false); pD.localPosition = new Vector3(0.2f, 0.1f, 0.05f);
        EnemigosUtil.Prim(PrimitiveType.Cube, pI, new Vector3(-0.7f, 0, 0), new Vector3(1.4f, 0.03f, 0.55f), ala);
        EnemigosUtil.Prim(PrimitiveType.Cube, pD, new Vector3(0.7f, 0, 0), new Vector3(1.4f, 0.03f, 0.55f), ala);
        var sc = g.AddComponent<SphereCollider>(); sc.radius = 0.65f;
        var v = g.AddComponent<Vida>(); v.vidaMax = v.vida = 38f; v.regeneracionPorSegundo = 0f;
        var vig = g.AddComponent<VigiaAlado>();
        vig.hogar = hogar; vig.alaI = pI; vig.alaD = pD; vig.matOjo = ojo; vig.vida = v;
        vig.ang = Random.value * 6.283f; vig.fase = Random.value * 6f;
        v.AlMorir += vig.AlMorir;
        return g;
    }

    void AlMorir(Vida v)
    {
        EfectosRuntime.Rafaga(transform.position, colorOjo, new Color(0.3f, 0.1f, 0.4f, 0f), 22, 0.2f, 5f, 0.7f, true, 1f, 0.4f);
        EnemigosUtil.Sonido(EfectosRuntime.Silbido(), transform.position, 0.6f);
    }

    void Update()
    {
        float dt = Time.deltaTime; if (dt <= 0f) return;
        if (vida != null && vida.Muerto) return;
        if (jugador == null) jugador = EnemigosUtil.BuscarJugador(out vJug);
        bool vivoJ = jugador != null && (vJug == null || !vJug.Muerto);
        bool hostil = EstadoJuego.misionAceptada && vivoJ;
        Vector3 pos = transform.position;
        Vector3 objetivo = pos;
        float vmax = velPatrulla;
        tEstado += dt; enfriamiento -= dt;

        switch (estado)
        {
            case E.Patrulla:
                ang += dt * 0.45f;
                objetivo = hogar + new Vector3(Mathf.Sin(ang), 0, Mathf.Cos(ang)) * radioHogar;
                objetivo.y = EnemigosUtil.Suelo(objetivo) + alturaVuelo + Mathf.Sin(Time.time + fase) * 1.2f;
                if (hostil && enfriamiento <= 0f && Vector3.Distance(pos, jugador.position) < rangoDeteccion
                    && Vector3.Distance(jugador.position, hogar) < 55f)
                { estado = E.Apuntar; tEstado = 0f; EnemigosUtil.Sonido(EfectosRuntime.Silbido(), pos, 0.5f); }
                break;
            case E.Apuntar:
                if (!hostil) { estado = E.Patrulla; break; }
                objetivo = jugador.position + Vector3.up * 6f; vmax = 11f;
                SetOjo(1f + 2f * Mathf.PingPong(tEstado * 6f, 1f));
                if (tEstado > 1.0f) { estado = E.Picar; tEstado = 0f; }
                break;
            case E.Picar:
                if (!hostil) { estado = E.Patrulla; break; }
                objetivo = jugador.position + Vector3.up * 1.0f; vmax = velPicado;
                if (Vector3.Distance(pos, objetivo) < 1.3f)
                {
                    if (vJug != null) vJug.RecibirDanio(danio);
                    EfectosRuntime.Rafaga(objetivo, colorOjo, new Color(1, 1, 1, 0), 8, 0.15f, 3f, 0.4f, true);
                    estado = E.Retirada; tEstado = 0f; break;
                }
                if (tEstado > 1.6f || pos.y < EnemigosUtil.Suelo(pos) + 0.4f) { estado = E.Retirada; tEstado = 0f; }
                break;
            case E.Retirada:
                SetOjo(1f);
                objetivo = pos + (hostil ? (pos - jugador.position).normalized * 8f : Vector3.zero);
                objetivo.y = EnemigosUtil.Suelo(objetivo) + alturaVuelo + 3f; vmax = 10f;
                if (tEstado > 2.2f) { estado = E.Patrulla; enfriamiento = Random.Range(2f, 3.5f); }
                break;
        }

        // regreso al hogar si se aleja demasiado
        if (estado == E.Patrulla && Vector3.Distance(pos, hogar) > 40f) { objetivo = hogar + Vector3.up * alturaVuelo; vmax = 10f; }

        Vector3 hacia = objetivo - pos;
        Vector3 vDeseada = hacia.sqrMagnitude > 0.01f ? hacia.normalized * Mathf.Min(vmax, hacia.magnitude * 2.5f + 1f) : Vector3.zero;
        vel = Vector3.Lerp(vel, vDeseada, 1f - Mathf.Exp(-(estado == E.Picar ? 7f : 3f) * dt));
        pos += vel * dt;
        pos.x = Mathf.Clamp(pos.x, -95f, 95f); pos.z = Mathf.Clamp(pos.z, -95f, 95f);
        float minY = EnemigosUtil.Suelo(pos) + (estado == E.Picar ? 0.4f : 1.5f);
        if (pos.y < minY) { pos.y = minY; if (vel.y < 0) vel.y = 0; }
        transform.position = pos;

        if (vel.sqrMagnitude > 0.5f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(vel.normalized), 1f - Mathf.Exp(-6f * dt));

        float batido = Mathf.Sin(Time.time * (estado == E.Picar ? 6f : 16f) + fase) * (estado == E.Picar ? 10f : 38f);
        alaI.localRotation = Quaternion.Euler(0, 0, -batido); alaD.localRotation = Quaternion.Euler(0, 0, batido);
    }

    void SetOjo(float k)
    {
        if (matOjo != null && matOjo.HasProperty("_EmissionColor")) matOjo.SetColor("_EmissionColor", colorOjo * k);
    }
}
