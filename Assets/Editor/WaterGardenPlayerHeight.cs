#if UNITY_EDITOR
// Put this in Assets/Editor. Open the generated garden scene.
// Tools > Water Garden > Adjust Player Height
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Joy.WaterGarden
{
    internal static class WaterGardenPlayerHeight
    {
        private const string Menu = "Tools/Water Garden/Adjust Player Height";
        private const float BodyHeight = 1.00f;
        private const float EyeHeight = 0.95f;

        [MenuItem(Menu, true)]
        private static bool CanApply() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem(Menu)]
        private static void Apply()
        {
            if (PrefabStageUtility.GetCurrentPrefabStage() != null) return;
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded) return;

            Transform garden = null;
            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.name == "Water Garden") { garden = root.transform; break; }
            Transform player = garden == null ? null :
                garden.Find("06 Preview camera and lighting/Player - First Person");
            CharacterController motor = player == null ? null : player.GetComponent<CharacterController>();
            Transform aim = player == null ? null : player.Find("Camera aim");
            if (motor == null || aim == null || aim.GetComponent<Camera>() == null)
            {
                EditorUtility.DisplayDialog("Player height",
                    "Open WaterGarden and run Enable First Person in Current Scene before adjusting the height.", "OK");
                return;
            }

            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Lower first-person player height");
            Undo.RecordObjects(new Object[] { motor, aim }, "Lower player and camera");

            // Preserve the existing feet position when resizing the capsule.
            // In the original installer the bottom is exactly at player local Y=0.
            float feetY = motor.center.y - motor.height * 0.5f;
            Vector3 center = motor.center;
            motor.height = BodyHeight;
            center.y = feetY + BodyHeight * 0.5f;
            motor.center = center;

            // Keep player width, movement speed, path collision and camera rotation unchanged.
            Vector3 eye = aim.localPosition;
            eye.y = feetY + EyeHeight;
            aim.localPosition = eye;
            EditorUtility.SetDirty(motor);
            EditorUtility.SetDirty(aim);
            EditorSceneManager.MarkSceneDirty(scene);
            Undo.CollapseUndoOperations(group);
            Selection.activeGameObject = player.gameObject;
            EditorUtility.DisplayDialog("Player height adjusted",
                "Body height: 1.00 m. Camera eye height: 0.95 m. Save (Cmd+S), then enter Play Mode.", "OK");
        }
    }
}
#endif
