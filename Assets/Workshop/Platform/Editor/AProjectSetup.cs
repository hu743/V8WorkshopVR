using System;
using System.IO;
using System.Linq;
using Unity.XR.PXR;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Management;

namespace WorkshopA
{
    public static class AProjectSetup
    {
        private const string MainScene = "Assets/Workshop/Main/Workshop.unity";
        private const string SmokeScene = "Assets/Workshop/Tests/A/A_PlatformSmoke.unity";
        private const string PlatformApk = @"D:\VR\V8WorkshopVR\Builds\V8Workshop-platform-smoke.apk";

        [MenuItem("Workshop A/Configure Project and Create Scenes")]
        public static void ConfigureAndCreate()
        {
            EnsureFolder("Assets/Workshop/Main");
            EnsureFolder("Assets/Workshop/Tests/A");
            EnsureFolder("Assets/Workshop/Platform/Editor");
            EnsureFolder("Assets/XR");
            EnsureFolder("Docs/A");

            ConfigureEditorSettings();
            ConfigureLayer();
            ConfigurePlayerAndAndroid();
            ConfigurePicoAndLoader();
            CreateMainScene();
            CreateSmokeScene();
            try
            {
                TMPro.TMP_PackageResourceImporter.ImportResources(
                    true,
                    false,
                    false
                );
                Debug.Log("WORKSHOP_A_TMP_ESSENTIALS_IMPORT_REQUESTED");
            }
            catch (Exception exception)
            {
                Debug.Log($"WORKSHOP_A_TMP_IMPORT_STATUS {exception.Message}");
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("WORKSHOP_A_SETUP_COMPLETED");
        }

        [MenuItem("Workshop A/Build Android Platform Smoke APK")]
        public static void BuildAndroidSmoke()
        {
            ConfigureAndCreate();
            Directory.CreateDirectory(Path.GetDirectoryName(PlatformApk));
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(SmokeScene, true)
            };
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { SmokeScene },
                locationPathName = PlatformApk,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            string resultPath = Path.Combine(
                Path.GetDirectoryName(PlatformApk),
                "platform_build_report.json"
            );
            File.WriteAllText(
                resultPath,
                "{\n" +
                $"  \"result\": \"{report.summary.result}\",\n" +
                $"  \"errors\": {report.summary.totalErrors},\n" +
                $"  \"warnings\": {report.summary.totalWarnings},\n" +
                $"  \"size_bytes\": {report.summary.totalSize},\n" +
                $"  \"build_seconds\": {report.summary.totalTime.TotalSeconds:F2}\n" +
                "}\n"
            );
            Debug.Log($"WORKSHOP_A_BUILD result={report.summary.result} errors={report.summary.totalErrors}");
            EditorApplication.Exit(
                report.summary.result == BuildResult.Succeeded ? 0 : 2
            );
        }

        private static void ConfigureEditorSettings()
        {
            VersionControlSettings.mode = "Visible Meta Files";
            EditorSettings.serializationMode = SerializationMode.ForceText;
        }

        private static void ConfigureLayer()
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0)
            {
                throw new InvalidOperationException("TagManager.asset could not be loaded.");
            }
            SerializedObject tagManager = new SerializedObject(assets[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");
            int targetIndex = -1;
            for (int i = 0; i < layers.arraySize; i++)
            {
                string value = layers.GetArrayElementAtIndex(i).stringValue;
                if (value == "WorkshopHit")
                {
                    targetIndex = i;
                    break;
                }
                if (targetIndex < 0 && i >= 8 && string.IsNullOrEmpty(value))
                {
                    targetIndex = i;
                }
            }
            if (targetIndex < 0)
            {
                throw new InvalidOperationException("No empty User Layer is available for WorkshopHit.");
            }
            layers.GetArrayElementAtIndex(targetIndex).stringValue = "WorkshopHit";
            tagManager.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log($"WORKSHOP_A_LAYER WorkshopHit={targetIndex}");
        }

        private static void ConfigurePlayerAndAndroid()
        {
            EditorUserBuildSettings.SwitchActiveBuildTarget(
                BuildTargetGroup.Android,
                BuildTarget.Android
            );
            PlayerSettings.companyName = "V8 Workshop Course Team";
            PlayerSettings.productName = "V8 Workshop VR";
            PlayerSettings.SetApplicationIdentifier(
                BuildTargetGroup.Android,
                "com.teamv8.workshopvr"
            );
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(
                NamedBuildTarget.Android,
                ScriptingImplementation.IL2CPP
            );
            PlayerSettings.SetIl2CppCompilerConfiguration(
                NamedBuildTarget.Android,
                Il2CppCompilerConfiguration.Release
            );
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(
                BuildTarget.Android,
                new[] { GraphicsDeviceType.OpenGLES3 }
            );

            // Enable the new Input System as required by XRI.
            UnityEngine.Object[] playerAssets = AssetDatabase.LoadAllAssetsAtPath(
                "ProjectSettings/ProjectSettings.asset"
            );
            if (playerAssets != null && playerAssets.Length > 0)
            {
                SerializedObject serialized = new SerializedObject(playerAssets[0]);
                SerializedProperty activeInput = serialized.FindProperty("activeInputHandler");
                if (activeInput != null)
                {
                    activeInput.intValue = 1;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        private static void ConfigurePicoAndLoader()
        {
            PXR_Settings settings = AssetDatabase.LoadAssetAtPath<PXR_Settings>(
                "Assets/XR/PICO_Settings.asset"
            );
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<PXR_Settings>();
                AssetDatabase.CreateAsset(settings, "Assets/XR/PICO_Settings.asset");
            }
            settings.stereoRenderingModeAndroid =
                PXR_Settings.StereoRenderingModeAndroid.Multiview;
            settings.systemDisplayFrequency =
                PXR_Settings.SystemDisplayFrequency.RefreshRate72;
            settings.optimizeBufferDiscards = true;
            settings.enableAppSpaceWarp = false;
            EditorBuildSettings.AddConfigObject(
                "Unity.XR.PXR.Settings",
                settings,
                true
            );
            EditorUtility.SetDirty(settings);

            EnsureFolder("Assets/Resources");
            PXR_PlatformSetting platformSetting =
                AssetDatabase.LoadAssetAtPath<PXR_PlatformSetting>(
                    "Assets/Resources/PXR_PlatformSetting.asset"
                );
            if (platformSetting == null)
            {
                platformSetting =
                    ScriptableObject.CreateInstance<PXR_PlatformSetting>();
                AssetDatabase.CreateAsset(
                    platformSetting,
                    "Assets/Resources/PXR_PlatformSetting.asset"
                );
            }
            platformSetting.entitlementCheckSimulation = false;
            platformSetting.startTimeEntitlementCheck = false;
            platformSetting.appID = string.Empty;
            EditorUtility.SetDirty(platformSetting);

            XRGeneralSettingsPerBuildTarget perTarget =
                AssetDatabase.FindAssets("t:XRGeneralSettingsPerBuildTarget")
                    .Select(AssetDatabase.GUIDToAssetPath)
                    .Select(AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>)
                    .FirstOrDefault();
            if (perTarget == null)
            {
                perTarget =
                    ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(
                    perTarget,
                    "Assets/XRGeneralSettingsPerBuildTarget.asset"
                );
            }
            XRGeneralSettings general =
                perTarget.SettingsForBuildTarget(BuildTargetGroup.Android);
            if (general == null)
            {
                general = ScriptableObject.CreateInstance<XRGeneralSettings>();
                AssetDatabase.AddObjectToAsset(general, perTarget);
                perTarget.SetSettingsForBuildTarget(
                    BuildTargetGroup.Android,
                    general
                );
            }
            if (general.Manager == null)
            {
                XRManagerSettings manager =
                    ScriptableObject.CreateInstance<XRManagerSettings>();
                AssetDatabase.AddObjectToAsset(manager, perTarget);
                general.Manager = manager;
            }
            while (general.Manager.activeLoaders.Count > 0)
            {
                string loaderName =
                    general.Manager.activeLoaders[0].GetType().FullName;
                XRPackageMetadataStore.RemoveLoader(
                    general.Manager,
                    loaderName,
                    BuildTargetGroup.Android
                );
            }
            bool assigned = XRPackageMetadataStore.AssignLoader(
                general.Manager,
                "Unity.XR.PXR.PXR_Loader",
                BuildTargetGroup.Android
            );
            general.InitManagerOnStart = true;
            general.Manager.automaticLoading = true;
            general.Manager.automaticRunning = true;
            EditorUtility.SetDirty(perTarget);
            EditorUtility.SetDirty(general);
            EditorUtility.SetDirty(general.Manager);
            Debug.Log($"WORKSHOP_A_PICO_LOADER assigned={assigned}");
        }

        private static void CreateMainScene()
        {
            Scene scene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene,
                NewSceneMode.Single
            );
            CreateGround();
            CreatePlaceholderCarHead();
            CreateLight();
            GameObject cameraObject = new GameObject("Temporary Preview Camera");
            cameraObject.transform.position = new Vector3(0f, 1.67f, -3.5f);
            cameraObject.transform.LookAt(new Vector3(-0.68f, 1.05f, 1.5f));
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 60f;
            cameraObject.tag = "MainCamera";
            cameraObject.AddComponent<AudioListener>();
            EditorSceneManager.SaveScene(scene, MainScene);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainScene, true)
            };
        }

        private static void CreateSmokeScene()
        {
            Scene scene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene,
                NewSceneMode.Single
            );
            CreateGround();
            CreateLight();
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = "A_PlatformSmokeCube";
            cube.transform.position = new Vector3(0f, 1.25f, 1.5f);
            cube.transform.localScale = new Vector3(0.45f, 0.45f, 0.45f);
            cube.layer = LayerMask.NameToLayer("WorkshopHit");

            GameObject origin = new GameObject("A_PlatformSmokeXR");
            origin.transform.position = new Vector3(0f, 0f, 0f);
            origin.AddComponent<PXR_Manager>();
            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.transform.SetParent(origin.transform, false);
            cameraObject.transform.localPosition = new Vector3(0f, 1.62f, 0f);
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 90f;
            camera.nearClipPlane = 0.035f;
            camera.farClipPlane = 80f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.24f, 0.25f, 0.27f);
            cameraObject.tag = "MainCamera";
            cameraObject.AddComponent<AudioListener>();

            EditorSceneManager.SaveScene(scene, SmokeScene);
        }

        private static void CreateGround()
        {
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "Ground";
            ground.transform.position = new Vector3(0f, -0.05f, 0f);
            ground.transform.localScale = new Vector3(6f, 0.1f, 6f);
        }

        private static void CreatePlaceholderCarHead()
        {
            GameObject hood = GameObject.CreatePrimitive(PrimitiveType.Cube);
            hood.name = "A_PlaceholderCarHead";
            hood.transform.position = new Vector3(-0.68f, 1.08f, 1.5f);
            hood.transform.localScale = new Vector3(1.35f, 0.65f, 1.35f);
        }

        private static void CreateLight()
        {
            GameObject lightObject = new GameObject("Directional Light");
            lightObject.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.shadows = LightShadows.Soft;
        }

        private static void EnsureFolder(string path)
        {
            if (path == "Assets" || string.IsNullOrEmpty(path))
            {
                return;
            }
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }
            string parent = Path.GetDirectoryName(path).Replace("\\", "/");
            string leaf = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            {
                EnsureFolder(parent);
            }
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
