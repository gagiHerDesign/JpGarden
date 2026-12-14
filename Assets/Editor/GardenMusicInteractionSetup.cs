using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace Joy.WaterGarden
{
    public static class GardenMusicInteractionSetup
    {
        [MenuItem("Tools/Water Garden/Set Up Musical Stones and Temple")]
        public static void Setup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var garden = GameObject.Find("Water Garden");
            var audio = UnityEngine.Object.FindAnyObjectByType<GardenFmodAudio>();
            if (!garden || !audio) throw new InvalidOperationException("Open the WaterGarden scene with Garden FMOD Audio first.");
            Transform Find(string name) => garden.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
            var pavilion = Find("Golden waterside pavilion (scenery only)");
            var torii = Find("02 Vermilion torii");
            if (!pavilion || !torii) throw new InvalidOperationException("Temple or torii not found.");
            var source = pavilion.Find("Temple music source");
            if (!source)
            {
                var go = new GameObject("Temple music source");
                Undo.RegisterCreatedObjectUndo(go, "Create temple music source");
                go.transform.SetParent(pavilion, false);go.transform.localPosition = new Vector3(0, 2, 0);source = go.transform;
            }
            Undo.RecordObject(audio, "Set temple music direction");audio.temple = source;
            var interactions = audio.GetComponent<GardenMusicInteractions>();
            if (!interactions) interactions = Undo.AddComponent<GardenMusicInteractions>(audio.gameObject);
            Undo.RecordObject(interactions, "Configure musical stepping stones");
            interactions.temple = source;interactions.torii = torii;
            var numbers = new[]{8,10,13,15,17};
            var names = new[]{"MainPart1","Harp","KotoC4","MainPart2","KotoG4"};
            interactions.cues = numbers.Select((n,i) => new GardenMusicInteractions.StoneCue {
                stone = Find("Stepping stone " + n), eventName = names[i], atGate = false,
                choir = i==0 || i==3, fadeIn = i==0 || i==3 ? 0.5f : 0.02f,
                fadeOut = i==0 || i==3 ? 1f : 0.3f
            }).ToArray();
            if (interactions.cues.Any(c=>!c.stone || !c.stone.GetComponent<Collider>()))
                throw new InvalidOperationException("A selected musical stone is missing its collider.");
            var turn = audio.GetComponent<GardenToriiTurnEffect>();
            if (!turn) turn = Undo.AddComponent<GardenToriiTurnEffect>(audio.gameObject);
            Undo.RecordObject(turn, "Configure torii turn effect");
            turn.torii = torii;
            turn.waterRenderers = garden.GetComponentsInChildren<Renderer>(true)
                .Where(r => r.name == "Pond" || r.name == "Basin water" || r.name == "Water accent").ToArray();
            EditorUtility.SetDirty(turn);
            GardenFmodSetup.ConfigureLink();
            EditorUtility.SetDirty(audio);EditorUtility.SetDirty(interactions);
            EditorSceneManager.MarkSceneDirty(audio.gameObject.scene);
            EditorSceneManager.SaveScene(audio.gameObject.scene);
            Selection.activeGameObject = audio.gameObject;
            Debug.Log("Garden music ready: MainPart1=8, Harp=10, KotoC4=13, MainPart2=15, KotoG4=17. Temple source="+source.position);
        }
    }
}
