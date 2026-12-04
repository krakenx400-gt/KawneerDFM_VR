#if KAWNEER_READY
using UnityEngine;

namespace Kawneer.DFM
{
    /// <summary>Sits on the XR Interaction Toolkit simulator. The simulator only runs in the Unity Editor when no real headset
    /// is connected: it is removed from Quest builds and switched off when Quest Link / a headset is active.</summary>
    [DefaultExecutionOrder(-10000)]
    public class XRSimulatorGuard : MonoBehaviour
    {
        void Awake()
        {
#if !UNITY_EDITOR
            gameObject.SetActive(false);
            Destroy(gameObject);
            RemoveSimulatedDevices();
#else
            if (HeadsetActive())
            {
                Debug.Log("[Kawneer] Headset detected - XR simulator disabled.");
                gameObject.SetActive(false);
            }
            else Debug.Log("[Kawneer] No headset - using the XR simulator. See README_KAWNEER.md for the simulator controls.");
#endif
        }

        /// <summary>Removes any fake headset/controllers the simulator may have registered, so the real Quest pose drives the camera.</summary>
        public static void RemoveSimulatedDevices()
        {
            var devs = UnityEngine.InputSystem.InputSystem.devices;
            for (int i = devs.Count - 1; i >= 0; i--)
            {
                var d = devs[i];
                if (d != null && d.layout != null && d.layout.IndexOf("Simulated", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    UnityEngine.InputSystem.InputSystem.RemoveDevice(d);
            }
        }

        static bool HeadsetActive()
        {
            var displays = new System.Collections.Generic.List<UnityEngine.XR.XRDisplaySubsystem>();
            SubsystemManager.GetSubsystems(displays);
            foreach (var d in displays) if (d.running) return true;
            return UnityEngine.XR.XRSettings.isDeviceActive;
        }
    }
}
#endif
