using System.Collections;
using UnityEngine;

// Câmera traseira do iPhone -> imagem "oriented" (em pé) usada no passthrough e na detecção de mãos.
public class PassthroughCamera : MonoBehaviour
{
    public static PassthroughCamera I;
    public RenderTexture oriented;
    public bool HasFrame;
    public bool Enabled = true;

    // Calibração manual (menu Ajustes): soma à rotação automática
    public int extraRotation = 0;
    public bool mirrorX, mirrorY;

    WebCamTexture cam;
    Material orientMat, passMat;
    GameObject[] quads = new GameObject[2];
    StereoRig rig;
    Vector2 scale = Vector2.one, offset = Vector2.zero;
    float camAspect = 16f / 9f;
    const float QuadDist = 60f;

    public void Init(StereoRig r)
    {
        I = this; rig = r;
        extraRotation = PlayerPrefs.GetInt("hub_cam_rot", 0);
        mirrorX = PlayerPrefs.GetInt("hub_cam_mx", 0) == 1;
        mirrorY = PlayerPrefs.GetInt("hub_cam_my", 0) == 1;
        orientMat = new Material(Shader.Find("Hub/CamOrient"));
        passMat = new Material(Shader.Find("Hub/UnlitTex"));
        passMat.SetFloat("_ZTest", 8);           // sempre
        passMat.renderQueue = 1000;              // desenha primeiro (fundo)

        quads[0] = MakeQuad(r.left);
        quads[1] = MakeQuad(r.right);
        MakeRT(1280, 720);
        StartCoroutine(Run());
    }

    GameObject MakeQuad(Camera c)
    {
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(q.GetComponent<Collider>());
        q.name = "PassthroughQuad";
        q.transform.SetParent(c.transform, false);
        q.transform.localPosition = new Vector3(0, 0, QuadDist);
        q.GetComponent<Renderer>().sharedMaterial = passMat;
        return q;
    }

    void MakeRT(int w, int h)
    {
        if (oriented != null && oriented.width == w && oriented.height == h) return;
        if (oriented != null) oriented.Release();
        oriented = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32);
        oriented.Create();
        camAspect = w / (float)h;
        passMat.mainTexture = oriented;
        ClearRT();
    }

    void ClearRT()
    {
        var prev = RenderTexture.active;
        RenderTexture.active = oriented;
        GL.Clear(true, true, new Color(0.12f, 0.14f, 0.18f, 1f));
        RenderTexture.active = prev;
    }

    IEnumerator Run()
    {
        yield return Application.RequestUserAuthorization(UserAuthorization.WebCam);
        string dev = null;
        foreach (var d in WebCamTexture.devices) if (!d.isFrontFacing) { dev = d.name; break; }
        if (dev == null && WebCamTexture.devices.Length > 0) dev = WebCamTexture.devices[0].name;
        if (dev == null) { HasFrame = true; yield break; } // sem câmera (ex.: PC sem webcam): fundo cinza

        cam = new WebCamTexture(dev, 1280, 720, 30);
        cam.Play();
        while (cam.width < 100) yield return null;
        HasFrame = true;
    }

    void Update()
    {
        // Ajusta tamanho dos quadros para preencher o campo de visão de cada olho
        float h = 2f * Mathf.Tan(rig.fov * 0.5f * Mathf.Deg2Rad) * QuadDist;
        float w = h * rig.eyeAspect;
        foreach (var q in quads) { q.transform.localScale = new Vector3(w, h, 1); q.SetActive(Enabled); }

        if (cam == null || !cam.isPlaying || cam.width < 100) return;
        if (!cam.didUpdateThisFrame) return;

        int rot = ((cam.videoRotationAngle + extraRotation) % 360 + 360) % 360;
        bool swap = (rot % 180) != 0;
        int rw = swap ? cam.height : cam.width, rh = swap ? cam.width : cam.height;
        MakeRT(rw, rh);

        orientMat.SetFloat("_Rot", rot);
        orientMat.SetFloat("_MirrorX", mirrorX ? 1 : 0);
        orientMat.SetFloat("_MirrorY", (cam.videoVerticallyMirrored ^ mirrorY) ? 1 : 0);
        Graphics.Blit(cam, oriented, orientMat);

        // recorte "cover": preenche o olho sem esticar a imagem
        float ea = rig.eyeAspect;
        if (ea < camAspect) { scale = new Vector2(ea / camAspect, 1f); }
        else { scale = new Vector2(1f, camAspect / ea); }
        offset = (Vector2.one - scale) * 0.5f;
        passMat.mainTextureScale = scale;
        passMat.mainTextureOffset = offset;
    }

    // Converte coordenada da imagem (0..1) para coordenada da vista de um olho (0..1)
    public Vector2 ImageToEye(Vector2 img)
    {
        return new Vector2((img.x - offset.x) / scale.x, (img.y - offset.y) / scale.y);
    }

    public void SaveCalibration()
    {
        PlayerPrefs.SetInt("hub_cam_rot", extraRotation);
        PlayerPrefs.SetInt("hub_cam_mx", mirrorX ? 1 : 0);
        PlayerPrefs.SetInt("hub_cam_my", mirrorY ? 1 : 0);
    }
}
