using UnityEngine;

// Cabeça virtual (giroscópio) + duas câmeras lado a lado (olho esquerdo/direito).
[DefaultExecutionOrder(-200)]
public class StereoRig : MonoBehaviour
{
    public static StereoRig I;
    public Transform head;
    public Camera left, right;
    public float ipd = 0.063f;
    public float fov = 75f;
    public float eyeAspect = 1.09f;

    Quaternion yawOffset = Quaternion.identity;
    Quaternion rawRot = Quaternion.identity;
    float edYaw, edPitch;

    public void Build()
    {
        I = this;
        transform.position = new Vector3(0, 1.4f, 0);
        head = new GameObject("Head").transform;
        head.SetParent(transform, false);
        head.gameObject.AddComponent<AudioListener>();
        left = MakeEye("OlhoEsquerdo", new Rect(0f, 0f, 0.5f, 1f));
        right = MakeEye("OlhoDireito", new Rect(0.5f, 0f, 0.5f, 1f));

        ipd = PlayerPrefs.GetFloat("hub_ipd", 0.063f);
        fov = PlayerPrefs.GetFloat("hub_fov", 75f);

        Input.gyro.enabled = true;
        Input.compensateSensors = true;
        ApplyEyes();
    }

    Camera MakeEye(string n, Rect r)
    {
        var go = new GameObject(n);
        go.transform.SetParent(head, false);
        var c = go.AddComponent<Camera>();
        c.rect = r;
        c.nearClipPlane = 0.05f; c.farClipPlane = 500f;
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = Color.black;
        c.allowHDR = false;
        c.depth = 0;
        return c;
    }

    public void ApplyEyes()
    {
        eyeAspect = (Screen.width * 0.5f) / Mathf.Max(1, Screen.height);
        foreach (var c in new[] { left, right })
        {
            c.fieldOfView = fov;
            c.aspect = eyeAspect;
        }
        left.transform.localPosition = new Vector3(-ipd * 0.5f, 0, 0);
        right.transform.localPosition = new Vector3(ipd * 0.5f, 0, 0);
    }

    public void SetIpd(float meters) { ipd = meters; PlayerPrefs.SetFloat("hub_ipd", ipd); ApplyEyes(); }
    public void SetFov(float deg) { fov = deg; PlayerPrefs.SetFloat("hub_fov", fov); ApplyEyes(); }
    public void SetBackground(Color c) { left.backgroundColor = c; right.backgroundColor = c; }

    float lastW;
    void Update()
    {
        if (!Mathf.Approximately(lastW, Screen.width)) { lastW = Screen.width; ApplyEyes(); }

#if UNITY_EDITOR
        if (Input.GetMouseButton(1))
        {
            edYaw += Input.GetAxis("Mouse X") * 3f;
            edPitch = Mathf.Clamp(edPitch - Input.GetAxis("Mouse Y") * 3f, -80f, 80f);
        }
        rawRot = Quaternion.Euler(edPitch, edYaw, 0);
#else
        Quaternion a = Input.gyro.attitude;
        Quaternion dev = Quaternion.Euler(90f, 0f, 0f) * new Quaternion(a.x, a.y, -a.z, -a.w);
        float roll = Screen.orientation == ScreenOrientation.LandscapeRight ? 90f : -90f;
        rawRot = dev * Quaternion.Euler(0f, 0f, roll);
#endif
        head.localRotation = yawOffset * rawRot;
    }

    // Define a direção "para frente" como a que você está olhando agora.
    public void Recenter()
    {
        float yaw = rawRot.eulerAngles.y;
        yawOffset = Quaternion.Euler(0, -yaw, 0);
    }

    // Raio que sai da cabeça passando pelo ponto (u,v) da vista de um olho (0..1).
    public Ray EyeRay(Vector2 uv)
    {
        float tv = Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
        float th = tv * eyeAspect;
        Vector3 dir = new Vector3((uv.x - 0.5f) * 2f * th, (uv.y - 0.5f) * 2f * tv, 1f).normalized;
        return new Ray(head.position, head.TransformDirection(dir));
    }
}
