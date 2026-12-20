using UnityEngine;

// Único script que você coloca na cena: ele cria todo o resto sozinho.
public class HubBootstrap : MonoBehaviour
{
    void Awake()
    {
        Application.targetFrameRate = 60;
        Screen.orientation = ScreenOrientation.LandscapeLeft;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        QualitySettings.vSyncCount = 0;
        QualitySettings.antiAliasing = 4;
        Theme.Load();

        var rig = new GameObject("StereoRig").AddComponent<StereoRig>();
        rig.Build();

        var audio = new GameObject("Audio").AddComponent<AudioManager>();
        audio.Init();

        var pass = new GameObject("Passthrough").AddComponent<PassthroughCamera>();
        pass.Init(rig);

        var ht = new GameObject("Maos").AddComponent<HandTracker>();
        ht.Init(rig, pass);

        var outline = new GameObject("ContornoMaos").AddComponent<HandOutlineRenderer>();
        outline.Init(rig, ht);

        var inter = new GameObject("Interacao").AddComponent<Interactor>();
        inter.Init(rig, ht);

        var scen = new GameObject("Cenarios").AddComponent<ScenarioManager>();
        scen.Init(rig, pass);

        var paint = new GameObject("EstudioPintura").AddComponent<PaintStudio>();
        paint.Init(rig, ht);

        var ui = new GameObject("MenuHub").AddComponent<HubUI>();
        ui.Init(rig);
    }
}
