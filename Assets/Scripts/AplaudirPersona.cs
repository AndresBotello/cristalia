using UnityEngine;

// Anima a un peatón que se une a la celebración: camina a su sitio y aplaude.
// Sustituye temporalmente a Peaton (que se desactiva mientras tanto).
public class AplaudirPersona : MonoBehaviour
{
    public Transform cuerpo, torso, cabeza, hombroI, hombroD, codoI, codoD, musloI, musloD, rodI, rodD;
    public Vector3 destino;
    public Transform mirarA;        // el Jugador (null = mirar a la plaza)
    public Vector3 centro;          // plaza
    public float velocidad = 2.3f;
    public float limiteLlegada = 25f;

    float fase, offset, t0, velAct;
    bool llego;

    void Start() { offset = Random.value * 6.28f; t0 = Time.time; }

    void Update()
    {
        float dt = Time.deltaTime;
        Vector3 d = destino - transform.position; d.y = 0f;
        velAct = 0f;
        if (!llego)
        {
            if (d.magnitude <= 0.15f || Time.time - t0 > limiteLlegada)
            {
                llego = true;
                var p = destino; p.y = 0f; transform.position = p;
            }
            else
            {
                Girar(d, 420f, dt);
                float alin = Mathf.Clamp01(Vector3.Dot(transform.forward, d.normalized) * 1.5f);
                Vector3 np = transform.position + d.normalized * velocidad * alin * dt; np.y = 0f;
                transform.position = np; velAct = velocidad * alin;
            }
        }
        else
        {
            Vector3 hacia = (mirarA != null ? mirarA.position : centro) - transform.position;
            Girar(hacia, 240f, dt);
        }
        Animar(dt);
    }

    void Girar(Vector3 dir, float gradosSeg, float dt)
    {
        dir.y = 0f; if (dir.sqrMagnitude < 0.0001f) return;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir.normalized, Vector3.up), gradosSeg * dt);
    }

    void Animar(float dt)
    {
        float t = Time.time + offset;
        float amp = Mathf.Clamp01(velAct / 1.2f);
        fase += velAct * dt * 2.6f;
        float sn = Mathf.Sin(fase), cs = Mathf.Cos(fase);

        float thI = -sn * 28f * amp, thD = sn * 28f * amp;
        float knI = amp * (Mathf.Max(0f, cs) * 45f + 4f), knD = amp * (Mathf.Max(0f, -cs) * 45f + 4f);
        float cuerpoY = 0.9f + Mathf.Abs(sn) * 0.025f * amp;

        float shI, shD, zI, zD, elI, elD;
        if (llego)
        {
            // aplauso: manos que se juntan y se separan
            float osc = 0.5f + 0.5f * Mathf.Sin(t * 11f);
            shI = shD = -50f;
            zI = 8f + 20f * osc; zD = -zI;
            elI = elD = -80f;
            cuerpoY += Mathf.Abs(Mathf.Sin(t * 5.5f)) * 0.02f;
        }
        else
        {
            shI = sn * 22f * amp; shD = -sn * 22f * amp;
            zI = -3f; zD = 3f; elI = elD = -(8f + 14f * amp);
        }

        if (cuerpo != null) cuerpo.localPosition = new Vector3(0f, cuerpoY, 0f);
        if (musloI != null) musloI.localRotation = Quaternion.Euler(thI, 0, 0);
        if (musloD != null) musloD.localRotation = Quaternion.Euler(thD, 0, 0);
        if (rodI != null) rodI.localRotation = Quaternion.Euler(knI, 0, 0);
        if (rodD != null) rodD.localRotation = Quaternion.Euler(knD, 0, 0);
        if (hombroI != null) hombroI.localRotation = Quaternion.Euler(shI, 0, zI);
        if (hombroD != null) hombroD.localRotation = Quaternion.Euler(shD, 0, zD);
        if (codoI != null) codoI.localRotation = Quaternion.Euler(elI, 0, 0);
        if (codoD != null) codoD.localRotation = Quaternion.Euler(elD, 0, 0);
        if (torso != null) torso.localRotation = Quaternion.Euler(0f, sn * 5f * amp, 0f);
        if (cabeza != null) cabeza.localRotation = Quaternion.Slerp(cabeza.localRotation, Quaternion.identity, 1f - Mathf.Exp(-8f * dt));
    }
}
