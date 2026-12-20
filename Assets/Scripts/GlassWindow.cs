using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public enum HitKind { Body, Bar, Corner }

public class HitTag : MonoBehaviour
{
    public GlassWindow win; public HitKind kind; public int corner;
}

// Janela flutuante curva de vidro fosco com barrinha inferior (mover) e alças nos cantos (redimensionar).
public class GlassWindow : MonoBehaviour
{
    public static readonly List<GlassWindow> All = new List<GlassWindow>();

    public Vector2 canvasSize;          // tamanho do conteúdo em "pixels" (1 px = 1 mm)
    public RectTransform canvasRT;
    public MeshCollider body;
    public readonly List<UIInteractable> items = new List<UIInteractable>();
    [System.NonSerialized] public bool hoverNow, dragging;

    Material mat, barMat, cornerMat, shadowMat;
    Transform bar; Transform[] corners = new Transform[4];
    float glow, baseScale = 1f;
    const float R = 2.5f; // raio da curvatura em metros

    public static Texture2D pillTex, ringTex, shadowTex;

    public static GlassWindow Create(string title, Vector2 canvasPx, bool withCorners)
    {
        var go = new GameObject("Janela_" + title);
        var w = go.AddComponent<GlassWindow>();
        w.Build(canvasPx, withCorners);
        All.Add(w);
        return w;
    }

    static float ArcZ(float x) { float phi = x / R; return -R * (1f - Mathf.Cos(phi)); }

    void Build(Vector2 px, bool withCorners)
    {
        canvasSize = px;
        float wM = px.x * 0.001f, hM = px.y * 0.001f;
        MakeTextures();

        // vidro
        var glass = new GameObject("Vidro");
        glass.transform.SetParent(transform, false);
        var mf = glass.AddComponent<MeshFilter>();
        var mr = glass.AddComponent<MeshRenderer>();
        mat = new Material(Shader.Find("Hub/Glass"));
        mat.SetFloat("_Aspect", wM / hM);
        mat.SetFloat("_Radius", Mathf.Clamp(0.07f / hM, 0.05f, 0.5f));
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var mesh = BuildMesh(wM, hM);
        mf.sharedMesh = mesh;
        body = glass.AddComponent<MeshCollider>();
        body.sharedMesh = mesh;
        var tag = glass.AddComponent<HitTag>(); tag.win = this; tag.kind = HitKind.Body;

        // sombra suave (atrás do vidro)
        shadowMat = new Material(Shader.Find("Hub/UnlitTex"));
        shadowMat.mainTexture = shadowTex; shadowMat.color = new Color(0, 0, 0, 0.45f);
        shadowMat.SetFloat("_ZTest", 4); shadowMat.renderQueue = 2980;
        var sh = MakeQuad("Sombra", transform, new Vector2(wM * 1.16f, hM * 1.22f), shadowMat);
        sh.localPosition = new Vector3(0, -hM * 0.06f, 0.06f);

        // canvas de conteúdo
        var cgo = new GameObject("Canvas", typeof(RectTransform));
        cgo.transform.SetParent(transform, false);
        var canvas = cgo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        var sc = cgo.AddComponent<CanvasScaler>();
        sc.dynamicPixelsPerUnit = 3f;
        sc.referencePixelsPerUnit = 100f;
        var host = cgo.AddComponent<CurveHost>();
        host.radiusPx = R / 0.001f;
        canvasRT = cgo.GetComponent<RectTransform>();
        canvasRT.sizeDelta = px;
        canvasRT.localScale = Vector3.one * 0.001f;
        canvasRT.localPosition = new Vector3(0, 0, -0.004f);

        // barrinha inferior
        barMat = new Material(Shader.Find("Hub/UnlitTex"));
        barMat.mainTexture = pillTex; barMat.SetFloat("_ZTest", 8); barMat.renderQueue = 3100;
        bar = MakeQuad("Barra", transform, new Vector2(0.22f, 0.018f), barMat);
        bar.localPosition = new Vector3(0, -hM * 0.5f - 0.05f, -0.004f);
        var bh = new GameObject("BarraHit");
        bh.transform.SetParent(bar, false);
        bh.transform.localScale = new Vector3(1f / 0.22f * 0.40f, 1f / 0.018f * 0.10f, 1f);
        var bc = bh.AddComponent<BoxCollider>(); bc.size = new Vector3(1, 1, 0.05f);
        var bt = bh.AddComponent<HitTag>(); bt.win = this; bt.kind = HitKind.Bar;

        // alças dos cantos
        if (withCorners)
        {
            cornerMat = new Material(Shader.Find("Hub/UnlitTex"));
            cornerMat.mainTexture = ringTex; cornerMat.SetFloat("_ZTest", 8); cornerMat.renderQueue = 3100;
            float[] sx = { -1, 1, -1, 1 }, sy = { -1, -1, 1, 1 };
            for (int i = 0; i < 4; i++)
            {
                float x = sx[i] * (wM * 0.5f + 0.018f), y = sy[i] * (hM * 0.5f + 0.018f);
                var c = MakeQuad("Alca" + i, transform, new Vector2(0.05f, 0.05f), cornerMat);
                c.localPosition = new Vector3(x, y, ArcZ(x) - 0.004f);
                var ch = new GameObject("AlcaHit");
                ch.transform.SetParent(c, false);
                var sc2 = ch.AddComponent<SphereCollider>(); sc2.radius = 1.6f;
                var ct = ch.AddComponent<HitTag>(); ct.win = this; ct.kind = HitKind.Corner; ct.corner = i;
                corners[i] = c;
            }
        }
        ApplyTheme();
        Theme.Changed += ApplyTheme;
    }

    void OnDestroy() { Theme.Changed -= ApplyTheme; All.Remove(this); }

    void ApplyTheme()
    {
        mat.SetColor("_Tint", Theme.Cur.tint);
        mat.SetColor("_Accent", Theme.Cur.accent);
        if (barMat != null) barMat.color = Theme.Index == 3 ? new Color(0.1f, 0.12f, 0.18f, 0.85f) : new Color(1, 1, 1, 0.85f);
        if (cornerMat != null) cornerMat.color = Theme.Index == 3 ? new Color(0.1f, 0.12f, 0.18f, 0.8f) : new Color(1, 1, 1, 0.8f);
    }

    static Transform MakeQuad(string n, Transform parent, Vector2 size, Material m)
    {
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.Destroy(q.GetComponent<Collider>());
        q.name = n;
        q.transform.SetParent(parent, false);
        q.transform.localScale = new Vector3(size.x, size.y, 1f);
        q.GetComponent<Renderer>().sharedMaterial = m;
        return q.transform;
    }

    static Mesh BuildMesh(float wM, float hM)
    {
        const int seg = 40;
        var v = new Vector3[(seg + 1) * 2]; var uv = new Vector2[v.Length];
        var t = new List<int>();
        for (int i = 0; i <= seg; i++)
        {
            float u = i / (float)seg;
            float x = (u - 0.5f) * wM;
            float phi = x / R;
            float px = R * Mathf.Sin(phi), pz = -R * (1f - Mathf.Cos(phi));
            v[2 * i] = new Vector3(px, -hM * 0.5f, pz); uv[2 * i] = new Vector2(u, 0);
            v[2 * i + 1] = new Vector3(px, hM * 0.5f, pz); uv[2 * i + 1] = new Vector2(u, 1);
        }
        for (int i = 0; i < seg; i++)
        {
            int a = 2 * i, c = 2 * i + 1, b = 2 * (i + 1), d = 2 * (i + 1) + 1;
            t.Add(a); t.Add(c); t.Add(d);
            t.Add(a); t.Add(d); t.Add(b);
        }
        var m = new Mesh(); m.vertices = v; m.uv = uv; m.triangles = t.ToArray();
        m.RecalculateBounds(); m.RecalculateNormals();
        return m;
    }

    static void MakeTextures()
    {
        if (pillTex != null) return;
        // pílula
        pillTex = new Texture2D(128, 32, TextureFormat.RGBA32, false);
        var px = new Color32[128 * 32];
        for (int y = 0; y < 32; y++)
            for (int x = 0; x < 128; x++)
            {
                float dx = Mathf.Max(Mathf.Abs(x + 0.5f - 64f) - (64f - 16f), 0f), dy = y + 0.5f - 16f;
                float d = Mathf.Sqrt(dx * dx + dy * dy) - 15f;
                px[y * 128 + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(0.5f - d) * 255));
            }
        pillTex.SetPixels32(px); pillTex.Apply(); pillTex.wrapMode = TextureWrapMode.Clamp;

        ringTex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        var rp = new Color32[64 * 64];
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                float d = Mathf.Sqrt((x + 0.5f - 32f) * (x + 0.5f - 32f) + (y + 0.5f - 32f) * (y + 0.5f - 32f));
                float ring = Mathf.Abs(d - 20f) - 4f;
                float dot = d - 8f;
                float a = Mathf.Clamp01(0.5f - Mathf.Min(ring, dot));
                rp[y * 64 + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        ringTex.SetPixels32(rp); ringTex.Apply(); ringTex.wrapMode = TextureWrapMode.Clamp;

        shadowTex = new Texture2D(128, 128, TextureFormat.RGBA32, false);
        var sp = new Color32[128 * 128];
        for (int y = 0; y < 128; y++)
            for (int x = 0; x < 128; x++)
            {
                float qx = Mathf.Abs(x + 0.5f - 64f) - 40f, qy = Mathf.Abs(y + 0.5f - 64f) - 40f;
                float d = Mathf.Sqrt(Mathf.Max(qx, 0) * Mathf.Max(qx, 0) + Mathf.Max(qy, 0) * Mathf.Max(qy, 0)) + Mathf.Min(Mathf.Max(qx, qy), 0) - 14f;
                float a = Mathf.Clamp01(1f - (d + 6f) / 30f); a = a * a;
                sp[y * 128 + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        shadowTex.SetPixels32(sp); shadowTex.Apply(); shadowTex.wrapMode = TextureWrapMode.Clamp;
    }

    public void RefreshItems()
    {
        items.Clear();
        items.AddRange(canvasRT.GetComponentsInChildren<UIInteractable>(true));
    }

    static readonly Vector3[] corners4 = new Vector3[4];
    void UpdateBounds(UIInteractable it)
    {
        var rt = (RectTransform)it.transform;
        rt.GetWorldCorners(corners4);
        Vector3 a = canvasRT.InverseTransformPoint(corners4[0]);
        Vector3 b = canvasRT.InverseTransformPoint(corners4[2]);
        it.bounds = Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
    }

    public UIInteractable HitTestUI(Vector2 canvasPos)
    {
        UIInteractable hit = null;
        foreach (var it in items)
        {
            if (it == null || !it.gameObject.activeInHierarchy) continue;
            UpdateBounds(it);
            Rect r = it.bounds;
            if (it is UISlider) r = new Rect(r.x, r.y - 14f, r.width, r.height + 28f);
            if (r.Contains(canvasPos)) hit = it;
        }
        return hit;
    }

    public Vector2 UVToCanvas(Vector2 uv) { return new Vector2((uv.x - 0.5f) * canvasSize.x, (uv.y - 0.5f) * canvasSize.y); }

    public void SetBaseScale(float s) { baseScale = s; transform.localScale = Vector3.one * s; }

    public void PlaceInFront(Transform head, float dist, Vector3 offsetLocal, float scale)
    {
        Vector3 fwd = head.forward; fwd.y = 0;
        if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
        fwd.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, fwd);
        Vector3 pos = head.position + fwd * dist + right * offsetLocal.x + Vector3.up * offsetLocal.y;
        transform.position = pos;
        transform.rotation = Quaternion.LookRotation(pos - head.position, Vector3.up);
        transform.localScale = Vector3.one * scale;
    }

    void LateUpdate()
    {
        bool on = hoverNow || dragging;
        glow = Mathf.MoveTowards(glow, on ? 1f : 0f, Time.deltaTime * 6f);
        mat.SetFloat("_Glow", glow);
        float a = 0.45f + 0.55f * glow;
        if (barMat != null) { var c = barMat.color; c.a = a; barMat.color = c; }
        if (cornerMat != null) { var c = cornerMat.color; c.a = 0.3f + 0.7f * glow; cornerMat.color = c; }
        if (bar != null) bar.localScale = new Vector3(0.22f * (1f + 0.25f * glow), 0.018f * (1f + 0.2f * glow), 1f);
        hoverNow = false;
    }
}
