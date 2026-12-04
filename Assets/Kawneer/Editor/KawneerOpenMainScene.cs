using UnityEditor;
using UnityEditor.SceneManagement;

namespace Kawneer.DFM.EditorTools
{
    /// <summary>On a fresh download (no Library folder yet) Unity opens an empty "Untitled" scene, which just looks grey.
    /// This opens the Kawneer training scene automatically whenever the editor starts on an empty, unsaved scene.</summary>
    [InitializeOnLoad]
    static class KawneerOpenMainScene
    {
        const string ScenePath = "Assets/Kawneer/Scenes/KawneerDFM.unity";
        const string SessionKey = "Kawneer.OpenMainScene.Done";

        static KawneerOpenMainScene()
        {
            if (SessionState.GetBool(SessionKey, false)) return;
            EditorApplication.delayCall += TryOpen;
        }

        static void TryOpen()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
            { EditorApplication.delayCall += TryOpen; return; }
            SessionState.SetBool(SessionKey, true);

            var active = EditorSceneManager.GetActiveScene();
            bool emptyUntitled = string.IsNullOrEmpty(active.path) && !active.isDirty && EditorSceneManager.sceneCount == 1;
            if (!emptyUntitled) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null) return;
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            UnityEngine.Debug.Log("[Kawneer] Opened the training scene: " + ScenePath);
        }
    }
}
