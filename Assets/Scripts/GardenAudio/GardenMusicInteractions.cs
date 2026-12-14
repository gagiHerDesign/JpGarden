using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using FMODUnity;

namespace Joy.WaterGarden
{
    public sealed class GardenMusicInteractions : MonoBehaviour
    {
        [Serializable] public sealed class StoneCue
        {
            public Transform stone;
            public string eventName;
            public bool choir;
            public bool atGate;
            public float fadeIn = 0.04f, fadeOut = 0.3f;
        }
        public Transform temple, torii;
        public StoneCue[] cues = Array.Empty<StoneCue>();
        public bool logTriggers;
        readonly HashSet<Transform> busy = new HashSet<Transform>();
        readonly HashSet<Transform> occupied = new HashSet<Transform>();
        readonly Dictionary<FadedVoice, Transform> owners = new Dictionary<FadedVoice, Transform>();
        int triggerCount;
        readonly Queue<StoneCue> choirQueue = new Queue<StoneCue>();
        readonly List<FadedVoice> voices = new List<FadedVoice>();
        CharacterController walker;
        bool ready, choirBusy;
        public bool Ready => ready;
        public int QueuedChoirs => choirQueue.Count;
        public int TriggeredCount => triggerCount;
        public FMOD.Studio.EventInstance CurrentChoir { get; private set; }
        public string CurrentChoirName { get; private set; }
        public int ActiveVoiceCount => voices.Count;
        IEnumerator Start()
        {
            while (!RuntimeManager.HaveAllBanksLoaded) yield return null;
            walker = FindAnyObjectByType<WaterGardenFirstPersonController>()?.GetComponent<CharacterController>();
            ready = true;
        }
        void Update()
        {
            for (int i = voices.Count - 1; i >= 0; --i)
                if (!voices[i].Tick())
                {
                    var v = voices[i];
                    if (owners.TryGetValue(v, out var stone)) { busy.Remove(stone); owners.Remove(v); }
                    v.Dispose(); voices.RemoveAt(i);
                }
            if (!ready || !walker) return;
            if (!walker.isGrounded) { occupied.Clear(); return; }
            // Test the player's feet, not their forward reach or capsule sides.
            Vector3 feet = walker.bounds.center;
            feet.y = walker.bounds.min.y;
            foreach (var cue in cues)
            {
                if (!cue.stone || !cue.stone.gameObject.activeInHierarchy) continue;
                var surface = cue.stone.GetComponent<Collider>();
                if (!surface || !surface.enabled) continue;
                Bounds b = surface.bounds;
                bool standing = feet.x >= b.min.x && feet.x <= b.max.x && feet.z >= b.min.z && feet.z <= b.max.z
                    && Mathf.Abs(feet.y - b.max.y) < 0.35f;
                if (standing) { if (occupied.Add(cue.stone)) TryTrigger(cue.stone); }
                else occupied.Remove(cue.stone);
            }
        }
        public bool TryTrigger(Transform stone)
        {
            if (!ready || !stone || busy.Contains(stone)) return false;
            var cue = Array.Find(cues, x => x.stone == stone);
            if (cue == null) return false;
            Transform source = cue.atGate ? torii : temple;
            if (!source) { Debug.LogError("Garden music needs its temple/gate source.", this); return false; }
            busy.Add(stone);
            triggerCount++;
            if (logTriggers) Debug.Log("Garden cue: " + cue.eventName + " from " + stone.name);
            if (cue.choir)
            {
                choirQueue.Enqueue(cue);
                if (!choirBusy) StartCoroutine(PlayChoirs());
            }
            else Play(cue);
            return true;
        }
        FadedVoice Play(StoneCue cue)
        {
            var v = new FadedVoice(cue.eventName, cue.atGate ? torii : temple, cue.fadeIn, cue.fadeOut, false);
            voices.Add(v);
            owners[v] = cue.stone;
            return v;
        }
        IEnumerator PlayChoirs()
        {
            choirBusy = true;
            while (choirQueue.Count > 0)
            {
                var cue = choirQueue.Dequeue();
                var v = Play(cue);
                CurrentChoir = v.Instance;
                CurrentChoirName = cue.eventName;
                // Leaving a stone never stops a phrase. Only natural completion advances the queue.
                yield return null;
                while (!v.Finished) yield return null;
            }
            CurrentChoirName = null;
            CurrentChoir = default;
            choirBusy = false;
        }
        void OnDestroy()
        {
            StopAllCoroutines();
            foreach (var v in voices) v.Dispose();
            voices.Clear();
        }
    }

    // Gain ramps multiply the authored FMOD volume without changing pitch or note duration.
    internal sealed class FadedVoice
    {
        public FMOD.Studio.EventInstance Instance { get; private set; }
        public bool Finished { get; private set; }
        readonly Transform source;
        readonly float fadeIn, fadeOut;
        readonly bool loop;
        readonly int length;
        float age;
        bool disposed;
        public FadedVoice(string eventName, Transform source, float fadeIn, float fadeOut, bool loop)
        {
            this.source = source; this.fadeIn = fadeIn; this.fadeOut = fadeOut; this.loop = loop;
            Instance = RuntimeManager.CreateInstance("event:/Garden/" + eventName);
            Instance.getDescription(out var description);
            description.getLength(out length);
            Instance.set3DAttributes(RuntimeUtils.To3DAttributes(source.position));
            Instance.setVolume(0);
            Instance.start();
        }
        public bool Tick()
        {
            if (disposed || !Instance.isValid()) { Finished = true; return false; }
            age += Time.unscaledDeltaTime;
            Instance.getPlaybackState(out var state);
            if (age > 0.15f && state == FMOD.Studio.PLAYBACK_STATE.STOPPED)
            { Finished = true; return false; }
            Instance.getTimelinePosition(out int position);
            float elapsed = position / 1000f;
            float remaining = Mathf.Max(0, length / 1000f - elapsed);
            float gain = Mathf.Min(fadeIn > 0 ? Mathf.Clamp01(elapsed / fadeIn) : 1,
                fadeOut > 0 ? Mathf.Clamp01(remaining / fadeOut) : 1);
            if (!loop && length <= 0) gain = Mathf.Clamp01(age / Mathf.Max(0.01f, fadeIn));
            Instance.setVolume(gain);
            if (source) Instance.set3DAttributes(RuntimeUtils.To3DAttributes(source.position));
            return true;
        }
        public void Dispose()
        {
            if (disposed) return;
            disposed = true; Finished = true;
            if (Instance.isValid()) { Instance.stop(FMOD.Studio.STOP_MODE.IMMEDIATE); Instance.release(); }
        }
    }
}
