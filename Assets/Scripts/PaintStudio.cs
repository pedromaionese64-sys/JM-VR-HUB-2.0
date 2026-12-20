using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public enum BrushType { Solid = 0, Neon = 1, Rainbow = 2 }
public enum ManipMode { Rotate = 0, Move = 1, Scale = 2 }

[Serializable] public class SaveStroke { public int brush; public Color color; public float radius; public float hue0; public int group; public Vector3[] pts; }
[Serializable] public class SaveData { public List<SaveStroke> strokes = new List<SaveStroke>(); }

// Um traço 3D volumétrico (tubo) que cresce ponto a ponto.
public class Stroke
{
    public GameObject go;
    public BrushType brush; public Color color; public float radius, hue0;
    public readonly List<Vector3> pts = new List<Vector3>();
    Mesh mesh;
    readonly List<Vector3> verts = new List<Vector3>(), norms = new List<Vector3>(), ups = new List<Vector3>();
    readonly List<Color> cols = new List<Color>();
    readonly List<Vector2> uvs = new List<Vector2>();
    readonly List<float> hues = new List<float>();
    readonly List<int> tris = new List<int>();
    float cum; bool dirty, finished;
    const int S = 7;

    public Stroke(Transform parent, Material mat, BrushType b, Color c, float r, float h0)
    {
        brush = b; color = c; radius = r; hue0 = h0;
        go = new GameObject("Traco");
        go.transform.SetParent(parent, false);
        var mf = go.AddComponent<MeshFilter>();
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        mesh = new Mesh();
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.MarkDynamic();
        mf.sharedMesh = mesh;
    }

    static Vector3 Perp(Vector3 t)
    {
        Vector3 a = Mathf.Abs(t.y) < 0.9f ? Vector3.up : Vector3.right;
        return Vector3.Cross(t, a).normalized;
    }

    float Factor(int k)
    {
        int last = pts.Count - 1;
        float f = 1f;
        if (k == 0) f = 0.3f; else if (k == 1) f = 0.65f;
        if (k == last && last > 0) f = Mathf.Min(f, finished ? 0.35f : 0.8f);
        return f;
    }

    void BuildRing(int k)
    {
        while (ups.Count <= k) ups.Add(Vector3.up);
        while (verts.Count < (k + 1) * S) { verts.Add(Vector3.zero); norms.Add(Vector3.up); cols.Add(Color.white); uvs.Add(Vector2.zero); }
        int last = pts.Count - 1;
        Vector3 t;
        if (k == 0) t = pts[1] - pts[0];
        else if (k == last) t = pts[k] - pts[k - 1];
        else t = pts[k + 1] - pts[k - 1];
        if (t.sqrMagnitude < 1e-12f) t = Vector3.forward;
        t.Normalize();
        Vector3 up = k == 0 ? Perp(t) : ups[k - 1];
        Vector3 n = up - Vector3.Dot(up, t) * t;
        if (n.sqrMagnitude < 1e-8f) n = Perp(t);
        n.Normalize();
        ups[k] = n;
        Vector3 b = Vector3.Cross(t, n);
        float r = radius * Factor(k);
        Color c = brush == BrushType.Rainbow ? Color.HSVToRGB(Mathf.Repeat(hues[k], 1f), 0.9f, 1f) : color;
        for (int s = 0; s < S; s++)
        {
            float a = s * 6.2831853f / S;
            Vector3 d = n * Mathf.Cos(a) + b * Mathf.Sin(a);
            int idx = k * S + s;
            verts[idx] = pts[k] + d * r; norms[idx] = d; cols[idx] = c; uvs[idx] = new Vector2(r, 0);
        }
    }

    public void AddPoint(Vector3 p)
    {
        if (pts.Count > 0) cum += Vector3.Distance(pts[pts.Count - 1], p);
        pts.Add(p); hues.Add(hue0 + cum * 2.5f);
        int n = pts.Count - 1;
        if (n == 0) return;
        BuildRing(n - 1);
        BuildRing(n);
        int k = n - 1;
        for (int s = 0; s < S; s++)
        {
            int a = k * S + s, b = k * S + (s + 1) % S, c = (k + 1) * S + s, d = (k + 1) * S + (s + 1) % S;
            tris.Add(a); tris.Add(c); tris.Add(b);
            tris.Add(b); tris.Add(c); tris.Add(d);
        }
        dirty = true;
    }

    public void Finish()
    {
        if (finished) return;
        finished = true;
        if (pts.Count == 1) AddPoint(pts[0] + Vector3.right * radius * 0.6f);
        if (pts.Count >= 2) { BuildRing(pts.Count - 1); dirty = true; }
        Flush();
    }

    public void Flush()
    {
        if (!dirty || verts.Count == 0) return;
        dirty = false;
        mesh.Clear();
        mesh.SetVertices(verts);
        mesh.SetNormals(norms);
        mesh.SetColors(cols);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
    }

    public void Kill()
    {
        UnityEngine.Object.Destroy(mesh);
        UnityEngine.Object.Destroy(go);
    }
}

// Estúdio de Pintura Espacial 3D.
[DefaultExecutionOrder(50)]
public class PaintStudio : MonoBehaviour
{
    public static PaintStudio I;
    public static event Action StateChanged;
    public bool Active;

    public BrushType brush = BrushType.Neon;
    public Color color = new Color(0.1f, 0.95f, 1f);
    public float radiusM = 0.007f;
    public int symmetry;                       // 0 desligada, 1 espelho, 2 mandala (6x)
    public bool particles = true, autoOrbit, orbitPaused, depthFromHand = true;
    public float orbitSpeed = 14f, reach = 1f;
    public ManipMode manip = ManipMode.Rotate;

    StereoRig rig; HandTracker ht;
    Transform container; GlassWindow palette; bool placed;
    readonly List<List<Stroke>> groups = new List<List<Stroke>>();
    List<Stroke> current; int paintHand = -1;
    Vector3 smooth, lastLocal; bool hasSmooth, hasLast; float brushK;
    readonly float[] depthS = new float[2];
    int manipHand = -1; Vector2 lastUV; Vector3 moveOffset; float startScale, startY;

    Material matSolid, matNeon, tipMat; Transform tip; ParticleSystem sparks; LineRenderer ring;
    Text toast; float toastT;
    const string DefaultTip = "Mão direita (pinça) pinta · mão esquerda (pinça) gira, move ou redimensiona a obra";

    // UI
    readonly List<UIButton> brushBtns = new List<UIButton>(), thickBtns = new List<UIButton>(), manipBtns = new List<UIButton>(), swatches = new List<UIButton>();
    UIButton symBtn, partBtn, orbitBtn, pauseBtn;
    static readonly Color[] Palette =
    {
        new Color(1f, 0.15f, 0.2f), new Color(1f, 0.55f, 0.1f), new Color(1f, 0.92f, 0.2f), new Color(0.2f, 1f, 0.35f),
        new Color(0.1f, 0.95f, 1f), new Color(0.2f, 0.45f, 1f), new Color(0.6f, 0.3f, 1f), new Color(1f, 0.3f, 0.75f), Color.white
    };
    static readonly float[] Radii = { 0.003f, 0.007f, 0.014f };

    public void Init(StereoRig r, HandTracker h)
    {
        I = this; rig = r; ht = h;
        container = new GameObject("ContainerEspacial").transform;
        container.position = new Vector3(0, 1.4f, 0.7f);

        matSolid = new Material(Shader.Find("Hub/BrushSolid"));
        matNeon = new Material(Shader.Find("Hub/BrushNeon"));

        var soft = Proc.Soft();
        var add = new Material(Shader.Find("Hub/ParticleAdd")); add.mainTexture = soft;

        tipMat = new Material(add);
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(q.GetComponent<Collider>());
        q.name = "PontaPincel"; q.GetComponent<Renderer>().sharedMaterial = tipMat;
        tip = q.transform; q.SetActive(false);

        var sg = new GameObject("Brilhos");
        sparks = sg.AddComponent<ParticleSystem>();
        var main = sparks.main; main.loop = true; main.startLifetime = 0.9f; main.startSpeed = new ParticleSystem.MinMaxCurve(0.03f, 0.14f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.006f, 0.014f); main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 500; main.gravityModifier = -0.04f;
        var em = sparks.emission; em.rateOverTime = 0f;
        var sh = sparks.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.006f;
        var col = sparks.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        sg.GetComponent<ParticleSystemRenderer>().sharedMaterial = add;

        // anel do "pedestal": mostra onde fica o centro/eixo de giro da obra
        var rg = new GameObject("Pedestal"); rg.transform.SetParent(container, false);
        ring = rg.AddComponent<LineRenderer>();
        ring.useWorldSpace = false; ring.loop = true; ring.positionCount = 64;
        for (int i = 0; i < 64; i++) { float a = i / 64f * Mathf.PI * 2f; ring.SetPosition(i, new Vector3(Mathf.Cos(a) * 0.22f, -0.3f, Mathf.Sin(a) * 0.22f)); }
        ring.startWidth = ring.endWidth = 0.004f;
        var rm = new Material(add); rm.color = new Color(1, 1, 1, 0.25f);
        ring.sharedMaterial = rm; ring.enabled = false;
        ring.alignment = LineAlignment.View;
    }

    public bool Busy(int i) { return i == paintHand || i == manipHand; }

    // ---------- abrir / fechar ----------
    public void SetActive(bool a)
    {
        Active = a;
        if (a)
        {
            if (palette == null) BuildPalette();
            palette.gameObject.SetActive(true);
            if (!placed) BringContainer();
            LayoutWindows();
        }
        else
        {
            if (palette != null) palette.gameObject.SetActive(false);
            EndPaint(); EndManip();
            if (HubUI.I != null) HubUI.I.DockMain(false);
        }
        if (StateChanged != null) StateChanged();
    }

    public void BringContainer()
    {
        Vector3 f = rig.head.forward; f.y = 0;
        if (f.sqrMagnitude < 0.01f) f = Vector3.forward;
        f.Normalize();
        container.position = rig.head.position + f * 0.7f + Vector3.down * 0.08f;
        placed = true;
    }

    public void LayoutWindows()
    {
        if (palette != null) palette.PlaceInFront(rig.head, 1.05f, new Vector3(-0.5f, -0.02f, 0), 0.66f);
        if (HubUI.I != null) HubUI.I.DockMain(true);
    }

    // ---------- laço principal ----------
    void Update()
    {
        if (autoOrbit && !orbitPaused && manipHand < 0)
            container.Rotate(Vector3.up, orbitSpeed * Time.deltaTime, Space.World);
        if (toast != null && toastT > 0f) { toastT -= Time.deltaTime; if (toastT <= 0f) toast.text = DefaultTip; }
        for (int i = 0; i < 2; i++) if (!ht.hands[i].present) depthS[i] = 0f;

        if (!Active)
        {
            EndPaint(); EndManip();
            tip.gameObject.SetActive(false);
            var e0 = sparks.emission; e0.rateOverTime = 0f;
            ring.enabled = false;
            if (AudioManager.I != null) AudioManager.I.SetBrush(0f);
            return;
        }
        ring.enabled = true;

        if (paintHand >= 0) { var h = ht.hands[paintHand]; if (!h.present || !h.pinching) EndPaint(); }
        if (manipHand >= 0) { var h = ht.hands[manipHand]; if (!h.present || !h.pinching) EndManip(); }

#if UNITY_EDITOR
        bool forceManip = Input.GetKey(KeyCode.LeftControl);   // no PC: segure CTRL + clique para "mão esquerda"
#else
        const bool forceManip = false;
#endif
        for (int i = 0; i < 2; i++)
        {
            var h = ht.hands[i];
            if (!h.present || !h.pinchDown) continue;
            if (Interactor.I != null && (Interactor.I.HandBusy(i) || Interactor.I.overHit[i])) continue;
            if (i == paintHand || i == manipHand) continue;
            bool other = ht.hands[1 - i].present;
            if ((other && i == 0 && paintHand != 0) || forceManip) { if (manipHand < 0) StartManip(i); }
            else if (paintHand < 0) StartPaint(i);
        }

        if (paintHand >= 0) DoPaint();
        if (manipHand >= 0) DoManip();

        // pré-visualização da ponta do pincel
        int c = ht.hands[1].present ? 1 : (ht.hands[0].present ? 0 : -1);
        bool show = paintHand >= 0;
        Vector3 tipPos = smooth;
        if (!show && c >= 0 && c != manipHand && !(Interactor.I != null && (Interactor.I.overHit[c] || Interactor.I.HandBusy(c))))
        {
            tipPos = BrushPoint(c); show = true;
        }
        tip.gameObject.SetActive(show);
        Color cc = CurrentColor();
        if (show)
        {
            tip.position = tipPos; tip.rotation = rig.head.rotation;
            tip.localScale = Vector3.one * Mathf.Max(radiusM * 5f, 0.014f);
            tipMat.color = new Color(cc.r, cc.g, cc.b, paintHand >= 0 ? 0.9f : 0.5f);
        }

        var em = sparks.emission;
        bool emit = particles && paintHand >= 0;
        em.rateOverTime = emit ? 85f : 0f;
        if (emit)
        {
            sparks.transform.position = tipPos;
            var m = sparks.main; m.startColor = cc;
        }
        if (AudioManager.I != null) AudioManager.I.SetBrush(paintHand >= 0 ? brushK : 0f);
    }

    Color CurrentColor()
    {
        return brush == BrushType.Rainbow ? Color.HSVToRGB(Mathf.Repeat(Time.time * 0.4f, 1f), 0.85f, 1f) : color;
    }

    // Ponto 3D do pincel: raio da cabeça passando pelo ponto de pinça, na profundidade estimada pelo tamanho da mão.
    Vector3 BrushPoint(int i)
    {
        var h = ht.hands[i];
        Ray r = rig.EyeRay(h.pointer);
        float d;
        if (depthFromHand)
        {
            float tv = Mathf.Tan(rig.fov * 0.5f * Mathf.Deg2Rad);
            float raw = 0.10f / (2f * tv * Mathf.Max(0.03f, h.size)) * reach;
            raw = Mathf.Clamp(raw, 0.25f, 1.0f);
            depthS[i] = depthS[i] <= 0f ? raw : Mathf.Lerp(depthS[i], raw, 0.12f);
            d = depthS[i];
        }
        else d = 0.55f * reach;
        return r.origin + r.direction * d;
    }

    // ---------- pintar ----------
    int StrokeCount() { return symmetry == 0 ? 1 : (symmetry == 1 ? 2 : 6); }

    Vector3 Sym(Vector3 p, int k)
    {
        if (symmetry == 1) return k == 0 ? p : new Vector3(-p.x, p.y, p.z);
        if (symmetry == 2) return Quaternion.Euler(0f, 60f * k, 0f) * p;
        return p;
    }

    void StartPaint(int i)
    {
        paintHand = i; hasSmooth = false; hasLast = false; brushK = 0f;
        current = new List<Stroke>();
        float rl = radiusM / Mathf.Max(0.0001f, container.lossyScale.x);
        float h0 = Mathf.Repeat(Time.time * 0.3f, 1f);
        Material m = brush == BrushType.Neon ? matNeon : matSolid;
        for (int k = 0; k < StrokeCount(); k++) current.Add(new Stroke(container, m, brush, color, rl, h0));
        groups.Add(current);
        if (AudioManager.I != null) AudioManager.I.Play(Sfx.Tick, 0.9f);
    }

    void DoPaint()
    {
        Vector3 raw = BrushPoint(paintHand);
        Vector3 prev = smooth;
        smooth = hasSmooth ? Vector3.Lerp(smooth, raw, 0.4f) : raw;
        float speed = hasSmooth ? (smooth - prev).magnitude / Mathf.Max(Time.deltaTime, 0.001f) : 0f;
        hasSmooth = true;
        brushK = Mathf.Lerp(brushK, Mathf.Clamp01(speed / 0.6f), 0.2f);

        Vector3 local = container.InverseTransformPoint(smooth);
        float minD = 0.006f / Mathf.Max(0.0001f, container.lossyScale.x);
        if (!hasLast || Vector3.Distance(local, lastLocal) >= minD)
        {
            for (int k = 0; k < current.Count; k++) current[k].AddPoint(Sym(local, k));
            lastLocal = local; hasLast = true;
        }
        foreach (var s in current) s.Flush();
    }

    void EndPaint()
    {
        if (paintHand < 0) return;
        if (current != null) foreach (var s in current) s.Finish();
        current = null; paintHand = -1; brushK = 0f;
    }

    // ---------- mexer na obra (mão esquerda) ----------
    void StartManip(int i)
    {
        manipHand = i;
        var h = ht.hands[i];
        lastUV = h.pointer;
        if (manip == ManipMode.Move) moveOffset = container.position - BrushPoint(i);
        if (manip == ManipMode.Scale) { startScale = container.localScale.x; startY = h.pointer.y; }
        if (AudioManager.I != null) AudioManager.I.Play(Sfx.Grab);
    }

    void DoManip()
    {
        var h = ht.hands[manipHand];
        switch (manip)
        {
            case ManipMode.Rotate:
                {
                    Vector2 d = h.pointer - lastUV; lastUV = h.pointer;
                    container.Rotate(Vector3.up, -d.x * 260f, Space.World);
                    container.Rotate(rig.head.right, d.y * 200f, Space.World);
                }
                break;
            case ManipMode.Move:
                {
                    Vector3 target = BrushPoint(manipHand) + moveOffset;
                    container.position = Vector3.Lerp(container.position, target, 1f - Mathf.Exp(-18f * Time.deltaTime));
                }
                break;
            case ManipMode.Scale:
                {
                    float s = Mathf.Clamp(startScale * Mathf.Exp((h.pointer.y - startY) * 2.6f), 0.25f, 4f);
                    container.localScale = Vector3.one * Mathf.Lerp(container.localScale.x, s, 0.3f);
                }
                break;
        }
    }

    void EndManip()
    {
        if (manipHand < 0) return;
        manipHand = -1;
        if (AudioManager.I != null) AudioManager.I.Play(Sfx.Release);
    }

    // ---------- ações ----------
    public void Undo()
    {
        if (groups.Count == 0) { Say("Nada para desfazer"); return; }
        EndPaint();
        var g = groups[groups.Count - 1]; groups.RemoveAt(groups.Count - 1);
        foreach (var s in g) s.Kill();
        Say("Último traço desfeito");
    }

    public void ClearAll()
    {
        EndPaint();
        foreach (var g in groups) foreach (var s in g) s.Kill();
        groups.Clear();
        Say("Pintura limpa");
    }

    string SavePath() { return System.IO.Path.Combine(Application.persistentDataPath, "pintura3d.json"); }

    public void Save()
    {
        var data = new SaveData();
        for (int gi = 0; gi < groups.Count; gi++)
            foreach (var s in groups[gi])
                data.strokes.Add(new SaveStroke { brush = (int)s.brush, color = s.color, radius = s.radius, hue0 = s.hue0, group = gi, pts = s.pts.ToArray() });
        try { System.IO.File.WriteAllText(SavePath(), JsonUtility.ToJson(data)); Say("Obra salva!"); }
        catch (Exception e) { Say("Não consegui salvar: " + e.Message); }
    }

    public void Load()
    {
        string p = SavePath();
        if (!System.IO.File.Exists(p)) { Say("Nenhuma obra salva ainda"); return; }
        try
        {
            var data = JsonUtility.FromJson<SaveData>(System.IO.File.ReadAllText(p));
            ClearAll();
            var map = new Dictionary<int, List<Stroke>>();
            foreach (var sd in data.strokes)
            {
                BrushType b = (BrushType)sd.brush;
                var st = new Stroke(container, b == BrushType.Neon ? matNeon : matSolid, b, sd.color, sd.radius, sd.hue0);
                foreach (var pt in sd.pts) st.AddPoint(pt);
                st.Finish();
                List<Stroke> g;
                if (!map.TryGetValue(sd.group, out g)) { g = new List<Stroke>(); map[sd.group] = g; groups.Add(g); }
                g.Add(st);
            }
            Say("Obra carregada!");
        }
        catch (Exception e) { Say("Erro ao carregar: " + e.Message); }
    }

    void Say(string m) { if (toast != null) { toast.text = m; toastT = 2.5f; } }

    // ---------- paleta flutuante ----------
    void Lbl(RectTransform c, string t, float y)
    {
        UIKit.Label(c, t, new Vector2(240, 44), new Vector2(-470, y), 26, TextAnchor.MiddleLeft, true);
    }

    void BuildPalette()
    {
        palette = GlassWindow.Create("Paleta", new Vector2(1240, 780), true);
        var c = palette.canvasRT;
        UIKit.Panel(c, "Fundo", new Vector2(1200, 740), Vector2.zero, new Color(1, 1, 1, 0.05f), 40);
        UIKit.Label(c, "Estúdio de Pintura 3D", new Vector2(600, 50), new Vector2(-290, 335), 34, TextAnchor.MiddleLeft);
        UIKit.Button(c, "Fechar", new Vector2(180, 60), new Vector2(500, 335), () => SetActive(false), 26);
        float[] xs = { -200, 60, 320 };

        Lbl(c, "Pincel", 255);
        string[] bn = { "Sólido", "Neon", "Arco-íris" };
        for (int i = 0; i < 3; i++) { int idx = i; brushBtns.Add(UIKit.Button(c, bn[i], new Vector2(240, 70), new Vector2(xs[i], 255), () => { brush = (BrushType)idx; Refresh(); }, 28)); }

        Lbl(c, "Espessura", 170);
        string[] tn = { "Fino", "Médio", "Grosso" };
        for (int i = 0; i < 3; i++) { int idx = i; thickBtns.Add(UIKit.Button(c, tn[i], new Vector2(240, 70), new Vector2(xs[i], 170), () => { radiusM = Radii[idx]; Refresh(); }, 28)); }

        Lbl(c, "Cor", 85);
        for (int i = 0; i < Palette.Length; i++)
        {
            int idx = i;
            var b = UIKit.ButtonBase(c, new Vector2(66, 66), new Vector2(-250 + i * 82, 85), () => { color = Palette[idx]; if (brush == BrushType.Rainbow) brush = BrushType.Neon; Refresh(); }, 33);
            b.fixedColor = true; b.fixedCol = Palette[i];
            swatches.Add(b);
        }

        Lbl(c, "Efeitos", 0);
        symBtn = UIKit.Button(c, "Simetria: Off", new Vector2(240, 70), new Vector2(xs[0], 0), () => { symmetry = (symmetry + 1) % 3; Refresh(); }, 24);
        partBtn = UIKit.Button(c, "Brilhos", new Vector2(240, 70), new Vector2(xs[1], 0), () => { particles = !particles; Refresh(); }, 28);
        orbitBtn = UIKit.Button(c, "Órbita auto", new Vector2(240, 70), new Vector2(xs[2], 0), () => { autoOrbit = !autoOrbit; if (autoOrbit) orbitPaused = false; Refresh(); }, 28);

        Lbl(c, "Mão esquerda", -85);
        string[] mn = { "Girar", "Mover", "Tamanho" };
        for (int i = 0; i < 3; i++) { int idx = i; manipBtns.Add(UIKit.Button(c, mn[i], new Vector2(240, 70), new Vector2(xs[i], -85), () => { manip = (ManipMode)idx; Refresh(); }, 28)); }

        UIKit.Button(c, "Desfazer", new Vector2(225, 84), new Vector2(-480, -185), () => Undo(), 26);
        UIKit.Button(c, "Limpar tudo", new Vector2(225, 84), new Vector2(-240, -185), () => ClearAll(), 26);
        pauseBtn = UIKit.Button(c, "Pausar órbita", new Vector2(225, 84), new Vector2(0, -185), () => { orbitPaused = !orbitPaused; Refresh(); }, 24);
        UIKit.Button(c, "Salvar", new Vector2(225, 84), new Vector2(240, -185), () => Save(), 26);
        UIKit.Button(c, "Carregar", new Vector2(225, 84), new Vector2(480, -185), () => Load(), 26);

        toast = UIKit.Label(c, DefaultTip, new Vector2(1120, 44), new Vector2(0, -280), 22, TextAnchor.MiddleCenter, true);
        UIKit.Label(c, "Dica: use a barrinha de baixo para mover esta paleta e os cantos para redimensionar.", new Vector2(1120, 40), new Vector2(0, -330), 20, TextAnchor.MiddleCenter, true);

        palette.RefreshItems();
        Refresh();
    }

    void Refresh()
    {
        for (int i = 0; i < brushBtns.Count; i++) brushBtns[i].selected = (int)brush == i;
        int ti = 1; for (int i = 0; i < Radii.Length; i++) if (Mathf.Approximately(Radii[i], radiusM)) ti = i;
        for (int i = 0; i < thickBtns.Count; i++) thickBtns[i].selected = i == ti;
        for (int i = 0; i < swatches.Count; i++) swatches[i].selected = brush != BrushType.Rainbow && Palette[i] == color;
        for (int i = 0; i < manipBtns.Count; i++) manipBtns[i].selected = (int)manip == i;
        symBtn.label.text = symmetry == 0 ? "Simetria: Off" : (symmetry == 1 ? "Simetria: Espelho" : "Simetria: Mandala");
        symBtn.selected = symmetry != 0;
        partBtn.selected = particles;
        orbitBtn.selected = autoOrbit;
        pauseBtn.label.text = orbitPaused ? "Retomar órbita" : "Pausar órbita";
        pauseBtn.selected = orbitPaused;
    }
}
