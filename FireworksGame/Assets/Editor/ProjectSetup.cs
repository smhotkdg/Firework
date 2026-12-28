using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Fireworks.EditorTools
{
    /// <summary>프로젝트 설정, 장면 생성, Windows 빌드. 메뉴 또는 -executeMethod 로 실행한다.</summary>
    public static class ProjectSetup
    {
        const string ScenePath = "Assets/Scenes/Main.unity";

        [MenuItem("FIREWORKS/Setup Project")]
        public static void Setup()
        {
            // 장면: GameBootstrap 하나
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("FIREWORKS");
            go.AddComponent<GameBootstrap>();
            Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            if (File.Exists("Assets/Scenes/SampleScene.unity")) AssetDatabase.DeleteAsset("Assets/Scenes/SampleScene.unity");
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            // URP: HDR, MSAA 4x, 그림자 없음 (얇은 불꽃 궤적의 계단 현상 방지)
            foreach (var guid in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset"))
            {
                var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset == null) continue;
                asset.supportsHDR = true;
                asset.msaaSampleCount = 4;
                asset.shadowDistance = 0f;
                EditorUtility.SetDirty(asset);
            }

            PlayerSettings.companyName = "FireworksStudio";
            PlayerSettings.productName = "FIREWORKS";
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.resizableWindow = true;
            // Alt+Enter는 게임이 직접 처리한다 (설정 저장과 창 크기 보정을 위해)
            PlayerSettings.allowFullscreenSwitch = false;
            PlayerSettings.runInBackground = false;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            AssetDatabase.SaveAssets();
            Debug.Log("[FIREWORKS] Setup complete");
        }

        [MenuItem("FIREWORKS/Build Windows")]
        public static void BuildWindows()
        {
            Setup();
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Builds/Win64/FIREWORKS.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
                File.WriteAllText(Path.ChangeExtension(opts.locationPathName, ".playtest"), "-fwplaytest -fwfinale -fwlake");
            Debug.Log("[FIREWORKS] Build result: " + report.summary.result + " size=" + report.summary.totalSize + " errors=" + report.summary.totalErrors);
            if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
        }
    }
}
