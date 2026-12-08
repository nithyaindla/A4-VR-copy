using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;

namespace SkiBall.EditorTools
{
    public static class SkiBallProjectSetup
    {
        public const string ScenePath = "Assets/Scenes/SkiBall.unity";
        const string MatPath = "Assets/SkiBall/Materials/SkiBallBase.mat";
        const string ApkPath = "Builds/SkiBallVR.apk";

        [MenuItem("Ski Ball/1. Set Up Project for Meta Quest", priority = 1)]
        public static void SetupAll()
        {
            ConfigurePlayer();
            ConfigureXR();
            CreateScene();
            AssetDatabase.SaveAssets();
            Debug.Log("[SkiBall] Project configured for Meta Quest (OpenXR, Android, IL2CPP/ARM64, Vulkan). Scene: " + ScenePath);
        }

        [MenuItem("Ski Ball/2. Build APK", priority = 2)]
        public static void BuildApk() => Build(false);

        [MenuItem("Ski Ball/3. Build And Run on Quest (USB)", priority = 3)]
        public static void BuildAndRun() => Build(true);

        static void Build(bool run)
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            Directory.CreateDirectory("Builds");
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = ApkPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = run ? BuildOptions.AutoRunPlayer : BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log($"[SkiBall] Build {report.summary.result}: {Path.GetFullPath(ApkPath)} ({report.summary.totalSize / (1024 * 1024)} MB)");
            if (Application.isBatchMode && report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "A4VR";
            PlayerSettings.productName = "Ski Ball VR";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.a4vr.skiball");
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)32;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;

            // Use the new Input System only (the scripts use InputAction).
            var ps = Unsupported.GetSerializedAssetInterfaceSingleton("PlayerSettings");
            var so = new SerializedObject(ps);
            var handler = so.FindProperty("activeInputHandler");
            if (handler != null && handler.intValue != 1)
            {
                handler.intValue = 1;
                so.ApplyModifiedProperties();
                Debug.Log("[SkiBall] Active Input Handling set to Input System (restart the editor if it asks).");
            }
        }

        static void ConfigureXR()
        {
            if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.settingsKey, out XRGeneralSettingsPerBuildTarget perTarget) || perTarget == null)
            {
                var guids = AssetDatabase.FindAssets("t:XRGeneralSettingsPerBuildTarget");
                if (guids.Length > 0)
                    perTarget = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(AssetDatabase.GUIDToAssetPath(guids[0]));
                else
                {
                    Directory.CreateDirectory("Assets/XR");
                    perTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                    AssetDatabase.CreateAsset(perTarget, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
                }
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.settingsKey, perTarget, true);
            }

            foreach (var group in new[] { BuildTargetGroup.Android, BuildTargetGroup.Standalone })
            {
                if (!perTarget.HasManagerSettingsForBuildTarget(group))
                    perTarget.CreateDefaultManagerSettingsForBuildTarget(group);
                var general = perTarget.SettingsForBuildTarget(group);
                general.InitManagerOnStart = true;
                bool ok = XRPackageMetadataStore.AssignLoader(general.Manager, "UnityEngine.XR.OpenXR.OpenXRLoader", group);
                Debug.Log($"[SkiBall] OpenXR loader on {group}: {(ok ? "assigned" : "already assigned / failed")}");
                EditorUtility.SetDirty(general);
                EditorUtility.SetDirty(general.Manager);

                var oxr = OpenXRSettings.GetSettingsForBuildTargetGroup(group);
                if (oxr == null) { Debug.LogWarning($"[SkiBall] No OpenXR settings for {group} yet; enable features manually."); continue; }
                FeatureHelpers.RefreshFeatures(group);
                EnableFeature(group, "com.unity.openxr.feature.input.oculustouch");
                if (group == BuildTargetGroup.Android) EnableFeature(group, "com.unity.openxr.feature.metaquest");
                EditorUtility.SetDirty(oxr);
            }
            EditorUtility.SetDirty(perTarget);
        }

        static void EnableFeature(BuildTargetGroup group, string id)
        {
            var f = FeatureHelpers.GetFeatureWithIdForBuildTarget(group, id);
            if (f == null) { Debug.LogWarning($"[SkiBall] OpenXR feature {id} not found for {group}"); return; }
            f.enabled = true;
            EditorUtility.SetDirty(f);
            Debug.Log($"[SkiBall] Enabled OpenXR feature {f.name} on {group}");
        }

        static void CreateScene()
        {
            Directory.CreateDirectory("Assets/Scenes");
            Directory.CreateDirectory(Path.GetDirectoryName(MatPath));
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
            if (mat == null)
            {
                var rp = GraphicsSettings.currentRenderPipeline;
                mat = rp != null && rp.defaultMaterial != null ? new Material(rp.defaultMaterial) : new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(mat, MatPath);
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("SkiBall");
            go.AddComponent<SkiBallSetup>().baseMaterial = mat;
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        /// <summary>Headless check that the lane/ramp/cups actually play: rolls balls at many speeds and reports where they end up.</summary>
        [MenuItem("Ski Ball/Run Physics Test (log)", priority = 20)]
        public static void PhysicsTest()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var setup = new GameObject("Test").AddComponent<SkiBallSetup>();
            setup.physicalBalls = 1;
            setup.Build(false);
            var lane = setup.laneFrame;
            var ball = setup.game.balls[0];
            var rb = ball.GetComponent<Rigidbody>();
            float r = setup.ballRadius;

            var prevMode = Physics.simulationMode;
            Physics.simulationMode = SimulationMode.Script;
            const float dt = 1f / 90f;
            var sb = new StringBuilder("[SkiBall] Physics test (speed m/s along lane, lateral offset m -> result)\n");
            var tally = new System.Collections.Generic.Dictionary<string, int>();

            foreach (float lateral in new[] { 0f, 0.07f, -0.12f })
            {
                for (float speed = 1.5f; speed <= 6.01f; speed += 0.25f)
                {
                    Vector3 start = lane.TransformPoint(new Vector3(lateral, r + 0.002f, 0.15f));
                    rb.isKinematic = false;
                    ball.transform.position = start;
                    rb.position = start;
                    rb.linearVelocity = lane.TransformDirection(new Vector3(0, 0, speed));
                    rb.angularVelocity = lane.TransformDirection(new Vector3(speed / r, 0, 0));
                    Physics.SyncTransforms();

                    string result = "timeout";
                    float idle = 0, maxH = 0;
                    for (int i = 0; i < 90 * 10; i++)
                    {
                        Physics.Simulate(dt);
                        Vector3 p = rb.position;
                        maxH = Mathf.Max(maxH, lane.InverseTransformPoint(p).y);
                        ScoreZone hit = null;
                        foreach (var z in setup.zones) if (z.Contains(p)) { hit = z; break; }
                        if (hit != null) { result = hit.points.ToString(); break; }
                        if (p.y < -1f) { result = "fell-out"; break; }
                        idle = rb.linearVelocity.magnitude < 0.03f ? idle + dt : 0;
                        if (idle > 2.5f) { result = $"stopped(laneZ={lane.InverseTransformPoint(p).z:F2})"; break; }
                    }
                    sb.AppendLine($"  v={speed:F2} x={lateral:+0.00;-0.00} -> {result}   (peak {maxH:F2} m above lane)");
                    string key = result.StartsWith("stopped") ? "stopped" : result;
                    tally[key] = tally.TryGetValue(key, out var c) ? c + 1 : 1;
                }
            }
            sb.Append("  Tally: ");
            foreach (var kv in tally) sb.Append($"{kv.Key}={kv.Value}  ");
            Physics.simulationMode = prevMode;
            Debug.Log(sb.ToString());
        }
    }
}
