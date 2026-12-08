using UnityEditor;
using UnityEditor.SceneManagement;

namespace SkiBall.EditorTools
{
    /// <summary>When the editor opens on an empty untitled scene, open the Ski Ball scene instead (once per session).</summary>
    [InitializeOnLoad]
    static class OpenSkiBallSceneOnLoad
    {
        static OpenSkiBallSceneOnLoad()
        {
            if (SessionState.GetBool("SkiBallSceneOpened", false)) return;
            EditorApplication.delayCall += () =>
            {
                SessionState.SetBool("SkiBallSceneOpened", true);
                var active = EditorSceneManager.GetActiveScene();
                if (!string.IsNullOrEmpty(active.path) || EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(SkiBallProjectSetup.ScenePath) == null) return;
                EditorSceneManager.OpenScene(SkiBallProjectSetup.ScenePath);
            };
        }
    }
}
