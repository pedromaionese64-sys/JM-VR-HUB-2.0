using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Monta o menu principal (abas) e a barrinha de hora/bateria.
public class HubUI : MonoBehaviour
{
    public static HubUI I;
    GlassWindow main, status;
    RectTransform pagesRoot;
    readonly List<GameObject> pages = new List<GameObject>();
    readonly List<UIButton> tabs = new List<UIButton>();
    readonly List<UIButton> sceneBtns = new List<UIButton>();
    readonly List<UIButton> colorBtns = new List<UIButton>();
    readonly List<UIButton> themeBtns = new List<UIButton>();
    readonly List<UIButton> trackBtns = new List<UIButton>();
    Text clockText, batText; Image batFill;
    float nextClock;

    public void Init(StereoRig rig)
    {
        I = this;
        main = GlassWindow.Create("Principal", new Vector2(1280, 760), true);
        BuildMain();
        main.RefreshItems();
        main.PlaceInFront(rig.head, 1.25f, Vector3.zero, 0.85f);

        status = GlassWindow.Create("Status", new Vector2(460, 100), false);
        BuildStatus();
        status.RefreshItems();
        status.PlaceInFront(rig.head, 1.25f, new Vector3(0, 0.56f, 0), 0.85f);
        ShowPage(0, false);
    }

    public void CenterWindows()
    {
        var h = StereoRig.I.head;
        main.PlaceInFront(h, 1.25f, Vector3.zero, 0.85f);
        status.PlaceInFront(h, 1.25f, new Vector3(0, 0.56f, 0), 0.85f);
        if (PaintStudio.I != null && PaintStudio.I.Active) PaintStudio.I.LayoutWindows();
        if (AudioManager.I != null) AudioManager.I.Play(Sfx.Tab);
    }

    void BuildStatus()
    {
        var c = status.canvasRT;
        clockText = UIKit.Label(c, "00:00", new Vector2(200, 80), new Vector2(-110, 0), 54, TextAnchor.MiddleCenter);
        UIKit.Panel(c, "BatBody", new Vector2(70, 34), new Vector2(60, 0), new Color(1, 1, 1, 0.25f), 9);
        batFill = UIKit.Panel(c, "BatFill", new Vector2(62, 26), new Vector2(60, 0), new Color(0.4f, 1f, 0.5f, 1f), 6);
        batText = UIKit.Label(c, "--%", new Vector2(110, 60), new Vector2(150, 0), 30, TextAnchor.MiddleLeft);
    }

    void Update()
    {
        if (Time.unscaledTime < nextClock || clockText == null) return;
        nextClock = Time.unscaledTime + 1f;
        clockText.text = DateTime.Now.ToString("HH:mm");
        float b = SystemInfo.batteryLevel;
        if (b < 0) { batText.text = "--%"; batFill.rectTransform.sizeDelta = new Vector2(62, 26); }
        else
        {
            batText.text = Mathf.RoundToInt(b * 100) + "%";
            batFill.rectTransform.sizeDelta = new Vector2(Mathf.Max(4f, 62f * b), 26);
            batFill.rectTransform.anchoredPosition = new Vector2(60 - (62f - 62f * b) / 2f, 0);
            batFill.color = b < 0.2f ? new Color(1f, 0.35f, 0.3f) : new Color(0.4f, 1f, 0.5f);
        }
    }

    void BuildMain()
    {
        var c = main.canvasRT;
        UIKit.Panel(c, "Trilho", new Vector2(150, 700), new Vector2(-560, 0), new Color(1, 1, 1, 0.06f), 40);
        UIKit.Panel(c, "Conteudo", new Vector2(1070, 690), new Vector2(65, -5), new Color(1, 1, 1, 0.05f), 40);
        UIKit.Label(c, "JM VR Hub", new Vector2(460, 50), new Vector2(-300, 340), 34, TextAnchor.MiddleLeft, true);

        string[] names = { "Ambientes", "Mãos", "Áudio", "Ajustes", "Estúdio" };
        string[] icons = { "grid", "hand", "music", "sliders", "brush" };
        for (int i = 0; i < 5; i++)
        {
            int idx = i;
            var b = UIKit.ButtonBase(c, new Vector2(116, 116), new Vector2(-560, 256 - i * 128), () => ShowPage(idx, true), 34);
            UIKit.Icon(b.transform, icons[i], 58, new Vector2(0, 20), Color.white);
            UIKit.Label(b.transform, names[i], new Vector2(116, 30), new Vector2(0, -42), 20);
            tabs.Add(b);
        }

        pagesRoot = UIKit.Rect("Paginas", c, new Vector2(1070, 640), new Vector2(65, -20));
        pages.Add(PageScenarios()); pages.Add(PageHands()); pages.Add(PageAudio()); pages.Add(PageSettings()); pages.Add(PageStudio());
    }

    void ShowPage(int i, bool sound)
    {
        for (int k = 0; k < pages.Count; k++) { pages[k].SetActive(k == i); tabs[k].selected = k == i; }
        if (sound && AudioManager.I != null) AudioManager.I.Play(Sfx.Tab);
    }

    RectTransform NewPage(string title)
    {
        var rt = UIKit.Rect("Pagina_" + title, pagesRoot, new Vector2(1070, 640), Vector2.zero);
        UIKit.Label(rt, title, new Vector2(600, 56), new Vector2(-230, 275), 40, TextAnchor.MiddleLeft);
        return rt;
    }

    // ---------- Ambientes ----------
    GameObject PageScenarios()
    {
        var p = NewPage("Ambientes");
        string[] t = { "Câmera Real", "Cabana na Montanha", "Terraço Espacial" };
        string[] s = { "Veja o seu quarto pela câmera traseira", "Lareira acesa, madeira e neve lá fora", "Planetas girando e luzes no vazio" };
        string[] ic = { "camera", "cabin", "planet" };
        for (int i = 0; i < 3; i++)
        {
            int idx = i;
            var b = UIKit.ButtonBase(p, new Vector2(320, 430), new Vector2(-345 + i * 345, -15), () => { ScenarioManager.I.Set((Scenario)idx); RefreshScenes(); }, 36);
            UIKit.Icon(b.transform, ic[i], 150, new Vector2(0, 105), Color.white);
            UIKit.Label(b.transform, t[i], new Vector2(290, 80), new Vector2(0, -35), 32);
            UIKit.Label(b.transform, s[i], new Vector2(270, 100), new Vector2(0, -120), 22, TextAnchor.UpperCenter, true);
            sceneBtns.Add(b);
        }
        RefreshScenes();
        return p.gameObject;
    }
    void RefreshScenes() { for (int i = 0; i < sceneBtns.Count; i++) sceneBtns[i].selected = (int)ScenarioManager.I.Current == i; }

    // ---------- Mãos ----------
    GameObject PageHands()
    {
        var p = NewPage("Mãos e Tema");
        UIKit.Label(p, "Cor do contorno das mãos", new Vector2(600, 40), new Vector2(-170, 190), 28, TextAnchor.MiddleLeft, true);
        string[] cn = { "Branco", "Azul", "Preto", "Arco-íris" };
        int curC = PlayerPrefs.GetInt("hub_handcolor", 0);
        for (int i = 0; i < 4; i++)
        {
            int idx = i;
            var b = UIKit.Button(p, cn[i], new Vector2(225, 90), new Vector2(-345 + i * 230, 110), () => { HandOutlineRenderer.I.SetColorIndex(idx); RefreshHands(); });
            colorBtns.Add(b);
        }
        UIKit.Label(p, "Tema da interface", new Vector2(600, 40), new Vector2(-170, 20), 28, TextAnchor.MiddleLeft, true);
        for (int i = 0; i < Theme.All.Length; i++)
        {
            int idx = i;
            var b = UIKit.Button(p, Theme.All[i].name, new Vector2(225, 90), new Vector2(-345 + i * 230, -60), () => { Theme.Set(idx); AudioManager.I.Play(Sfx.Plic); RefreshHands(); });
            themeBtns.Add(b);
        }
        UIKit.Label(p, "Espessura do contorno", new Vector2(360, 40), new Vector2(-330, -190), 26, TextAnchor.MiddleLeft, true);
        UIKit.Slider(p, new Vector2(600, 64), new Vector2(150, -190), 0.002f, 0.010f, HandOutlineRenderer.I.width,
                     v => HandOutlineRenderer.I.SetWidth(v), "0.000");
        UIKit.Label(p, "O contorno acompanha só a silhueta da mão, sem ossos nem juntas.", new Vector2(900, 40), new Vector2(0, -270), 22, TextAnchor.MiddleCenter, true);
        RefreshHands();
        return p.gameObject;
    }
    void RefreshHands()
    {
        int c = PlayerPrefs.GetInt("hub_handcolor", 0);
        for (int i = 0; i < colorBtns.Count; i++) colorBtns[i].selected = i == c;
        for (int i = 0; i < themeBtns.Count; i++) themeBtns[i].selected = i == Theme.Index;
    }

    // ---------- Áudio ----------
    GameObject PageAudio()
    {
        var p = NewPage("Trilha Sonora");
        var am = AudioManager.I;
        int n = Mathf.Min(am.TrackCount, 8);
        for (int i = 0; i < n; i++)
        {
            int idx = i;
            var b = UIKit.Button(p, am.TrackName(i), new Vector2(500, 70), new Vector2(-265 + (i % 2) * 530, 185 - (i / 2) * 82), () => { am.SelectTrack(idx); RefreshTracks(); }, 26);
            trackBtns.Add(b);
        }
        UIKit.Label(p, "Volume da música", new Vector2(340, 40), new Vector2(-340, -170), 26, TextAnchor.MiddleLeft, true);
        UIKit.Slider(p, new Vector2(620, 64), new Vector2(150, -170), 0f, 1f, am.MusicVolume, v => am.SetMusicVolume(v), "0.00");
        UIKit.Label(p, "Volume dos efeitos", new Vector2(340, 40), new Vector2(-340, -250), 26, TextAnchor.MiddleLeft, true);
        UIKit.Slider(p, new Vector2(620, 64), new Vector2(150, -250), 0f, 1f, am.SfxVolume, v => { am.SetSfxVolume(v); }, "0.00");
        RefreshTracks();
        return p.gameObject;
    }
    void RefreshTracks() { for (int i = 0; i < trackBtns.Count; i++) trackBtns[i].selected = i == AudioManager.I.CurrentTrack; }

    // ---------- Estúdio de Pintura 3D ----------
    UIButton studioBtn, depthBtn;

    // Com o estúdio aberto, o menu principal vai para o lado e fica menor.
    public void DockMain(bool studio)
    {
        var h = StereoRig.I.head;
        if (studio) main.PlaceInFront(h, 1.15f, new Vector3(0.5f, 0f, 0f), 0.5f);
        else main.PlaceInFront(h, 1.25f, Vector3.zero, 0.85f);
    }

    GameObject PageStudio()
    {
        var p = NewPage("Estúdio 3D");
        var ps = PaintStudio.I;
        UIKit.Label(p, "Pinte no ar com a pinça. A mão direita pinta; a esquerda (em pinça) gira, move ou redimensiona a obra.", new Vector2(980, 90), new Vector2(0, 190), 26, TextAnchor.MiddleCenter, true);
        studioBtn = UIKit.Button(p, "Abrir Estúdio de Pintura", new Vector2(720, 100), new Vector2(0, 90), () => ps.SetActive(!ps.Active), 32);
        UIKit.Label(p, "Alcance do pincel", new Vector2(340, 40), new Vector2(-340, -20), 26, TextAnchor.MiddleLeft, true);
        UIKit.Slider(p, new Vector2(620, 64), new Vector2(150, -20), 0.5f, 2f, ps.reach, v => ps.reach = v, "0.00");
        UIKit.Label(p, "Velocidade da órbita", new Vector2(340, 40), new Vector2(-340, -100), 26, TextAnchor.MiddleLeft, true);
        UIKit.Slider(p, new Vector2(620, 64), new Vector2(150, -100), 0f, 60f, ps.orbitSpeed, v => ps.orbitSpeed = v, "0", " °/s");
        depthBtn = UIKit.Button(p, "Profundidade pela mão", new Vector2(480, 84), new Vector2(-255, -190), () => { ps.depthFromHand = !ps.depthFromHand; RefreshStudio(); });
        UIKit.Button(p, "Trazer obra p/ frente", new Vector2(480, 84), new Vector2(255, -190), () => ps.BringContainer());
        UIKit.Label(p, "Aproxime a mão da câmera para pintar mais perto; afaste para pintar mais longe.", new Vector2(980, 40), new Vector2(0, -275), 22, TextAnchor.MiddleCenter, true);
        PaintStudio.StateChanged += RefreshStudio;
        RefreshStudio();
        return p.gameObject;
    }

    void RefreshStudio()
    {
        var ps = PaintStudio.I;
        if (studioBtn == null || ps == null) return;
        studioBtn.label.text = ps.Active ? "Fechar Estúdio de Pintura" : "Abrir Estúdio de Pintura";
        studioBtn.selected = ps.Active;
        depthBtn.selected = ps.depthFromHand;
    }

    // ---------- Ajustes ----------
    GameObject PageSettings()
    {
        var p = NewPage("Ajustes");
        var rig = StereoRig.I;
        UIKit.Label(p, "Distância entre lentes (IPD)", new Vector2(400, 40), new Vector2(-310, 190), 26, TextAnchor.MiddleLeft, true);
        UIKit.Slider(p, new Vector2(560, 64), new Vector2(180, 190), 54f, 74f, rig.ipd * 1000f, v => rig.SetIpd(v / 1000f), "0.0", " mm");
        UIKit.Label(p, "Campo de visão", new Vector2(400, 40), new Vector2(-310, 110), 26, TextAnchor.MiddleLeft, true);
        UIKit.Slider(p, new Vector2(560, 64), new Vector2(180, 110), 55f, 100f, rig.fov, v => rig.SetFov(v), "0", "°");
        UIKit.Button(p, "Centralizar janelas", new Vector2(480, 84), new Vector2(-255, 10), () => CenterWindows());
        UIKit.Button(p, "Recentrar visão", new Vector2(480, 84), new Vector2(255, 10), () => { rig.Recenter(); AudioManager.I.Play(Sfx.Tab); });
        UIKit.Button(p, "Girar câmera 90°", new Vector2(480, 84), new Vector2(-255, -90), () =>
        { var pc = PassthroughCamera.I; pc.extraRotation = (pc.extraRotation + 90) % 360; pc.SaveCalibration(); });
        UIKit.Button(p, "Espelhar câmera", new Vector2(480, 84), new Vector2(255, -90), () =>
        { var pc = PassthroughCamera.I; pc.mirrorX = !pc.mirrorX; pc.SaveCalibration(); });
        UIKit.Button(p, "Inverter vertical da mão", new Vector2(480, 84), new Vector2(-255, -190), () => HandTracker.I.ToggleFlip());
        UIKit.Button(p, "Espelhar vertical câmera", new Vector2(480, 84), new Vector2(255, -190), () =>
        { var pc = PassthroughCamera.I; pc.mirrorY = !pc.mirrorY; pc.SaveCalibration(); });
        UIKit.Label(p, "Se a imagem ou a mão aparecer girada/invertida, use os botões acima.", new Vector2(950, 40), new Vector2(0, -275), 22, TextAnchor.MiddleCenter, true);
        return p.gameObject;
    }
}
