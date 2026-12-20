using UnityEngine;

// Desenha SOMENTE o contorno (silhueta) da mão: monta uma silhueta "cheia" fora da vista,
// renderiza numa textura e um shader mostra só a borda brilhante por cima de tudo.
public class HandOutlineRenderer : MonoBehaviour
{
    public static HandOutlineRenderer I;

    class HandShape
    {
        public GameObject root;
        public LineRenderer[] fingers = new LineRenderer[5];
        public LineRenderer palmLoop;
        public Mesh palmMesh;
    }

    StereoRig rig; HandTracker ht;
    Camera maskCam; RenderTexture mask;
    Material flat, outlineMat;
    HandShape[] shapes = new HandShape[2];
    GameObject[] overlays = new GameObject[2];
    Transform maskRoot;
    float aspect;

    public Color color = Color.white;
    public bool rainbow;
    public float width = 0.004f;

    static readonly int[][] FingerJoints = {
        new[] { 1, 2, 3, 4 }, new[] { 5, 6, 7, 8 }, new[] { 9, 10, 11, 12 }, new[] { 13, 14, 15, 16 }, new[] { 17, 18, 19, 20 } };
    static readonly int[] PalmJoints = { 0, 1, 5, 9, 13, 17 };

    public void Init(StereoRig r, HandTracker h)
    {
        I = this; rig = r; ht = h;
        aspect = rig.eyeAspect;

        flat = new Material(Shader.Find("Hub/FlatColor"));
        outlineMat = new Material(Shader.Find("Hub/HandOutline"));

        int mh = 704, mw = Mathf.RoundToInt(mh * aspect);
        mask = new RenderTexture(mw, mh, 0, RenderTextureFormat.ARGB32);
        mask.filterMode = FilterMode.Bilinear;
        mask.Create();

        // câmera da máscara, longe de tudo (fora do alcance das câmeras dos olhos)
        var mr = new GameObject("MaskRig");
        mr.transform.position = new Vector3(0, -5000f, 0);
        maskRoot = mr.transform;
        var cgo = new GameObject("MaskCam");
        cgo.transform.SetParent(maskRoot, false);
        cgo.transform.localPosition = new Vector3(aspect * 0.5f, 0.5f, -2f);
        maskCam = cgo.AddComponent<Camera>();
        maskCam.orthographic = true; maskCam.orthographicSize = 0.5f; maskCam.aspect = aspect;
        maskCam.clearFlags = CameraClearFlags.SolidColor; maskCam.backgroundColor = Color.black;
        maskCam.targetTexture = mask; maskCam.nearClipPlane = 0.1f; maskCam.farClipPlane = 10f;
        maskCam.depth = -10;

        for (int i = 0; i < 2; i++) shapes[i] = MakeShape(i);

        outlineMat.SetTexture("_Mask", mask);
        outlineMat.SetFloat("_Aspect", aspect);
        for (int e = 0; e < 2; e++)
        {
            var cam = e == 0 ? rig.left : rig.right;
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(q.GetComponent<Collider>());
            q.name = "HandOutlineOverlay";
            q.transform.SetParent(cam.transform, false);
            q.transform.localPosition = new Vector3(0, 0, 1f);
            q.GetComponent<Renderer>().sharedMaterial = outlineMat;
            overlays[e] = q;
        }
        SetColorIndex(PlayerPrefs.GetInt("hub_handcolor", 0));
        width = PlayerPrefs.GetFloat("hub_handwidth", 0.004f);
    }

    HandShape MakeShape(int idx)
    {
        var s = new HandShape();
        s.root = new GameObject("HandShape" + idx);
        s.root.transform.SetParent(maskRoot, false);
        for (int f = 0; f < 5; f++) s.fingers[f] = MakeLine(s.root.transform, "Finger" + f, false);
        s.palmLoop = MakeLine(s.root.transform, "PalmLoop", true);
        var pm = new GameObject("Palm");
        pm.transform.SetParent(s.root.transform, false);
        var mf = pm.AddComponent<MeshFilter>();
        var mrr = pm.AddComponent<MeshRenderer>();
        mrr.sharedMaterial = flat;
        s.palmMesh = new Mesh();
        mf.sharedMesh = s.palmMesh;
        s.root.SetActive(false);
        return s;
    }

    LineRenderer MakeLine(Transform parent, string n, bool loop)
    {
        var go = new GameObject(n);
        go.transform.SetParent(parent, false);
        var lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.sharedMaterial = flat;
        lr.numCapVertices = 8; lr.numCornerVertices = 6;
        lr.alignment = LineAlignment.View;
        lr.loop = loop;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;
        return lr;
    }

    public void SetColorIndex(int i)
    {
        PlayerPrefs.SetInt("hub_handcolor", i);
        rainbow = false;
        switch (i)
        {
            case 0: color = Color.white; break;
            case 1: color = new Color(0.25f, 0.6f, 1f, 1f); break;
            case 2: color = new Color(0.02f, 0.02f, 0.03f, 1f); break;
            default: rainbow = true; color = Color.white; break;
        }
        outlineMat.SetColor("_Color", color);
        outlineMat.SetFloat("_Rainbow", rainbow ? 1f : 0f);
    }

    public void SetWidth(float w) { width = w; PlayerPrefs.SetFloat("hub_handwidth", w); }

    Vector3 M(Vector2 uv) { return maskRoot.position + new Vector3(uv.x * aspect, uv.y, 0f); }

    void LateUpdate()
    {
        outlineMat.SetFloat("_Width", width);
        for (int i = 0; i < 2; i++)
        {
            var h = ht.hands[i]; var s = shapes[i];
            if (!h.present) { if (s.root.activeSelf) s.root.SetActive(false); continue; }
            if (!s.root.activeSelf) s.root.SetActive(true);

            float w = h.size;
            for (int f = 0; f < 5; f++)
            {
                var lr = s.fingers[f]; var ids = FingerJoints[f];
                lr.positionCount = ids.Length;
                for (int k = 0; k < ids.Length; k++) lr.SetPosition(k, M(h.j[ids[k]]));
                lr.startWidth = w * 0.22f; lr.endWidth = w * 0.17f;
            }
            s.palmLoop.positionCount = PalmJoints.Length;
            for (int k = 0; k < PalmJoints.Length; k++) s.palmLoop.SetPosition(k, M(h.j[PalmJoints[k]]));
            s.palmLoop.startWidth = s.palmLoop.endWidth = w * 0.30f;

            // preenchimento da palma (leque de triângulos a partir do centro)
            var verts = new Vector3[PalmJoints.Length + 1];
            Vector3 c = Vector3.zero;
            for (int k = 0; k < PalmJoints.Length; k++) { verts[k] = M(h.j[PalmJoints[k]]); c += verts[k]; }
            verts[PalmJoints.Length] = c / PalmJoints.Length;
            var tris = new int[PalmJoints.Length * 3];
            for (int k = 0; k < PalmJoints.Length; k++)
            {
                tris[k * 3] = PalmJoints.Length;
                tris[k * 3 + 1] = k;
                tris[k * 3 + 2] = (k + 1) % PalmJoints.Length;
            }
            s.palmMesh.Clear();
            s.palmMesh.vertices = verts;
            s.palmMesh.triangles = tris;
            s.palmMesh.RecalculateBounds();
        }

        // overlays acompanham o campo de visão
        float hgt = 2f * Mathf.Tan(rig.fov * 0.5f * Mathf.Deg2Rad);
        foreach (var o in overlays) o.transform.localScale = new Vector3(hgt * rig.eyeAspect, hgt, 1f);
    }
}
