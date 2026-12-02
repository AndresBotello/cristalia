using System.Text;
using UnityEngine;

public static partial class GeneradorAnimaciones
{
    public static string ManosPose()
    {
        Open();
        try
        {
            iSpine = Idx("Spine Front-Back"); iChest = Idx("Chest Front-Back"); leanPerUnit = 5.2f;
            var b = (float[])rest.muscles.Clone(); var sb = new StringBuilder();
            BuildLados(22f, b, 0f);
            foreach (var kv in new[] { new System.Collections.Generic.KeyValuePair<string, Spec>("rifle", PoseRifle()), new System.Collections.Generic.KeyValuePair<string, Spec>("idle", Quieto()), new System.Collections.Generic.KeyValuePair<string, Spec>("pistola", PosePistola()) })
            {
                Fr(kv.Value, b);
                var hr = L(HumanBodyBones.RightHand); var hl = L(HumanBodyBones.LeftHand); var er = L(HumanBodyBones.RightLowerArm); var ur = L(HumanBodyBones.RightUpperArm);
                sb.Append(kv.Key + ": manoR=" + hr.ToString("F2") + " manoL=" + hl.ToString("F2") + " codoR=" + er.ToString("F2") + " hombroR=" + ur.ToString("F2") + " hips=" + L(HumanBodyBones.Hips).ToString("F2") + "\n");
            }
            return sb.ToString();
        }
        finally { Close(); }
    }
}
