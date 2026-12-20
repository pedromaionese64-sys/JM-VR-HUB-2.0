using System;
using UnityEngine;

// Cores do tema + configurações salvas no aparelho.
public static class Theme
{
    public struct Pal
    {
        public string name;
        public Color tint, accent, text, subtext, tile;
    }

    public static readonly Pal[] All =
    {
        new Pal { name = "Meia-noite", tint = new Color(0.05f, 0.07f, 0.12f, 0.62f), accent = new Color(0.25f, 0.55f, 1f, 1f),
                  text = Color.white, subtext = new Color(1, 1, 1, 0.65f), tile = new Color(1, 1, 1, 0.10f) },
        new Pal { name = "Aurora", tint = new Color(0.03f, 0.14f, 0.13f, 0.62f), accent = new Color(0.2f, 0.9f, 0.7f, 1f),
                  text = Color.white, subtext = new Color(1, 1, 1, 0.65f), tile = new Color(1, 1, 1, 0.10f) },
        new Pal { name = "Pôr do sol", tint = new Color(0.17f, 0.07f, 0.10f, 0.62f), accent = new Color(1f, 0.52f, 0.30f, 1f),
                  text = Color.white, subtext = new Color(1, 1, 1, 0.65f), tile = new Color(1, 1, 1, 0.10f) },
        new Pal { name = "Claro", tint = new Color(0.93f, 0.95f, 0.98f, 0.60f), accent = new Color(0.10f, 0.45f, 1f, 1f),
                  text = new Color(0.08f, 0.10f, 0.15f, 1f), subtext = new Color(0.08f, 0.10f, 0.15f, 0.6f), tile = new Color(0, 0, 0, 0.08f) },
    };

    public static int Index;
    public static Pal Cur { get { return All[Index]; } }
    public static event Action Changed;

    public static void Load() { Index = Mathf.Clamp(PlayerPrefs.GetInt("hub_theme", 0), 0, All.Length - 1); }

    public static void Set(int i)
    {
        Index = Mathf.Clamp(i, 0, All.Length - 1);
        PlayerPrefs.SetInt("hub_theme", Index);
        if (Changed != null) Changed();
    }
}
