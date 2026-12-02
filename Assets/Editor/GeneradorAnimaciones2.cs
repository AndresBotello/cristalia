using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static partial class GeneradorAnimaciones
{
    static Spec Lerp(Spec a, Spec b, float k)
    {
        Func<float, float, float> f = (x, y) => Mathf.Lerp(x, y, k);
        return new Spec
        {
            legL = f(a.legL, b.legL), legR = f(a.legR, b.legR), kneeL = f(a.kneeL, b.kneeL), kneeR = f(a.kneeR, b.kneeR),
            armL = f(a.armL, b.armL), armR = f(a.armR, b.armR), elbowL = f(a.elbowL, b.elbowL), elbowR = f(a.elbowR, b.elbowR),
            ankL = f(a.ankL, b.ankL), ankR = f(a.ankR, b.ankR), lean = f(a.lean, b.lean), lift = f(a.lift, b.lift), breathe = f(a.breathe, b.breathe)
        };
    }

    static Spec Quieto() { return new Spec { legL = 0, legR = 0, kneeL = 1, kneeR = 1, armL = 0, armR = 0, elbowL = 8, elbowR = 8 }; }
    static Spec Agachado() { return new Spec { legL = 38, legR = 38, kneeL = 75, kneeR = 75, armL = -35, armR = -35, elbowL = 25, elbowR = 25, lean = 10 }; }
    static Spec Extendido() { return new Spec { legL = 4, legR = 4, kneeL = 4, kneeR = 4, armL = 70, armR = 70, elbowL = 15, elbowR = 15, lean = 2 }; }
    static Spec AireA() { return new Spec { legL = 28, legR = -8, kneeL = 50, kneeR = 55, armL = 55, armR = 40, elbowL = 30, elbowR = 25, lean = 3 }; }
    static Spec AireB() { return new Spec { legL = 22, legR = -2, kneeL = 45, kneeR = 60, armL = 45, armR = 55, elbowL = 25, elbowR = 30, lean = 3 }; }

    static Frame[] Secuencia(int n, bool loop, Func<float, Spec> f, float[] b)
    {
        var fr = new Frame[n];
        for (int i = 0; i < n; i++) fr[i] = Fr(f(loop ? (float)i / n : (float)i / (n - 1)), b);
        return fr;
    }

    static float Salto(float s, float[] pts, float[] vals) { return 0; }

    static Gait Caminata() { return new Gait { A = 36f, d = 0.6f, kneeSwing = 62f, kneeStance = 10f, armAmp = 26f, elbowMin = 8f, elbowMax = 26f, lean = 2f, flight = 0f, ankSwing = 0f }; }
    static Gait Carrera() { return new Gait { A = 48f, d = 0.38f, kneeSwing = 105f, kneeStance = 22f, armAmp = 42f, elbowMin = 70f, elbowMax = 100f, lean = 6f, flight = 0.03f, ankSwing = 0f }; }

    public static string Generar()
    {
        Open();
        var sb = new StringBuilder();
        try
        {
            iSpine = Idx("Spine Front-Back"); iChest = Idx("Chest Front-Back"); leanPerUnit = -5.2f;
            var b = (float[])rest.muscles.Clone();
            if (!AssetDatabase.IsValidFolder(DIR)) AssetDatabase.CreateFolder("Assets", "Animaciones");

            // ---- marcha y carrera: elige la menor abduccion del brazo que no atraviese el torso
            Resultado walk = null, run = null; float abdW = 0, abdR = 0;
            foreach (var abd in new[] { 14f, 18f, 22f, 26f }) { walk = Marcha(Caminata(), 2.5f, abd, 24, b); abdW = abd; if (walk.pen < 0.012f) break; }
            foreach (var abd in new[] { 14f, 18f, 22f, 26f, 30f, 34f }) { run = Marcha(Carrera(), 5f, abd, 24, b); abdR = abd; if (run.pen < 0.012f) break; }
            sb.Append("Caminar: ciclo=" + walk.Tciclo.ToString("F3") + "s paso=" + walk.D.ToString("F2") + "m abd=" + abdW + " penetracion=" + walk.pen.ToString("F3") + " deslizPie medio/max=" + walk.deslizMedio.ToString("F2") + "/" + walk.deslizMax.ToString("F2") + " m/s\n");
            sb.Append("Correr: ciclo=" + run.Tciclo.ToString("F3") + "s paso=" + run.D.ToString("F2") + "m abd=" + abdR + " penetracion=" + run.pen.ToString("F3") + " deslizPie medio/max=" + run.deslizMedio.ToString("F2") + "/" + run.deslizMax.ToString("F2") + " m/s\n");
            Guardar(Crear("Caminar", walk.frames, walk.Tciclo, true));
            Guardar(Crear("Correr", run.frames, run.Tciclo, true));

            // ---- idle con respiracion
            BuildLados(20f, b, 0f);
            var idleF = new Frame[24]; float pen = 0;
            for (int i = 0; i < 24; i++) { var sp = Quieto(); sp.breathe = Mathf.Sin(2f * Mathf.PI * i / 24f); idleF[i] = Fr(sp, b); pen = Mathf.Max(pen, Penetracion()); }
            Guardar(Crear("Idle", idleF, 3.2f, true));
            sb.Append("Idle: 3.2s respiracion, penetracion=" + pen.ToString("F3") + "\n");

            // ---- salto
            BuildLados(24f, b, 0f);
            var des = Secuencia(10, false, s => s < 0.5f ? Lerp(Quieto(), Agachado(), Smooth(s / 0.5f)) : Lerp(Agachado(), Extendido(), Smooth((s - 0.5f) / 0.5f)), b);
            Guardar(Crear("Salto_Despegue", des, 0.28f, false));
            var aire = Secuencia(16, true, s => Lerp(AireA(), AireB(), 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * s)), b);
            Guardar(Crear("Salto_Aire", aire, 0.6f, true));
            var ater = Secuencia(12, false, s => s < 0.35f ? Lerp(AireA(), Agachado(), Smooth(s / 0.35f)) : Lerp(Agachado(), Quieto(), Smooth((s - 0.35f) / 0.65f)), b);
            Guardar(Crear("Salto_Aterrizaje", ater, 0.4f, false));
            float penJ = 0; foreach (var f in des.Concat(aire).Concat(ater)) { Apply(f.m, f.by); penJ = Mathf.Max(penJ, Penetracion()); }
            sb.Append("Salto: despegue 0.28s, aire 0.6s (loop), aterrizaje 0.4s, penetracion max=" + penJ.ToString("F3") + "\n");
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            sb.Append("twist brazo L/R = " + lados[0].twist.ToString("F2") + "/" + lados[1].twist.ToString("F2"));
            return sb.ToString();
        }
        finally { Close(); }
    }

    // ---- controlador ----
    public static string ConstruirControlador()
    {
        var path = DIR + "/JugadorAnimator.controller";
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (ctrl == null) ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
        Func<string, AnimationClip> C = n => AssetDatabase.LoadAssetAtPath<AnimationClip>(DIR + "/" + n + ".anim");
        foreach (var n in new[] { "Idle", "Caminar", "Correr", "Salto_Despegue", "Salto_Aire", "Salto_Aterrizaje" }) if (C(n) == null) throw new Exception("falta clip " + n);

        for (int i = ctrl.parameters.Length - 1; i >= 0; i--) ctrl.RemoveParameter(i);
        ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("Jump", AnimatorControllerParameterType.Trigger);

        var layers = ctrl.layers; var sm = layers[0].stateMachine;
        foreach (var st in sm.states.ToArray()) sm.RemoveState(st.state);
        foreach (var ts in sm.anyStateTransitions.ToArray()) sm.RemoveAnyStateTransition(ts);

        BlendTree bt;
        var loco = ctrl.CreateBlendTreeInController("Locomocion", out bt, 0);
        // CreateBlendTreeInController crea el estado en la capa indicada
        bt.blendParameter = "Speed"; bt.useAutomaticThresholds = false;
        bt.AddChild(C("Idle"), 0f); bt.AddChild(C("Caminar"), 2.5f); bt.AddChild(C("Correr"), 5f);
        var ch = bt.children; for (int i = 0; i < ch.Length; i++) { ch[i].timeScale = 1f; } bt.children = ch;
        sm = ctrl.layers[0].stateMachine;
        var locoSt = sm.states.First(x => x.state.name == "Locomocion").state;
        sm.defaultState = locoSt;
        var des = sm.AddState("Salto_Despegue"); des.motion = C("Salto_Despegue");
        var air = sm.AddState("Salto_Aire"); air.motion = C("Salto_Aire");
        var lan = sm.AddState("Salto_Aterrizaje"); lan.motion = C("Salto_Aterrizaje");

        Func<AnimatorState, AnimatorState, bool, float, float, AnimatorStateTransition> T = (a, bb, exit, et, dur) =>
        { var t = a.AddTransition(bb); t.hasExitTime = exit; t.exitTime = et; t.duration = dur; t.hasFixedDuration = true; t.interruptionSource = TransitionInterruptionSource.None; return t; };

        var t1 = T(locoSt, des, false, 0, 0.05f); t1.AddCondition(AnimatorConditionMode.If, 0, "Jump");
        var t2 = T(locoSt, air, false, 0, 0.12f); t2.AddCondition(AnimatorConditionMode.IfNot, 0, "Grounded");
        var t3 = T(des, air, true, 0.85f, 0.08f);
        var t4 = T(air, lan, false, 0, 0.05f); t4.AddCondition(AnimatorConditionMode.If, 0, "Grounded");
        var t5 = T(lan, locoSt, true, 0.7f, 0.15f);
        var t6 = T(lan, air, false, 0, 0.08f); t6.AddCondition(AnimatorConditionMode.IfNot, 0, "Grounded");
        var t7 = T(lan, des, false, 0, 0.05f); t7.AddCondition(AnimatorConditionMode.If, 0, "Jump");
        EditorUtility.SetDirty(ctrl); AssetDatabase.SaveAssets();
        return "controlador: " + string.Join(", ", ctrl.layers[0].stateMachine.states.Select(x => x.state.name)) + " | params: " + string.Join(", ", ctrl.parameters.Select(x => x.name));
    }
}
