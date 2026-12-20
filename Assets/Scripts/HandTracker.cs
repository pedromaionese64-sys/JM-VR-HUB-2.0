using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

public class Hand
{
    public bool present;
    public Vector2[] j = new Vector2[21];   // 21 articulações em coordenadas da vista do olho (0..1)
    public float size;                       // tamanho da mão (punho -> base do dedo médio), em "alturas de tela"
    public Vector2 pointer;                  // ponto de pinça (entre polegar e indicador)
    public bool pinching, pinchDown, pinchUp;
    public int lost;
}

[DefaultExecutionOrder(-100)]
public class HandTracker : MonoBehaviour
{
    public static HandTracker I;
    public Hand[] hands = { new Hand(), new Hand() };
    public bool flipY;                 // se a mão aparecer de cabeça para baixo, o app corrige sozinho
    public bool autoCalibrate = true;

    StereoRig rig; PassthroughCamera pass;
    RenderTexture small; bool busy; float lastSend;
    byte[] buf, buf2;
    float[] res = new float[126];
    int lastFrame = -1;
    // auto-calibração do sentido vertical
    int calPhase, calCount; int[] calHits = new int[2];

    const int W = 480, H = 270;

#if UNITY_IOS && !UNITY_EDITOR
    [DllImport("__Internal")] static extern void HT_Init();
    [DllImport("__Internal")] static extern void HT_Process(byte[] rgba, int w, int h);
    [DllImport("__Internal")] static extern int HT_GetResult(float[] outData, out int frame);
    static void NInit() { HT_Init(); }
    static void NProcess(byte[] d, int w, int h) { HT_Process(d, w, h); }
    static int NGet(float[] r, out int f) { return HT_GetResult(r, out f); }
    const bool Native = true;
#else
    static void NInit() { }
    static void NProcess(byte[] d, int w, int h) { }
    static int NGet(float[] r, out int f) { f = 0; return 0; }
    const bool Native = false;
#endif

    public void Init(StereoRig r, PassthroughCamera p)
    {
        I = this; rig = r; pass = p;
        flipY = PlayerPrefs.GetInt("hub_handflip", 0) == 1;
        if (PlayerPrefs.HasKey("hub_handflip")) autoCalibrate = false;
        small = new RenderTexture(W, H, 0, RenderTextureFormat.ARGB32);
        small.Create();
        buf = new byte[W * H * 4]; buf2 = new byte[W * H * 4];
        if (Native) NInit();
    }

    public void ToggleFlip()
    {
        flipY = !flipY; autoCalibrate = false;
        PlayerPrefs.SetInt("hub_handflip", flipY ? 1 : 0);
    }

    void Update()
    {
        foreach (var h in hands) { h.pinchDown = false; h.pinchUp = false; }
        if (!Native) { Fake(); return; }
        if (pass == null || !pass.HasFrame || pass.oriented == null) return;

        if (!busy && Time.unscaledTime - lastSend > 0.02f && SystemInfo.supportsAsyncGPUReadback)
        {
            lastSend = Time.unscaledTime;
            Graphics.Blit(pass.oriented, small);
            busy = true;
            AsyncGPUReadback.Request(small, 0, TextureFormat.RGBA32, OnRead);
        }
        Poll();
    }

    void OnRead(AsyncGPUReadbackRequest req)
    {
        busy = false;
        if (req.hasError) return;
        var data = req.GetData<byte>();
        bool flip = autoCalibrate ? (calPhase == 1) : flipY;
        if (!flip) data.CopyTo(buf);
        else
        {
            data.CopyTo(buf2);
            int row = W * 4;
            for (int y = 0; y < H; y++) System.Buffer.BlockCopy(buf2, (H - 1 - y) * row, buf, y * row, row);
        }
        NProcess(buf, W, H);
    }

    void Poll()
    {
        int fid;
        int n = NGet(res, out fid);
        if (fid == lastFrame) return;
        lastFrame = fid;

        if (autoCalibrate)
        {
            calCount++;
            if (n > 0) calHits[calPhase]++;
            if (calCount >= 50)
            {
                calCount = 0;
                if (calPhase == 0) calPhase = 1;
                else
                {
                    if (calHits[0] + calHits[1] >= 4)
                    {
                        flipY = calHits[1] > calHits[0];
                        autoCalibrate = false;
                        PlayerPrefs.SetInt("hub_handflip", flipY ? 1 : 0);
                    }
                    else { calPhase = 0; calHits[0] = calHits[1] = 0; }
                }
            }
        }

        // converte detecções para coordenadas do olho
        Vector2[][] pts = new Vector2[2][]; int cnt = 0;
        for (int d = 0; d < n && d < 2; d++)
        {
            if (res[d * 63 + 2] < 0.3f) continue;
            var p = new Vector2[21];
            for (int k = 0; k < 21; k++)
                p[k] = pass.ImageToEye(new Vector2(res[d * 63 + k * 3], res[d * 63 + k * 3 + 1]));
            pts[cnt++] = p;
        }

        int[] slot = { -1, -1 };
        if (cnt == 1)
        {
            int s = 0;
            if (hands[0].present && hands[1].present) s = Vector2.Distance(pts[0][0], hands[0].j[0]) <= Vector2.Distance(pts[0][0], hands[1].j[0]) ? 0 : 1;
            else if (hands[0].present) s = Vector2.Distance(pts[0][0], hands[0].j[0]) < 0.35f ? 0 : 1;
            else if (hands[1].present) s = Vector2.Distance(pts[0][0], hands[1].j[0]) < 0.35f ? 1 : 0;
            slot[s] = 0;
        }
        else if (cnt == 2)
        {
            if (pts[0][0].x <= pts[1][0].x) { slot[0] = 0; slot[1] = 1; } else { slot[0] = 1; slot[1] = 0; }
        }

        for (int s = 0; s < 2; s++)
        {
            if (slot[s] >= 0) Apply(hands[s], pts[slot[s]]);
            else
            {
                hands[s].lost++;
                if (hands[s].present && hands[s].lost > 4) Lose(hands[s]);
            }
        }
    }

    void Lose(Hand h)
    {
        if (h.pinching) { h.pinching = false; h.pinchUp = true; }
        h.present = false;
    }

    void Apply(Hand h, Vector2[] p)
    {
        h.lost = 0;
        if (!h.present) { for (int k = 0; k < 21; k++) h.j[k] = p[k]; h.present = true; }
        else
        {
            for (int k = 0; k < 21; k++)
            {
                float d = Vector2.Distance(h.j[k], p[k]);
                float a = Mathf.Clamp01(0.35f + d * 14f);
                h.j[k] = Vector2.Lerp(h.j[k], p[k], a);
            }
        }
        Finish(h);
    }

    void Finish(Hand h)
    {
        float asp = rig.eyeAspect;
        h.size = Mathf.Max(0.02f, Dist(h.j[0], h.j[9], asp));
        h.pointer = (h.j[4] + h.j[8]) * 0.5f;
        float ratio = Dist(h.j[4], h.j[8], asp) / h.size;
        bool was = h.pinching;
        if (!h.pinching && ratio < 0.32f) h.pinching = true;
        else if (h.pinching && ratio > 0.50f) h.pinching = false;
        if (h.pinching && !was) h.pinchDown = true;
        if (!h.pinching && was) h.pinchUp = true;
    }

    static float Dist(Vector2 a, Vector2 b, float asp)
    {
        return Mathf.Sqrt((a.x - b.x) * (a.x - b.x) * asp * asp + (a.y - b.y) * (a.y - b.y));
    }

    // ---------- Simulação com mouse (somente no PC/Editor) ----------
    static readonly Vector2[] Tpl = {
        new Vector2(0,0), new Vector2(-0.03f,0.02f), new Vector2(-0.06f,0.05f), new Vector2(-0.085f,0.08f), new Vector2(-0.10f,0.105f),
        new Vector2(-0.035f,0.12f), new Vector2(-0.04f,0.16f), new Vector2(-0.042f,0.185f), new Vector2(-0.043f,0.205f),
        new Vector2(-0.005f,0.125f), new Vector2(-0.005f,0.17f), new Vector2(-0.005f,0.20f), new Vector2(-0.005f,0.225f),
        new Vector2(0.025f,0.12f), new Vector2(0.028f,0.16f), new Vector2(0.03f,0.185f), new Vector2(0.031f,0.205f),
        new Vector2(0.05f,0.105f), new Vector2(0.056f,0.135f), new Vector2(0.059f,0.155f), new Vector2(0.061f,0.17f) };

    void Fake()
    {
        var h = hands[0];
        // Segure SHIFT para mostrar a mão no mouse; clique esquerdo = pinça.
        bool show = Input.GetKey(KeyCode.LeftShift) || Input.GetMouseButton(0);
        hands[1].present = false;
        if (!show) { if (h.present) Lose(h); return; }
        float half = Screen.width * 0.5f;
        float u = Mathf.Repeat(Input.mousePosition.x, half) / half;
        float v = Input.mousePosition.y / Screen.height;
        bool pinch = Input.GetMouseButton(0);
        Vector2 anchor = new Vector2(u, v);
        Vector2[] p = new Vector2[21];
        Vector2 tipIdx = Tpl[8];
        for (int k = 0; k < 21; k++)
        {
            Vector2 o = Tpl[k] - tipIdx;
            p[k] = anchor + new Vector2(o.x / rig.eyeAspect, o.y);
        }
        if (pinch) { p[4] = Vector2.Lerp(p[4], p[8], 0.97f); p[3] = Vector2.Lerp(p[3], p[8], 0.6f); }
        h.lost = 0; h.present = true;
        for (int k = 0; k < 21; k++) h.j[k] = p[k];
        Finish(h);
    }
}
