using System;
using System.Linq;
using System.Text;
using UnityEngine;

public static partial class GeneradorAnimaciones
{
    static string PenPorParte()
    {
        dyB = L(HumanBodyBones.Hips).y - hipsY0;
        var r = new StringBuilder();
        foreach (var s in sleeves)
        {
            float pen = 0; Vector3 w = Vector3.zero;
            foreach (var v in Verts(s))
            {
                if (v.y - dyB < 0.45f || v.y - dyB > 0.70f) continue;
                int b = Mathf.FloorToInt((v.y - dyB - BIN0) / BIN); if (b < 0 || b >= NBIN || axBin[b] <= 0) continue;
                if (v.z > zMaxBin[b] - 0.01f || v.z < zMinBin[b] + 0.01f) continue;
                float d = axBin[b] - Mathf.Abs(v.x); if (d > pen) { pen = d; w = v; }
            }
            if (pen > 0.001f) r.Append(s.name + ":" + pen.ToString("F3") + "@(" + w.x.ToString("F2") + "," + w.y.ToString("F2") + "," + w.z.ToString("F2") + ") ");
        }
        return r.ToString();
    }

    public static string ExplorarPen()
    {
        Open();
        try
        {
            iSpine = Idx("Spine Front-Back"); iChest = Idx("Chest Front-Back"); leanPerUnit = -5.2f;
            var b = (float[])rest.muscles.Clone(); var sb = new StringBuilder();
            sb.Append("perfil torso semiancho: "); for (int i = 4; i < 20; i++) sb.Append((BIN0 + i * BIN).ToString("F2") + "=" + axBin[i].ToString("F2") + " "); sb.Append("\n");
            foreach (var abd in new[] { 5f, 10f, 20f, 30f, 40f })
            {
                BuildLados(abd, b, 0f);
                foreach (var el in new[] { 0f, 8f })
                {
                    var sp = Quieto(); sp.elbowL = sp.elbowR = el; var f = Fr(sp, b);
                    sb.Append("abd=" + abd + " codo=" + el + " pen=" + Penetracion().ToString("F3") + " | " + PenPorParte() + " | armAbd=" + ArmAbd(true).ToString("F1") + " manoX=" + L(HumanBodyBones.LeftHand).x.ToString("F2") + " hombroX=" + L(HumanBodyBones.LeftUpperArm).x.ToString("F2") + "\n");
                }
            }
            return sb.ToString();
        }
        finally { Close(); }
    }

    public static string DiagMarcha(bool correr, float abd)
    {
        Open();
        try
        {
            iSpine = Idx("Spine Front-Back"); iChest = Idx("Chest Front-Back"); leanPerUnit = -5.2f;
            var b = (float[])rest.muscles.Clone(); var sb = new StringBuilder();
            var g = correr ? Carrera() : Caminata(); BuildLados(abd, b, 0f);
            for (int k = 0; k < 24; k += 2)
            {
                float sp = k / 24f; var spec = GaitSpec(g, sp); var f = Fr(spec, b);
                sb.Append("s=" + sp.ToString("F2") + " armL=" + spec.armL.ToString("F0") + " elbL=" + spec.elbowL.ToString("F0") + " dirZ=" + DirZ(true).ToString("F2") + " dirX=" + DirX(true).ToString("F2") + " tgtX=" + Mathf.Sin(curAbd*Mathf.Deg2Rad).ToString("F2") + " fbMed=" + ArmFB(true).ToString("F0") + " abdMed=" + ArmAbd(true).ToString("F0") + " mDU=" + f.m[lados[0].iDU].ToString("F2") + " mFB=" + f.m[lados[0].iFB].ToString("F2") + " mTw=" + f.m[lados[0].iTw].ToString("F2") + " codoX=" + L(HumanBodyBones.LeftLowerArm).x.ToString("F2") + " pen=" + Penetracion().ToString("F3") + "\n");
            }
            return sb.ToString();
        }
        finally { Close(); }
    }

    static float[] legTab;
    static void PrepararLegTab(Gait g, int N, float zFront, float zBack, float[] baseM)
    {
        legTab = null; var tab = new float[N];
        for (int i = 0; i < N; i++)
        {
            float ph = (float)i / N;
            if (ph < g.d)
            {
                float target = Mathf.Lerp(zFront, zBack, ph / g.d); float lo = -g.A - 25f, hi = g.A + 25f;
                for (int it = 0; it < 13; it++)
                {
                    float mid = (lo + hi) * 0.5f; var sp = GaitSpec(g, ph); sp.legL = mid; Fr(sp, baseM);
                    if (FootZ() < target) lo = mid; else hi = mid;
                }
                tab[i] = (lo + hi) * 0.5f;
            }
            else { float u = (ph - g.d) / (1f - g.d); tab[i] = -g.A + 2f * g.A * Smooth(u); }
        }
        legTab = tab;
    }
    static float curAbd;
    const float FW = -1f;   // el frente del modelo (Mecanim) es -Z en el marco del FBX
    static float FootZ() { return FW * L(HumanBodyBones.LeftFoot).z; }
    static float DirZ(bool l) { var d = L(LA(l)) - L(UA(l)); return FW * d.z / d.magnitude; }
    static float DirX(bool l) { var d = L(LA(l)) - L(UA(l)); return Mathf.Abs(d.x) / d.magnitude; }

    static void Eval2(float[] m, Lado ld, float u, float v, out float z, out float x)
    {
        m[ld.iFB] = u; m[ld.iDU] = v; Apply(m, rest.bodyPosition.y); z = DirZ(ld.l); x = DirX(ld.l);
    }
    static void Resolver2(float[] m, Lado ld, float tz, float tx)
    {
        float u = ld.fbNeutral, v = ld.duNeutral; const float e = 0.03f;
        for (int it = 0; it < 10; it++)
        {
            float z, x, z1, x1, z2, x2;
            Eval2(m, ld, u, v, out z, out x);
            float ez = tz - z, ex = tx - x; if (Mathf.Abs(ez) < 0.004f && Mathf.Abs(ex) < 0.004f) break;
            Eval2(m, ld, u + e, v, out z1, out x1); Eval2(m, ld, u, v + e, out z2, out x2);
            float a = (z1 - z) / e, c = (x1 - x) / e, b2 = (z2 - z) / e, d = (x2 - x) / e; // dz/du, dx/du, dz/dv, dx/dv
            float det = a * d - b2 * c; if (Mathf.Abs(det) < 1e-5f) break;
            float du = (ez * d - b2 * ex) / det, dv = (a * ex - c * ez) / det;
            du = Mathf.Clamp(du, -0.3f, 0.3f); dv = Mathf.Clamp(dv, -0.3f, 0.3f);
            u = Mathf.Clamp(u + du, -1f, 1f); v = Mathf.Clamp(v + dv, -1f, 1f);
        }
        m[ld.iFB] = u; m[ld.iDU] = v;
    }

    public static string DebugRes()
    {
        Open();
        try
        {
            var b = (float[])rest.muscles.Clone(); var sb = new StringBuilder(); BuildLados(26f, b, 0f); var ld = lados[0];
            sb.Append("neutral u="+ld.fbNeutral.ToString("F2")+" v="+ld.duNeutral.ToString("F2")+"\n");
            float z,x;
            foreach (var u in new[]{-0.4f,-0.2f,0f,0.2f,0.4f,0.6f}) { var line="u="+u.ToString("F1")+": "; foreach (var v in new[]{-0.8f,-0.6f,-0.4f,-0.2f,0f}) { Eval2((float[])b.Clone(), ld, u, v, out z, out x); line+="("+z.ToString("F2")+","+x.ToString("F2")+") "; } sb.Append(line+"\n"); }
            var m = (float[])b.Clone(); float tz=Mathf.Sin(-5f*Mathf.Deg2Rad), tx=Mathf.Sin(26f*Mathf.Deg2Rad); Resolver2(m, ld, tz, tx);
            Eval2(m, ld, m[ld.iFB], m[ld.iDU], out z, out x);
            { var sp=Quieto(); sp.lean=6f; Fr(sp,b); var hv=L(HumanBodyBones.Head)-L(HumanBodyBones.Hips); sb.Append("lean pedido 6 -> angulo real="+(Mathf.Atan2(hv.z,hv.y)*Mathf.Rad2Deg).ToString("F1")+" (reposo "+""+")\n"); }
            sb.Append("resolver -> u="+m[ld.iFB].ToString("F2")+" v="+m[ld.iDU].ToString("F2")+" z="+z.ToString("F2")+" (tgt "+tz.ToString("F2")+") x="+x.ToString("F2")+" (tgt "+tx.ToString("F2")+")");
            return sb.ToString();
        }
        finally { Close(); }
    }

    public static string DebugPen()
    {
        Open();
        try
        {
            iSpine = Idx("Spine Front-Back"); iChest = Idx("Chest Front-Back"); leanPerUnit = -5.2f;
            var b = (float[])rest.muscles.Clone(); var sb = new StringBuilder();
            foreach (var abd in new[]{26f,34f})
            {
                BuildLados(abd, b, 0f);
                foreach (var lean in new[]{0f,6f}) foreach (var el in new[]{0f,80f}) { var line="abd="+abd+" lean="+lean+" codo="+el+": "; foreach (var fb in new[]{-40f,-24f,-10f,0f,20f,40f}) { var sp=Quieto(); sp.armL=sp.armR=fb; sp.elbowL=sp.elbowR=el; sp.lean=lean; Fr(sp,b); line+="fb"+fb+"="+Penetracion().ToString("F3")+" "; } sb.Append(line+"\n"); }
            }
            return sb.ToString();
        }
        finally { Close(); }
    }
}
