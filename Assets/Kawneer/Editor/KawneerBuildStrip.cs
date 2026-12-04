#if KAWNEER_READY
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Kawneer.DFM.EditorTools
{
    /// <summary>Removes the XR Interaction Simulator from the scene while building the player (Quest), so its fake
    /// headset can never take over the camera on the device. The scene file itself is not changed.</summary>
    public class KawneerBuildStrip : IProcessSceneWithReport
    {
        public int callbackOrder => 0;

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (!BuildPipeline.isBuildingPlayer) return;
            int n = 0;
            foreach (var g in Object.FindObjectsByType<XRSimulatorGuard>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            { Object.DestroyImmediate(g.gameObject); n++; }
            foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (mb == null) continue;
                var ns = mb.GetType().Namespace ?? "";
                if (ns.EndsWith(".Inputs.Simulation") && mb.GetComponentInParent<Transform>() != null && mb.gameObject.scene == scene)
                { Object.DestroyImmediate(mb.gameObject); n++; }
            }
            if (n > 0) Debug.Log("[Kawneer] Build: removed the XR simulator from " + scene.name + " (" + n + ").");
        }
    }
}
#endif
