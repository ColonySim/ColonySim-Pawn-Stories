using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PawnStories.Editor
{
    internal static class PrototypeSceneMenu
    {
        const string Sample = "Assets/Scenes/SampleScene.unity";
        const string StartupChecked = "PawnStories.StartupSceneChecked";

        [InitializeOnLoadMethod]
        static void OnEditorLoad()
        {
            if (!Application.isBatchMode) EditorApplication.delayCall += CheckInitialScene;
        }

        static void CheckInitialScene()
        {
            if (SessionState.GetBool(StartupChecked, false) || EditorApplication.isPlayingOrWillChangePlaymode) return;
            SessionState.SetBool(StartupChecked, true);
            var scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded || EditorSceneManager.IsPreviewScene(scene)) return;
            if (scene.path == Sample || (scene.path.Length == 0 && !scene.isDirty && SceneManager.sceneCount == 1))
                OpenPrototype();
        }

        [MenuItem("Tools/Pawn Stories/Открыть сцену и выбрать корень")]
        public static void OpenPrototype()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var scene = SceneManager.GetSceneByPath(Sample);
            if (!scene.isLoaded)
                scene = EditorSceneManager.OpenScene(Sample, OpenSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            SelectOrCreateRoot(scene);
        }

        [MenuItem("GameObject/Pawn Stories/Корень с модулями", false, 10)]
        static void CreateInActiveScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            SelectOrCreateRoot(SceneManager.GetActiveScene());
        }

        static void SelectOrCreateRoot(Scene scene)
        {
            foreach (var obj in scene.GetRootGameObjects())
            {
                var existing = obj.GetComponentInChildren<PawnStoriesRoot>(true);
                if (!existing) continue;
                Selection.activeGameObject = existing.gameObject;
                EditorGUIUtility.PingObject(existing.gameObject);
                return;
            }

            var root = new GameObject("Pawn Stories Root");
            SceneManager.MoveGameObjectToScene(root, scene);
            Undo.RegisterCreatedObjectUndo(root, "Create Pawn Stories Root");
            Undo.AddComponent<PawnStoriesRoot>(root);
            Undo.AddComponent<SharedWorldModule>(root);
            Undo.AddComponent<PopulationGroupModule>(root);
            Undo.AddComponent<PawnBehaviorModule>(root);
            Undo.AddComponent<CityModule>(root);
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = root;
            EditorGUIUtility.PingObject(root);
        }
    }
}
