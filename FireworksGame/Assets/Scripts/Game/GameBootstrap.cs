using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Fireworks
{
    /// <summary>장면 전체를 코드로 구성한다. Main 장면에는 이 컴포넌트 하나만 있다.</summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        void Awake()
        {
            FestivalTuning.Load();
            GameOptions.Load();
            Application.targetFrameRate = -1;
            QualitySettings.vSyncCount = 1;
            bool captureLayout=Application.isBatchMode && FestivalSave.Playtest &&
                System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-fwlayout")>=0;
            if (!DemoDirector.Requested() && !Application.isEditor && !captureLayout) DisplayMode.ApplySaved();
            gameObject.AddComponent<DisplayMode>();

            // 카메라: 발사대 바로 뒤, 약 12도 올려다봄, 수직 시야 52도 (§10.1)
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(transform, false);
            camGo.transform.position = new Vector3(0f, 1.55f, -4.8f);
            camGo.transform.rotation = Quaternion.Euler(-12f, 0f, 0f);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = PerfSpace.BaseVFov;
            cam.nearClipPlane = 0.08f;
            cam.farClipPlane = 1600f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Mats.Hex("#091334");
            cam.allowHDR = true;
            cam.allowMSAA = true;
            camGo.AddComponent<AudioListener>();
            var camData = cam.GetUniversalAdditionalCameraData();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.None;
            camData.renderShadows = false;

            // 후처리: 은은한 광번짐. 화면 전체가 하얗게 뜨지 않게 자동 노출 없음 (§10.2)
            var volGo = new GameObject("Post Volume");
            volGo.transform.SetParent(transform, false);
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.85f);
            bloom.intensity.Override(1.15f);
            bloom.scatter.Override(0.72f);
            bloom.highQualityFiltering.Override(true);
            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.Neutral);
            var vig = profile.Add<Vignette>(true);
            vig.intensity.Override(0.28f);
            vig.smoothness.Override(0.5f);
            vig.color.Override(new Color(0.01f, 0.01f, 0.05f));
            var ca = profile.Add<ColorAdjustments>(true);
            ca.postExposure.Override(0.1f);
            ca.saturation.Override(8f);
            vol.sharedProfile = profile;

            var lighting = gameObject.AddComponent<SceneLighting>();

            var fxGo = new GameObject("Fireworks FX");
            fxGo.transform.SetParent(transform, false);
            var fx = fxGo.AddComponent<FireworkRenderer>();
            fx.Init(cam);

            var world = new WorldBuilder();
            world.Build(transform, lighting);
            if (FestivalSave.Lake) LakeGrove.Build(cam, world.Root, lighting);

            var lGo = new GameObject("Main Launcher");
            lGo.transform.SetParent(transform, false);
            lGo.transform.position = new Vector3(0f, 0.35f, 0.3f);
            var launcher = lGo.AddComponent<Launcher>();
            launcher.Build();

            var kids = new Kid[2];
            kids[0] = MakeKid("Guest A", new Vector3(-5.4f, 0.35f, 3.6f), 14f, false, Mats.Hex("#6FA8DC"), Mats.Hex("#1E1A22"), Mats.Hex("#E8B999"), Mats.Hex("#2E3A5A"));
            kids[1] = MakeKid("Guest B", new Vector3(5.6f, 0.35f, 3.2f), -16f, true, Mats.Hex("#E8834A"), Mats.Hex("#2A1C1A"), Mats.Hex("#F0C3A2"), Mats.Hex("#C95F3A"));

            fx.SpawnFireflies(new Vector3(-10.5f, 1.0f, 9f), new Vector3(2.5f, 0.6f, 5f), 9);
            fx.SpawnFireflies(new Vector3(10.2f, 0.9f, 7f), new Vector3(1.5f, 0.5f, 2f), 5);

            var audioGo = new GameObject("Audio");
            audioGo.transform.SetParent(transform, false);
            var sfx = audioGo.AddComponent<AudioDirector>();

            var hudGo = new GameObject("UI");
            hudGo.transform.SetParent(transform, false);
            var hud = hudGo.AddComponent<Hud>();
            hud.Build();

            var rackGo = new GameObject("Auto Launchers");
            rackGo.transform.SetParent(transform, false);
            var rack = rackGo.AddComponent<AutoLauncherRack>();
            rack.Init(world, new Vector3(0f, 26f, 62f));

            var gc = gameObject.AddComponent<GameController>();
            if (DemoDirector.RecoveryCheck) DemoDirector.PrepareRecovery();
            gc.Init(cam, fx, launcher, kids, world, hud, sfx, rack);

            if (GameOptions.Checking || DemoDirector.Requested() || DemoDirector.RecoveryCheck || DemoDirector.ResetCheck || DemoDirector.FinaleTrial)
                gameObject.AddComponent<DemoDirector>().Init(gc, hud);
        }

        Kid MakeKid(string name, Vector3 pos, float yaw, bool girl, Color top, Color hair, Color skin, Color bottom)
        {
            var root = new GameObject(name);
            root.transform.SetParent(transform, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0, yaw, 0);
            var seat = new MeshBuilder();
            var r = new System.Random(name.GetHashCode());
            seat.Box(new Vector3(0, 0.15f, 0.02f), new Vector3(0.5f, 0.3f, 0.42f), Mats.Vary(Mats.Hex("#6A3A28"), 0.08f, r));
            seat.Box(new Vector3(0, 0.305f, 0.02f), new Vector3(0.52f, 0.02f, 0.44f), Mats.Hex("#4A281D"));
            seat.Build("Seat", root.transform, Mats.Prop);
            var kid = new GameObject("Kid");
            kid.transform.SetParent(root.transform, false);
            var k = kid.AddComponent<Kid>();
            k.Build(girl, top, hair, skin, bottom);
            return k;
        }
    }
}
