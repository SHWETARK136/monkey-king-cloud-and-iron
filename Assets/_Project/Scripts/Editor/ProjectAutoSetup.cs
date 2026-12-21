#if UNITY_EDITOR
using System.IO;
using MonkeyKing.Core;
using MonkeyKing.Data;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MonkeyKing.EditorTools
{
    /// <summary>
    /// One-click & headless CI automation for configuring Landscape Android settings,
    /// generating starter ScriptableObjects & scene, and building APK / AAB bundles.
    /// </summary>
    public static class ProjectAutoSetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/Chapter1_AutoSetup.unity";
        private const string ConfigFolder = "Assets/_Project/Config";

        [MenuItem("Monkey King/1. Auto-Setup Landscape Android Project")]
        public static void AutoSetupLandscapeProject()
        {
            ConfigureAndroidLandscapeSettings();
            CreateStarterConfigAssets();
            CreateBootstrapSceneAndRegister();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[MonkeyKing AutoSetup] Complete! Landscape Android settings, configs, and scene are ready.");
        }

        [MenuItem("Monkey King/2. Build Android APK (Landscape)")]
        public static void BuildAndroidApk()
        {
            AutoSetupLandscapeProject();
            EditorUserBuildSettings.buildAppBundle = false;
            RunBuild("Build/MonkeyKing_CloudAndIron.apk");
        }

        [MenuItem("Monkey King/3. Build Android AAB (Google Play)")]
        public static void BuildAndroidAab()
        {
            AutoSetupLandscapeProject();
            EditorUserBuildSettings.buildAppBundle = true;
            RunBuild("Build/MonkeyKing_CloudAndIron.aab");
        }

        /// <summary>
        /// Batchmode entry point for CI/CD:
        /// Unity -quit -batchmode -projectPath . -buildTarget Android -executeMethod MonkeyKing.EditorTools.ProjectAutoSetup.ConfigureAndBuildAndroid
        /// </summary>
        public static void ConfigureAndBuildAndroid()
        {
            BuildAndroidApk();
        }

        private static void ConfigureAndroidLandscapeSettings()
        {
            PlayerSettings.productName = GameConfig.GameTitle;
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, GameConfig.DefaultPackageId);

            // Force Landscape mode (Left & Right only; Portrait completely disabled).
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            // Android Play Store modern defaults (check Target API level yearly in Play Console).
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
        }

        private static void CreateStarterConfigAssets()
        {
            Directory.CreateDirectory(ConfigFolder);

            CreateFormIfMissing("Form_StoneApe.asset", TransformationFormId.StoneApe, "Stone Ape", 35f, 8f, new Color(0.55f, 0.50f, 0.45f));
            CreateFormIfMissing("Form_WindCicada.asset", TransformationFormId.WindCicada, "Wind Cicada", 35f, 8f, new Color(0.35f, 0.85f, 0.72f));

            CreateProductIfMissing("Product_UnlockFullStory.asset", GameConfig.ProductUnlockFullStory, "Full Pilgrimage (Ch. 2-5)", "Unlocks Chapters 2-5 permanently.");
            CreateProductIfMissing("Product_CosmeticAutumnInk.asset", GameConfig.ProductCosmeticAutumnInk, "Autumn Ink Mantle", "Cosmetic outfit only — zero combat stats.");
            CreateProductIfMissing("Product_CosmeticGoldenLotus.asset", GameConfig.ProductCosmeticGoldenLotus, "Golden Lotus Trail", "Cosmetic staff trail — zero combat stats.");
        }

        private static void CreateFormIfMissing(string file, TransformationFormId id, string title, float cost, float dur, Color tint)
        {
            string path = Path.Combine(ConfigFolder, file);
            if (AssetDatabase.LoadAssetAtPath<TransformationData>(path) != null) return;
            var asset = ScriptableObject.CreateInstance<TransformationData>();
            asset.formId = id;
            asset.displayName = title;
            asset.spiritCost = cost;
            asset.durationSeconds = dur;
            asset.tintColor = tint;
            AssetDatabase.CreateAsset(asset, path);
        }

        private static void CreateProductIfMissing(string file, string playId, string title, string desc)
        {
            string path = Path.Combine(ConfigFolder, file);
            if (AssetDatabase.LoadAssetAtPath<ShopProductData>(path) != null) return;
            var asset = ScriptableObject.CreateInstance<ShopProductData>();
            asset.playProductId = playId;
            asset.displayName = title;
            asset.description = desc;
            asset.kind = ProductKind.NonConsumable;
            asset.entitlementKey = playId;
            asset.isCosmeticOrStoryOnly = true;
            AssetDatabase.CreateAsset(asset, path);
        }

        private static void CreateBootstrapSceneAndRegister()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath) ?? "Assets/_Project/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var bootGo = new GameObject("GameBootstrap");
            bootGo.AddComponent<GameBootstrap>();
            EditorSceneManager.SaveScene(scene, ScenePath);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
        }

        private static void RunBuild(string outputPath)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath) ?? "Build");
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = outputPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[MonkeyKing Build] Succeeded: {outputPath} ({report.summary.totalSize} bytes)");
            }
            else
            {
                Debug.LogError($"[MonkeyKing Build] Failed: {report.summary.result}");
            }
        }
    }
}
#endif
