#if KAWNEER_READY
// Automatic one-time project setup (runs after KawneerBootstrap installed the packages):
//   1. Player / Android / input settings, URP pipeline asset, XR Plug-in Management + OpenXR features (Quest + hands)
//   2. Imports the XR Interaction Toolkit samples (Starter Assets, Hands Interaction Demo) + XR Hands visualizer
//   3. Builds the scene (KawneerSceneBuilder) and adds it to the build
//   4. Switches the build target to Android (if Android Build Support is installed)
// Every step can also be re-run from the "Kawneer" menu.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.PackageManager.UI;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Kawneer.DFM.EditorTools
{
    [InitializeOnLoad]
    public static class KawneerSetup
    {
        const string StateFile = "ProjectSettings/KawneerSetupState.txt";
        public const string ScenePath = "Assets/Kawneer/Scenes/KawneerDFM.unity";
        static bool scheduled;

        static KawneerSetup() { Schedule(); }

        static void Schedule()
        {
            if (scheduled) return;
            scheduled = true;
            EditorApplication.delayCall += () => { scheduled = false; Continue(); };
        }

        static string ReadState() => File.Exists(StateFile) ? File.ReadAllText(StateFile).Trim() : "";
        static void WriteState(string s) => File.WriteAllText(StateFile, s);

        static void Continue()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) { Schedule(); return; }
            string state = ReadState();
            try
            {
                switch (state)
                {
                    case "":
                        Debug.Log("[Kawneer] Setup step 1/3: configuring project settings (URP, OpenXR for Meta Quest, Android)...");
                        ConfigureProject();
                        WriteState("configured");
                        goto case "configured";
                    case "configured":
                        Debug.Log("[Kawneer] Setup step 2/3: importing XR Interaction Toolkit samples...");
                        WriteState("samples");
                        if (ImportSamples())
                        {
                            AssetDatabase.Refresh();
                            Schedule();   // continues after the recompile/domain reload
                            return;
                        }
                        goto case "samples";
                    case "samples":
                        if (EditorApplication.isCompiling) { Schedule(); return; }
                        if (KawneerRigBuilder.FindRigPrefabPath() == null)
                        {
                            int tries = SessionState.GetInt("Kawneer.SampleRetries", 0);
                            if (tries < 3)
                            {
                                SessionState.SetInt("Kawneer.SampleRetries", tries + 1);
                                Debug.LogWarning("[Kawneer] XR rig sample not found yet - importing samples again (attempt " + (tries + 1) + ")...");
                                ImportSamples(true);
                                AssetDatabase.Refresh();
                                Schedule();
                                return;
                            }
                            Debug.LogError("[Kawneer] XR Interaction Toolkit samples could not be imported. Import 'Starter Assets' and 'Hands Interaction Demo' in Window > Package Manager > XR Interaction Toolkit > Samples, then use Kawneer > Rebuild Scene.");
                        }
                        Debug.Log("[Kawneer] Setup step 3/3: building the scene...");
                        KawneerSceneBuilder.BuildScene();
                        WriteState("built");
                        FinishAndSwitchToAndroid();
                        break;
                    default:
                        break;   // "built": nothing to do
                }
            }
            catch (Exception e)
            {
                Debug.LogError("[Kawneer] Setup failed in state '" + state + "': " + e + "\nFix the error and use menu Kawneer > Setup > Run Full Setup Again.");
            }
        }

        static void FinishAndSwitchToAndroid()
        {
            // No automatic platform switch any more: develop/test on Windows (Editor + XR simulator or Quest Link),
            // switch to Android only when building to the Quest (Kawneer > Setup > Switch To Android).
            string msg = "Kawneer DFM Training is set up.\n\nScene: " + ScenePath +
                         "\n\nPress Play to test with the XR simulator (no headset) or Quest Link." +
                         "\nTo put it on the Quest: Kawneer > Setup > Switch To Android, then File > Build Profiles > Build And Run.";
            EditorUtility.DisplayDialog("Kawneer setup complete", msg, "OK");
        }

        // ------------------------------------------------------------------ menu
        [MenuItem("Kawneer/Setup/Run Full Setup Again", priority = 10)]
        static void RunAgain()
        {
            if (!EditorUtility.DisplayDialog("Kawneer", "Re-run the whole setup? This rebuilds the scene (your manual scene edits will be replaced).", "Run", "Cancel")) return;
            WriteState("");
            Continue();
        }

        [MenuItem("Kawneer/Rebuild Scene", priority = 0)]
        static void RebuildScene()
        {
            if (!EditorUtility.DisplayDialog("Kawneer", "Rebuild the scene from scratch? Manual edits to the scene will be replaced.", "Rebuild", "Cancel")) return;
            KawneerSceneBuilder.BuildScene();
        }

        [MenuItem("Kawneer/Setup/Configure Project Settings (XR, URP, Android)", priority = 11)]
        public static void ConfigureProject()
        {
            ConfigurePlayer();
            ConfigureURP();
            ConfigureXR(BuildTargetGroup.Android, true);
            ConfigureXR(BuildTargetGroup.Standalone, false);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Kawneer/Setup/Import XR Samples", priority = 12)]
        static void ImportSamplesMenu() { ImportSamples(true); AssetDatabase.Refresh(); }

        [MenuItem("Kawneer/Setup/Add XR Simulator To Scene", priority = 14)]
        static void AddSimulatorMenu()
        {
            if (!ImportSample("com.unity.xr.interaction.toolkit", "XR Interaction Simulator", out bool found) && !found)
                ImportSample("com.unity.xr.interaction.toolkit", "XR Device Simulator");
            AssetDatabase.Refresh();
            EditorApplication.delayCall += () =>
            {
                var xr = GameObject.Find("--- XR ---");
                KawneerRigBuilder.AddSimulator(xr != null ? xr.transform : null);
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            };
        }

        [MenuItem("Kawneer/Restart Unity", priority = 2)]
        static void RestartUnity()
        {
            UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();
            EditorApplication.OpenProject(System.IO.Directory.GetCurrentDirectory());
        }

        [MenuItem("Kawneer/Setup/Switch To Windows (testing)", priority = 15)]
        static void SwitchWindows() => EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);

        [MenuItem("Kawneer/Setup/Switch To Android", priority = 13)]
        static void SwitchAndroid() => EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

        // ------------------------------------------------------------------ player
        static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "Georgia Tech ME 8803";
            PlayerSettings.productName = "Kawneer DFM Training";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "edu.gatech.kawneerdfm");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)32;
            try
            {
                PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
                PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
            }
            catch (Exception e) { Debug.LogWarning("[Kawneer] Could not set graphics API: " + e.Message); }
            try { EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC; } catch { }

            // Active Input Handling = Both (XR Interaction Toolkit uses the Input System package)
            try
            {
                var ps = Unsupported.GetSerializedAssetInterfaceSingleton("PlayerSettings");
                var so = new SerializedObject(ps);
                var p = so.FindProperty("activeInputHandler");
                if (p != null && p.intValue != 1)
                {
                    p.intValue = 1;   // Input System Package (New) only - avoids the Input Manager deprecation warning
                    so.ApplyModifiedProperties();
                    Debug.LogWarning("[Kawneer] Active Input Handling set to 'Input System Package (New)'. Restart Unity once when convenient so the Editor uses it.");
                }
            }
            catch (Exception e) { Debug.LogWarning("[Kawneer] Could not set Active Input Handling: " + e.Message); }
        }

        // ------------------------------------------------------------------ URP
        static void ConfigureURP()
        {
            const string dir = "Assets/Kawneer/Settings";
            EnsureFolder(dir);
            string assetPath = dir + "/Kawneer_URP.asset";
            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
            if (urp == null)
            {
                ScriptableRendererData renderer = null;
                try
                {
                    // internal helper that creates a correctly initialised Universal Renderer asset
                    var m = typeof(UniversalRenderPipelineAsset).GetMethods(BindingFlags.NonPublic | BindingFlags.Static)
                        .FirstOrDefault(x => x.Name == "CreateRendererAsset" && x.GetParameters().Length >= 2);
                    if (m != null)
                    {
                        var ps = m.GetParameters();
                        var args = new object[ps.Length];
                        args[0] = dir + "/Kawneer_URP_Renderer.asset";
                        args[1] = Enum.ToObject(ps[1].ParameterType, 1);   // RendererType.UniversalRenderer
                        for (int i = 2; i < ps.Length; i++) args[i] = ps[i].HasDefaultValue ? ps[i].DefaultValue : null;
                        if (ps.Length > 2 && ps[2].ParameterType == typeof(bool)) args[2] = false;   // relativePath = false
                        renderer = m.Invoke(null, args) as ScriptableRendererData;
                    }
                }
                catch (Exception e) { Debug.Log("[Kawneer] CreateRendererAsset not available (" + e.Message + "), using fallback."); }
                if (renderer == null)
                {
                    renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                    AssetDatabase.CreateAsset(renderer, dir + "/Kawneer_URP_Renderer.asset");
                }
                urp = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(urp, assetPath);
            }
            urp.msaaSampleCount = 4;
            urp.supportsHDR = false;
            urp.renderScale = 1f;
            urp.shadowDistance = 18f;
            EditorUtility.SetDirty(urp);

            GraphicsSettings.defaultRenderPipeline = urp;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urp;
            }
            QualitySettings.SetQualityLevel(current, false);
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------------ XR (reflection: no compile-time dependency on XR editor assemblies)
        static Type FindType(string fullName)
        {
            foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
            {
                var t = a.GetType(fullName, false);
                if (t != null) return t;
            }
            return null;
        }

        static void ConfigureXR(BuildTargetGroup group, bool quest)
        {
            try { ConfigureXRManagement(group); }
            catch (Exception e) { Debug.LogWarning("[Kawneer] XR Plug-in Management setup for " + group + " failed: " + e.Message + "\nEnable OpenXR manually in Project Settings > XR Plug-in Management."); }
            try { ConfigureOpenXRFeatures(group, quest); }
            catch (Exception e) { Debug.LogWarning("[Kawneer] OpenXR feature setup for " + group + " failed: " + e.Message + "\nEnable Meta Quest Support, Oculus Touch profile, Hand Tracking manually in Project Settings > XR Plug-in Management > OpenXR."); }
        }

        static void ConfigureXRManagement(BuildTargetGroup group)
        {
            var perType = FindType("UnityEditor.XR.Management.XRGeneralSettingsPerBuildTarget");
            var gsType = FindType("UnityEngine.XR.Management.XRGeneralSettings");
            var mgrType = FindType("UnityEngine.XR.Management.XRManagerSettings");
            var storeType = FindType("UnityEditor.XR.Management.Metadata.XRPackageMetadataStore");
            if (perType == null || gsType == null || mgrType == null || storeType == null) throw new Exception("XR Management types not found");

            var keyField = gsType.GetField("k_SettingsKey", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            string key = keyField != null ? (string)keyField.GetValue(null) : "com.unity.xr.management.loader_settings";

            UnityEngine.Object perTarget;
            EditorBuildSettings.TryGetConfigObject(key, out perTarget);
            if (perTarget == null)
            {
                EnsureFolder("Assets/XR");
                const string path = "Assets/XR/XRGeneralSettingsPerBuildTarget.asset";
                perTarget = AssetDatabase.LoadAssetAtPath(path, perType);
                if (perTarget == null)
                {
                    perTarget = ScriptableObject.CreateInstance(perType);
                    AssetDatabase.CreateAsset(perTarget, path);
                }
                EditorBuildSettings.AddConfigObject(key, perTarget, true);
            }

            var getSettings = perType.GetMethod("SettingsForBuildTarget", new[] { typeof(BuildTargetGroup) });
            var setSettings = perType.GetMethod("SetSettingsForBuildTarget", new[] { typeof(BuildTargetGroup), gsType });
            var gs = getSettings.Invoke(perTarget, new object[] { group }) as ScriptableObject;
            var managerProp = gsType.GetProperty("Manager", BindingFlags.Public | BindingFlags.Instance);
            if (gs == null)
            {
                gs = ScriptableObject.CreateInstance(gsType);
                gs.name = group + " Settings";
                AssetDatabase.AddObjectToAsset(gs, perTarget);
                setSettings.Invoke(perTarget, new object[] { group, gs });
            }
            var manager = managerProp.GetValue(gs) as ScriptableObject;
            if (manager == null)
            {
                manager = ScriptableObject.CreateInstance(mgrType);
                manager.name = group + " Providers";
                AssetDatabase.AddObjectToAsset(manager, perTarget);
                managerProp.SetValue(gs, manager);
            }
            var so = new SerializedObject(gs);
            var init = so.FindProperty("m_InitManagerOnStart");
            if (init != null) { init.boolValue = true; so.ApplyModifiedPropertiesWithoutUndo(); }

            var assign = storeType.GetMethods(BindingFlags.Public | BindingFlags.Static).First(m => m.Name == "AssignLoader" && m.GetParameters().Length == 3);
            bool ok = (bool)assign.Invoke(null, new object[] { manager, "UnityEngine.XR.OpenXR.OpenXRLoader", group });
            Debug.Log("[Kawneer] OpenXR loader assigned for " + group + ": " + ok);
            EditorUtility.SetDirty(gs); EditorUtility.SetDirty(manager); EditorUtility.SetDirty(perTarget);
            AssetDatabase.SaveAssets();
        }

        static void ConfigureOpenXRFeatures(BuildTargetGroup group, bool quest)
        {
            var helpers = FindType("UnityEditor.XR.OpenXR.Features.FeatureHelpers");
            var refresh = helpers != null ? helpers.GetMethod("RefreshFeatures", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(BuildTargetGroup) }, null) : null;
            refresh?.Invoke(null, new object[] { group });

            var settingsType = FindType("UnityEngine.XR.OpenXR.OpenXRSettings");
            if (settingsType == null) throw new Exception("OpenXRSettings type not found");
            var get = settingsType.GetMethod("GetSettingsForBuildTargetGroup", BindingFlags.Public | BindingFlags.Static);
            var settings = get.Invoke(null, new object[] { group }) as UnityEngine.Object;
            if (settings == null) throw new Exception("OpenXR settings for " + group + " not created yet");

            var getFeatures = settingsType.GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .First(m => m.Name == "GetFeatures" && !m.IsGenericMethod && m.GetParameters().Length == 0);
            var features = (Array)getFeatures.Invoke(settings, null);

            var want = new System.Collections.Generic.HashSet<string>
            {
                "OculusTouchControllerProfile", "MetaQuestTouchPlusControllerProfile", "MetaQuestTouchProControllerProfile",
                "HandInteractionProfile", "HandTracking", "MetaHandTrackingAim",
            };
            if (quest) want.Add("MetaQuestFeature");

            foreach (var f in features)
            {
                if (f == null) continue;
                var t = f.GetType();
                if (!want.Contains(t.Name)) continue;
                var enabledProp = t.GetProperty("enabled", BindingFlags.Public | BindingFlags.Instance);
                if (enabledProp != null && enabledProp.CanWrite) enabledProp.SetValue(f, true);
                EditorUtility.SetDirty((UnityEngine.Object)f);
                Debug.Log("[Kawneer] OpenXR " + group + ": enabled " + t.Name);
            }
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------------ samples
        /// <summary>Returns true if anything was imported (=> a recompile follows).</summary>
        static bool ImportSamples(bool force = false)
        {
            forceImport = force;
            bool any = false;
            any |= ImportSample("com.unity.xr.interaction.toolkit", "Starter Assets");
            any |= ImportSample("com.unity.xr.hands", "HandVisualizer");
            any |= ImportSample("com.unity.xr.interaction.toolkit", "Hands Interaction Demo");
            // Editor testing without a headset (newer XRI: "XR Interaction Simulator", older: "XR Device Simulator")
            bool simImported = ImportSample("com.unity.xr.interaction.toolkit", "XR Interaction Simulator", out bool found);
            if (!found) simImported = ImportSample("com.unity.xr.interaction.toolkit", "XR Device Simulator");
            any |= simImported;
            return any;
        }

        static bool forceImport;
        static bool ImportSample(string package, string sampleName) => ImportSample(package, sampleName, out _);

        static bool ImportSample(string package, string sampleName, out bool found)
        {
            found = false;
            var info = UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages().FirstOrDefault(p => p.name == package);
            if (info == null) { Debug.LogWarning("[Kawneer] Package not installed: " + package); return false; }
            foreach (var s in Sample.FindByPackage(package, info.version))
            {
                if (!string.Equals(s.displayName, sampleName, StringComparison.OrdinalIgnoreCase)) continue;
                found = true;
                if (s.isImported && !forceImport) return false;
                bool ok = s.Import(Sample.ImportOptions.OverridePreviousImports | Sample.ImportOptions.HideImportWindow);
                Debug.Log("[Kawneer] Imported sample '" + sampleName + "' from " + package + " " + info.version + ": " + ok);
                return ok;
            }
            Debug.Log("[Kawneer] Sample '" + sampleName + "' not found in " + package + " " + info.version);
            return false;
        }

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
#endif
