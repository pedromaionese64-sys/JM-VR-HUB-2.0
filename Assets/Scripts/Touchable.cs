using UnityEngine;

// Objeto de cenário que reage ao ponteiro da mão (passar o dedo / pinça).
public abstract class Touchable : MonoBehaviour
{
    [System.NonSerialized] public bool hover;
    Renderer[] rends; float glow;

    protected virtual void Awake() { rends = GetComponentsInChildren<Renderer>(); }

    public virtual void SetHover(bool h)
    {
        if (h && !hover && AudioManager.I != null) AudioManager.I.Play(Sfx.Tick, 0.8f);
        hover = h;
    }

    public virtual void OnPinchDown(Vector3 point, Vector3 dir) { }

    protected virtual void Update()
    {
        glow = Mathf.MoveTowards(glow, hover ? 0.35f : 0f, Time.deltaTime * 3f);
        if (rends == null) return;
        foreach (var r in rends)
            if (r != null && r.material.HasProperty("_Glow")) r.material.SetFloat("_Glow", glow);
    }
}
