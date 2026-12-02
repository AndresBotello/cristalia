using UnityEngine;

// Animacion fluida del Guardian: respiracion, balanceo, inclinacion en giros, agachado antes de atacar,
// rodillas, cola articulada, cabeza que se adelanta al cuerpo y brasas flotando alrededor.
public partial class Guardian
{
    Transform[] rodillas;
    Transform colaPivote, gema, mandibula;
    float mandAng;
    Transform[] colaSegs;
    Vector3 gemaEscala = Vector3.one;
    ParticleSystem brasas;
    bool anticipando;
    float respira, yawPrev, velPrev, rollAct, pitchAct, agachar, aterriza, altPrev, cabYaw, bobX;

    void PrepararAnimacion()
    {
        rodillas = new Transform[patas.Length];
        for (int i = 0; i < patas.Length; i++) rodillas[i] = patas[i].Find("Rodilla");
        colaPivote = transform.Find("Visual/ColaPivote");
        var lista = new System.Collections.Generic.List<Transform>();
        var p = colaPivote;
        while (p != null) { var sg = p.Find("ColaSeg" + lista.Count) ?? FindSeg(p, lista.Count); if (sg == null) break; lista.Add(sg); p = sg; }
        colaSegs = lista.ToArray();
        gema = transform.Find("Visual/Costra/GemaPecho");
        mandibula = transform.Find("Visual/Cabeza/MandibulaPivote");
        if (gema != null) gemaEscala = gema.localScale;
        var vis = transform.Find("Visual");
        if (vis != null)
        {
            brasas = EfectosRuntime.Continuo(vis, new Vector3(0f, 2.6f, 0f), new Color(1f, 0.55f, 0.15f, 1f), new Color(1f, 0.85f, 0.4f, 1f), 5f, 0.26f, 0.8f, 3f, true, 0.4f);
            var sh = brasas.shape; sh.radius = 2.3f;
            var m = brasas.main; m.gravityModifier = -0.06f; m.maxParticles = 40;
        }
    }

    static Transform FindSeg(Transform padre, int i)
    {
        foreach (Transform c in padre) if (c.name == "ColaSeg" + i) return c;
        return null;
    }

    void AnimarCuerpo(float dt)
    {
        float dtS = Mathf.Max(dt, 0.0001f);
        bool mueve = velActual > 0.1f;
        float ampF = Mathf.Clamp01(velActual / 3f);

        // respiracion: mas rapida con las fases
        float frec = faseActual >= 3 ? 2.7f : (faseActual == 2 ? 2.1f : 1.5f);
        respira += dt * frec;
        float resp = Mathf.Sin(respira) * 0.5f + 0.5f;

        // giro y aceleracion -> inclinacion del cuerpo
        float yaw = transform.eulerAngles.y;
        float yawRate = Mathf.DeltaAngle(yawPrev, yaw) / dtS; yawPrev = yaw;
        float acc = (velCuerpo - velPrev) / dtS; velPrev = velCuerpo;
        float rollObj = Mathf.Clamp(-yawRate * 0.06f, -9f, 9f) + (mueve ? Mathf.Sin(fase) * 2.5f * ampF : 0f);
        if (estado == Estado.Aturdido) rollObj += Mathf.Sin(Time.time * 5f) * 6f;
        float pitchObj = Mathf.Clamp(acc * 0.45f, -5f, 5f) + (estado == Estado.Embestir ? 7f : 0f);
        float k1 = 1f - Mathf.Exp(-dt * 6f);
        rollAct = Mathf.Lerp(rollAct, rollObj, k1); pitchAct = Mathf.Lerp(pitchAct, pitchObj, k1);

        // agachado: preparar embestida, aviso de habilidad, recuperacion pesada
        float agObj = 0f;
        if (estado == Estado.Preparar) agObj = Mathf.Clamp01(t / 0.35f);
        else if (anticipando) agObj = 1f;
        else if (estado == Estado.Recuperar) agObj = 0.4f * (1f - Mathf.Clamp01(t / 0.5f));
        else if (estado == Estado.Perseguir && mueve) agObj = 0.22f;   // acecha con el cuerpo bajo
        agachar = Mathf.Lerp(agachar, agObj, 1f - Mathf.Exp(-dt * (agObj > agachar ? 14f : 7f)));

        // golpe al aterrizar
        if (altPrev > 0.5f && alturaExtra <= 0.05f) aterriza = 1f;
        altPrev = alturaExtra;
        aterriza = Mathf.MoveTowards(aterriza, 0f, dt * 1.8f);
        float sq = aterriza * aterriza;

        float rug = rugidoAnim > 0f ? Mathf.Sin(Mathf.PI * Mathf.Clamp01(rugidoAnim / 1.2f)) : 0f;

        if (visual != null)
        {
            float rebote = mueve ? Mathf.Abs(Mathf.Sin(fase)) * 0.14f * ampF : 0f;
            bobX = mueve ? Mathf.Sin(fase) * 0.07f * ampF : 0f;
            float y = rebote + resp * 0.05f - agachar * 0.55f - sq * 0.5f;
            visual.localPosition = Vector3.Lerp(visual.localPosition, new Vector3(bobX, y, 0f), 1f - Mathf.Exp(-dt * 14f));
            float pit = pitchAct + agachar * 6f - rug * 9f;
            visual.localRotation = Quaternion.Slerp(visual.localRotation, Quaternion.Euler(pit, 0f, rollAct), 1f - Mathf.Exp(-dt * 10f));
            float esc = 1f + resp * 0.012f + rug * 0.04f;
            visual.localScale = new Vector3(esc, 1f + resp * 0.02f + rug * 0.03f - sq * 0.06f, esc + sq * 0.04f);
        }

        if (cabeza != null)
        {
            float pitch = 0f;
            if (estado == Estado.Preparar) pitch = 25f;
            else if (estado == Estado.Embestir) pitch = 15f;
            else if (estado == Estado.Aturdido) pitch = 38f;
            else if (cargandoRayo) pitch = 10f;
            else if (anticipando) pitch = 14f;
            if (rugidoAnim > 0f) pitch = -22f * rug;
            if (pataAnim > 0f) pitch = 12f;
            pitch += Mathf.Sin(respira * 0.5f) * 2.5f;
            cabYaw = Mathf.Lerp(cabYaw, Mathf.Clamp(yawRate * 0.18f, -32f, 32f), 1f - Mathf.Exp(-dt * 7f));
            cabeza.localRotation = Quaternion.Slerp(cabeza.localRotation, Quaternion.Euler(pitch, cabYaw, 0f), 1f - Mathf.Exp(-dt * 9f));
        }

        // mandibula: boca entreabierta que respira y se abre al rugir, morder o cargar
        if (mandibula != null)
        {
            float ang = 12f + resp * 5f;
            if (estado == Estado.Preparar) ang = 30f; else if (estado == Estado.Embestir) ang = 24f;
            else if (estado == Estado.Aturdido) ang = 26f; else if (cargandoRayo) ang = 36f; else if (anticipando) ang = 24f;
            if (rugidoAnim > 0f) ang = 12f + 34f * rug;
            if (pataAnim > 0f) ang = 12f + 24f * Mathf.Sin(Mathf.PI * (1f - pataAnim));
            mandAng = Mathf.Lerp(mandAng, ang, 1f - Mathf.Exp(-dt * 14f));
            mandibula.localRotation = Quaternion.Euler(mandAng, 0f, 0f);
        }

        // cola: ondula con retraso y se levanta cuando esta tensa
        if (colaPivote != null)
        {
            float tens = Mathf.Clamp01(agachar + (faseActual >= 3 ? 0.5f : 0f));
            float vt = Time.time * (1.5f + ampF * 1.2f + tens * 1.5f);
            colaPivote.localRotation = Quaternion.Euler(-tens * 18f, Mathf.Sin(vt) * 10f - yawRate * 0.04f, 0f);
            for (int k = 0; k < colaSegs.Length; k++)
                colaSegs[k].localRotation = Quaternion.Euler(Mathf.Sin(vt * 0.7f + k) * 5f - tens * 6f, Mathf.Sin(vt - (k + 1) * 0.9f) * (16f + 5f * k), 0f);
        }

        if (gema != null) gema.localScale = gemaEscala * (1f + 0.1f * Mathf.Sin(Time.time * (faseActual >= 3 ? 6f : 3f)) + rug * 0.15f);
    }
}
