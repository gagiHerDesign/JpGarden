#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Joy.WaterGarden
{
    internal static class WaterGardenFirstPersonInstaller
    {
        private const string Menu = "Tools/Water Garden/Enable First Person in Current Scene";
        [MenuItem(Menu, true)]
        private static bool CanInstall() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem(Menu)]
        private static void Install()
        {
            if (PrefabStageUtility.GetCurrentPrefabStage() != null)
            {
                EditorUtility.DisplayDialog("Water Garden", "Exit Prefab Mode first.", "OK");
                return;
            }

            Scene scene = SceneManager.GetActiveScene();
            Transform garden = null;
            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.name == "Water Garden") { garden = root.transform; break; }

            if (garden == null)
            {
                EditorUtility.DisplayDialog("Water Garden", "Open the generated WaterGarden.unity scene first.", "OK");
                return;
            }

            if (garden.GetComponentInChildren<WaterGardenFirstPersonController>(true) != null)
            {
                EditorUtility.DisplayDialog("Water Garden", "This scene already has a first-person player. Press Play and click the Game view.", "OK");
                return;
            }

            Transform rig = garden.Find("06 Preview camera and lighting/Camera walk rig");
            if (rig == null)
            {
                EditorUtility.DisplayDialog("Water Garden", "The original Camera walk rig was not found. Open the generated, unmodified WaterGarden scene.", "OK");
                return;
            }
            Transform aim = rig.Find("Camera aim");
            if (aim == null || aim.GetComponent<Camera>() == null)
            {
                EditorUtility.DisplayDialog("Water Garden", "The original Camera aim was not found.", "OK");
                return;
            }

            // Convert only the existing camera, retaining its rendering/audio settings.
            // The Undo group makes the scene change reversible.
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Enable Water Garden First Person");
            try
            {
                Animation walk = rig.GetComponent<Animation>();
                if (walk != null) Undo.DestroyObjectImmediate(walk);

                Undo.RecordObject(rig.gameObject, "Rename player");
                rig.name = "Player - First Person";
                Undo.RecordObject(rig, "Position player");
                rig.localPosition = new Vector3(0f, 0.28f, -10.3f);
                rig.localRotation = Quaternion.identity;
                rig.localScale = Vector3.one;
                Undo.RecordObject(aim, "Position player camera");
                aim.localPosition = new Vector3(0f, 1.58f, 0f);
                aim.localRotation = Quaternion.identity;

                CharacterController motor = Undo.AddComponent<CharacterController>(rig.gameObject);
                motor.height = 1.75f;
                motor.radius = 0.28f;
                motor.center = new Vector3(0f, 0.875f, 0f);
                motor.stepOffset = 0.30f;
                motor.slopeLimit = 45f;
                motor.skinWidth = 0.035f;
                motor.minMoveDistance = 0f;

                var player = Undo.AddComponent<WaterGardenFirstPersonController>(rig.gameObject);
                player.view = aim;
                player.walkSpeed = 2.2f;
                player.fastWalkSpeed = 3.5f;
                player.mouseSensitivity = 0.12f;
                EditorUtility.SetDirty(motor);
                EditorUtility.SetDirty(player);
                EditorSceneManager.MarkSceneDirty(scene);
                Selection.activeGameObject = rig.gameObject;
                Undo.CollapseUndoOperations(group);
            }
            catch (System.Exception e)
            {
                Undo.RevertAllDownToGroup(group);
                Debug.LogException(e);
                EditorUtility.DisplayDialog("Water Garden", "First-person setup failed. Check the Console.", "OK");
                return;
            }
            EditorUtility.DisplayDialog("First person ready",
                "Save the scene (Cmd+S / Ctrl+S), press Play and click the Game view.\n\nWASD / arrows: move\nMouse: look around\nShift: fast walk\nR: reset position\nEsc: release cursor", "OK");
        }
    }
}
#endif
