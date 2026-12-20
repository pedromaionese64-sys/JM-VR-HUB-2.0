using System;
using System.Collections.Generic;
using UnityEngine;

public enum Sfx { Tick, Plic, Ploc, Grab, Release, Tab }

// Sons de interface (sintetizados, estilo "plic/ploc") + trilha sonora ambiente.
// Para usar suas próprias músicas: coloque arquivos .mp3/.wav em Assets/Resources/Music.
public class AudioManager : MonoBehaviour
{
    public static AudioManager I;

    class Track { public string name; public Func<AudioClip> make; public AudioClip clip; }

    AudioSource musicSrc, sfxSrc, brushSrc;
    readonly Dictionary<Sfx, AudioClip> sfx = new Dictionary<Sfx, AudioClip>();
    readonly List<Track> tracks = new List<Track>();
    public float MusicVolume = 0.5f, SfxVolume = 0.7f;
    public int CurrentTrack = 0; // 0 = silêncio

    public int TrackCount { get { return tracks.Count; } }
    public string TrackName(int i) { return tracks[i].name; }

    const int SR = 44100;

    public void Init()
    {
        I = this;
        musicSrc = gameObject.AddComponent<AudioSource>();
        musicSrc.loop = true; musicSrc.playOnAwake = false; musicSrc.spatialBlend = 0f;
        sfxSrc = gameObject.AddComponent<AudioSource>();
        sfxSrc.playOnAwake = false; sfxSrc.spatialBlend = 0f;
        brushSrc = gameObject.AddComponent<AudioSource>();
        brushSrc.loop = true; brushSrc.playOnAwake = false; brushSrc.spatialBlend = 0f; brushSrc.volume = 0f;
        brushSrc.clip = MakeBrush();

        MusicVolume = PlayerPrefs.GetFloat("hub_vol_music", 0.5f);
        SfxVolume = PlayerPrefs.GetFloat("hub_vol_sfx", 0.7f);

        sfx[Sfx.Tick] = Synth("tick", 0.05f, t => Mathf.Sin(6.2832f * 2200f * t) * Mathf.Exp(-t * 150f) * 0.22f);
        sfx[Sfx.Plic] = Synth("plic", 0.14f, t => (Mathf.Sin(6.2832f * 1480f * t) * Mathf.Exp(-t * 50f) * 0.5f + Mathf.Sin(6.2832f * 2960f * t) * Mathf.Exp(-t * 90f) * 0.14f));
        sfx[Sfx.Ploc] = Synth("ploc", 0.18f, t =>
        {
            float ph = 6.2832f * (300f * t + (620f / 9f) * (1f - Mathf.Exp(-9f * t)));
            return Mathf.Sin(ph) * Mathf.Exp(-t * 26f) * 0.6f;
        });
        sfx[Sfx.Grab] = Synth("grab", 0.2f, t =>
        {
            float ph = 6.2832f * (200f * t + (60f / 12f) * (1f - Mathf.Exp(-12f * t)));
            return Mathf.Sin(ph) * Mathf.Exp(-t * 18f) * 0.55f;
        });
        sfx[Sfx.Release] = Synth("release", 0.16f, t => Mathf.Sin(6.2832f * 520f * t) * Mathf.Exp(-t * 34f) * 0.4f);
        sfx[Sfx.Tab] = Synth("tab", 0.2f, t =>
        {
            float a = Mathf.Sin(6.2832f * 1175f * t) * Mathf.Exp(-t * 45f) * 0.4f;
            float t2 = t - 0.06f;
            float b = t2 > 0 ? Mathf.Sin(6.2832f * 1568f * t2) * Mathf.Exp(-t2 * 45f) * 0.4f : 0f;
            return a + b;
        });

        tracks.Add(new Track { name = "Silêncio" });
        tracks.Add(new Track { name = "Aurora (suave)", make = () => Pad("Aurora", new[] {
            new[] { 220f, 261.63f, 329.63f, 493.88f }, new[] { 174.61f, 220f, 261.63f, 329.63f },
            new[] { 261.63f, 329.63f, 392f, 493.88f }, new[] { 196f, 246.94f, 293.66f, 329.63f } }, false, false) });
        tracks.Add(new Track { name = "Lareira (calma)", make = () => Pad("Lareira", new[] {
            new[] { 146.83f, 174.61f, 220f, 261.63f }, new[] { 116.54f, 146.83f, 174.61f, 233.08f },
            new[] { 130.81f, 164.81f, 196f, 261.63f }, new[] { 98f, 146.83f, 196f, 246.94f } }, true, false) });
        tracks.Add(new Track { name = "Cosmos (espacial)", make = () => Pad("Cosmos", new[] {
            new[] { 164.81f, 246.94f, 369.99f, 493.88f }, new[] { 146.83f, 220f, 329.63f, 440f },
            new[] { 130.81f, 196f, 293.66f, 392f }, new[] { 146.83f, 220f, 349.23f, 523.25f } }, false, true) });

        foreach (var c in Resources.LoadAll<AudioClip>("Music"))
        {
            var clip = c;
            tracks.Add(new Track { name = clip.name, clip = clip, make = () => clip });
        }

        CurrentTrack = Mathf.Clamp(PlayerPrefs.GetInt("hub_track", 1), 0, tracks.Count - 1);
        ApplyVolumes();
        SelectTrack(CurrentTrack, false);
    }

    public void ApplyVolumes()
    {
        musicSrc.volume = MusicVolume;
        sfxSrc.volume = SfxVolume;
    }

    public void SetMusicVolume(float v) { MusicVolume = v; PlayerPrefs.SetFloat("hub_vol_music", v); ApplyVolumes(); }
    public void SetSfxVolume(float v) { SfxVolume = v; PlayerPrefs.SetFloat("hub_vol_sfx", v); ApplyVolumes(); }

    public void SelectTrack(int i, bool save = true)
    {
        CurrentTrack = i;
        if (save) PlayerPrefs.SetInt("hub_track", i);
        musicSrc.Stop();
        if (i <= 0) return;
        var t = tracks[i];
        if (t.clip == null && t.make != null) t.clip = t.make();
        musicSrc.clip = t.clip;
        musicSrc.Play();
    }

    public void Play(Sfx s, float vol = 1f)
    {
        AudioClip c;
        if (sfx.TryGetValue(s, out c)) sfxSrc.PlayOneShot(c, vol);
    }

    // Som suave e contínuo do pincel enquanto pinta (k = 0..1, velocidade do traço).
    public void SetBrush(float k)
    {
        if (brushSrc == null) return;
        if (k > 0.01f)
        {
            if (!brushSrc.isPlaying) brushSrc.Play();
            float target = (0.04f + 0.26f * Mathf.Clamp01(k)) * SfxVolume;
            brushSrc.volume = Mathf.Lerp(brushSrc.volume, target, 0.25f);
            brushSrc.pitch = 0.85f + 0.5f * Mathf.Clamp01(k);
        }
        else
        {
            brushSrc.volume = Mathf.MoveTowards(brushSrc.volume, 0f, 0.04f);
            if (brushSrc.volume <= 0.002f && brushSrc.isPlaying) brushSrc.Stop();
        }
    }

    static AudioClip MakeBrush()
    {
        const int sr = 22050; const int xf = 2000;
        int n = sr + xf;
        var d = new float[n];
        var rnd = new System.Random(3);
        float lp = 0f, lp2 = 0f;
        for (int i = 0; i < n; i++)
        {
            float w = (float)rnd.NextDouble() * 2f - 1f;
            lp += (w - lp) * 0.12f; lp2 += (lp - lp2) * 0.2f;
            d[i] = lp2 * 1.8f;
        }
        int len = n - xf;
        var o = new float[len];
        for (int i = 0; i < len; i++) o[i] = d[i];
        for (int i = 0; i < xf; i++) { float t = i / (float)xf; o[i] = o[i] * t + d[len + i] * (1f - t); }
        for (int i = 0; i < len; i++) o[i] = Mathf.Clamp(o[i], -0.9f, 0.9f);
        var clip = AudioClip.Create("pincel", len, 1, sr, false);
        clip.SetData(o, 0);
        return clip;
    }

    // ---------- síntese ----------
    static AudioClip Synth(string name, float dur, Func<float, float> f)
    {
        int n = (int)(dur * SR);
        var d = new float[n];
        for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(f(i / (float)SR), -1f, 1f);
        var clip = AudioClip.Create(name, n, 1, SR, false);
        clip.SetData(d, 0);
        return clip;
    }

    // Pad ambiente em loop perfeito de 16 s (frequências quantizadas para ciclos inteiros).
    static AudioClip Pad(string name, float[][] chords, bool crackle, bool bells)
    {
        const int sr = 22050; const float L = 16f;
        int n = (int)(L * sr);
        var d = new float[n];
        System.Random rnd = new System.Random(7);

        float[][] q = new float[chords.Length][];
        for (int k = 0; k < chords.Length; k++)
        {
            q[k] = new float[chords[k].Length];
            for (int j = 0; j < chords[k].Length; j++) q[k][j] = Mathf.Round(chords[k][j] * L) / L;
        }

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float s = 0f;
            for (int k = 0; k < chords.Length; k++)
            {
                float u = Mathf.Repeat(t - 4f * k, L);
                if (u >= 8f) continue;
                float w = Mathf.Sin(Mathf.PI * u / 8f); w *= w;
                float c = 0f;
                for (int j = 0; j < q[k].Length; j++)
                {
                    float f = q[k][j];
                    c += Mathf.Sin(6.2832f * f * t) * 0.6f + Mathf.Sin(6.2832f * f * 1.002f * t + 1.3f) * 0.4f;
                }
                c += Mathf.Sin(6.2832f * (q[k][0] * 0.5f) * t) * 0.9f;
                s += c * w;
            }
            float lfo = 1f + 0.18f * Mathf.Sin(6.2832f * 2f * t / L);
            d[i] = s * 0.05f * lfo;
        }

        if (crackle)
        {
            for (int c = 0; c < 70; c++)
            {
                int start = rnd.Next(0, n - 3000);
                float amp = 0.05f + (float)rnd.NextDouble() * 0.12f;
                int len = 150 + rnd.Next(0, 500);
                for (int i = 0; i < len; i++)
                    d[start + i] += ((float)rnd.NextDouble() * 2f - 1f) * amp * Mathf.Exp(-i / 60f);
            }
        }
        if (bells)
        {
            float[] times = { 0.5f, 3.2f, 5.6f, 8.4f, 10.7f, 13.0f };
            float[] freqs = { 987.77f, 739.99f, 1318.5f, 880f, 659.25f, 1108.7f };
            for (int b = 0; b < times.Length; b++)
            {
                int start = (int)(times[b] * sr);
                for (int i = 0; start + i < n; i++)
                {
                    float tt = i / (float)sr;
                    d[start + i] += Mathf.Sin(6.2832f * freqs[b] * tt) * Mathf.Exp(-tt * 2.2f) * 0.09f;
                }
            }
        }
        for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(d[i], -0.95f, 0.95f);
        var clip = AudioClip.Create(name, n, 1, sr, false);
        clip.SetData(d, 0);
        return clip;
    }
}
