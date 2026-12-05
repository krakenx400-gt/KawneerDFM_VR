#if KAWNEER_READY
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Kawneer.DFM.EditorTools
{
    /// <summary>Kawneer > Record POV Clips: plays through the app like a trainee and saves first-person frames
    /// next to the project (../_pov_frames) for the portfolio video.</summary>
    static class KawneerPOVMenu
    {
        [MenuItem("Kawneer/Record POV Clips (Play mode)", priority = 5)]
        static void Record()
        {
            if (!Application.isPlaying) { EditorUtility.DisplayDialog("Kawneer", "Press Play first (right after Play, while the welcome screen shows).", "OK"); return; }
            var root = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "..", "_pov_frames"));
            Directory.CreateDirectory(root);
            var go = new GameObject("POVRecorder");
            go.AddComponent<POVRecorder>().outRoot = root;
            Debug.Log("[Kawneer] Recording POV clips to " + root);
        }

        [MenuItem("Kawneer/Record Cinematic Takes (Play mode)", priority = 6)]
        static void RecordCine()
        {
            if (!Application.isPlaying) { EditorUtility.DisplayDialog("Kawneer", "Press Play first (right after Play, while the welcome screen shows).", "OK"); return; }
            var root = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "..", "_cine"));
            Directory.CreateDirectory(root);
            new GameObject("CineRecorder").AddComponent<CineRecorder>().outRoot = root;
            Debug.Log("[Kawneer] Recording cinematic takes to " + root);
        }
    }
}
#endif
