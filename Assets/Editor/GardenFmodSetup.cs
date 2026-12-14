using UnityEditor;
using UnityEngine;
using UnityEditor.SceneManagement;
namespace Joy.WaterGarden
{
    public static class GardenFmodSetup
    {
        [MenuItem("Tools/Water Garden/Link FMOD 2.03 Project")]
        public static void ConfigureLink()
        {
            var settings = FMODUnity.Settings.Instance;
            settings.HasSourceProject = true;
            settings.HasPlatforms = true;
            settings.SourceProjectPath = "/Users/joy/projects/FMOD_JpGarden/JpGarden203/JpGarden203.fspro";
            settings.SourceBankPath = "/Users/joy/projects/FMOD_JpGarden/JpGarden203/Build";
            settings.AutomaticEventLoading = true;
            settings.HideSetupWizard = true;
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            FMODUnity.EventManager.RefreshBanks();
            Debug.Log("Garden FMOD 2.03 project linked.");
        }
        [MenuItem("Tools/Water Garden/Set Up FMOD Audio in Current Scene")]
        public static void Setup()
        {
            ConfigureLink();
            if (Object.FindAnyObjectByType<GardenFmodAudio>()) { Debug.Log("Garden audio already exists."); return; }
            var garden = GameObject.Find("Water Garden");
            if (!garden) { Debug.LogError("Open your WaterGarden scene first."); return; }
            Camera cam = Camera.main;
            if (!cam) { Debug.LogError("A MainCamera is required."); return; }
            if (!cam.GetComponent<FMODUnity.StudioListener>()) Undo.AddComponent<FMODUnity.StudioListener>(cam.gameObject);
            var go = new GameObject("Garden FMOD Audio");
            Undo.RegisterCreatedObjectUndo(go, "Set up garden audio");
            go.transform.SetParent(garden.transform, false);
            var audio = Undo.AddComponent<GardenFmodAudio>(go);
            foreach (var t in garden.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Pond") audio.water = t;
                if (t.name == "Bamboo tipping tube") audio.bamboo = t;
                if (t.name == "Ema rack") audio.ema = t;
            }
            var crow = new GameObject("Crow sound position - move near trees");
            Undo.RegisterCreatedObjectUndo(crow, "Create crow sound position");
            crow.transform.SetParent(go.transform, false);crow.transform.localPosition = new Vector3(0, 5, 8);audio.crow = crow.transform;
            EditorSceneManager.MarkSceneDirty(go.scene);
            Selection.activeGameObject = go;
            Debug.Log("Garden FMOD audio configured. Review source positions, then save the scene. Recorded footsteps play while the first-person controller moves.");
        }
    }
}
