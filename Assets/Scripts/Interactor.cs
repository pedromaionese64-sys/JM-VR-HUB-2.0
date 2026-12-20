using System.Collections.Generic;
using UnityEngine;

// Transforma a pinça das mãos em "cliques": botões, sliders, mover/redimensionar janelas e tocar objetos.
public class Interactor : MonoBehaviour
{
    public static Interactor I;
    enum Mode { None, Move, Resize, UI, Scene }

    class P
    {
        public Transform cursor; public Material cursorMat;
        public Mode mode;
        public GlassWindow win; public UIInteractable ui; public Touchable touch;
        public UIInteractable hoverUI; public Touchable hoverTouch; public GlassWindow hoverWin;
        public float dist, startScale, startRad; public Vector3 offset;
    }

    struct Hit
    {
        public bool valid; public HitTag tag; public Touchable touch; public Vector3 point; public float distance; public Vector2 uv;
    }

    StereoRig rig; HandTracker ht;
    P[] ps = { new P(), new P() };
    static Texture2D dotTex;
    public Color cursorColor = Color.white;
    public bool[] overHit = new bool[2];   // mão está sobre botão/barra/alça (a pintura espera)
    public bool HandBusy(int i) { return ps[i].mode != Mode.None; }

    public void Init(StereoRig r, HandTracker h)
    {
        I = this; rig = r; ht = h;
        if (dotTex == null)
        {
            dotTex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            var px = new Color32[64 * 64];
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - 32f) * (x + 0.5f - 32f) + (y + 0.5f - 32f) * (y + 0.5f - 32f));
                    float a = Mathf.Max(Mathf.Clamp01(0.5f - (d - 14f)), Mathf.Clamp01(1.5f - Mathf.Abs(d - 25f)) * 0.9f);
                    px[y * 64 + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255));
                }
            dotTex.SetPixels32(px); dotTex.Apply(); dotTex.wrapMode = TextureWrapMode.Clamp;
        }
        foreach (var p in ps)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(q.GetComponent<Collider>());
            q.name = "Cursor";
            p.cursorMat = new Material(Shader.Find("Hub/UnlitTex"));
            p.cursorMat.mainTexture = dotTex; p.cursorMat.SetFloat("_ZTest", 8); p.cursorMat.renderQueue = 3500;
            q.GetComponent<Renderer>().sharedMaterial = p.cursorMat;
            p.cursor = q.transform; q.SetActive(false);
        }
    }

    Hit Pick(Ray ray)
    {
        var hits = Physics.RaycastAll(ray, 60f, ~0, QueryTriggerInteraction.Collide);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        Hit res = new Hit();
        foreach (var h in hits)
        {
            var tag = h.collider.GetComponent<HitTag>();
            if (tag != null)
            {
                res.valid = true; res.tag = tag; res.point = h.point; res.distance = h.distance; res.uv = h.textureCoord;
                return res;
            }
        }
        if (PaintStudio.I != null && PaintStudio.I.Active) return res;   // no estúdio, objetos do cenário não roubam a pinça
        foreach (var h in hits)
        {
            var t = h.collider.GetComponentInParent<Touchable>();
            if (t != null) { res.valid = true; res.touch = t; res.point = h.point; res.distance = h.distance; return res; }
        }
        return res;
    }

    void Update()
    {
        for (int i = 0; i < 2; i++)
        {
            var hand = ht.hands[i]; var p = ps[i];
            if (!hand.present)
            {
                Release(p); ClearHover(p); p.cursor.gameObject.SetActive(false); overHit[i] = false;
                continue;
            }
            Ray ray = rig.EyeRay(hand.pointer);

            if (p.mode == Mode.None)
            {
                if (PaintStudio.I != null && PaintStudio.I.Busy(i)) { ClearHover(p); p.cursor.gameObject.SetActive(false); overHit[i] = false; continue; }
                Hit hit = Pick(ray);
                UpdateHover(p, hit);
                overHit[i] = hit.valid && (hit.tag == null || hit.tag.kind != HitKind.Body || p.hoverUI != null);
                ShowCursor(p, hit.valid, hit.point, hand.pinching);
                if (hand.pinchDown && hit.valid) Begin(p, hit, ray);
            }
            else
            {
                Continue(p, ray, hand);
                if (hand.pinchUp || !hand.pinching) Release(p);
            }
        }
    }

    void ShowCursor(P p, bool show, Vector3 pos, bool pinching)
    {
        p.cursor.gameObject.SetActive(show);
        if (!show) return;
        p.cursor.position = pos;
        p.cursor.rotation = rig.head.rotation;
        float s = pinching ? 0.022f : 0.032f;
        p.cursor.localScale = Vector3.one * s * Mathf.Max(1f, Vector3.Distance(pos, rig.head.position) / 1.2f);
        Color c = Theme.Cur.accent; c.a = 1f;
        p.cursorMat.color = pinching ? Color.white : c;
    }

    void UpdateHover(P p, Hit hit)
    {
        UIInteractable ui = null; Touchable touch = null; GlassWindow win = null;
        if (hit.valid)
        {
            if (hit.tag != null)
            {
                win = hit.tag.win;
                if (hit.tag.kind == HitKind.Body) ui = win.HitTestUI(win.UVToCanvas(hit.uv));
            }
            else touch = hit.touch;
        }
        if (p.hoverUI != ui) { if (p.hoverUI != null) p.hoverUI.SetHover(false); if (ui != null) ui.SetHover(true); p.hoverUI = ui; }
        if (p.hoverTouch != touch) { if (p.hoverTouch != null) p.hoverTouch.SetHover(false); if (touch != null) touch.SetHover(true); p.hoverTouch = touch; }
        if (win != null) win.hoverNow = true;
        p.hoverWin = win;
    }

    void ClearHover(P p)
    {
        if (p.hoverUI != null) { p.hoverUI.SetHover(false); p.hoverUI = null; }
        if (p.hoverTouch != null) { p.hoverTouch.SetHover(false); p.hoverTouch = null; }
        p.hoverWin = null;
    }

    void Begin(P p, Hit hit, Ray ray)
    {
        if (hit.tag != null)
        {
            var w = hit.tag.win;
            switch (hit.tag.kind)
            {
                case HitKind.Body:
                    var ui = w.HitTestUI(w.UVToCanvas(hit.uv));
                    if (ui != null) { p.mode = Mode.UI; p.ui = ui; p.win = w; ui.OnPinchDown(w.UVToCanvas(hit.uv)); }
                    break;
                case HitKind.Bar:
                    p.mode = Mode.Move; p.win = w; w.dragging = true;
                    p.dist = hit.distance; p.offset = w.transform.position - hit.point;
                    AudioManager.I.Play(Sfx.Grab);
                    break;
                case HitKind.Corner:
                    p.mode = Mode.Resize; p.win = w; w.dragging = true;
                    var plane = new Plane(-w.transform.forward, w.transform.position);
                    float e; plane.Raycast(ray, out e);
                    p.startRad = Mathf.Max(0.05f, (ray.GetPoint(e) - w.transform.position).magnitude);
                    p.startScale = w.transform.localScale.x;
                    AudioManager.I.Play(Sfx.Grab);
                    break;
            }
        }
        else if (hit.touch != null)
        {
            p.mode = Mode.Scene; p.touch = hit.touch;
            hit.touch.OnPinchDown(hit.point, ray.direction);
            AudioManager.I.Play(Sfx.Plic);
        }
    }

    void Continue(P p, Ray ray, Hand hand)
    {
        switch (p.mode)
        {
            case Mode.Move:
                {
                    Vector3 target = ray.origin + ray.direction * p.dist + p.offset;
                    var t = p.win.transform;
                    t.position = Vector3.Lerp(t.position, target, 1f - Mathf.Exp(-22f * Time.deltaTime));
                    Vector3 look = t.position - rig.head.position;
                    if (look.sqrMagnitude > 0.01f)
                        t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(look, Vector3.up), 1f - Mathf.Exp(-8f * Time.deltaTime));
                    ShowCursor(p, true, ray.origin + ray.direction * p.dist, true);
                }
                break;
            case Mode.Resize:
                {
                    var w = p.win;
                    var plane = new Plane(-w.transform.forward, w.transform.position);
                    float e;
                    if (plane.Raycast(ray, out e))
                    {
                        float rad = (ray.GetPoint(e) - w.transform.position).magnitude;
                        float s = Mathf.Clamp(p.startScale * rad / p.startRad, 0.4f, 2.6f);
                        w.transform.localScale = Vector3.Lerp(w.transform.localScale, Vector3.one * s, 1f - Mathf.Exp(-20f * Time.deltaTime));
                        ShowCursor(p, true, ray.GetPoint(e), true);
                    }
                }
                break;
            case Mode.UI:
                {
                    RaycastHit h;
                    if (p.ui is UISlider && p.win.body.Raycast(ray, out h, 60f))
                    {
                        p.ui.OnDrag(p.win.UVToCanvas(h.textureCoord));
                        ShowCursor(p, true, h.point, true);
                    }
                }
                break;
        }
    }

    void Release(P p)
    {
        if (p.mode == Mode.None) return;
        if (p.mode == Mode.UI && p.ui != null) p.ui.OnPinchUp();
        if ((p.mode == Mode.Move || p.mode == Mode.Resize) && p.win != null) { p.win.dragging = false; AudioManager.I.Play(Sfx.Release); }
        p.mode = Mode.None; p.win = null; p.ui = null; p.touch = null;
    }
}
