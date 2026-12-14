using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using FMODUnity;
using UnityEngine.UI;
namespace Joy.WaterGarden
{
    public sealed class GardenToriiTurnEffect : MonoBehaviour
    {
        public Transform torii;
        public Renderer[] waterRenderers;
        public float transitionSeconds = 1.5f;
        public Color redWater = new Color(0.65f,0.015f,0.025f,1);
        public bool HasCrossed { get; private set; }
        public bool Triggered { get; private set; }
        public bool Transformed { get; private set; }
        public bool WhiteoutComplete { get; private set; }
        public float WhiteoutAlpha { get; private set; }
        public float whiteoutSeconds = 2.5f;
        GameObject whiteoutCanvas;
        FMOD.Studio.Bus endingBus;
        float originalFmodVolume, originalUnityVolume;
        bool originalFmodMute, originalRuntimeMute, capturedAudio;
        public bool TaikoStarted { get; private set; }
        public FMOD.Studio.EventInstance Taiko => taiko != null ? taiko.Instance : default;
        Transform player, view;
        Camera cameraView;
        Vector3 previous;
        float lookTime;
        bool initialized;
        FadedVoice taiko;
        readonly List<Material> copies = new List<Material>();
        readonly Dictionary<Renderer,Material[]> originals = new Dictionary<Renderer,Material[]>();
        Material oldSky;
        Color oldBackground, oldFog, oldAmbient;
        CameraClearFlags oldClear;
        void Start()
        {
            var controller = FindAnyObjectByType<WaterGardenFirstPersonController>();
            if (!controller || !torii) { enabled = false; return; }
            player = controller.transform;view = controller.view;
            cameraView = view.GetComponent<Camera>();
            if (!cameraView) cameraView = view.GetComponentInChildren<Camera>();
            previous = torii.InverseTransformPoint(player.position); initialized = true;
        }
        void Update()
        {
            taiko?.Tick();
            if (!initialized || Triggered) return;
            Vector3 current = torii.InverseTransformPoint(player.position);
            if (!HasCrossed && previous.z < 0 && current.z >= 0)
            {
                float u = -previous.z / (current.z - previous.z);
                Vector3 crossing = Vector3.Lerp(previous,current,u);
                if (Mathf.Abs(crossing.x) < 2.2f && crossing.y > -0.5f && crossing.y < 4f) HasCrossed = true;
            }
            previous = current;
            Vector3 towardGate = torii.position + Vector3.up*1.5f - view.position;
            bool lookingBack = HasCrossed && current.z > 0.7f
                && Vector3.Dot(view.forward,towardGate.normalized) > 0.75f;
            lookTime = lookingBack ? lookTime + Time.deltaTime : 0;
            if (lookTime >= 0.25f) { Triggered = true;StartCoroutine(TransformGarden()); }
        }
        IEnumerator TransformGarden()
        {
            oldSky=RenderSettings.skybox;oldFog=RenderSettings.fogColor;oldAmbient=RenderSettings.ambientLight;
            if(cameraView){oldBackground=cameraView.backgroundColor;oldClear=cameraView.clearFlags;cameraView.clearFlags=CameraClearFlags.SolidColor;}
            var starts=new List<Color>();
            foreach(var r in waterRenderers)
            {
                if(!r)continue;
                originals[r]=r.sharedMaterials;
                var mats=r.materials;
                foreach(var m in mats)
                {
                    copies.Add(m);
                    starts.Add(m.HasProperty("_BaseColor")?m.GetColor("_BaseColor"):m.color);
                }
            }
            RenderSettings.skybox=null;
            float elapsed=0;
            do
            {
                elapsed+=Time.deltaTime;float t=Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/Mathf.Max(.01f,transitionSeconds)));
                for(int i=0;i<copies.Count;i++)
                {
                    Color color=Color.Lerp(starts[i],redWater,t);
                    if(copies[i].HasProperty("_BaseColor"))copies[i].SetColor("_BaseColor",color);
                    if(copies[i].HasProperty("_Color"))copies[i].SetColor("_Color",color);
                }
                if(cameraView)cameraView.backgroundColor=Color.Lerp(oldBackground,Color.black,t);
                RenderSettings.fogColor=Color.Lerp(oldFog,Color.black,t);
                RenderSettings.ambientLight=Color.Lerp(oldAmbient,new Color(.06f,.015f,.015f),t);
                yield return null;
            }while(elapsed<transitionSeconds);
            Transformed=true;
            while(!RuntimeManager.HaveAllBanksLoaded)yield return null;
            taiko=new FadedVoice("Taiko",torii,.02f,.4f,false);TaikoStarted=true;
            // Wait for the actual FMOD event to stop, not a hard-coded clip timer.
            yield return null;
            while(!taiko.Finished)yield return null;
            yield return FadeToWhite();
        }
        IEnumerator FadeToWhite()
        {
            endingBus=RuntimeManager.GetBus("bus:/");
            endingBus.getVolume(out originalFmodVolume);
            endingBus.getMute(out originalFmodMute);
            originalRuntimeMute=RuntimeManager.IsMuted;
            originalUnityVolume=AudioListener.volume;
            capturedAudio=true;
            whiteoutCanvas=new GameObject("White ending",typeof(Canvas),typeof(CanvasScaler));
            whiteoutCanvas.transform.SetParent(transform,false);
            var canvas=whiteoutCanvas.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=32767;
            var panel=new GameObject("White fade",typeof(RectTransform),typeof(Image));panel.transform.SetParent(whiteoutCanvas.transform,false);
            var rect=panel.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
            var image=panel.GetComponent<Image>();image.raycastTarget=false;image.color=new Color(1,1,1,0);
            float t=0;
            while(t<whiteoutSeconds){t+=Time.unscaledDeltaTime;WhiteoutAlpha=Mathf.SmoothStep(0,1,Mathf.Clamp01(t/Mathf.Max(.01f,whiteoutSeconds)));image.color=new Color(1,1,1,WhiteoutAlpha);FadeAllAudio(1-WhiteoutAlpha);yield return null;}
            WhiteoutAlpha=1;image.color=Color.white;
            FadeAllAudio(0);
            RuntimeManager.MuteAllEvents(true);
            endingBus.stopAllEvents(FMOD.Studio.STOP_MODE.IMMEDIATE);
            WhiteoutComplete=true;
        }
        void FadeAllAudio(float gain)
        {
            if(endingBus.isValid())endingBus.setVolume(originalFmodVolume*Mathf.Clamp01(gain));
            AudioListener.volume=originalUnityVolume*Mathf.Clamp01(gain);
        }
        void OnDestroy()
        {
            StopAllCoroutines();taiko?.Dispose();
            if(whiteoutCanvas)Destroy(whiteoutCanvas);
            // Restore shared mixer state so replaying or changing scenes is not left muted.
            if(capturedAudio)
            {
                AudioListener.volume=originalUnityVolume;
                if(RuntimeManager.IsInitialized && endingBus.isValid())
                {endingBus.setVolume(originalFmodVolume);RuntimeManager.MuteAllEvents(originalRuntimeMute);endingBus.setMute(originalFmodMute);}
            }
            if(Triggered)
            {
                RenderSettings.skybox=oldSky;RenderSettings.fogColor=oldFog;RenderSettings.ambientLight=oldAmbient;
                if(cameraView){cameraView.backgroundColor=oldBackground;cameraView.clearFlags=oldClear;}
                foreach(var pair in originals)if(pair.Key)pair.Key.sharedMaterials=pair.Value;
                foreach(var m in copies)if(m)Destroy(m);
            }
        }
    }
}
