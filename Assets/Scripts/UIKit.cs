using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// ---------- Componentes de interface ----------

public class ThemedText : MonoBehaviour
{
    public bool sub;
    Text t;
    void Awake() { t = GetComponent<Text>(); }
    void OnEnable() { Theme.Changed += Apply; Apply(); }
    void OnDisable() { Theme.Changed -= Apply; }
    void Apply() { if (t == null) t = GetComponent<Text>(); if (t != null) t.color = sub ? Theme.Cur.subtext : Theme.Cur.text; }
}

public abstract class UIInteractable : MonoBehaviour
{
    [NonSerialized] public Rect bounds;   // retângulo em coordenadas do canvas (atualizado pela janela)
    [NonSerialized] public bool hover;
    public virtual void SetHover(bool h) { hover = h; }
    public virtual void OnPinchDown(Vector2 canvasPos) { }
    public virtual void OnDrag(Vector2 canvasPos) { }
    public virtual void OnPinchUp() { }
}

public class UIButton : UIInteractable
{
    public Image bg, glow;
    public Text label;
    public Action onClick;
    public bool selected;
    public bool fixedColor; public Color fixedCol;
    float h; // 0..1 animação do brilho

    void Update()
    {
        h = Mathf.MoveTowards(h, hover ? 1f : 0f, Time.unscaledDeltaTime * 8f);
        Color acc = Theme.Cur.accent;
        Color tile = Theme.Cur.tile;
        if (fixedColor)
        {
            if (bg != null) bg.color = fixedCol;
            if (glow != null) glow.color = selected ? new Color(1, 1, 1, 0.95f) : new Color(acc.r, acc.g, acc.b, 0.45f * h);
            return;
        }
        Color target = selected ? new Color(acc.r, acc.g, acc.b, 0.85f) : tile;
        target = Color.Lerp(target, new Color(acc.r, acc.g, acc.b, Mathf.Max(target.a, 0.55f)), h * (selected ? 0.3f : 0.6f));
        if (bg != null) bg.color = target;
        if (glow != null) glow.color = new Color(acc.r, acc.g, acc.b, 0.45f * h);
    }

    public override void OnPinchDown(Vector2 canvasPos)
    {
        if (AudioManager.I != null) AudioManager.I.Play(Sfx.Ploc);
        if (onClick != null) onClick();
    }
    public override void SetHover(bool v)
    {
        if (v && !hover && AudioManager.I != null) AudioManager.I.Play(Sfx.Tick);
        hover = v;
    }
}

public class UISlider : UIInteractable
{
    public Image track, fill, knob;
    public Text valueLabel;
    public float min, max, value;
    public Action<float> onChange;
    public string format = "0";
    public string suffix = "";
    bool drag;
    float h;

    public void SetValue(float v, bool notify)
    {
        value = Mathf.Clamp(v, min, max);
        Refresh();
        if (notify && onChange != null) onChange(value);
    }

    public void Refresh()
    {
        RectTransform rt = (RectTransform)transform;
        float w = rt.sizeDelta.x - 40f;
        float t = Mathf.InverseLerp(min, max, value);
        if (fill != null)
        {
            RectTransform f = fill.rectTransform;
            f.sizeDelta = new Vector2(Mathf.Max(6f, w * t), f.sizeDelta.y);
            f.anchoredPosition = new Vector2(-w / 2f + f.sizeDelta.x / 2f, 0);
        }
        if (knob != null) knob.rectTransform.anchoredPosition = new Vector2(-w / 2f + w * t, 0);
        if (valueLabel != null) valueLabel.text = value.ToString(format) + suffix;
    }

    void Update()
    {
        h = Mathf.MoveTowards(h, (hover || drag) ? 1f : 0f, Time.unscaledDeltaTime * 8f);
        Color acc = Theme.Cur.accent;
        if (fill != null) fill.color = acc;
        if (track != null) track.color = Theme.Cur.tile;
        if (knob != null)
        {
            knob.color = Color.Lerp(Color.white, acc, h * 0.5f);
            knob.rectTransform.localScale = Vector3.one * (1f + 0.25f * h);
        }
    }

    void SetFromCanvasX(float x)
    {
        float left = bounds.xMin + 20f, right = bounds.xMax - 20f;
        float t = Mathf.InverseLerp(left, right, x);
        SetValue(Mathf.Lerp(min, max, t), true);
    }

    public override void OnPinchDown(Vector2 p)
    {
        drag = true;
        if (AudioManager.I != null) AudioManager.I.Play(Sfx.Grab);
        SetFromCanvasX(p.x);
    }
    public override void OnDrag(Vector2 p) { SetFromCanvasX(p.x); }
    public override void OnPinchUp()
    {
        drag = false;
        if (AudioManager.I != null) AudioManager.I.Play(Sfx.Release);
    }
}

// ---------- Fábrica de elementos ----------

public static class UIKit
{
    static Sprite round, circle;
    static Font font;
    static readonly Dictionary<string, Sprite> icons = new Dictionary<string, Sprite>();

    public static Font Font
    {
        get
        {
            if (font == null)
            {
#if UNITY_2022_2_OR_NEWER
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif
                if (font == null) font = Font.CreateDynamicFontFromOSFont("Helvetica", 32);
            }
            return font;
        }
    }

    public static Sprite Round
    {
        get
        {
            if (round == null)
            {
                const int S = 64, R = 24;
                var t = NewTex(S);
                var px = new Color32[S * S];
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        float dx = Mathf.Max(Mathf.Abs(x + 0.5f - S / 2f) - (S / 2f - R), 0f);
                        float dy = Mathf.Max(Mathf.Abs(y + 0.5f - S / 2f) - (S / 2f - R), 0f);
                        float d = Mathf.Sqrt(dx * dx + dy * dy) - R;
                        px[y * S + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(0.5f - d) * 255));
                    }
                t.SetPixels32(px); t.Apply();
                round = Sprite.Create(t, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(R, R, R, R));
            }
            return round;
        }
    }

    public static Sprite Circle
    {
        get
        {
            if (circle == null)
            {
                const int S = 64;
                var t = NewTex(S);
                var px = new Color32[S * S];
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        float d = Mathf.Sqrt((x + 0.5f - S / 2f) * (x + 0.5f - S / 2f) + (y + 0.5f - S / 2f) * (y + 0.5f - S / 2f)) - S / 2f + 1f;
                        px[y * S + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(0.5f - d) * 255));
                    }
                t.SetPixels32(px); t.Apply();
                circle = Sprite.Create(t, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
            }
            return circle;
        }
    }

    static Texture2D NewTex(int s)
    {
        var t = new Texture2D(s, s, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Bilinear;
        return t;
    }

    public static RectTransform Rect(string name, Transform parent, Vector2 size, Vector2 pos)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size; rt.anchoredPosition = pos;
        return rt;
    }

    static T Curved<T>(GameObject go) where T : Graphic
    {
        var g = go.AddComponent<T>();
        g.raycastTarget = false;
        go.AddComponent<CurveEffect>();
        return g;
    }

    public static Image Panel(Transform parent, string name, Vector2 size, Vector2 pos, Color c, float radius = 24f)
    {
        var rt = Rect(name, parent, size, pos);
        var img = Curved<Image>(rt.gameObject);
        img.sprite = Round; img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = 24f / Mathf.Max(1f, radius);
        img.color = c;
        return img;
    }

    public static Image Dot(Transform parent, string name, Vector2 size, Vector2 pos, Color c)
    {
        var rt = Rect(name, parent, size, pos);
        var img = Curved<Image>(rt.gameObject);
        img.sprite = Circle; img.color = c;
        return img;
    }

    public static Text Label(Transform parent, string text, Vector2 size, Vector2 pos, int fontSize,
                             TextAnchor anchor = TextAnchor.MiddleCenter, bool sub = false)
    {
        var rt = Rect("Label", parent, size, pos);
        var t = Curved<Text>(rt.gameObject);
        t.font = Font; t.text = text; t.fontSize = fontSize; t.alignment = anchor;
        t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
        var th = rt.gameObject.AddComponent<ThemedText>(); th.sub = sub;
        return t;
    }

    public static Image Icon(Transform parent, string icon, float size, Vector2 pos, Color c)
    {
        var rt = Rect("Icon_" + icon, parent, new Vector2(size, size), pos);
        var img = Curved<Image>(rt.gameObject);
        img.sprite = IconSprite(icon); img.color = c;
        return img;
    }

    // Botão base (sem texto): brilho + fundo arredondado.
    public static UIButton ButtonBase(Transform parent, Vector2 size, Vector2 pos, Action onClick, float radius = 28f)
    {
        var rt = Rect("Button", parent, size, pos);
        var b = rt.gameObject.AddComponent<UIButton>();
        b.glow = Panel(rt, "Glow", size + new Vector2(26, 26), Vector2.zero, new Color(1, 1, 1, 0), radius + 10f);
        b.bg = Panel(rt, "Bg", size, Vector2.zero, Theme.Cur.tile, radius);
        b.onClick = onClick;
        return b;
    }

    public static UIButton Button(Transform parent, string text, Vector2 size, Vector2 pos, Action onClick, int fontSize = 28)
    {
        var b = ButtonBase(parent, size, pos, onClick, Mathf.Min(size.y * 0.5f, 40f));
        b.label = Label(b.transform, text, size - new Vector2(20, 0), Vector2.zero, fontSize);
        return b;
    }

    public static UISlider Slider(Transform parent, Vector2 size, Vector2 pos, float min, float max, float value,
                                  Action<float> onChange, string format = "0", string suffix = "")
    {
        var rt = Rect("Slider", parent, size, pos);
        var s = rt.gameObject.AddComponent<UISlider>();
        float w = size.x - 40f;
        s.track = Panel(rt, "Track", new Vector2(w, 14), Vector2.zero, Theme.Cur.tile, 7);
        s.fill = Panel(rt, "Fill", new Vector2(w, 14), Vector2.zero, Theme.Cur.accent, 7);
        s.knob = Dot(rt, "Knob", new Vector2(42, 42), Vector2.zero, Color.white);
        s.min = min; s.max = max; s.format = format; s.suffix = suffix; s.onChange = onChange;
        s.value = Mathf.Clamp(value, min, max);
        s.Refresh();
        return s;
    }

    // ---------- Ícones procedurais ----------
    static float Circ(float x, float y, float cx, float cy, float r) { return Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r; }
    static float Box(float x, float y, float cx, float cy, float hw, float hh, float rr)
    {
        float qx = Mathf.Abs(x - cx) - (hw - rr), qy = Mathf.Abs(y - cy) - (hh - rr);
        return Mathf.Sqrt(Mathf.Max(qx, 0) * Mathf.Max(qx, 0) + Mathf.Max(qy, 0) * Mathf.Max(qy, 0)) + Mathf.Min(Mathf.Max(qx, qy), 0) - rr;
    }
    static float Cap(float x, float y, float ax, float ay, float bx, float by, float r)
    {
        float pax = x - ax, pay = y - ay, bax = bx - ax, bay = by - ay;
        float h = Mathf.Clamp01((pax * bax + pay * bay) / (bax * bax + bay * bay));
        float dx = pax - bax * h, dy = pay - bay * h;
        return Mathf.Sqrt(dx * dx + dy * dy) - r;
    }

    static float IconSd(string n, float x, float y)
    {
        float d = 10f;
        switch (n)
        {
            case "grid":
                d = Mathf.Min(Mathf.Min(Box(x, y, -0.42f, 0.42f, 0.32f, 0.32f, 0.12f), Box(x, y, 0.42f, 0.42f, 0.32f, 0.32f, 0.12f)),
                              Mathf.Min(Box(x, y, -0.42f, -0.42f, 0.32f, 0.32f, 0.12f), Box(x, y, 0.42f, -0.42f, 0.32f, 0.32f, 0.12f)));
                break;
            case "camera":
                d = Box(x, y, 0, -0.08f, 0.85f, 0.5f, 0.16f);
                d = Mathf.Max(d, -Circ(x, y, 0, -0.08f, 0.32f));
                d = Mathf.Min(d, Circ(x, y, 0, -0.08f, 0.17f));
                d = Mathf.Min(d, Box(x, y, 0.38f, 0.5f, 0.26f, 0.13f, 0.06f));
                break;
            case "cabin":
                {
                    float body = Box(x, y, 0, -0.3f, 0.62f, 0.42f, 0.05f);
                    float nl = Mathf.Sqrt(0.65f * 0.65f + 0.85f * 0.85f);
                    float roof = Mathf.Max(0.1f - y, Mathf.Max(((x + 0.9f) * -0.65f + (y - 0.1f) * 0.85f) / nl, ((x - 0.9f) * 0.65f + (y - 0.1f) * 0.85f) / nl));
                    d = Mathf.Min(body, roof);
                    d = Mathf.Max(d, -Box(x, y, 0, -0.5f, 0.14f, 0.24f, 0.04f));
                }
                break;
            case "planet":
                {
                    d = Circ(x, y, 0, 0, 0.5f);
                    float c = Mathf.Cos(0.35f), s = Mathf.Sin(0.35f);
                    float rx = x * c - y * s, ry = (x * s + y * c) * 2.6f;
                    float ring = (Mathf.Abs(Mathf.Sqrt(rx * rx + ry * ry) - 0.95f)) * 0.45f - 0.05f;
                    d = Mathf.Min(d, ring);
                }
                break;
            case "music":
                d = Circ(x, y, -0.28f, -0.5f, 0.3f);
                d = Mathf.Min(d, Cap(x, y, 0.0f, -0.5f, 0.0f, 0.65f, 0.08f));
                d = Mathf.Min(d, Cap(x, y, 0.0f, 0.65f, 0.55f, 0.25f, 0.08f));
                break;
            case "hand":
                d = Box(x, y, 0.05f, -0.3f, 0.5f, 0.38f, 0.16f);
                d = Mathf.Min(d, Cap(x, y, -0.33f, -0.05f, -0.33f, 0.55f, 0.1f));
                d = Mathf.Min(d, Cap(x, y, -0.11f, -0.05f, -0.11f, 0.75f, 0.1f));
                d = Mathf.Min(d, Cap(x, y, 0.11f, -0.05f, 0.11f, 0.68f, 0.1f));
                d = Mathf.Min(d, Cap(x, y, 0.33f, -0.05f, 0.33f, 0.45f, 0.1f));
                d = Mathf.Min(d, Cap(x, y, -0.5f, -0.25f, -0.82f, 0.1f, 0.1f));
                break;
            case "sliders":
                d = Cap(x, y, -0.8f, 0.5f, 0.8f, 0.5f, 0.07f);
                d = Mathf.Min(d, Cap(x, y, -0.8f, 0f, 0.8f, 0f, 0.07f));
                d = Mathf.Min(d, Cap(x, y, -0.8f, -0.5f, 0.8f, -0.5f, 0.07f));
                d = Mathf.Min(d, Circ(x, y, -0.3f, 0.5f, 0.2f));
                d = Mathf.Min(d, Circ(x, y, 0.35f, 0f, 0.2f));
                d = Mathf.Min(d, Circ(x, y, -0.1f, -0.5f, 0.2f));
                break;
            case "brush":
                d = Cap(x, y, -0.75f, -0.75f, 0.15f, 0.15f, 0.13f);
                d = Mathf.Min(d, Cap(x, y, 0.15f, 0.15f, 0.6f, 0.6f, 0.24f));
                d = Mathf.Min(d, Circ(x, y, -0.55f, 0.6f, 0.2f));
                d = Mathf.Min(d, Circ(x, y, 0.65f, -0.55f, 0.14f));
                break;
            case "target":
                d = Mathf.Abs(Circ(x, y, 0, 0, 0.62f)) - 0.07f;
                d = Mathf.Min(d, Circ(x, y, 0, 0, 0.18f));
                d = Mathf.Min(d, Cap(x, y, 0, 0.62f, 0, 0.95f, 0.07f));
                d = Mathf.Min(d, Cap(x, y, 0, -0.62f, 0, -0.95f, 0.07f));
                d = Mathf.Min(d, Cap(x, y, 0.62f, 0, 0.95f, 0, 0.07f));
                d = Mathf.Min(d, Cap(x, y, -0.62f, 0, -0.95f, 0, 0.07f));
                break;
        }
        return d;
    }

    public static Sprite IconSprite(string name)
    {
        Sprite s;
        if (icons.TryGetValue(name, out s)) return s;
        const int S = 96;
        var t = NewTex(S);
        var px = new Color32[S * S];
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float X = (x + 0.5f) / S * 2f - 1f, Y = (y + 0.5f) / S * 2f - 1f;
                float d = IconSd(name, X, Y);
                px[y * S + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(0.5f - d * 48f) * 255));
            }
        t.SetPixels32(px); t.Apply();
        s = Sprite.Create(t, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
        icons[name] = s;
        return s;
    }
}
