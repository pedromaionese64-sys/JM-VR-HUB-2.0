using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Marca o Canvas da janela com o raio da curvatura (em "pixels" do canvas).
public class CurveHost : MonoBehaviour
{
    public float radiusPx = 2500f;
}

// Curva qualquer Image/Text do canvas para acompanhar a curvatura do vidro.
public class CurveEffect : BaseMeshEffect
{
    const float Seg = 40f;
    static readonly List<UIVertex> src = new List<UIVertex>();
    static readonly List<UIVertex> dst = new List<UIVertex>();

    public override void ModifyMesh(VertexHelper vh)
    {
        if (!IsActive() || vh.currentVertCount == 0) return;
        var host = GetComponentInParent<CurveHost>();
        float R = host != null ? host.radiusPx : 2500f;

        // posição do elemento dentro do canvas (para curvar pelo X do canvas, não do elemento)
        Transform canvasT = host != null ? host.transform : null;
        Matrix4x4 toCanvas = canvasT != null ? canvasT.worldToLocalMatrix * transform.localToWorldMatrix : transform.localToWorldMatrix;
        Matrix4x4 fromCanvas = toCanvas.inverse;

        src.Clear(); dst.Clear();
        vh.GetUIVertexStream(src);
        for (int i = 0; i + 2 < src.Count; i += 3)
            Sub(src[i], src[i + 1], src[i + 2], dst, 0, toCanvas);

        for (int i = 0; i < dst.Count; i++)
        {
            UIVertex v = dst[i];
            Vector3 p = toCanvas.MultiplyPoint3x4(v.position);
            float phi = p.x / R;
            p = new Vector3(R * Mathf.Sin(phi), p.y, -R * (1f - Mathf.Cos(phi)));
            v.position = fromCanvas.MultiplyPoint3x4(p);
            dst[i] = v;
        }
        vh.Clear();
        vh.AddUIVertexTriangleStream(dst);
    }

    static UIVertex Mid(UIVertex a, UIVertex b)
    {
        UIVertex m = a;
        m.position = (a.position + b.position) * 0.5f;
        m.uv0 = (a.uv0 + b.uv0) * 0.5f;
        m.uv1 = (a.uv1 + b.uv1) * 0.5f;
        m.color = Color32.Lerp(a.color, b.color, 0.5f);
        return m;
    }

    static void Sub(UIVertex a, UIVertex b, UIVertex c, List<UIVertex> o, int depth, Matrix4x4 toCanvas)
    {
        float ax = toCanvas.MultiplyPoint3x4(a.position).x;
        float bx = toCanvas.MultiplyPoint3x4(b.position).x;
        float cx = toCanvas.MultiplyPoint3x4(c.position).x;
        float mx = Mathf.Max(Mathf.Abs(ax - bx), Mathf.Max(Mathf.Abs(bx - cx), Mathf.Abs(cx - ax)));
        if (mx <= Seg || depth >= 5) { o.Add(a); o.Add(b); o.Add(c); return; }
        UIVertex ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
        Sub(a, ab, ca, o, depth + 1, toCanvas);
        Sub(ab, b, bc, o, depth + 1, toCanvas);
        Sub(ca, bc, c, o, depth + 1, toCanvas);
        Sub(ab, bc, ca, o, depth + 1, toCanvas);
    }
}
