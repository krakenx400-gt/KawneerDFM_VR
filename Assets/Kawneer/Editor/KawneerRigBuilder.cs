#if KAWNEER_READY
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Kawneer.DFM.EditorTools
{
    /// <summary>Adds the XR Interaction Toolkit rig (hands + controllers) and tweaks it for this app:
    /// no free teleport, thumbstick walking + snap turn, UI rays/poke stay on.</summary>
    public static class KawneerRigBuilder
    {
        public static string FindRigPrefabPath()
        {
            var all = AssetDatabase.FindAssets("XR Origin t:Prefab")
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => p.StartsWith("Assets/Samples/"))
                .ToList();
            string pick =
                all.FirstOrDefault(p => p.Contains("Hands Interaction Demo") && System.IO.Path.GetFileName(p).StartsWith("XR Origin Hands")) ??
                all.FirstOrDefault(p => p.Contains("Hands Interaction Demo") && System.IO.Path.GetFileName(p).StartsWith("XR Origin")) ??
                all.FirstOrDefault(p => p.Contains("Starter Assets") && System.IO.Path.GetFileName(p) == "XR Origin (XR Rig).prefab") ??
                all.FirstOrDefault(p => System.IO.Path.GetFileName(p).StartsWith("XR Origin"));
            return pick;
        }

        public static GameObject Build(Transform parent, Vector3 pos, Quaternion rot, out Camera cam)
        {
            cam = null;
            string path = FindRigPrefabPath();
            GameObject rig;
            if (path != null)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                rig = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                Debug.Log("[Kawneer] Using XR rig: " + path);
            }
            else
            {
                Debug.LogError("[Kawneer] No XR Origin prefab found in Assets/Samples. Use Kawneer > Setup > Import XR Samples, then Kawneer > Rebuild Scene. A camera-only placeholder rig is used for now.");
                rig = new GameObject("XR Origin (placeholder)");
                rig.transform.SetParent(parent, false);
                var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                camGo.tag = "MainCamera";
                camGo.transform.SetParent(rig.transform, false);
                camGo.transform.localPosition = new Vector3(0, 1.65f, 0);
            }
            rig.transform.SetPositionAndRotation(pos, rot);
            cam = rig.GetComponentsInChildren<Camera>(true).FirstOrDefault(c => c.CompareTag("MainCamera")) ?? rig.GetComponentInChildren<Camera>(true);
            if (cam != null)
            {
                cam.nearClipPlane = 0.03f;
                cam.farClipPlane = 150f;
                cam.clearFlags = CameraClearFlags.Skybox;
                cam.backgroundColor = new Color(0.1f, 0.11f, 0.12f);
            }
            Tweak(rig);
            return rig;
        }

        static void Tweak(GameObject rig)
        {
            foreach (var c in rig.GetComponentsInChildren<Component>(true))
            {
                if (c == null) continue;
                var tn = c.GetType().Name;
                var so = new SerializedObject(c);
                bool changed = false;

                if (tn == "TeleportationProvider" && c is Behaviour tb) { tb.enabled = false; }
                if (tn == "ControllerInputActionManager")
                {
                    bool left = c.gameObject.name.IndexOf("Left", StringComparison.OrdinalIgnoreCase) >= 0;
                    changed |= SetBool(so, "m_SmoothMotionEnabled", left);   // left stick walks, right stick snap-turns
                    changed |= SetBool(so, "m_SmoothTurnEnabled", false);
                    var tp = so.FindProperty("m_TeleportInteractor");
                    if (tp != null && tp.propertyType == SerializedPropertyType.ObjectReference) { tp.objectReferenceValue = null; changed = true; }
                }
                if (tn == "ContinuousMoveProvider" || tn == "DynamicMoveProvider")
                {
                    changed |= SetFloat(so, "m_MoveSpeed", 1.2f);
                    changed |= SetBool(so, "m_UseGravity", false);
                    changed |= SetBool(so, "m_EnableFly", false);
                }
                if (tn == "XROrigin")
                {
                    // Height used when tracking is in Device mode (XR simulator / seated): stand at eye height
                    changed |= SetFloat(so, "m_CameraYOffset", 1.6f);
                }
                if (tn == "SnapTurnProvider")
                {
                    changed |= SetFloat(so, "m_TurnAmount", 45f);
                }
                if (changed) so.ApplyModifiedPropertiesWithoutUndo();
            }
            // free-teleport interactors off (we only teleport between the two zones from code)
            foreach (var t in rig.GetComponentsInChildren<Transform>(true))
                if (t.name.IndexOf("Teleport", StringComparison.OrdinalIgnoreCase) >= 0 &&
                    (t.name.IndexOf("Interactor", StringComparison.OrdinalIgnoreCase) >= 0 || t.name.IndexOf("Stabilized", StringComparison.OrdinalIgnoreCase) >= 0))
                    t.gameObject.SetActive(false);
        }

        static bool SetBool(SerializedObject so, string prop, bool v)
        {
            var p = so.FindProperty(prop);
            if (p == null || p.propertyType != SerializedPropertyType.Boolean) return false;
            p.boolValue = v; return true;
        }

        static bool SetFloat(SerializedObject so, string prop, float v)
        {
            var p = so.FindProperty(prop);
            if (p == null || p.propertyType != SerializedPropertyType.Float) return false;
            p.floatValue = v; return true;
        }

        /// <summary>EventSystem with XRI's XRUIInputModule + an XR Interaction Manager (looked up by name).</summary>
        public static void BuildEventSystem(Transform parent)
        {
            var es = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem));
            es.transform.SetParent(parent, false);
            var modType = FindType("UnityEngine.XR.Interaction.Toolkit.UI.XRUIInputModule");
            if (modType != null) es.AddComponent(modType);
            else es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();

            var mgrType = FindType("UnityEngine.XR.Interaction.Toolkit.XRInteractionManager");
            if (mgrType != null && UnityEngine.Object.FindFirstObjectByType(mgrType) == null)
            {
                var m = new GameObject("XR Interaction Manager");
                m.transform.SetParent(parent, false);
                m.AddComponent(mgrType);
            }
        }

        /// <summary>Adds the XR Interaction Toolkit simulator to the scene (Editor only; switches itself off on the Quest and with Quest Link).</summary>
        public static GameObject AddSimulator(Transform parent)
        {
            var existing = UnityEngine.Object.FindFirstObjectByType<XRSimulatorGuard>(FindObjectsInactive.Include);
            if (existing != null) return existing.gameObject;
            var paths = AssetDatabase.FindAssets("Simulator t:Prefab", new[] { "Assets/Samples" }).Select(AssetDatabase.GUIDToAssetPath).ToList();
            string pick = paths.FirstOrDefault(p => System.IO.Path.GetFileNameWithoutExtension(p) == "XR Interaction Simulator") ??
                          paths.FirstOrDefault(p => System.IO.Path.GetFileNameWithoutExtension(p) == "XR Device Simulator") ??
                          paths.FirstOrDefault(p => p.Contains("Simulator") && !p.Contains("UI"));
            if (pick == null)
            {
                Debug.LogWarning("[Kawneer] XR simulator prefab not found. Use Kawneer > Setup > Add XR Simulator To Scene after the XRI sample is imported.");
                return null;
            }
            var sim = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(pick), parent);
            sim.AddComponent<XRSimulatorGuard>();
            Debug.Log("[Kawneer] Added XR simulator: " + pick);
            return sim;
        }

        public static Type FindType(string full)
        {
            foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
            {
                var t = a.GetType(full, false);
                if (t != null) return t;
            }
            return null;
        }
    }
}
#endif
