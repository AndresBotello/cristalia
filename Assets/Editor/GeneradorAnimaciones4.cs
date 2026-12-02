using System;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static partial class GeneradorAnimaciones
{
    static Spec Brazos(float aR, float eR, float aL, float eL, float lean = 0f)
    {
        var s = Quieto(); s.armR = aR; s.elbowR = eR; s.armL = aL; s.elbowL = eL; s.lean = lean; return s;
    }
    static Spec PosePistola() { return Brazos(78f, 12f, 0f, 8f); }
    static Spec PoseRifle() { return Brazos(40f, 88f, 76f, 22f); }
    static Spec PoseCuerpo() { return Brazos(42f, 95f, 0f, 10f); }

    // Clips de brazos PROVISIONALES para la capa "Arma" (la mascara solo deja pasar brazos y dedos)
    public static string GenerarArmas()
    {
        Open();
        var sb = new StringBuilder();
        try
        {
            iSpine = Idx("Spine Front-Back"); iChest = Idx("Chest Front-Back"); leanPerUnit = -5.2f;
            var b = (float[])rest.muscles.Clone();
            Func<string, Spec, float, string> hold = (nombre, spec, abd) =>
            {
                BuildLados(abd, b, 0f);
                var f = Fr(spec, b);
                Guardar(Crear(nombre, new[] { f, f }, 1f, true));
                return nombre + ": pen=" + Penetracion().ToString("F3") + " dirZ R/L=" + DirZ(false).ToString("F2") + "/" + DirZ(true).ToString("F2") + " codoR=" + ElbowFlex(false).ToString("F0");
            };
            sb.Append(hold("Sostener_Pistola", PosePistola(), 20f) + "\n");
            sb.Append(hold("Sostener_Rifle", PoseRifle(), 22f) + "\n");
            sb.Append(hold("Sostener_Cuerpo", PoseCuerpo(), 22f) + "\n");

            // disparo: retroceso rapido del brazo derecho y vuelta
            BuildLados(20f, b, 0f);
            var disp = Secuencia(10, false, s =>
            {
                float k = s < 0.2f ? Smooth(s / 0.2f) : 1f - Smooth((s - 0.2f) / 0.8f);
                return Lerp(PosePistola(), Brazos(90f, 6f, 0f, 8f, 1f), k * 0.6f);
            }, b);
            Guardar(Crear("Atacar_Disparo", disp, 0.25f, false));

            // tajo: arma hacia atras/abajo -> golpe hacia delante -> vuelta a la pose de sostener
            BuildLados(22f, b, 0f);
            var tajo = Secuencia(14, false, s =>
            {
                Spec a = PoseCuerpo(), v = Brazos(-20f, 115f, 0f, 10f, -2f), g = Brazos(80f, 20f, 0f, 10f, 4f);
                if (s < 0.25f) return Lerp(a, v, Smooth(s / 0.25f));
                if (s < 0.6f) return Lerp(v, g, Smooth((s - 0.25f) / 0.35f));
                return Lerp(g, a, Smooth((s - 0.6f) / 0.4f));
            }, b);
            Guardar(Crear("Atacar_Cuerpo", tajo, 0.4f, false));
            float pen = 0; foreach (var f in disp.Concat(tajo)) { Apply(f.m, f.by); pen = Mathf.Max(pen, Penetracion()); }
            sb.Append("ataques: pen max=" + pen.ToString("F3"));
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            return sb.ToString();
        }
        finally { Close(); }
    }

    public static string ConstruirCapaArma()
    {
        var path = DIR + "/JugadorAnimator.controller";
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        Func<string, AnimationClip> C = n => AssetDatabase.LoadAssetAtPath<AnimationClip>(DIR + "/" + n + ".anim");
        foreach (var n in new[] { "Sostener_Pistola", "Sostener_Rifle", "Sostener_Cuerpo", "Atacar_Disparo", "Atacar_Cuerpo" }) if (C(n) == null) throw new Exception("falta " + n);

        string mp = DIR + "/MascaraArma.mask";
        var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(mp);
        if (mask == null) { mask = new AvatarMask(); AssetDatabase.CreateAsset(mask, mp); }
        foreach (AvatarMaskBodyPart part in Enum.GetValues(typeof(AvatarMaskBodyPart)))
        {
            if (part == AvatarMaskBodyPart.LastBodyPart) continue;
            bool on = part == AvatarMaskBodyPart.LeftArm || part == AvatarMaskBodyPart.RightArm || part == AvatarMaskBodyPart.LeftFingers || part == AvatarMaskBodyPart.RightFingers;
            mask.SetHumanoidBodyPartActive(part, on);
        }
        EditorUtility.SetDirty(mask);

        if (!ctrl.parameters.Any(p => p.name == "TipoArma")) ctrl.AddParameter("TipoArma", AnimatorControllerParameterType.Int);
        if (!ctrl.parameters.Any(p => p.name == "Atacar")) ctrl.AddParameter("Atacar", AnimatorControllerParameterType.Trigger);

        int idx = Array.FindIndex(ctrl.layers, l => l.name == "Arma");
        if (idx >= 0) ctrl.RemoveLayer(idx);
        ctrl.AddLayer("Arma");
        var layers = ctrl.layers; idx = layers.Length - 1;
        var layer = layers[idx]; layer.avatarMask = mask; layer.defaultWeight = 0f; layer.blendingMode = AnimatorLayerBlendingMode.Override; layer.iKPass = false;
        ctrl.layers = layers.Select((l, i) => i == idx ? layer : l).ToArray();
        var sm = ctrl.layers[idx].stateMachine;
        foreach (var st in sm.states.ToArray()) sm.RemoveState(st.state);

        var hp = sm.AddState("Sostener_Pistola"); hp.motion = C("Sostener_Pistola");
        var hr = sm.AddState("Sostener_Rifle"); hr.motion = C("Sostener_Rifle");
        var hc = sm.AddState("Sostener_Cuerpo"); hc.motion = C("Sostener_Cuerpo");
        var ad = sm.AddState("Atacar_Disparo"); ad.motion = C("Atacar_Disparo");
        var ac = sm.AddState("Atacar_Cuerpo"); ac.motion = C("Atacar_Cuerpo");
        sm.defaultState = hp;

        Func<AnimatorState, AnimatorState, int, AnimatorStateTransition> Cambio = (x, y, k) =>
        { var t = x.AddTransition(y); t.hasExitTime = false; t.duration = 0.12f; t.hasFixedDuration = true; t.AddCondition(AnimatorConditionMode.Equals, k, "TipoArma"); return t; };
        var hs = new[] { hp, hr, hc };
        for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) if (i != j) Cambio(hs[i], hs[j], j);

        Action<AnimatorState, AnimatorState, int> Ataque = (hold, atk, tipo) =>
        {
            var t = hold.AddTransition(atk); t.hasExitTime = false; t.duration = 0.04f; t.hasFixedDuration = true;
            t.AddCondition(AnimatorConditionMode.If, 0, "Atacar"); t.AddCondition(AnimatorConditionMode.Equals, tipo, "TipoArma");
            var r = atk.AddTransition(hold); r.hasExitTime = true; r.exitTime = 0.95f; r.duration = 0.08f; r.hasFixedDuration = true; r.AddCondition(AnimatorConditionMode.Equals, tipo, "TipoArma");
        };
        Ataque(hp, ad, 0); Ataque(hr, ad, 1); Ataque(hc, ac, 2);
        EditorUtility.SetDirty(ctrl); AssetDatabase.SaveAssets();
        return "capas: " + string.Join(", ", ctrl.layers.Select(l => l.name + (l.avatarMask != null ? "(mascara)" : ""))) + " | params: " + string.Join(", ", ctrl.parameters.Select(p => p.name));
    }
}
