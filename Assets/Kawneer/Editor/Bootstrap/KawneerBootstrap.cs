// Step 0 of the automatic project setup. This file has NO package dependencies, so it always compiles.
// It installs the XR / URP packages (latest versions compatible with this Unity editor), then turns on the
// KAWNEER_READY scripting define, which lets the rest of the Kawneer editor + runtime code compile.
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

namespace Kawneer.DFM.EditorTools
{
    [InitializeOnLoad]
    public static class KawneerBootstrap
    {
        public const string Define = "KAWNEER_READY";

        // Package names only: the Package Manager picks the version that matches this editor.
        static readonly string[] Required =
        {
            "com.unity.ugui",
            "com.unity.inputsystem",
            "com.unity.xr.management",
            "com.unity.xr.openxr",
            "com.unity.xr.interaction.toolkit",
            "com.unity.xr.hands",
            "com.unity.render-pipelines.universal",
            "com.unity.ide.visualstudio",
        };

        static AddAndRemoveRequest request;
        static bool scheduled;

        static KawneerBootstrap()
        {
            if (Application.isBatchMode && !SessionState.GetBool("Kawneer.AllowBatch", true)) return;
            Schedule();
        }

        static void Schedule()
        {
            if (scheduled) return;
            scheduled = true;
            EditorApplication.delayCall += () => { scheduled = false; Check(); };
        }

        [MenuItem("Kawneer/Setup/1. Install Packages + Enable Scripts", priority = 1)]
        public static void CheckFromMenu() => Check(true);

        static void Check(bool verbose = false)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) { Schedule(); return; }

            var installed = new HashSet<string>(UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages().Select(p => p.name));
            var missing = Required.Where(r => !installed.Contains(r)).ToArray();
            if (missing.Length > 0)
            {
                if (request != null && !request.IsCompleted) return;
                Debug.Log("[Kawneer] Installing packages: " + string.Join(", ", missing) + "  (this can take a few minutes the first time)");
                request = Client.AddAndRemove(missing, null);
                EditorApplication.update -= Poll;
                EditorApplication.update += Poll;
                return;
            }

            EnsureDefine(NamedBuildTarget.Android);
            EnsureDefine(NamedBuildTarget.Standalone);
            if (verbose) Debug.Log("[Kawneer] All packages present and " + Define + " is enabled.");
        }

        static void Poll()
        {
            if (request == null || !request.IsCompleted) return;
            EditorApplication.update -= Poll;
            if (request.Status == StatusCode.Success)
                Debug.Log("[Kawneer] Packages installed. Unity will recompile, then the Kawneer setup continues automatically.");
            else
                Debug.LogError("[Kawneer] Package install failed: " + (request.Error != null ? request.Error.message : "unknown") +
                               "\nCheck your internet connection, then use menu Kawneer > Setup > 1. Install Packages.");
            request = null;
            Schedule();
        }

        static void EnsureDefine(NamedBuildTarget target)
        {
            string defs = PlayerSettings.GetScriptingDefineSymbols(target);
            var list = defs.Split(';').Select(s => s.Trim()).Where(s => s.Length > 0).ToList();
            if (list.Contains(Define)) return;
            list.Add(Define);
            PlayerSettings.SetScriptingDefineSymbols(target, string.Join(";", list));
            Debug.Log("[Kawneer] Enabled scripting define " + Define + " for " + target.TargetName);
        }
    }
}
