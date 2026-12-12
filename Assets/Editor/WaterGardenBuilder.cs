#if UNITY_EDITOR
// Place this file in Assets/Editor. Run Tools > Water Garden > Create Demo Scene.
// No packages or FMOD required. Creates a new, uniquely named scene.
// Revision 3: use Single mode; no SetActiveScene calls.
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Joy.WaterGarden
{
    internal static class WaterGardenBuilder
    {
        private const string Menu = "Tools/Water Garden/Create Demo Scene";

        [MenuItem(Menu, true)]
        private static bool CanBuild() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem(Menu)]
        private static void Build()
        {
            // Single mode closes the open scenes. Ask about unsaved work first.
            if (PrefabStageUtility.GetCurrentPrefabStage() != null)
            {
                EditorUtility.DisplayDialog("Water Garden", "Exit Prefab Mode using the back arrow in the Hierarchy, then run this command again.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Scene garden = default(Scene);
            string folder = null;
            string scenePath = null;
            try
            {
                string wanted = AssetDatabase.GenerateUniqueAssetPath("Assets/WaterGardenDemo");
                string guid = AssetDatabase.CreateFolder("Assets", System.IO.Path.GetFileName(wanted));
                folder = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(folder))
                    throw new InvalidOperationException("Could not create a new WaterGardenDemo folder.");

                garden = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                if (!garden.IsValid() || !garden.isLoaded)
                    throw new InvalidOperationException("Unity could not create the new garden scene.");

                var root = new GameObject("Water Garden").transform;
                // Ensure the complete garden hierarchy belongs to the new scene.
                if (root.gameObject.scene != garden)
                    SceneManager.MoveGameObjectToScene(root.gameObject, garden);
                var water = Paint(folder, "Pond - deep jade", 0x246B67, true);
                var aqua = Paint(folder, "Pond - ripples", 0x559F8A, true);
                var ground = Paint(folder, "Ground - moss", 0x455B45);
                var stone = Paint(folder, "Stone - basalt", 0x768078);
                var red = Paint(folder, "Torii - vermilion", 0xC1422E);
                var dark = Paint(folder, "Wood - charcoal", 0x382C2A);
                var bamboo = Paint(folder, "Bamboo - reed green", 0x849447);
                var olive = Paint(folder, "Leaves - olive", 0x657D4B);
                var pine = Paint(folder, "Leaves - pine", 0x264B42);
                var brass = Paint(folder, "Chimes - warm brass", 0xD6AA53);
                var paper = Paint(folder, "Paper - warm cream", 0xFFE1A4, true);

                var pond = Group(root, "01 Pond and stepping stones");
                Box(pond, "Ground", V(0,-0.49f,1), V(34,0.8f,40), ground);
                Box(pond, "Pond", V(0,-0.055f,0.6f), V(12,0.10f,19.6f), water);
                for (int i = 0; i < 22; i++)
                {
                    float z = -10.3f + i * 0.91f;
                    float x = 0.36f * Mathf.Sin((z + 4) * 0.36f);
                    var step = Make(pond, PrimitiveType.Cylinder, "Stepping stone " + (i+1),
                        V(x,0.045f,z), V(1.55f + 0.16f*Mathf.Sin(i*2.1f),0.12f,0.80f), stone);
                    step.localRotation = Quaternion.Euler(0, (i%5-2)*5f, 0);
                }

                var gate = Group(root, "02 Vermilion torii");
                gate.localPosition = V(0,0,-5.25f);
                foreach (float x in new[] { -1.25f, 1.25f })
                {
                    Cylinder(gate, "Stone base", V(x,0.10f,0), 0.49f, 0.30f, stone);
                    Beam(gate, "Vermilion pillar", V(x,0.19f,0), V(x*0.91f,2.98f,0), 0.28f, red);
                    Cylinder(gate, "Dark foot", V(x,0.38f,0), 0.31f, 0.43f, dark);
                }
                Box(gate, "Lower crossbeam", V(0,2.44f,0), V(3.46f,0.21f,0.24f), red);
                Box(gate, "Center plaque", V(0,2.76f,0), V(0.32f,0.52f,0.23f), red);
                Box(gate, "Upper lintel", V(0,3.09f,0), V(3.62f,0.26f,0.40f), red);
                Box(gate, "Dark top cap", V(0,3.28f,0), V(3.85f,0.17f,0.53f), dark);
                Box(gate, "Left upturned end", V(-1.99f,3.31f,0), V(0.55f,0.16f,0.53f), dark)
                    .localRotation = Quaternion.Euler(0,0,-10);
                Box(gate, "Right upturned end", V(1.99f,3.31f,0), V(0.55f,0.16f,0.53f), dark)
                    .localRotation = Quaternion.Euler(0,0,10);

                var knock = Group(root, "03 Bamboo listening spot");
                knock.localPosition = V(-2.4f,0,-1.15f);
                Box(knock, "Island", V(0,0.04f,0), V(2.13f,0.23f,2.04f), stone);
                Cylinder(knock, "Support", V(0,0.51f,0), 0.14f, 0.80f, dark);
                Beam(knock, "Bamboo tipping tube", V(-0.72f,0.63f,0), V(0.49f,1.04f,0), 0.24f, bamboo);
                Beam(knock, "Bamboo bands", V(-0.23f,0.80f,0), V(-0.16f,0.83f,0), 0.255f, olive);
                Cylinder(knock, "Basin rim", V(-0.53f,0.25f,0), 0.70f, 0.28f, dark);
                Cylinder(knock, "Basin water", V(-0.53f,0.395f,0), 0.57f, 0.018f, aqua);
                Cylinder(knock, "Strike stone", V(0.53f,0.31f,0), 0.49f, 0.27f, stone);
                for (int i = 0; i < 4; i++)
                {
                    float x = -0.88f + i*0.21f;
                    float z = 0.72f + 0.12f*(i%2);
                    float h = 1.0f + 0.25f*i;
                    Beam(knock,"Bamboo stalk", V(x,0.14f,z), V(x+0.13f,h,z), 0.085f, bamboo);
                    Blob(knock,"Bamboo leaves", V(x+0.25f,h-0.17f,z), V(0.55f,0.14f,0.28f), olive);
                }

                var chime = Group(root, "04 Wind chime listening spot");
                chime.localPosition = V(2.25f,0,4.6f);
                Box(chime,"Island", V(0,0.04f,0), V(2.05f,0.23f,1.95f), stone);
                Cylinder(chime,"Hanging post", V(0.64f,1.13f,0.28f), 0.15f,2.05f,dark);
                Beam(chime,"Crossbar", V(0.67f,2.10f,0.28f), V(-0.58f,2.10f,0.28f),0.13f,dark);
                Cylinder(chime,"Suspension line", V(-0.35f,1.96f,0.28f),0.014f,0.30f,dark);
                Cylinder(chime,"Chime cap", V(-0.35f,1.80f,0.28f),0.46f,0.10f,brass);
                for (int i=0;i<5;i++)
                {
                    float theta=i*2*Mathf.PI/5;
                    float h=0.23f+0.065f*i;
                    Cylinder(chime,"Chime tube " + (i+1), V(-0.35f+0.16f*Mathf.Cos(theta),
                        1.73f-h/2,0.28f+0.16f*Mathf.Sin(theta)),0.044f,h,brass);
                }
                Cylinder(chime,"Tail cord", V(-0.35f,1.43f,0.28f),0.015f,0.62f,dark);
                Box(chime,"Paper tail", V(-0.35f,1.11f,0.28f),V(0.12f,0.30f,0.023f),paper)
                    .localRotation=Quaternion.Euler(0,-20,-8);

                var banks = Group(root,"05 Lanterns, water details and trees");
                foreach (Vector3 p in new[] { V(-1.9f,0,-7.6f), V(1.9f,0,-7.6f),
                    V(-1.55f,0,2.8f), V(1.64f,0,7.7f) })
                {
                    var lantern = Group(banks,"Stone lantern");
                    lantern.localPosition = p;
                    Cylinder(lantern,"Foot",V(0,0.09f,0),0.49f,0.28f,stone);
                    Cylinder(lantern,"Post",V(0,0.43f,0),0.18f,0.53f,stone);
                    Box(lantern,"Lantern panel",V(0,0.76f,0),V(0.29f,0.28f,0.29f),paper);
                    Cylinder(lantern,"Roof",V(0,0.98f,0),0.52f,0.16f,dark);
                }
                var rng=new System.Random(412);
                for (int i=0;i<30;i++)
                {
                    float side=i%2==0 ? -1f : 1f;
                    float x=side*(2.95f+(float)rng.NextDouble()*2.5f);
                    float z=-8.5f+(float)rng.NextDouble()*17;
                    if ((side<0 && Mathf.Abs(z+1.15f)<1.2f && Mathf.Abs(x)<3.7f)
                        || (side>0 && Mathf.Abs(z-4.6f)<1.2f && x<3.6f)) continue;
                    var drift= Cylinder(banks,"Water accent",V(x,0.01f,z),0.55f,0.014f,i%3==0 ? olive : aqua);
                    drift.localScale=V(0.35f+0.64f*(float)rng.NextDouble(),0.007f,0.075f+0.17f*(float)rng.NextDouble());
                    drift.localRotation=Quaternion.Euler(0,side*8,0);
                }
                for(int i=0;i<18;i++)
                {
                    float x=i<12 ? (i%2==0 ? -1f:1f)*(6.7f+(float)rng.NextDouble()*2) : (i-14.5f)*2.35f;
                    float z=i<12 ? -7+(i/2)*3.32f : 11+(float)rng.NextDouble()*4;
                    float h=2.0f+(float)rng.NextDouble()*2.25f;
                    var tree=Group(banks,"Pine silhouette");
                    tree.localPosition=V(x,0,z);
                    Beam(tree,"Trunk",V(0,0,0),V(0.21f,h,0),0.19f,dark);
                    Blob(tree,"Lower foliage",V(-0.32f,h*0.72f,0.16f),V(2.1f*h/3,0.65f,1.35f),pine);
                    Blob(tree,"Middle foliage",V(0.42f,h*0.87f,0),V(1.79f*h/3,0.64f,1.16f),pine);
                    Blob(tree,"Top foliage",V(0.14f,h,0),V(1.29f*h/3,0.69f,1.05f),olive);
                }

                var preview = Group(root,"06 Preview camera and lighting");
                var lightObject=Group(preview,"Warm afternoon light");
                var sun=lightObject.gameObject.AddComponent<Light>();
                sun.type=LightType.Directional;
                sun.color=new Color(1f,0.92f,0.80f);
                sun.intensity=1f;
                sun.shadows=LightShadows.Soft;
                lightObject.rotation=Quaternion.Euler(39,-33,0);
                RenderSettings.ambientMode=AmbientMode.Flat;
                RenderSettings.ambientLight=new Color(0.57f,0.61f,0.59f);

                var cameraRig=Group(preview,"Camera walk rig");
                cameraRig.localPosition=V(0,1.66f,-9.8f);
                var aim=Group(cameraRig,"Camera aim");
                aim.localRotation=Quaternion.Euler(1,0,0);
                var camera=aim.gameObject.AddComponent<Camera>();
                camera.clearFlags=CameraClearFlags.SolidColor;
                camera.backgroundColor=new Color(0.71f,0.77f,0.71f);
                camera.fieldOfView=64;
                camera.nearClipPlane=0.05f;
                camera.farClipPlane=60;
                camera.tag="MainCamera";
                aim.gameObject.AddComponent<AudioListener>();
                AddWalkthrough(folder,cameraRig);

                scenePath=folder+"/WaterGarden.unity";
                if (!EditorSceneManager.SaveScene(garden,scenePath))
                    throw new InvalidOperationException("Unity could not save the new garden scene.");
            }
            catch (Exception ex)
            {
                scenePath = null;
                Debug.LogException(ex);
                EditorUtility.DisplayDialog("Water Garden", "The garden could not be generated. Check the Console for the first error. Existing scene files have not been overwritten. A partially generated scene or asset folder may remain.", "OK");
            }
            if (scenePath == null) return;
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            var asset=AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath);
            Selection.activeObject=asset;
            EditorGUIUtility.PingObject(asset);
            EditorUtility.DisplayDialog("Water Garden ready", "Created "+scenePath+"\n\nThe garden scene is open. Press Play to preview. The garden has no audio yet.", "OK");
        }

        private static void AddWalkthrough(string folder, Transform rig)
        {
            var clip=new AnimationClip { name="Garden Walkthrough", legacy=true, wrapMode=WrapMode.ClampForever };
            // Hold by the bamboo, then move to the chimes. No input package needed.
            float[] t={ 0,0.7f,3.4f,6.8f,8.6f,12.0f,15.0f,18.2f,21.0f };
            Curve(clip,"", "localPosition.x",t,new[] { 0f,0f,0f,0.12f,0.13f,0.13f,-0.04f,0.10f,0.10f });
            Curve(clip,"", "localPosition.y",t,new[] { 1.66f,1.66f,1.66f,1.66f,1.66f,1.66f,1.66f,1.66f,1.66f });
            Curve(clip,"", "localPosition.z",t,new[] { -9.8f,-9.8f,-6.4f,-3.35f,-2.8f,-2.8f,0.25f,2.8f,2.8f });
            float[] yaw={ 0f,0f,0f,-30f,-55f,-55f,0f,50f,50f };
            float[] pitch={ 1f,1f,1f,8f,14f,14f,2f,5f,5f };
            var rotation = new float[4][];
            for (int channel=0; channel<4; channel++) rotation[channel]=new float[t.Length];
            for (int i=0; i<t.Length; i++)
            {
                Quaternion q = Quaternion.Euler(pitch[i], yaw[i], 0);
                rotation[0][i]=q.x;
                rotation[1][i]=q.y;
                rotation[2][i]=q.z;
                rotation[3][i]=q.w;
            }
            string[] axes={ "x","y","z","w" };
            for (int channel=0; channel<4; channel++)
                Curve(clip,"Camera aim","localRotation."+axes[channel],t,rotation[channel]);
            clip.EnsureQuaternionContinuity();
            AssetDatabase.CreateAsset(clip,folder+"/Garden Walkthrough.anim");
            var walk=rig.gameObject.AddComponent<Animation>();
            walk.AddClip(clip,clip.name);
            walk.clip=clip;
            walk.wrapMode=WrapMode.ClampForever;
            walk.cullingType=AnimationCullingType.AlwaysAnimate;
            walk.playAutomatically=true;
        }

        private static void Curve(AnimationClip clip,string path,string property,float[] times,float[] values)
        {
            var keys=new Keyframe[times.Length];
            for(int i=0;i<keys.Length;i++) keys[i]=new Keyframe(times[i],values[i],0,0);
            clip.SetCurve(path,typeof(Transform),property,new AnimationCurve(keys));
        }

        private static Material Paint(string folder,string name,int rgb,bool flat=false)
        {
            var pipeline=GraphicsSettings.currentRenderPipeline;
            string type=pipeline==null ? "" : pipeline.GetType().Name;
            string[] candidates;
            if(type.Contains("HDRender"))
                candidates=flat ? new[]{"HDRP/Unlit","HDRP/Lit"} : new[]{"HDRP/Lit","HDRP/Unlit"};
            else if(type.Contains("Universal"))
                candidates=flat ? new[]{"Universal Render Pipeline/Unlit","Universal Render Pipeline/Lit"} :
                    new[]{"Universal Render Pipeline/Lit","Universal Render Pipeline/Unlit"};
            else
                candidates=flat ? new[]{"Unlit/Color","Standard"} : new[]{"Standard","Unlit/Color"};
            Shader shader=null;
            foreach(string candidate in candidates)
            {
                shader=Shader.Find(candidate);
                if(shader!=null && shader.isSupported) break;
                shader=null;
            }
            if(shader==null)
                throw new InvalidOperationException("No supported Unity material shader found for "+type+".");
            var m=new Material(shader){name=name};
            Color c=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
            foreach(string p in new[]{"_Color","_BaseColor","_UnlitColor"})
                if(m.HasProperty(p)) m.SetColor(p,c);
            if(m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness",0.15f);
            if(m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness",0.15f);
            AssetDatabase.CreateAsset(m,folder+"/"+name+".mat");
            return m;
        }

        private static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        private static Transform Group(Transform parent,string name)
        {
            var t=new GameObject(name).transform;
            t.SetParent(parent,false);
            return t;
        }

        private static Transform Make(Transform parent,PrimitiveType primitive,string name,Vector3 p,Vector3 s,Material m)
        {
            var o=GameObject.CreatePrimitive(primitive);
            o.name=name;
            o.transform.SetParent(parent,false);
            o.transform.localPosition=p;
            o.transform.localScale=s;
            o.GetComponent<Renderer>().sharedMaterial=m;
            return o.transform;
        }

        private static Transform Box(Transform p,string n,Vector3 position,Vector3 scale,Material m)
            =>Make(p,PrimitiveType.Cube,n,position,scale,m);
        private static Transform Blob(Transform p,string n,Vector3 position,Vector3 scale,Material m)
            =>Make(p,PrimitiveType.Sphere,n,position,scale,m);
        private static Transform Cylinder(Transform p,string n,Vector3 position,float diameter,float height,Material m)
            =>Make(p,PrimitiveType.Cylinder,n,position,V(diameter,height/2,diameter),m);
        private static Transform Beam(Transform p,string n,Vector3 a,Vector3 b,float diameter,Material m)
        {
            var t=Cylinder(p,n,(a+b)*0.5f,diameter,(b-a).magnitude,m);
            t.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);
            return t;
        }
    }
}
#endif
