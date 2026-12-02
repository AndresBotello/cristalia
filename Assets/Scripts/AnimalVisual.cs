using UnityEngine;

// Animación procedural encima de Animal: respiración, parpadeo, mirada, orejas, rodillas, reposo y reacción a la caricia.
[DefaultExecutionOrder(100)]
public class AnimalVisual : MonoBehaviour
{
    public Animal animal;
    public bool gato;
    public Transform torso, cabeza, colaBase;
    public Transform[] ojos, orejas, colaSeg, rodillas;
    public float respiracion = 0.02f;

    Vector3 torsoEsc;
    Quaternion torsoRot, cabezaRot, colaBaseRot;
    Vector3[] ojosEsc, patasPos;
    Quaternion[] orejasRot, segRot;
    float[] segYaw, earS;
    float respFase, quieto, sentarMio, tumbado, tumbarEn, sigParpadeo, parpadeoT = 99f, cierre, yawS, pitchS, ultimoColaYaw, ultimoYawCab, vol, rateCab;
    Transform jugador, raiz;
    AudioSource audioR;
    bool listo;

    void Start()
    {
        if (animal == null || torso == null) return;
        raiz = animal.transform;
        torsoEsc = torso.localScale; torsoRot = torso.localRotation; cabezaRot = cabeza.localRotation; colaBaseRot = colaBase.localRotation;
        ojosEsc = new Vector3[ojos.Length];
        for (int i = 0; i < ojos.Length; i++) ojosEsc[i] = ojos[i].localScale;
        orejasRot = new Quaternion[orejas.Length]; earS = new float[orejas.Length];
        for (int i = 0; i < orejas.Length; i++) orejasRot[i] = orejas[i].localRotation;
        segRot = new Quaternion[colaSeg.Length]; segYaw = new float[colaSeg.Length];
        for (int i = 0; i < colaSeg.Length; i++) segRot[i] = colaSeg[i].localRotation;
        patasPos = new Vector3[4];
        for (int i = 0; i < 4; i++) patasPos[i] = animal.patas[i].localPosition;
        sigParpadeo = Random.Range(3f, 6f);
        tumbarEn = Random.Range(5f, 10f);
        respFase = Random.Range(0f, 6.28f);
        if (gato) CrearRonroneo();
        listo = true;
    }

    void CrearRonroneo()
    {
        audioR = gameObject.AddComponent<AudioSource>();
        int sr = 22050; var d = new float[sr]; var rn = new System.Random(5);
        float lp = 0, lp2 = 0, mx = 0.0001f;
        for (int i = 0; i < sr; i++)
        {
            float n = (float)(rn.NextDouble() * 2 - 1);
            lp += (n - lp) * 0.06f; lp2 += (lp - lp2) * 0.2f;
            float env = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * 25f * i / sr);
            d[i] = lp2 * env; mx = Mathf.Max(mx, Mathf.Abs(d[i]));
        }
        for (int i = 0; i < sr; i++) d[i] = d[i] / mx * 0.8f;
        var clip = AudioClip.Create("ronroneo", sr, 1, sr, false); clip.SetData(d, 0);
        audioR.clip = clip; audioR.loop = true; audioR.playOnAwake = false; audioR.spatialBlend = 1f;
        audioR.minDistance = 0.5f; audioR.maxDistance = 8f; audioR.rolloffMode = AudioRolloffMode.Linear; audioR.volume = 0f;
    }

    void LateUpdate()
    {
        if (!listo) return;
        float dt = Time.deltaTime; if (dt <= 0f) return;
        float t = Time.time;
        float vel = animal.Velocidad, fase = animal.Fase;
        bool acar = animal.EstaAcariciado;
        float walk = Mathf.Clamp01(vel / 1.5f);

        if (jugador == null) { var p = GameObject.FindGameObjectWithTag("Player"); if (p != null) jugador = p.transform; }
        float dist = 999f;
        if (jugador != null) { Vector3 aj = jugador.position - raiz.position; aj.y = 0; dist = aj.magnitude; }
        bool cerca = dist < 8f;

        // respiración (±2%) y balanceo de cadera
        respFase += dt * (gato ? 2.4f : 1.9f) * (1f + walk * 0.8f);
        float r = Mathf.Sin(respFase) * respiracion;
        torso.localScale = new Vector3(torsoEsc.x * (1f + r * 0.5f), torsoEsc.y * (1f + r), torsoEsc.z * (1f + r * 0.5f));
        torso.localRotation = torsoRot * Quaternion.Euler(0, Mathf.Sin(fase) * 2.5f * walk, Mathf.Sin(fase) * 3f * walk);

        // reposo
        if (vel > 0.08f || (acar && !gato)) quieto = 0f; else quieto += dt;
        if (quieto < 0.01f) tumbarEn = Random.Range(5f, 10f);
        float retraso = gato ? 1.2f : 2.5f;
        float objSent = quieto > retraso ? 1f : 0f;
        float objTum = (!gato && quieto > retraso + tumbarEn && dist > 5f) ? 1f : 0f;
        sentarMio = Mathf.MoveTowards(sentarMio, objSent, dt * 2.5f);
        tumbado = Mathf.MoveTowards(tumbado, objTum, dt * 1.4f);
        float sc = Mathf.Max(sentarMio, animal.Sentar);
        float extra = gato ? Mathf.Max(0f, sentarMio - animal.Sentar) : 0f;
        float sd = gato ? 0f : sentarMio * (1f - tumbado);
        float ld = gato ? 0f : tumbado;

        var vis = animal.visual; var pt = animal.patas;
        if (extra > 0f) { vis.localRotation *= Quaternion.Euler(-25f * extra, 0, 0); vis.localPosition += new Vector3(0, -0.025f * extra, 0); }
        if (sd > 0.001f) { vis.localRotation *= Quaternion.Euler(-30f * sd, 0, 0); vis.localPosition += new Vector3(0, -0.03f * sd, 0); }
        if (ld > 0.001f) vis.localPosition += new Vector3(0, -0.19f * ld, 0);

        for (int i = 0; i < 4; i++)
        {
            bool del = i < 2;
            float signo = (i == 0 || i == 3) ? 1f : -1f;
            float amp = walk * 32f;
            float sw = Mathf.Sin(fase) * amp * signo;
            float lift = Mathf.Max(0f, -sw) / 32f;
            float bend = lift * (del ? 35f : 50f);
            float rot = 0f; float dy = 0f;
            if (gato)
            {
                rot = del ? 25f * extra : -80f * extra;
                if (!del) bend += 100f * sc;
            }
            else
            {
                rot = del ? 30f * sd : -75f * sd;
                if (!del) bend += 105f * sd;
                if (ld > 0f) { rot += del ? -88f * ld : -70f * ld; if (!del) bend += 130f * ld; dy = -(del ? 0.12f : 0.10f) * ld; }
            }
            pt[i].localRotation *= Quaternion.Euler(rot, 0, 0);
            pt[i].localPosition = patasPos[i] + new Vector3(0, dy, 0);
            rodillas[i].localRotation = Quaternion.Euler(bend, 0, 0);
        }

        // cola
        float pitchCola = gato ? 0f : 40f * sd + 25f * ld;
        float curl = gato ? sc : 0f;
        colaBase.localRotation = colaBaseRot * Quaternion.Euler(pitchCola, 70f * curl, 0);
        if (!gato && acar) animal.cola.localRotation = Quaternion.Euler(0, Mathf.Sin(t * 30f) * 48f, 0);
        float yaw = Mathf.DeltaAngle(0, animal.cola.localEulerAngles.y);
        float rate = Mathf.Clamp((yaw - ultimoColaYaw) / dt, -1800f, 1800f); ultimoColaYaw = yaw;
        for (int k = 0; k < colaSeg.Length; k++)
        {
            float target = Mathf.Clamp(-rate * 0.018f * (k + 1), -40f, 40f) + Mathf.Sin(t * 1.3f + k) * (gato ? 5f : 4f);
            segYaw[k] = Mathf.Lerp(segYaw[k], target, 1f - Mathf.Exp(-14f * dt));
            float cur = (gato && k == 0) ? 55f * curl : 0f;
            colaSeg[k].localRotation = segRot[k] * Quaternion.Euler(0, segYaw[k] + cur, 0);
        }

        // cabeza mira al jugador
        float tgtYaw = 0f, tgtPitch = 0f;
        if (cerca && jugador != null)
        {
            Vector3 v = raiz.InverseTransformPoint(jugador.position + Vector3.up * 1.2f) - raiz.InverseTransformPoint(cabeza.position);
            float yw = Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;
            float hz = new Vector2(v.x, v.z).magnitude;
            float pw = -Mathf.Atan2(v.y, hz) * Mathf.Rad2Deg;
            float visPitch = Mathf.DeltaAngle(0, vis.localEulerAngles.x);
            if (Mathf.Abs(yw) < 110f) { tgtYaw = Mathf.Clamp(yw, -65f, 65f); tgtPitch = Mathf.Clamp(pw - visPitch, -30f, 25f); }
        }
        float k2 = 1f - Mathf.Exp(-6f * dt);
        yawS = Mathf.Lerp(yawS, tgtYaw, k2); pitchS = Mathf.Lerp(pitchS, tgtPitch, k2);
        rateCab = Mathf.Lerp(rateCab, Mathf.Clamp((yawS - ultimoYawCab) / dt, -400f, 400f), 1f - Mathf.Exp(-10f * dt)); ultimoYawCab = yawS;
        float bob = walk * Mathf.Sin(fase * 2f) * 2f;
        cabeza.localRotation = cabezaRot * Quaternion.Euler(pitchS + bob, yawS, 0);

        // orejas
        for (int i = 0; i < orejas.Length; i++)
        {
            float side = i == 0 ? -1f : 1f;
            if (gato)
            {
                float ye = Mathf.Clamp(yawS * 0.35f, -22f, 22f) + Mathf.Sin(t * 0.8f + i * 2f) * 2f;
                float back = acar ? 18f : 0f;
                orejas[i].localRotation = orejasRot[i] * Quaternion.Euler(back, ye, 0);
            }
            else
            {
                float objetivo = Mathf.Sin(fase * 2f + i * 0.6f - 0.7f) * walk * 16f - rateCab * 0.03f;
                earS[i] = Mathf.Lerp(earS[i], objetivo, 1f - Mathf.Exp(-12f * dt));
                float flop = Mathf.Sin(fase * 2f + i) * walk * 8f * side;
                orejas[i].localRotation = orejasRot[i] * Quaternion.Euler(earS[i], 0, flop);
            }
        }

        // parpadeo y ojos cerrados al acariciar
        sigParpadeo -= dt;
        if (sigParpadeo <= 0f) { parpadeoT = 0f; sigParpadeo = Random.Range(3f, 6f); }
        float bl = 0f;
        if (parpadeoT < 0.18f) { parpadeoT += dt; bl = Mathf.Sin(Mathf.Clamp01(parpadeoT / 0.18f) * Mathf.PI); }
        cierre = Mathf.MoveTowards(cierre, acar ? 1f : 0f, dt * 8f);
        float tot = Mathf.Max(bl, cierre);
        for (int i = 0; i < ojos.Length; i++)
            ojos[i].localScale = new Vector3(ojosEsc[i].x, ojosEsc[i].y * Mathf.Lerp(1f, 0.06f, tot), ojosEsc[i].z);

        // ronroneo
        if (audioR != null)
        {
            vol = Mathf.MoveTowards(vol, acar ? 0.35f : 0f, dt * 1.5f);
            audioR.volume = vol;
            if (vol > 0.01f && !audioR.isPlaying) audioR.Play();
            else if (vol <= 0.001f && audioR.isPlaying) audioR.Stop();
        }
    }
}
