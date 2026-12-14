using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using FMODUnity;

namespace Joy.WaterGarden
{
    // Added through Tools > Water Garden > Set Up FMOD Audio in Current Scene.
    public sealed class GardenFmodAudio : MonoBehaviour
    {
        public Transform water, bamboo, ema, crow, temple;
        FadedVoice music;
        public bool musicEnabled = true;
        readonly List<FMOD.Studio.EventInstance> voices = new List<FMOD.Studio.EventInstance>();
        bool running;
        bool ready, footstepsPlaying;
        CharacterController walker;
        FMOD.Studio.EventInstance footsteps;
        IEnumerator Start()
        {
            running = true;
            while (!RuntimeManager.HaveAllBanksLoaded) yield return null;
            walker = FindAnyObjectByType<WaterGardenFirstPersonController>()?.GetComponent<CharacterController>();
            if (walker)
            {
                footsteps = RuntimeManager.CreateInstance("event:/Garden/FootstepsStone");
                voices.Add(footsteps);
            }
            ready = true;
            if (musicEnabled && temple) music = new FadedVoice("Music", temple, 2f, 2f, true);
            StartVoice("Wind", transform);
            if (water) StartVoice("Water", water);
            if (bamboo) StartCoroutine(Repeat("ShishiOdoshi", bamboo, 8f, 16f));
            if (crow) StartCoroutine(Repeat("Crow", crow, 20f, 40f));
            if (ema) StartCoroutine(Repeat("Ema", ema, 70f, 95f));
        }
        void Update()
        {
            music?.Tick();
            if (!ready || !walker || !footsteps.isValid()) return;
            Vector3 velocity = walker.velocity;
            velocity.y = 0;
            bool moving = walker.isGrounded && velocity.sqrMagnitude > 0.04f;
            footsteps.set3DAttributes(RuntimeUtils.To3DAttributes(walker.transform.position));
            if (moving)
            {
                footsteps.getPlaybackState(out var state);
                if (!footstepsPlaying || state == FMOD.Studio.PLAYBACK_STATE.STOPPED)
                    footsteps.start();
            }
            else if (footstepsPlaying) footsteps.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
            footstepsPlaying = moving;
        }
        void StartVoice(string name, Transform source)
        {
            var voice = RuntimeManager.CreateInstance("event:/Garden/" + name);
            voice.set3DAttributes(RuntimeUtils.To3DAttributes(source.position));
            voice.start();
            voices.Add(voice);
        }
        IEnumerator Repeat(string name, Transform source, float min, float max)
        {
            yield return new WaitForSeconds(Random.Range(2f, 6f));
            while (running && source)
            {
                RuntimeManager.PlayOneShot("event:/Garden/" + name, source.position);
                yield return new WaitForSeconds(Random.Range(min, max));
            }
        }
        void OnDestroy()
        {
            music?.Dispose();
            running = false;
            StopAllCoroutines();
            foreach (var voice in voices)
            {
                voice.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
                voice.release();
            }
        }
    }
}
