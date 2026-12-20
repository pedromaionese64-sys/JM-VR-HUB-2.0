using System.Collections.Generic;
using UnityEngine;

public enum Scenario { Passthrough = 0, Cabin = 1, Space = 2 }

// ---------- Utilitários de texturas procedurais ----------
public static class Proc
{
    static Texture2D Make(int w, int h, System.Func<float, float, Color> f, bool repeat = false)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, true);
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = f(x / (float)w, y / (float)h);
        t.SetPixels32(px); t.Apply();
        t.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        t.filterMode = FilterMode.Bilinear;
        return t;
    }
    static float N(float x, float y, float s, float o = 0f) { return Mathf.PerlinNoise(x * s + o, y * s + o); }

    public static Texture2D Wood(Color a, Color b)
    {
        return Make(256, 256, (u, v) =>
        {
            float plank = Mathf.Floor(v * 6f);
            float off = Mathf.Sin(plank * 12.9898f) * 43.5f; off -= Mathf.Floor(off);
            float grain = Mathf.Sin((u * 3f + N(u, v, 6f, plank * 3f) * 2.2f + off) * 18f) * 0.5f + 0.5f;
            float t = grain * 0.6f + N(u * 2f, v * 14f, 4f, plank) * 0.4f;
            Color c = Color.Lerp(a, b, t);
            float seam = Mathf.Abs(Mathf.Repeat(v * 6f, 1f) - 0.5f) * 2f;
            if (seam > 0.965f) c *= 0.45f;
            return c;
        }, true);
    }

    public static Texture2D Stone()
    {
        return Make(256, 256, (u, v) =>
        {
            float row = Mathf.Floor(v * 6f);
            float cu = u * 4f + (row % 2 == 0 ? 0f : 0.5f);
            float fu = Mathf.Repeat(cu, 1f), fv = Mathf.Repeat(v * 6f, 1f);
            float g = 0.42f + N(u, v, 14f) * 0.25f + N(u, v, 40f) * 0.08f;
            float edge = Mathf.Min(Mathf.Min(fu, 1f - fu) * 1.0f, Mathf.Min(fv, 1f - fv) * 1.5f);
            if (edge < 0.05f) g *= 0.45f;
            return new Color(g, g * 0.97f, g * 0.93f, 1f);
        }, true);
    }

    public static Texture2D Soft()
    {
        return Make(64, 64, (u, v) =>
        {
            float d = Mathf.Sqrt((u - 0.5f) * (u - 0.5f) + (v - 0.5f) * (v - 0.5f)) * 2f;
            float a = Mathf.Clamp01(1f - d); a *= a;
            return new Color(1, 1, 1, a);
        });
    }

    public static Texture2D Planet(int kind, Color c1, Color c2)
    {
        return Make(512, 256, (u, v) =>
        {
            float n;
            if (kind == 0) // gasoso: faixas
            {
                n = Mathf.Sin(v * 40f + N(u, v, 5f) * 5f) * 0.5f + 0.5f;
                n = n * 0.7f + N(u, v, 12f) * 0.3f;
                return Color.Lerp(c1, c2, n);
            }
            if (kind == 1) // terra: oceano/continentes
            {
                n = N(u, v, 5f, 3f) * 0.65f + N(u, v, 14f, 9f) * 0.35f;
                if (n < 0.5f) return Color.Lerp(new Color(0.03f, 0.12f, 0.35f), new Color(0.06f, 0.3f, 0.6f), n * 2f);
                float cloud = N(u, v, 9f, 20f);
                Color land = Color.Lerp(new Color(0.15f, 0.42f, 0.15f), new Color(0.55f, 0.5f, 0.3f), (n - 0.5f) * 3f);
                return Color.Lerp(land, Color.white, Mathf.Clamp01((cloud - 0.6f) * 2.5f) * 0.7f);
            }
            n = N(u, v, 10f, 4f) * 0.6f + N(u, v, 30f, 1f) * 0.4f; // rochoso
            return Color.Lerp(c1, c2, n);
        }, true);
    }

    public static Texture2D RingTex()
    {
        return Make(256, 256, (u, v) =>
        {
            float d = Mathf.Sqrt((u - 0.5f) * (u - 0.5f) + (v - 0.5f) * (v - 0.5f)) * 2f;
            float a = (d > 0.55f && d < 0.98f) ? 1f : 0f;
            float band = Mathf.Sin(d * 90f) * 0.5f + 0.5f;
            a *= 0.35f + band * 0.5f;
            a *= Mathf.Clamp01((d - 0.55f) * 20f) * Mathf.Clamp01((0.98f - d) * 20f);
            return new Color(0.85f, 0.75f, 0.6f, a);
        });
    }

    public static Texture2D Mountains()
    {
        return Make(1024, 512, (u, v) =>
        {
            // céu do entardecer
            Color sky = Color.Lerp(new Color(0.95f, 0.55f, 0.35f), new Color(0.08f, 0.1f, 0.3f), Mathf.Clamp01((v - 0.35f) * 1.8f));
            float star = Mathf.PerlinNoise(u * 300f, v * 300f);
            if (v > 0.6f && star > 0.9f) sky += Color.white * (star - 0.9f) * 6f * (v - 0.6f);
            Color c = sky;
            float r1 = 0.42f + N(u, 0f, 5f, 1f) * 0.22f;  // montanhas distantes
            float r2 = 0.30f + N(u, 0f, 7f, 7f) * 0.20f;
            float r3 = 0.16f + N(u, 0f, 9f, 3f) * 0.12f;
            if (v < r1) c = Color.Lerp(new Color(0.32f, 0.34f, 0.5f), sky, 0.25f);
            if (v < r2) c = new Color(0.17f, 0.2f, 0.32f);
            if (v < r3) c = new Color(0.05f, 0.09f, 0.1f);
            // topo nevado
            if (v < r1 && v > r1 - 0.025f) c = Color.Lerp(c, new Color(1f, 0.9f, 0.85f), 0.8f);
            // pinheiros
            float tx = Mathf.Repeat(u * 70f, 1f);
            float treeH = r3 + 0.05f * Mathf.PerlinNoise(Mathf.Floor(u * 70f), 3f) + 0.04f;
            float tri = (1f - Mathf.Abs(tx - 0.5f) * 2f) * 0.06f;
            if (v < r3 + tri + 0.01f && v > r3 - 0.02f && v < treeH) c = new Color(0.03f, 0.07f, 0.06f);
            return c;
        });
    }
}

// ---------- Componentes de cena ----------
public class Spin : MonoBehaviour
{
    public Vector3 axis = Vector3.up; public float speed = 10f; public float boost;
    void Update()
    {
        transform.Rotate(axis, (speed + boost) * Time.deltaTime, Space.Self);
        boost = Mathf.MoveTowards(boost, 0f, Time.deltaTime * 40f);
    }
}

public class Orbit : MonoBehaviour
{
    public Vector3 center; public float radius = 14f, speed = 6f, angle, height = 2f;
    void Update()
    {
        angle += speed * Time.deltaTime;
        float a = angle * Mathf.Deg2Rad;
        transform.position = center + new Vector3(Mathf.Cos(a) * radius, height, Mathf.Sin(a) * radius);
    }
}

public class Flicker : MonoBehaviour
{
    public Light l; public float baseIntensity = 1.4f; public float boost; float seed;
    void Start() { seed = Random.value * 100f; }
    void Update()
    {
        boost = Mathf.MoveTowards(boost, 0f, Time.deltaTime * 1.2f);
        l.intensity = baseIntensity * (0.85f + 0.3f * Mathf.PerlinNoise(Time.time * 7f, seed)) + boost;
    }
}

public class FireTouch : Touchable
{
    public ParticleSystem fire; public Flicker flick;
    public override void OnPinchDown(Vector3 p, Vector3 d)
    {
        fire.Emit(60); flick.boost = 2.5f;
        var em = fire.emission; // fogo mais forte por alguns segundos
        StopAllCoroutines(); StartCoroutine(Stoke(em));
    }
    System.Collections.IEnumerator Stoke(ParticleSystem.EmissionModule em)
    {
        em.rateOverTime = 70f; yield return new WaitForSeconds(2.5f); em.rateOverTime = 28f;
    }
}

public class LampTouch : Touchable
{
    public Light l; public Renderer shade; bool on = true;
    public override void OnPinchDown(Vector3 p, Vector3 d)
    {
        on = !on; l.enabled = on;
        shade.material.SetColor("_Emission", on ? new Color(1f, 0.75f, 0.4f) : Color.black);
    }
}

public class PushBody : Touchable
{
    public Rigidbody rb; Vector3 start;
    protected override void Awake() { base.Awake(); start = transform.position; }
    public override void OnPinchDown(Vector3 p, Vector3 d) { rb.AddForceAtPosition(d.normalized * 2.2f + Vector3.up * 0.6f, p, ForceMode.Impulse); }
    protected override void Update()
    {
        base.Update();
        if (transform.position.y < -2f) { rb.linearVelocity = Vector3.zero; transform.position = start; }
    }
}

public class PlanetTouch : Touchable
{
    public Spin spin; float pulse;
    public override void OnPinchDown(Vector3 p, Vector3 d) { spin.boost = 220f; pulse = 1f; }
    Vector3 baseScale; bool init;
    protected override void Update()
    {
        base.Update();
        if (!init) { baseScale = transform.localScale; init = true; }
        pulse = Mathf.MoveTowards(pulse, 0f, Time.deltaTime * 1.5f);
        transform.localScale = baseScale * (1f + 0.06f * Mathf.Sin(pulse * Mathf.PI));
    }
}

public class OrbTouch : Touchable
{
    Vector3 home; Vector3 vel; float respawn; Renderer r; float t0;
    protected override void Awake() { base.Awake(); home = transform.position; t0 = Random.value * 10f; r = GetComponent<Renderer>(); }
    public override void OnPinchDown(Vector3 p, Vector3 d) { if (respawn <= 0f) { vel = d.normalized * 5f; respawn = 3f; } }
    protected override void Update()
    {
        base.Update();
        if (respawn > 0f)
        {
            respawn -= Time.deltaTime;
            transform.position += vel * Time.deltaTime; vel *= 0.98f;
            float s = respawn > 1.5f ? Mathf.Clamp01((respawn - 1.5f) / 1.5f) : 0f;
            if (respawn <= 1.5f) { transform.position = home; s = Mathf.Clamp01(1f - respawn / 1.5f); }
            transform.localScale = Vector3.one * 0.14f * Mathf.Max(0.05f, s);
        }
        else
        {
            transform.localScale = Vector3.one * 0.14f;
            transform.position = home + Vector3.up * Mathf.Sin(Time.time * 1.3f + t0) * 0.06f;
        }
    }
}

// ---------- Gerenciador ----------
public class ScenarioManager : MonoBehaviour
{
    public static ScenarioManager I;
    public Scenario Current = Scenario.Passthrough;
    StereoRig rig; PassthroughCamera pass;
    GameObject cabin, space; Light sun;
    Texture2D soft;

    public void Init(StereoRig r, PassthroughCamera p)
    {
        I = this; rig = r; pass = p;
        soft = Proc.Soft();
        var sunGo = new GameObject("Sol");
        sun = sunGo.AddComponent<Light>(); sun.type = LightType.Directional; sun.enabled = false;
        Set((Scenario)PlayerPrefs.GetInt("hub_scenario", 0), false);
    }

    public void Set(Scenario s, bool sound = true)
    {
        Current = s;
        PlayerPrefs.SetInt("hub_scenario", (int)s);
        if (sound && AudioManager.I != null) AudioManager.I.Play(Sfx.Tab);

        if (cabin != null) cabin.SetActive(s == Scenario.Cabin);
        if (space != null) space.SetActive(s == Scenario.Space);
        if (s == Scenario.Cabin && cabin == null) cabin = BuildCabin();
        if (s == Scenario.Space && space == null) space = BuildSpace();

        pass.Enabled = s == Scenario.Passthrough;
        sun.enabled = s == Scenario.Space;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        switch (s)
        {
            case Scenario.Passthrough: RenderSettings.ambientLight = new Color(0.4f, 0.4f, 0.4f); rig.SetBackground(Color.black); break;
            case Scenario.Cabin: RenderSettings.ambientLight = new Color(0.22f, 0.17f, 0.14f); rig.SetBackground(new Color(0.05f, 0.04f, 0.04f)); break;
            case Scenario.Space: RenderSettings.ambientLight = new Color(0.05f, 0.07f, 0.13f); rig.SetBackground(Color.black); break;
        }
    }

    // ---------- helpers ----------
    Material Mat(Texture tex, Color c, Color emi = default(Color), Vector2? tiling = null)
    {
        var m = new Material(Shader.Find("Hub/SimpleLit"));
        if (tex != null) { m.mainTexture = tex; if (tiling.HasValue) m.mainTextureScale = tiling.Value; }
        m.SetColor("_Color", c); m.SetColor("_Emission", emi);
        return m;
    }

    GameObject Prim(PrimitiveType t, Transform parent, string n, Vector3 pos, Vector3 scale, Material m, bool collider = false)
    {
        var g = GameObject.CreatePrimitive(t);
        g.name = n; g.transform.SetParent(parent, false);
        g.transform.localPosition = pos; g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = m;
        if (!collider) Destroy(g.GetComponent<Collider>());
        return g;
    }

    ParticleSystem MakeParticles(Transform parent, string n, Vector3 pos, Color col, float size, float life, float rate, float speed, Vector3 shapeScale)
    {
        var go = new GameObject(n); go.transform.SetParent(parent, false); go.transform.localPosition = pos;
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main; main.startLifetime = life; main.startSpeed = speed; main.startSize = size;
        main.startColor = col; main.loop = true; main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 400;
        var em = ps.emission; em.rateOverTime = rate;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = shapeScale;
        var rend = go.GetComponent<ParticleSystemRenderer>();
        var mat = new Material(Shader.Find("Hub/ParticleAdd")); mat.mainTexture = soft;
        rend.sharedMaterial = mat;
        return ps;
    }

    // ---------- CABANA ----------
    GameObject BuildCabin()
    {
        var root = new GameObject("Cenario_Cabana");
        var wood = Mat(Proc.Wood(new Color(0.42f, 0.26f, 0.13f), new Color(0.65f, 0.43f, 0.22f)), Color.white, default(Color), new Vector2(3, 3));
        var darkWood = Mat(Proc.Wood(new Color(0.22f, 0.12f, 0.06f), new Color(0.38f, 0.22f, 0.1f)), Color.white);
        var stone = Mat(Proc.Stone(), Color.white);
        var cloth = Mat(null, new Color(0.45f, 0.12f, 0.1f));

        var floor = Prim(PrimitiveType.Cube, root.transform, "Piso", new Vector3(0, -0.05f, 0), new Vector3(6, 0.1f, 6), wood, true);
        Prim(PrimitiveType.Cube, root.transform, "Teto", new Vector3(0, 2.85f, 0), new Vector3(6.2f, 0.1f, 6.2f), darkWood);
        for (int i = -1; i <= 1; i++) Prim(PrimitiveType.Cube, root.transform, "Viga", new Vector3(i * 2f, 2.72f, 0), new Vector3(0.2f, 0.2f, 6f), darkWood);
        Prim(PrimitiveType.Cube, root.transform, "ParedeE", new Vector3(-3.05f, 1.4f, 0), new Vector3(0.1f, 2.8f, 6.2f), wood);
        Prim(PrimitiveType.Cube, root.transform, "ParedeD", new Vector3(3.05f, 1.4f, 0), new Vector3(0.1f, 2.8f, 6.2f), wood);
        Prim(PrimitiveType.Cube, root.transform, "ParedeTras", new Vector3(0, 1.4f, -3.05f), new Vector3(6.2f, 2.8f, 0.1f), wood);
        // parede do fundo com janela (x -1.7..-0.3, y 0.9..2.1)
        Prim(PrimitiveType.Cube, root.transform, "F1", new Vector3(-2.35f, 1.4f, 3.05f), new Vector3(1.3f, 2.8f, 0.1f), wood);
        Prim(PrimitiveType.Cube, root.transform, "F2", new Vector3(1.35f, 1.4f, 3.05f), new Vector3(3.3f, 2.8f, 0.1f), wood);
        Prim(PrimitiveType.Cube, root.transform, "F3", new Vector3(-1f, 0.45f, 3.05f), new Vector3(1.4f, 0.9f, 0.1f), wood);
        Prim(PrimitiveType.Cube, root.transform, "F4", new Vector3(-1f, 2.45f, 3.05f), new Vector3(1.4f, 0.7f, 0.1f), wood);
        // moldura e vista da montanha
        Prim(PrimitiveType.Cube, root.transform, "MolV", new Vector3(-1f, 1.5f, 3f), new Vector3(0.05f, 1.2f, 0.12f), darkWood);
        Prim(PrimitiveType.Cube, root.transform, "MolH", new Vector3(-1f, 1.5f, 3f), new Vector3(1.4f, 0.05f, 0.12f), darkWood);
        var viewMat = new Material(Shader.Find("Hub/UnlitTex")); viewMat.mainTexture = Proc.Mountains(); viewMat.SetFloat("_ZTest", 4); viewMat.renderQueue = 2000;
        var view = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(view.GetComponent<Collider>());
        view.name = "VistaMontanha"; view.transform.SetParent(root.transform, false);
        view.transform.localPosition = new Vector3(-2f, 1.7f, 6f); view.transform.localScale = new Vector3(8f, 4.5f, 1f);
        view.GetComponent<Renderer>().sharedMaterial = viewMat;
        var snow = MakeParticles(root.transform, "Neve", new Vector3(-1f, 3.2f, 4.2f), new Color(1, 1, 1, 0.8f), 0.05f, 5f, 40f, 0.6f, new Vector3(4f, 0.1f, 2f));
        var snowMain = snow.main; snowMain.gravityModifier = 0.05f;
        var snowShape = snow.shape; snowShape.rotation = new Vector3(90, 0, 0);

        // tapete
        Prim(PrimitiveType.Cylinder, root.transform, "Tapete", new Vector3(0, 0.012f, 1.7f), new Vector3(2.4f, 0.005f, 2.4f), cloth);

        // lareira (x 0.6..2.6, z 2.4..3.0)
        Prim(PrimitiveType.Cube, root.transform, "LarPilarE", new Vector3(0.85f, 1.1f, 2.7f), new Vector3(0.5f, 2.2f, 0.6f), stone);
        Prim(PrimitiveType.Cube, root.transform, "LarPilarD", new Vector3(2.35f, 1.1f, 2.7f), new Vector3(0.5f, 2.2f, 0.6f), stone);
        Prim(PrimitiveType.Cube, root.transform, "LarBase", new Vector3(1.6f, 0.075f, 2.6f), new Vector3(2f, 0.15f, 0.8f), stone);
        Prim(PrimitiveType.Cube, root.transform, "LarCima", new Vector3(1.6f, 1.55f, 2.7f), new Vector3(2f, 1.3f, 0.6f), stone);
        Prim(PrimitiveType.Cube, root.transform, "LarFundo", new Vector3(1.6f, 0.5f, 2.95f), new Vector3(1f, 0.8f, 0.1f), Mat(null, new Color(0.05f, 0.04f, 0.04f)));
        var logMat = Mat(null, new Color(0.2f, 0.1f, 0.05f), new Color(0.25f, 0.06f, 0.0f));
        var l1 = Prim(PrimitiveType.Cylinder, root.transform, "Lenha1", new Vector3(1.45f, 0.22f, 2.7f), new Vector3(0.12f, 0.35f, 0.12f), logMat);
        l1.transform.localRotation = Quaternion.Euler(0, 0, 90);
        var l2 = Prim(PrimitiveType.Cylinder, root.transform, "Lenha2", new Vector3(1.75f, 0.22f, 2.7f), new Vector3(0.12f, 0.33f, 0.12f), logMat);
        l2.transform.localRotation = Quaternion.Euler(0, 40, 90);

        var fire = MakeParticles(root.transform, "Fogo", new Vector3(1.6f, 0.3f, 2.7f), new Color(1f, 0.55f, 0.15f, 0.9f), 0.28f, 0.9f, 28f, 0.55f, new Vector3(0.4f, 0.05f, 0.2f));
        var fm = fire.main; fm.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
        var fsh = fire.shape; fsh.rotation = new Vector3(-90, 0, 0);
        var col = fire.colorOverLifetime; col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.9f, 0.4f), 0f), new GradientColorKey(new Color(1f, 0.35f, 0.05f), 0.5f), new GradientColorKey(new Color(0.4f, 0.05f, 0f), 1f) },
                     new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.2f), new GradientAlphaKey(0f, 1f) });
        col.color = grad;
        var sol = fire.sizeOverLifetime; sol.enabled = true; sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0.2f));

        var lgo = new GameObject("LuzFogo"); lgo.transform.SetParent(root.transform, false); lgo.transform.localPosition = new Vector3(1.6f, 0.7f, 2.3f);
        var light = lgo.AddComponent<Light>(); light.type = LightType.Point; light.color = new Color(1f, 0.55f, 0.25f); light.range = 7f;
        var fl = lgo.AddComponent<Flicker>(); fl.l = light;
        var fireHit = new GameObject("FogoToque"); fireHit.transform.SetParent(root.transform, false); fireHit.transform.localPosition = new Vector3(1.6f, 0.55f, 2.6f);
        var bc = fireHit.AddComponent<BoxCollider>(); bc.size = new Vector3(1f, 0.8f, 0.5f);
        var ft = fireHit.AddComponent<FireTouch>(); ft.fire = fire; ft.flick = fl;

        // mesa e abajur
        Prim(PrimitiveType.Cube, root.transform, "MesaTampo", new Vector3(-1.9f, 0.72f, 2.2f), new Vector3(1.1f, 0.06f, 0.6f), darkWood);
        foreach (var o in new[] { new Vector2(-0.5f, -0.25f), new Vector2(0.5f, -0.25f), new Vector2(-0.5f, 0.25f), new Vector2(0.5f, 0.25f) })
            Prim(PrimitiveType.Cube, root.transform, "Perna", new Vector3(-1.9f + o.x, 0.35f, 2.2f + o.y), new Vector3(0.06f, 0.7f, 0.06f), darkWood);
        Prim(PrimitiveType.Cylinder, root.transform, "AbajurBase", new Vector3(-1.9f, 0.8f, 2.2f), new Vector3(0.12f, 0.03f, 0.12f), darkWood);
        var shade = Prim(PrimitiveType.Sphere, root.transform, "AbajurLuz", new Vector3(-1.9f, 0.98f, 2.2f), new Vector3(0.24f, 0.24f, 0.24f), Mat(null, new Color(1f, 0.85f, 0.6f), new Color(1f, 0.75f, 0.4f)), true);
        var llight = new GameObject("LuzAbajur"); llight.transform.SetParent(shade.transform, false);
        var ll = llight.AddComponent<Light>(); ll.type = LightType.Point; ll.range = 4f; ll.intensity = 0.9f; ll.color = new Color(1f, 0.8f, 0.5f);
        var lt = shade.AddComponent<LampTouch>(); lt.l = ll; lt.shade = shade.GetComponent<Renderer>();

        // caixas empilhadas e bola (fisica)
        for (int i = 0; i < 3; i++)
        {
            var c = Prim(PrimitiveType.Cube, root.transform, "Caixa" + i, new Vector3(0.1f + (i == 2 ? 0.05f : 0f), 0.18f + i * 0.37f, 1.9f), new Vector3(0.35f, 0.35f, 0.35f),
                         Mat(Proc.Wood(new Color(0.5f, 0.35f, 0.18f), new Color(0.75f, 0.55f, 0.3f)), Color.white), true);
            var rb = c.AddComponent<Rigidbody>(); rb.mass = 0.6f;
            var pb = c.AddComponent<PushBody>(); pb.rb = rb;
        }
        var ball = Prim(PrimitiveType.Sphere, root.transform, "Bola", new Vector3(-0.6f, 0.2f, 1.5f), new Vector3(0.3f, 0.3f, 0.3f), Mat(null, new Color(0.9f, 0.2f, 0.15f)), true);
        var brb = ball.AddComponent<Rigidbody>(); brb.mass = 0.4f; brb.linearDamping = 0.4f; brb.angularDamping = 0.3f;
        var bpb = ball.AddComponent<PushBody>(); bpb.rb = brb;
        return root;
    }

    // ---------- TERRAÇO ESPACIAL ----------
    GameObject BuildSpace()
    {
        var root = new GameObject("Cenario_Espaco");
        var metal = Mat(null, new Color(0.13f, 0.15f, 0.2f), new Color(0.01f, 0.015f, 0.03f));
        Prim(PrimitiveType.Cylinder, root.transform, "Plataforma", new Vector3(0, -0.06f, 0), new Vector3(7.5f, 0.06f, 7.5f), metal, false);
        Prim(PrimitiveType.Cylinder, root.transform, "PlataformaBorda", new Vector3(0, -0.14f, 0), new Vector3(7.8f, 0.04f, 7.8f), Mat(null, new Color(0.06f, 0.07f, 0.1f)), false);

        var glowMat = new Material(Shader.Find("Hub/ParticleAdd")); glowMat.mainTexture = soft;
        Ring(root.transform, "AnelA", 2.2f, 0.01f, new Color(0.2f, 0.8f, 1f, 1f), glowMat, 0.06f);
        Ring(root.transform, "AnelB", 3.1f, 0.01f, new Color(0.5f, 0.4f, 1f, 1f), glowMat, 0.05f);
        Ring(root.transform, "Corrimao", 3.55f, 1.05f, new Color(0.3f, 0.9f, 1f, 1f), glowMat, 0.03f);
        for (int i = 0; i < 28; i++)
        {
            float a = i / 28f * Mathf.PI * 2f;
            Prim(PrimitiveType.Cylinder, root.transform, "Poste", new Vector3(Mathf.Cos(a) * 3.55f, 0.52f, Mathf.Sin(a) * 3.55f), new Vector3(0.04f, 0.52f, 0.04f), metal);
        }

        // sol + luz
        Vector3 sunDir = new Vector3(0.6f, 0.3f, 0.75f).normalized;
        var sunBall = Prim(PrimitiveType.Sphere, root.transform, "Sol", sunDir * 220f + Vector3.up * 1.4f, Vector3.one * 26f, Mat(null, Color.black, new Color(1f, 0.85f, 0.55f)));
        sun.transform.rotation = Quaternion.LookRotation(-sunDir); sun.intensity = 1.15f; sun.color = new Color(1f, 0.93f, 0.82f);

        // planetas
        Planet(root.transform, "GigantePlaneta", new Vector3(-38f, 16f, 70f), 20f, Proc.Planet(0, new Color(0.85f, 0.6f, 0.35f), new Color(0.55f, 0.3f, 0.2f)), 3f, true);
        Planet(root.transform, "Terra", new Vector3(26f, 9f, 48f), 8f, Proc.Planet(1, Color.white, Color.white), 5f, false);
        Planet(root.transform, "Vermelho", new Vector3(55f, -14f, 95f), 12f, Proc.Planet(2, new Color(0.55f, 0.2f, 0.12f), new Color(0.8f, 0.45f, 0.25f)), 4f, false);
        var moon = Planet(root.transform, "Lua", Vector3.zero, 1.8f, Proc.Planet(2, new Color(0.4f, 0.4f, 0.42f), new Color(0.75f, 0.75f, 0.78f)), 8f, false);
        var orb = moon.AddComponent<Orbit>(); orb.center = new Vector3(0, 1.4f, 0); orb.radius = 16f; orb.speed = 4f; orb.height = 3f;

        // estrelas
        var starGo = new GameObject("Estrelas"); starGo.transform.SetParent(root.transform, false);
        var sp = starGo.AddComponent<ParticleSystem>();
        var sm = sp.main; sm.loop = false; sm.startLifetime = 1e6f; sm.startSpeed = 0f; sm.startSize = new ParticleSystem.MinMaxCurve(0.4f, 1.2f);
        sm.startColor = new ParticleSystem.MinMaxGradient(new Color(0.8f, 0.9f, 1f), new Color(1f, 0.95f, 0.8f)); sm.maxParticles = 1500; sm.simulationSpace = ParticleSystemSimulationSpace.World;
        var se = sp.emission; se.rateOverTime = 0; se.SetBursts(new[] { new ParticleSystem.Burst(0f, 1500) });
        var ssh = sp.shape; ssh.shapeType = ParticleSystemShapeType.Sphere; ssh.radius = 260f; ssh.radiusThickness = 0f;
        var srend = starGo.GetComponent<ParticleSystemRenderer>(); srend.sharedMaterial = glowMat;
        starGo.transform.position = new Vector3(0, 1.4f, 0);

        // nebulosas
        Neb(root.transform, new Vector3(-120f, 60f, 150f), 160f, new Color(0.5f, 0.2f, 0.8f, 0.35f), glowMat);
        Neb(root.transform, new Vector3(140f, 20f, 120f), 190f, new Color(0.1f, 0.5f, 0.7f, 0.3f), glowMat);
        Neb(root.transform, new Vector3(10f, 90f, -160f), 170f, new Color(0.8f, 0.3f, 0.5f, 0.25f), glowMat);

        // orbes flutuantes (interativos)
        var orbMat = Mat(null, Color.black, new Color(0.3f, 0.9f, 1f));
        for (int i = 0; i < 5; i++)
        {
            float a = (i / 5f) * Mathf.PI * 2f + 0.4f;
            var o = Prim(PrimitiveType.Sphere, root.transform, "Orbe" + i, new Vector3(Mathf.Cos(a) * 1.9f, 1.3f + (i % 2) * 0.3f, 1.2f + Mathf.Sin(a) * 1.6f), Vector3.one * 0.14f, orbMat, true);
            o.AddComponent<OrbTouch>();
        }
        return root;
    }

    GameObject Planet(Transform parent, string n, Vector3 pos, float scale, Texture2D tex, float spin, bool ring)
    {
        var p = Prim(PrimitiveType.Sphere, parent, n, pos, Vector3.one * scale, Mat(tex, Color.white), true);
        var sp = p.AddComponent<Spin>(); sp.speed = spin; sp.axis = Vector3.up;
        var pt = p.AddComponent<PlanetTouch>(); pt.spin = sp;
        if (ring)
        {
            var rm = new Material(Shader.Find("Hub/UnlitTex")); rm.mainTexture = Proc.RingTex(); rm.SetFloat("_ZTest", 4);
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(q.GetComponent<Collider>());
            q.name = "Aneis"; q.transform.SetParent(p.transform, false);
            q.transform.localRotation = Quaternion.Euler(90f, 0f, 0f) * Quaternion.Euler(0, 0, 18f); q.transform.localScale = Vector3.one * 2.6f;
            q.GetComponent<Renderer>().sharedMaterial = rm;
        }
        return p;
    }

    void Neb(Transform parent, Vector3 pos, float size, Color c, Material m)
    {
        var mm = new Material(m); mm.color = c;
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(q.GetComponent<Collider>());
        q.name = "Nebulosa"; q.transform.SetParent(parent, false);
        q.transform.position = pos; q.transform.localScale = Vector3.one * size;
        q.transform.rotation = Quaternion.LookRotation(pos - new Vector3(0, 1.4f, 0));
        q.GetComponent<Renderer>().sharedMaterial = mm;
    }

    void Ring(Transform parent, string n, float radius, float y, Color col, Material m, float width)
    {
        var go = new GameObject(n); go.transform.SetParent(parent, false);
        var lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = false; lr.loop = true; lr.positionCount = 96;
        for (int i = 0; i < 96; i++)
        {
            float a = i / 96f * Mathf.PI * 2f;
            lr.SetPosition(i, new Vector3(Mathf.Cos(a) * radius, y, Mathf.Sin(a) * radius));
        }
        lr.startWidth = lr.endWidth = width;
        lr.sharedMaterial = m; lr.startColor = lr.endColor = col;
        lr.alignment = LineAlignment.View;
    }
}
