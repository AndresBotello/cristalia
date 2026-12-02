using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Generador de clips humanoides PROVISIONALES (curvas de musculos) para el Funko.
// Mide el esqueleto real con HumanPoseHandler y resuelve los musculos por angulos (no por signos supuestos),
// nivela los pies contra el suelo en cada muestra y ajusta la duracion del ciclo para que el pie de apoyo no patine.
// Requiere que el FBX NO tenga Optimize Game Objects activo mientras se genera.
public static partial class GeneradorAnimaciones
{
    const string FBX = "Assets/Personajes/Funko/Personaje.fbx";
    public const string DIR = "Assets/Animaciones";

    // ---------- entorno ----------
    static Scene escena; static GameObject go; static Animator an; static Avatar avatar; static HumanPoseHandler h; static HumanPose rest;
    static SkinnedMeshRenderer[] smrAll, shoes, sleeves; static Mesh bake;
    static float kBody, groundOffset;
    const float BIN = 0.02f, BIN0 = 0.40f; const int NBIN = 40;
    static float[] axBin = new float[NBIN], zMaxBin = new float[NBIN], zMinBin = new float[NBIN];
    static float footPitch0;

    static Transform T(HumanBodyBones b) { return an.GetBoneTransform(b); }
    static Vector3 L(HumanBodyBones b) { return go.transform.InverseTransformPoint(T(b).position); }
    static int Idx(string n) { int i = Array.IndexOf(HumanTrait.MuscleName, n); if (i < 0) throw new Exception("musculo no existe: " + n); return i; }
    static HumanPose Pose(float[] m, float by) { return new HumanPose { bodyPosition = new Vector3(rest.bodyPosition.x, by, rest.bodyPosition.z), bodyRotation = rest.bodyRotation, muscles = m }; }
    static void Apply(float[] m, float by) { var p = Pose(m, by); h.SetHumanPose(ref p); }
    static float Smooth(float u) { u = Mathf.Clamp01(u); return u * u * (3f - 2f * u); }
    static float Frac(float x) { return x - Mathf.Floor(x); }

    static void Open()
    {
        escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(FBX);
        avatar = AssetDatabase.LoadAllAssetsAtPath(FBX).OfType<Avatar>().First();
        go = (GameObject)UnityEngine.Object.Instantiate(fbx); SceneManager.MoveGameObjectToScene(go, escena);
        an = go.GetComponent<Animator>(); if (an == null) an = go.AddComponent<Animator>(); an.avatar = avatar;
        if (T(HumanBodyBones.Hips) == null) { Close(); throw new Exception("huesos no accesibles: desactiva Optimize Game Objects en el FBX"); }
        h = new HumanPoseHandler(avatar, go.transform); rest = new HumanPose(); h.GetHumanPose(ref rest);
        smrAll = go.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        shoes = smrAll.Where(s => s.name.StartsWith("Zapatilla")).ToArray();
        sleeves = smrAll.Where(s => s.name.StartsWith("Manga") || s.name.StartsWith("Brazo") || s.name.StartsWith("Mano")).ToArray();
        bake = new Mesh();
        Apply((float[])rest.muscles.Clone(), rest.bodyPosition.y);
        float y0 = L(HumanBodyBones.Hips).y; groundOffset = MinShoeY();
        Apply((float[])rest.muscles.Clone(), rest.bodyPosition.y + 0.1f);
        kBody = 0.1f / (L(HumanBodyBones.Hips).y - y0);
        Apply((float[])rest.muscles.Clone(), rest.bodyPosition.y);
        footPitch0 = FootPitch(true); hipsY0 = L(HumanBodyBones.Hips).y;
        BuildTorsoProfile();
    }

    static void Close()
    {
        if (h != null) h.Dispose();
        if (bake != null) UnityEngine.Object.DestroyImmediate(bake);
        if (escena.IsValid()) EditorSceneManager.CloseScene(escena, true);
    }

    static IEnumerable<Vector3> Verts(SkinnedMeshRenderer s)
    {
        s.BakeMesh(bake, true);
        var mtx = go.transform.worldToLocalMatrix * s.transform.localToWorldMatrix;
        foreach (var v in bake.vertices) yield return mtx.MultiplyPoint3x4(v);
    }

    static float MinShoeY() { float m = float.MaxValue; foreach (var s in shoes) foreach (var v in Verts(s)) if (v.y < m) m = v.y; return m; }

    static void BuildTorsoProfile()
    {
        dyB = 0;
        for (int i = 0; i < NBIN; i++) { axBin[i] = 0; zMaxBin[i] = -9; zMinBin[i] = 9; }
        foreach (var s in smrAll.Where(s => s.name == "Chaqueta" || s.name == "Polo" || s.name == "Torso"))
            foreach (var v in Verts(s))
            {
                int b = Mathf.FloorToInt((v.y - BIN0) / BIN); if (b < 0 || b >= NBIN) continue;
                axBin[b] = Mathf.Max(axBin[b], Mathf.Abs(v.x)); zMaxBin[b] = Mathf.Max(zMaxBin[b], v.z); zMinBin[b] = Mathf.Min(zMinBin[b], v.z);
            }
        var a2 = (float[])axBin.Clone();
        for (int i = 0; i < NBIN; i++) { for (int d = -1; d <= 1; d++) { int j = i + d; if (j >= 0 && j < NBIN) a2[i] = Mathf.Max(a2[i], axBin[j]); } }
        axBin = a2;
    }

    // profundidad maxima con la que las mangas/brazos/manos entran en el torso (m); 0 si no entran
    static float dyB, hipsY0;
    static float Penetracion()
    {
        dyB = L(HumanBodyBones.Hips).y - hipsY0; float pen = 0;
        foreach (var s in sleeves)
            foreach (var v in Verts(s))
            {
                if (v.y - dyB < 0.45f || v.y - dyB > 0.70f) continue;
                int b = Mathf.FloorToInt((v.y - dyB - BIN0) / BIN); if (b < 0 || b >= NBIN || axBin[b] <= 0) continue;
                if (v.z > zMaxBin[b] - 0.01f || v.z < zMinBin[b] + 0.01f) continue;
                float d = axBin[b] - Mathf.Abs(v.x); if (d > pen) pen = d;
            }
        return pen;
    }

    // ---------- medidas ----------
    static HumanBodyBones UL(bool l) { return l ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg; }
    static HumanBodyBones LL(bool l) { return l ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg; }
    static HumanBodyBones FT(bool l) { return l ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot; }
    static HumanBodyBones TO(bool l) { return l ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes; }
    static HumanBodyBones UA(bool l) { return l ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm; }
    static HumanBodyBones LA(bool l) { return l ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm; }
    static HumanBodyBones HA(bool l) { return l ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand; }
    static float LegAngle(bool l) { var d = L(LL(l)) - L(UL(l)); return Mathf.Atan2(FW * d.z, -d.y) * Mathf.Rad2Deg; }
    static float KneeFlex(bool l) { return Vector3.Angle(L(LL(l)) - L(UL(l)), L(FT(l)) - L(LL(l))); }
    static float ElbowFlex(bool l) { return Vector3.Angle(L(LA(l)) - L(UA(l)), L(HA(l)) - L(LA(l))); }
    static float ArmFB(bool l) { var d = L(LA(l)) - L(UA(l)); return Mathf.Atan2(FW * d.z, -d.y) * Mathf.Rad2Deg; }
    static float ArmAbd(bool l) { var d = L(LA(l)) - L(UA(l)); return Mathf.Atan2(Mathf.Abs(d.x), -d.y) * Mathf.Rad2Deg; }
    static float FootPitch(bool l) { var d = L(TO(l)) - L(FT(l)); return Mathf.Atan2(d.y, d.z) * Mathf.Rad2Deg; }

    // ---------- tablas e inversion ----------
    class Tabla { public float[] v, a; }
    static Tabla Build(float[] baseM, int idx, Func<float> measure)
    {
        var m = (float[])baseM.Clone(); int n = 41; var t = new Tabla { v = new float[n], a = new float[n] };
        for (int i = 0; i < n; i++) { float v = -1f + 2f * i / (n - 1); m[idx] = v; Apply(m, rest.bodyPosition.y); t.v[i] = v; t.a[i] = measure(); }
        return t;
    }
    static float Inv(Tabla t, float target)
    {
        int n = t.v.Length; bool inc = t.a[n - 1] > t.a[0];
        float lo = Mathf.Min(t.a[0], t.a[n - 1]), hi = Mathf.Max(t.a[0], t.a[n - 1]);
        if (target <= lo) return inc ? t.v[0] : t.v[n - 1];
        if (target >= hi) return inc ? t.v[n - 1] : t.v[0];
        for (int i = 0; i < n - 1; i++)
        {
            float a0 = t.a[i], a1 = t.a[i + 1];
            if ((target >= Mathf.Min(a0, a1)) && (target <= Mathf.Max(a0, a1))) { float k = Mathf.Abs(a1 - a0) < 1e-5f ? 0f : (target - a0) / (a1 - a0); return Mathf.Lerp(t.v[i], t.v[i + 1], k); }
        }
        return 0f;
    }
    static float SolveMuscle(float[] m, int idx, Func<float> measure, float target)
    {
        float lo = -1f, hi = 1f;
        Func<float, float> f = v => { m[idx] = v; Apply(m, rest.bodyPosition.y); return measure(); };
        float flo = f(lo), fhi = f(hi); bool inc = fhi > flo;
        if (target <= Mathf.Min(flo, fhi)) { m[idx] = inc ? lo : hi; return m[idx]; }
        if (target >= Mathf.Max(flo, fhi)) { m[idx] = inc ? hi : lo; return m[idx]; }
        for (int it = 0; it < 18; it++) { float mid = (lo + hi) * 0.5f; float fm = f(mid); if ((fm < target) == inc) lo = mid; else hi = mid; }
        m[idx] = (lo + hi) * 0.5f; return m[idx];
    }

    class Lado
    {
        public bool l; public int iUL, iKnee, iAnk, iDU, iFB, iFore, iTw; public float twist;
        public Tabla tLeg, tKnee, tFore, tFB; public float duNeutral, fbNeutral;
    }
    static Lado[] lados;

    static void BuildLados(float abd, float[] baseM, float foreTwistFix)
    {
        lados = new Lado[2]; curAbd = abd;
        for (int k = 0; k < 2; k++)
        {
            bool l = k == 0; string P = l ? "Left " : "Right ";
            var ld = new Lado { l = l, iUL = Idx(P + "Upper Leg Front-Back"), iKnee = Idx(P + "Lower Leg Stretch"), iAnk = Idx(P + "Foot Up-Down"), iDU = Idx(P + "Arm Down-Up"), iFB = Idx(P + "Arm Front-Back"), iFore = Idx(P + "Forearm Stretch"), iTw = Idx(P + "Arm Twist In-Out") };
            var m = (float[])baseM.Clone();
            ld.tLeg = Build(m, ld.iUL, () => LegAngle(l));
            ld.tKnee = Build(m, ld.iKnee, () => KneeFlex(l));
            ld.tFore = Build(m, ld.iFore, () => ElbowFlex(l));
            // brazo neutro: vertical (FB=0) y con la abduccion pedida
            for (int it = 0; it < 3; it++)
            {
                SolveMuscle(m, ld.iFB, () => ArmFB(l), 0f);
                SolveMuscle(m, ld.iDU, () => ArmAbd(l), abd);
            }
            ld.duNeutral = m[ld.iDU]; ld.fbNeutral = m[ld.iFB];
            {
                var mt = (float[])m.Clone(); mt[ld.iFore] = Inv(ld.tFore, 70f); Apply(m, rest.bodyPosition.y);
                float o = L(UA(l)).x < 0 ? -1f : 1f; float best = -9f, bt = 0f;
                for (int q = -20; q <= 20; q++) { float tw = q / 20f; mt[ld.iTw] = tw; Apply(mt, rest.bodyPosition.y); var dd = L(HA(l)) - L(LA(l)); float sc = FW * dd.z - 1.5f * Mathf.Max(0f, -o * dd.x); if (sc > best) { best = sc; bt = tw; } }
                ld.twist = bt;
            }
            ld.tFB = Build(m, ld.iFB, () => ArmFB(l));
            lados[k] = ld;
        }
    }

    // ---------- pose por especificacion ----------
    class Spec
    {
        public float legL, legR, kneeL, kneeR;          // grados (+ = adelante / flexion)
        public float armL, armR, elbowL, elbowR;       // grados
        public float ankL, ankR;                       // delta de cabeceo del pie respecto a plano (grados), NaN = no tocar
        public float lean;                              // grados de inclinacion del torso (+ adelante)
        public float lift;                              // elevacion extra del cuerpo (m); si level=false se usa tal cual
        public bool level = true;
        public float breathe;                           // -1..1 respiracion
        public Spec() { ankL = ankR = 0; }
    }
    static int iSpine, iChest; static float leanPerUnit; // grados por unidad de musculo (con signo: + = adelante)

    static float[] MusclesFor(Spec s, float[] baseM, out float by)
    {
        var m = (float[])baseM.Clone();
        for (int k = 0; k < 2; k++)
        {
            var ld = lados[k]; bool l = ld.l;
            m[ld.iUL] = Inv(ld.tLeg, l ? s.legL : s.legR);
            m[ld.iKnee] = Inv(ld.tKnee, l ? s.kneeL : s.kneeR);
            m[ld.iFB] = Inv(ld.tFB, l ? s.armL : s.armR);
            m[ld.iFore] = Inv(ld.tFore, l ? s.elbowL : s.elbowR);
            m[ld.iDU] = ld.duNeutral; m[ld.iTw] = ld.twist;
        }
        if (Mathf.Abs(s.lean) > 0.01f) { m[iSpine] = Mathf.Clamp(m[iSpine] + s.lean * 0.6f / leanPerUnit, -1, 1); m[iChest] = Mathf.Clamp(m[iChest] + s.lean * 0.4f / leanPerUnit, -1, 1); }
        if (Mathf.Abs(s.breathe) > 0.001f) { m[iChest] = Mathf.Clamp(m[iChest] + s.breathe * 0.04f, -1, 1); m[iSpine] = Mathf.Clamp(m[iSpine] + s.breathe * 0.02f, -1, 1); }
        for (int k2 = 0; k2 < 2; k2++)
        {
            var ld2 = lados[k2]; bool l2 = ld2.l; float tgt = l2 ? s.armL : s.armR;
            float tz = Mathf.Sin(tgt * Mathf.Deg2Rad), tx = Mathf.Sin(curAbd * Mathf.Deg2Rad) * Mathf.Cos(tgt * Mathf.Deg2Rad);
            Resolver2(m, ld2, tz, tx);
        }
        // tobillos: el pie queda plano respecto al suelo (pitch del pie = pitch de reposo + delta)
        for (int k = 0; k < 2; k++)
        {
            var ld = lados[k]; bool l = ld.l;
            Apply(m, rest.bodyPosition.y);
            float target = footPitch0 + (l ? s.ankL : s.ankR);
            SolveMuscle(m, ld.iAnk, () => FootPitch(l), target);
        }
        by = rest.bodyPosition.y;
        Apply(m, by);
        if (s.level) { float dy = -(MinShoeY() - groundOffset) + s.lift; by = rest.bodyPosition.y + dy * kBody; }
        else by = rest.bodyPosition.y + s.lift * kBody;
        Apply(m, by);
        return m;
    }

    class Frame { public float[] m; public float by; }
    static Frame Fr(Spec s, float[] baseM) { float by; var m = MusclesFor(s, baseM, out by); return new Frame { m = m, by = by }; }

    // ---------- marcha ----------
    class Gait { public float A, d, kneeSwing, kneeStance, armAmp, elbowMin, elbowMax, lean, flight, ankSwing; }
    static Spec GaitSpec(Gait g, float s)
    {
        var sp = new Spec();
        Func<float, float> leg = ph => { if (legTab != null) return legTab[Mathf.RoundToInt(Frac(ph) * legTab.Length) % legTab.Length]; if (ph < g.d) return g.A - 2f * g.A * (ph / g.d); float u = (ph - g.d) / (1f - g.d); return -g.A + 2f * g.A * Smooth(u); };
        Func<float, float> knee = ph => { if (ph < g.d) return g.kneeStance * Mathf.Sin(Mathf.PI * ph / g.d); float u = (ph - g.d) / (1f - g.d); return g.kneeSwing * Mathf.Sin(Mathf.PI * u); };
        Func<float, float> ank = ph => { if (ph < g.d) return 0f; float u = (ph - g.d) / (1f - g.d); return g.ankSwing * Mathf.Sin(Mathf.PI * u); };
        float pl = Frac(s), pr = Frac(s + 0.5f);
        sp.legL = leg(pl); sp.legR = leg(pr); sp.kneeL = knee(pl); sp.kneeR = knee(pr); sp.ankL = ank(pl); sp.ankR = ank(pr);
        sp.armL = -g.armAmp / g.A * sp.legL; sp.armR = -g.armAmp / g.A * sp.legR;
        // codo: mas flexionado cuando el brazo va adelante
        sp.elbowL = Mathf.Lerp(g.elbowMin, g.elbowMax, Mathf.Clamp01(0.5f + 0.5f * sp.armL / Mathf.Max(1f, g.armAmp)));
        sp.elbowR = Mathf.Lerp(g.elbowMin, g.elbowMax, Mathf.Clamp01(0.5f + 0.5f * sp.armR / Mathf.Max(1f, g.armAmp)));
        sp.lean = g.lean;
        // fase de vuelo (solo correr, d < 0.5): ambos pies en el aire
        sp.lift = 0f;
        if (g.d < 0.5f && g.flight > 0f)
        {
            float f1 = g.d, f2 = 0.5f; float f3 = 0.5f + g.d, f4 = 1f;
            float u = -1f; if (s >= f1 && s < f2) u = (s - f1) / (f2 - f1); else if (s >= f3 && s < f4) u = (s - f3) / (f4 - f3);
            if (u >= 0f) sp.lift = g.flight * Mathf.Sin(Mathf.PI * u);
        }
        return sp;
    }

    class Resultado { public Frame[] frames; public float D, Tciclo, pen, deslizMedio, deslizMax, abd; public float[] stanceMinY; }

    static Resultado Marcha(Gait g, float v, float abd, int N, float[] baseM)
    {
        BuildLados(abd, baseM, 0f);
        var res = new Resultado { abd = abd, frames = new Frame[N] };
        // recorrido del pie de apoyo (tobillo izquierdo) entre s=0 y s=d
        var f0 = Fr(GaitSpec(g, 0f), baseM); float z0 = FootZ();
        var fd = Fr(GaitSpec(g, g.d - 1e-4f), baseM); float zd = FootZ();
        res.D = z0 - zd; res.Tciclo = res.D / (g.d * v);
        PrepararLegTab(g, N, z0, zd, baseM);
        float pen = 0;
        for (int i = 0; i < N; i++)
        {
            float s = (float)i / N; res.frames[i] = Fr(GaitSpec(g, s), baseM);
            float p = Penetracion(); if (p > pen) pen = p;
        }
        res.pen = pen;
        // deslizamiento del pie de apoyo: velocidad relativa del tobillo respecto a la cadera vs -v
        float sum = 0, mx = 0; int cnt = 0; float dt = res.Tciclo / N;
        for (int i = 0; i < N; i++)
        {
            float s = (float)i / N; if (s + 1f / N >= g.d - 0.02f || s < 0.02f) continue;   // solo apoyo estable
            Apply(res.frames[i].m, res.frames[i].by); float za = FootZ();
            Apply(res.frames[i + 1 < N ? i + 1 : 0].m, res.frames[i + 1 < N ? i + 1 : 0].by); float zb = FootZ();
            float vrel = (zb - za) / dt; float err = Mathf.Abs(vrel + v); sum += err; cnt++; if (err > mx) mx = err;
        }
        res.deslizMedio = cnt > 0 ? sum / cnt : 0; res.deslizMax = mx; legTab = null;
        return res;
    }

    // ---------- clips ----------
    static AnimationCurve Curve(float[] vals, float T, bool loop)
    {
        int n = vals.Length; var keys = new List<Keyframe>();
        if (loop)
        {
            float dt = T / n;
            for (int i = 0; i <= n; i++) { int ic = i % n; float slope = (vals[(ic + 1) % n] - vals[(ic - 1 + n) % n]) / (2f * dt); keys.Add(new Keyframe(i * dt, vals[ic], slope, slope)); }
        }
        else
        {
            float dt = T / (n - 1);
            for (int i = 0; i < n; i++) { float slope = (i == 0 || i == n - 1) ? 0f : (vals[i + 1] - vals[i - 1]) / (2f * dt); keys.Add(new Keyframe(i * dt, vals[i], slope, slope)); }
        }
        return new AnimationCurve(keys.ToArray());
    }

    static AnimationClip Crear(string nombre, Frame[] frames, float Tsec, bool loop)
    {
        var clip = new AnimationClip { name = nombre, frameRate = 30f };
        int n = frames.Length; int nm = rest.muscles.Length;
        for (int k = 0; k < nm; k++)
        {
            var vals = new float[n]; for (int i = 0; i < n; i++) vals[i] = frames[i].m[k];
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), HumanTrait.MuscleName[k]), Curve(vals, Tsec, loop));
        }
        var ys = new float[n]; for (int i = 0; i < n; i++) ys[i] = frames[i].by;
        void C(string prop, float val) { AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), prop), AnimationCurve.Constant(0f, Tsec, val)); }
        C("RootT.x", rest.bodyPosition.x); C("RootT.z", rest.bodyPosition.z);
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), "RootT.y"), Curve(ys, Tsec, loop));
        C("RootQ.x", rest.bodyRotation.x); C("RootQ.y", rest.bodyRotation.y); C("RootQ.z", rest.bodyRotation.z); C("RootQ.w", rest.bodyRotation.w);
        var s = AnimationUtility.GetAnimationClipSettings(clip);
        s.loopTime = loop; s.loopBlend = loop;
        s.loopBlendPositionY = true; s.keepOriginalPositionY = true; s.heightFromFeet = false;
        s.loopBlendPositionXZ = true; s.keepOriginalPositionXZ = true;
        s.loopBlendOrientation = true; s.keepOriginalOrientation = false;
        s.startTime = 0f; s.stopTime = Tsec;
        AnimationUtility.SetAnimationClipSettings(clip, s);
        return clip;
    }

    static AnimationClip Guardar(AnimationClip clip)
    {
        string p = DIR + "/" + clip.name + ".anim";
        var ex = AssetDatabase.LoadAssetAtPath<AnimationClip>(p);
        if (ex != null) { EditorUtility.CopySerialized(clip, ex); EditorUtility.SetDirty(ex); return ex; }
        AssetDatabase.CreateAsset(clip, p); return clip;
    }

    static float[] Interp(Frame a, Frame b, float k) { var r = new float[a.m.Length]; for (int i = 0; i < r.Length; i++) r[i] = Mathf.Lerp(a.m[i], b.m[i], k); return r; }

    // ---------- API ----------
    public static string CalibrarEjes()
    {
        Open();
        try
        {
            var sb = new StringBuilder();
            sb.Append("kBody=" + kBody.ToString("F3") + " groundOffset=" + groundOffset.ToString("F4") + " footPitch0=" + footPitch0.ToString("F1") + "\n");
            var m = (float[])rest.muscles.Clone();
            iSpine = Idx("Spine Front-Back"); iChest = Idx("Chest Front-Back");
            // inclinacion: +0.3 en spine+chest -> desplazamiento de la cabeza
            var m2 = (float[])m.Clone(); m2[iSpine] += 0.3f; m2[iChest] += 0.3f; Apply(m, rest.bodyPosition.y); float hz0 = L(HumanBodyBones.Head).z; Apply(m2, rest.bodyPosition.y); float hz1 = L(HumanBodyBones.Head).z;
            sb.Append("spine+chest +0.3 -> cabeza dz=" + (hz1 - hz0).ToString("F3") + " (positivo = adelante)\n");
            // codo: flexion 70 grados -> hacia donde va la mano
            var ld = new Lado { l = true };
            int iFore = Idx("Left Forearm Stretch"); var t = Build(m, iFore, () => ElbowFlex(true));
            var m3 = (float[])m.Clone(); m3[iFore] = Inv(t, 70f); Apply(m3, rest.bodyPosition.y);
            var el = L(HumanBodyBones.LeftLowerArm); var ha = L(HumanBodyBones.LeftHand);
            sb.Append("codo flex 70: musculo=" + m3[iFore].ToString("F2") + " mano-codo=(" + (ha - el).x.ToString("F2") + "," + (ha - el).y.ToString("F2") + "," + (ha - el).z.ToString("F2") + ") (x>0 = hacia fuera, z>0 = adelante, y>0 = arriba)\n");
            int iTw = Idx("Left Forearm Twist In-Out");
            foreach (var tw in new[] { -0.5f, 0.5f }) { var m4 = (float[])m3.Clone(); m4[iTw] = tw; Apply(m4, rest.bodyPosition.y); var d = L(HumanBodyBones.LeftHand) - L(HumanBodyBones.LeftLowerArm); sb.Append("  + forearm twist " + tw.ToString("F1") + " -> mano-codo=(" + d.x.ToString("F2") + "," + d.y.ToString("F2") + "," + d.z.ToString("F2") + ")\n"); }
            int iAt = Idx("Left Arm Twist In-Out");
            foreach (var tw in new[] { -0.5f, 0.5f }) { var m4 = (float[])m3.Clone(); m4[iAt] = tw; Apply(m4, rest.bodyPosition.y); var d = L(HumanBodyBones.LeftHand) - L(HumanBodyBones.LeftLowerArm); sb.Append("  + arm twist " + tw.ToString("F1") + " -> mano-codo=(" + d.x.ToString("F2") + "," + d.y.ToString("F2") + "," + d.z.ToString("F2") + ")\n"); }
            // torso: perfil
            sb.Append("perfil torso (y: semiancho / zmin..zmax): ");
            for (int b = 4; b < 20; b += 2) sb.Append((BIN0 + b * BIN).ToString("F2") + ": " + axBin[b].ToString("F2") + " / " + zMinBin[b].ToString("F2") + ".." + zMaxBin[b].ToString("F2") + " | ");
            sb.Append("\nmangas/brazos/manos: " + string.Join(",", sleeves.Select(s => s.name)) + " | zapatillas: " + string.Join(",", shoes.Select(s => s.name)));
            Apply(m, rest.bodyPosition.y);
            sb.Append("\nreposo: penetracion=" + Penetracion().ToString("F3"));
            return sb.ToString();
        }
        finally { Close(); }
    }

    public static string ExplorarCodo()
    {
        Open();
        try
        {
            var sb = new StringBuilder(); var b = (float[])rest.muscles.Clone();
            iSpine = Idx("Spine Front-Back"); iChest = Idx("Chest Front-Back");
            BuildLados(12f, b, 0f);
            var ld = lados[0]; var m = (float[])b.Clone(); m[ld.iDU] = ld.duNeutral; m[ld.iFB] = ld.fbNeutral;
            int iTw = Idx("Left Arm Twist In-Out");
            sb.Append("neutral DU="+ld.duNeutral.ToString("F2")+" FB="+ld.fbNeutral.ToString("F2")+"\n");
            foreach (var fs in new[]{-1f,-0.5f,0f,0.5f,1f})
            {
                var m2=(float[])m.Clone(); m2[ld.iFore]=fs; Apply(m2, rest.bodyPosition.y);
                var d=L(HumanBodyBones.LeftHand)-L(HumanBodyBones.LeftLowerArm);
                sb.Append("fore="+fs.ToString("F1")+" flex="+ElbowFlex(true).ToString("F0")+" mano-codo=("+d.x.ToString("F2")+","+d.y.ToString("F2")+","+d.z.ToString("F2")+")\n");
            }
            foreach (var tw in new[]{-1f,-0.75f,-0.5f,-0.25f,0f,0.25f,0.5f,1f})
            {
                var m2=(float[])m.Clone(); m2[iTw]=tw; m2[ld.iFore]=ld.tFore!=null?Inv(ld.tFore,70f):0f; Apply(m2, rest.bodyPosition.y);
                var d=L(HumanBodyBones.LeftHand)-L(HumanBodyBones.LeftLowerArm);
                sb.Append("twist="+tw.ToString("F2")+" flex="+ElbowFlex(true).ToString("F0")+" mano-codo=("+d.x.ToString("F2")+","+d.y.ToString("F2")+","+d.z.ToString("F2")+")\n");
            }
            return sb.ToString();
        }
        finally { Close(); }
    }
}
