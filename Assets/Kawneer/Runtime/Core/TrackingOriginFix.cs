#if KAWNEER_READY
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace Kawneer.DFM
{
    /// <summary>On a real headset: asks for Floor tracking so the user's real standing height is used (kneeling works),
    /// and re-places the user on the current zone pad once tracking actually starts or after a recenter.
    /// Installs itself on the XR Origin at startup - nothing to set up in the scene.</summary>
    public class TrackingOriginFix : MonoBehaviour
    {
        Component origin;
        Transform head;
        readonly List<XRInputSubsystem> inputs = new List<XRInputSubsystem>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;   // "Start Over" reloads the scene
            AddToOrigins();
        }

        static void OnSceneLoaded(UnityEngine.SceneManagement.Scene s, UnityEngine.SceneManagement.LoadSceneMode m) => AddToOrigins();

        static void AddToOrigins()
        {
            foreach (var mb in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (mb != null && mb.GetType().Name == "XROrigin" && mb.GetComponent<TrackingOriginFix>() == null)
                    mb.gameObject.AddComponent<TrackingOriginFix>().origin = mb;
        }

        static bool RealHeadset()
        {
#if !UNITY_EDITOR
            return true;
#else
            var displays = new List<XRDisplaySubsystem>();
            SubsystemManager.GetSubsystems(displays);
            foreach (var d in displays) if (d.running) return true;
            return false;
#endif
        }

        IEnumerator Start()
        {
            if (!RealHeadset()) yield break;   // XR simulator in the editor keeps its own setup
            head = Camera.main != null ? Camera.main.transform : null;

            SetMode("Floor");
            SubsystemManager.GetSubsystems(inputs);
            foreach (var s in inputs)
            {
                s.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor);
                s.trackingOriginUpdated += OnRecenter;
            }

            // wait until the headset pose is really coming in (the app can start before the headset is worn)
            float t = 0;
            while (head != null && head.localPosition.sqrMagnitude < 1e-6f && t < 30f) { t += Time.deltaTime; yield return null; }
            yield return new WaitForSeconds(0.2f);

            // floor tracking failed (head near the floor): fall back to device mode, which lifts the view to eye height
            if (head != null && head.position.y - transform.position.y < 0.5f)
            {
                Debug.LogWarning("[Kawneer] Floor tracking not available - using standing eye height.");
                SetMode("Device");
            }
            Resnap();
        }

        void OnRecenter(XRInputSubsystem s) => StartCoroutine(ResnapNextFrame());
        IEnumerator ResnapNextFrame() { yield return null; Resnap(); }

        void Resnap()
        {
            var boundary = GetComponent<ZoneBoundary>();
            var area = boundary != null ? boundary.currentArea : null;
            if (area != null && RigTeleporter.Instance != null) RigTeleporter.Instance.SnapTo(area.transform);
        }

        void SetMode(string mode)
        {
            if (origin == null) return;
            var p = origin.GetType().GetProperty("RequestedTrackingOriginMode");
            if (p == null || !p.CanWrite) return;
            try { p.SetValue(origin, Enum.Parse(p.PropertyType, mode)); }
            catch (Exception e) { Debug.LogWarning("[Kawneer] Could not set tracking origin: " + e.Message); }
        }

        void OnDestroy()
        {
            foreach (var s in inputs) if (s != null) s.trackingOriginUpdated -= OnRecenter;
        }
    }
}
#endif
