#if UNITY_EDITOR
// Assets/Editor. Tools > Water Garden > Add Floating Lanterns.
// Independent scenery and lighting add-on; does not change the water material or player.
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Joy.WaterGarden
{
    internal static class WaterGardenFloatingLanterns
    {
        private const string AddMenu="Tools/Water Garden/Add Floating Lanterns";
        private const string ToggleMenu="Tools/Water Garden/Toggle Floating Lantern Lights";
        private const string RootName="09 Floating water lanterns";
        private static string folder;
        [MenuItem(AddMenu,true)]
        [MenuItem(ToggleMenu,true)]
        private static bool CanRun()=>!EditorApplication.isPlayingOrWillChangePlaymode;

        private static Transform FindGarden()
        {
            Scene scene=SceneManager.GetActiveScene();
            if(!scene.IsValid()||!scene.isLoaded)return null;
            foreach(GameObject obj in scene.GetRootGameObjects())
                if(obj.name=="Water Garden")return obj.transform;
            return null;
        }

        [MenuItem(AddMenu)]
        private static void Add()
        {
            if(PrefabStageUtility.GetCurrentPrefabStage()!=null)return;
            Transform garden=FindGarden();
            if(garden==null)
            {
                EditorUtility.DisplayDialog("Floating lanterns","Open the generated WaterGarden.unity scene first.","OK");return;
            }
            if(garden.Find(RootName)!=null)
            {
                EditorUtility.DisplayDialog("Floating lanterns","Lanterns already exist. Use Toggle Floating Lantern Lights to turn them on or off.","OK");return;
            }
            Transform pond=garden.Find("01 Pond and stepping stones/Pond");
            if(pond==null)
            {
                EditorUtility.DisplayDialog("Floating lanterns","The pond was not found.","OK");return;
            }
            // Derive the top of the existing cube water surface. The garden's transform
            // and pond geometry remain untouched.
            float surfaceY=garden.InverseTransformPoint(pond.TransformPoint(new Vector3(0,0.5f,0))).y;
            Undo.IncrementCurrentGroup();
            int undoGroup=Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Add floating water lanterns");
            try
            {
                string path=AssetDatabase.GenerateUniqueAssetPath("Assets/WaterGardenLanternMaterials");
                folder=AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder("Assets",System.IO.Path.GetFileName(path)));
                if(string.IsNullOrEmpty(folder))throw new InvalidOperationException("Could not create lantern materials.");

                Material raft=Paint("Floating cedar base",0x514036,false);
                Material frame=Paint("Dark lacquered lantern frame",0x47302A,false);
                Material paper=Paint("Unlit translucent-looking paper",0xD3B387,false);
                Material lit=Paint("Warm glowing paper",0xFFB14A,true);
                Material bright=Paint("Golden inner glow",0xFFD778,true);
                Material reflection=Paint("Stylized warm water reflection",0xAD7040,true);
                Material reflectionDim=Paint("Stylized dim water reflection",0x795D46,true);
                Transform root=Group(garden,RootName,Vector3.zero);
                var random=new System.Random(932);

                // A balanced, slightly irregular arrangement, with generous clearance
                // from the stones, bamboo station, ema station, and small islands.
                Vector3[] places={
                    V(-2.1f,0,-8.4f),V(2.7f,0,-8.2f),
                    V(-3.4f,0,-5.9f),V(2.9f,0,-4.6f),
                    V(-3.9f,0,-2.8f),V(3.4f,0,-0.9f),
                    V(-2.5f,0,1.1f),V(4.4f,0,2.5f),
                    V(-2.9f,0,4.2f),V(4.1f,0,6.2f),
                    V(-5.5f,0,7f),V(6.2f,0,9.5f),
                    V(-5.1f,0,12.1f),V(4.8f,0,13.7f),
                    V(-8.1f,0,20.4f),V(8.4f,0,22.6f),
                    V(-11.8f,0,25f),V(14.2f,0,29f)
                };
                // When the open-water update has not yet been applied, skip anything
                // that would be outside the pond rather than placing it on land.
                Vector3 waterCenter=garden.InverseTransformPoint(pond.position);
                Vector3 waterSize=pond.localScale;
                int count=0;
                for(int i=0;i<places.Length;i++)
                {
                    Vector3 pos=places[i];
                    if(Mathf.Abs(pos.x-waterCenter.x)>Mathf.Abs(waterSize.x)*0.5f-0.6f ||
                       Mathf.Abs(pos.z-waterCenter.z)>Mathf.Abs(waterSize.z)*0.5f-0.6f)continue;
                    pos.y=surfaceY;
                    float size=0.86f+(float)random.NextDouble()*0.25f;
                    bool cluster=i==0||i==6;
                    Transform floatLantern=Group(root,"Floating lantern "+(i+1).ToString("00"),pos);
                    floatLantern.localRotation=Quaternion.Euler(0,random.Next(-22,23),0);
                    floatLantern.localScale=Vector3.one*size;

                    // A single wooden float with one paper lantern, or an asymmetric
                    // three-lantern arrangement inspired by the reference picture.
                    Box(floatLantern,"Floating wood platform",V(0,0.055f,0),cluster?V(1.18f,0.11f,0.66f):V(0.52f,0.11f,0.52f),raft);
                    Transform glow=Group(floatLantern,"Light and glow",Vector3.zero);
                    Lantern(floatLantern,glow,V(0,0.11f,0),cluster?0.42f:0.34f,cluster?0.53f:0.40f,frame,paper,lit,bright);
                    if(cluster)
                    {
                        Lantern(floatLantern,glow,V(-0.43f,0.11f,0.09f),0.19f,0.21f,frame,paper,lit,bright);
                        Lantern(floatLantern,glow,V(0.43f,0.11f,-0.05f),0.19f,0.23f,frame,paper,lit,bright);
                    }

                    // A limited number of real, shadowless point lights for nearby
                    // geometry. All lanterns look luminous, even with a low URP light budget.
                    if(i<10)
                    {
                        Transform bulb=Group(glow,"Warm point light",V(0,0.48f,0));
                        Light light=Undo.AddComponent<Light>(bulb.gameObject);
                        light.type=LightType.Point;light.color=new Color(1f,0.54f,0.20f);
                        light.intensity=cluster?1.8f:1.25f;light.range=cluster?3.8f:2.8f;
                        light.shadows=LightShadows.None;
                        light.lightmapBakeType=LightmapBakeType.Realtime;
                    }
                    // Graphic reflection strokes on the original flat unlit water.
                    // These are deliberately subtle approximations, not mirror reflections.
                    for(int k=0;k<5;k++)
                    {
                        float shift=(k%2==0?1:-1)*(0.025f+0.025f*k);
                        Box(glow,"Soft reflection stroke",V(shift,0.003f+0.0004f*k,-0.34f-k*0.12f),
                            V((cluster?0.45f:0.25f)*(1f-k*0.105f),0.004f,0.027f),k<2?reflection:reflectionDim);
                    }
                    count++;
                }
                EditorSceneManager.MarkSceneDirty(garden.gameObject.scene);
                AssetDatabase.SaveAssets();
                Undo.CollapseUndoOperations(undoGroup);
                Selection.activeObject=root.gameObject;
                EditorUtility.DisplayDialog("Floating lanterns ready",
                    "Added "+count+" decorative floating lantern platforms. They start lit. Use Tools > Water Garden > Toggle Floating Lantern Lights. Save (Cmd+S).","OK");
            }
            catch(Exception error)
            {
                Undo.RevertAllDownToGroup(undoGroup);Debug.LogException(error);
                EditorUtility.DisplayDialog("Floating lanterns","Setup failed. Check Console. A material folder may remain.","OK");
            }
        }

        [MenuItem(ToggleMenu)]
        private static void Toggle()
        {
            Transform garden=FindGarden(), root=garden==null?null:garden.Find(RootName);
            if(root==null)
            {
                EditorUtility.DisplayDialog("Floating lanterns","Run Add Floating Lanterns first.","OK");return;
            }
            bool turnOn=true;
            foreach(Transform item in root)
            {
                Transform glow=item.Find("Light and glow");
                if(glow!=null&&glow.gameObject.activeSelf){turnOn=false;break;}
            }
            Undo.IncrementCurrentGroup();
            int group=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Toggle floating lantern lights");
            foreach(Transform item in root)
            {
                Transform glow=item.Find("Light and glow");
                if(glow==null)continue;
                Undo.RecordObject(glow.gameObject,"Toggle lantern light");
                glow.gameObject.SetActive(turnOn);
            }
            EditorSceneManager.MarkSceneDirty(garden.gameObject.scene);
            Undo.CollapseUndoOperations(group);
        }

        private static void Lantern(Transform baseRoot,Transform glowRoot,Vector3 at,float width,float height,
            Material frame,Material paper,Material lit,Material bright)
        {
            Transform p=Group(baseRoot,"Paper lantern",at), g=Group(glowRoot,"Luminous paper panels",at);
            float hw=width*0.5f;
            Box(p,"Lower frame",V(0,0.025f,0),V(width+0.025f,0.05f,width+0.025f),frame);
            Box(p,"Upper frame",V(0,height-0.022f,0),V(width+0.025f,0.045f,width+0.025f),frame);
            Box(p,"Paper body",V(0,height/2,0),V(width-0.018f,height-0.07f,width-0.018f),paper);
            foreach(float x in new[]{-hw,hw}) foreach(float z in new[]{-hw,hw})
                Box(p,"Corner wood strip",V(x,height/2,z),V(0.022f,height,0.022f),frame);
            // Four luminous panels fit inside the existing wood frame. A narrow inner
            // band gives a softly lit golden center and amber edges.
            foreach(float side in new[]{-1f,1f})
            {
                Box(g,"Amber face",V(0,height/2,side*(hw-0.006f)),V(width-0.028f,height-0.09f,0.012f),lit);
                Box(g,"Amber face",V(side*(hw-0.006f),height/2,0),V(0.012f,height-0.09f,width-0.028f),lit);
                Box(g,"Golden center",V(0,height*0.45f,side*(hw+0.001f)),V(width*0.54f,height*0.55f,0.003f),bright);
                Box(g,"Golden center",V(side*(hw+0.001f),height*0.45f,0),V(0.003f,height*0.55f,width*0.54f),bright);
                // Simple decorative wooden cross rails, reminiscent of traditional framed paper lamps.
                Box(p,"Horizontal paper frame",V(0,height*0.27f,side*(hw+0.011f)),V(width,0.012f,0.015f),frame);
                Box(p,"Horizontal paper frame",V(side*(hw+0.011f),height*0.27f,0),V(0.015f,0.012f,width),frame);
            }
        }
        private static Material Paint(string name,int rgb,bool luminous)
        {
            string type=GraphicsSettings.currentRenderPipeline==null?"":GraphicsSettings.currentRenderPipeline.GetType().Name;
            string[] choices=type.Contains("HDRender")?
                (luminous?new[]{"HDRP/Unlit","HDRP/Lit"}:new[]{"HDRP/Lit","HDRP/Unlit"}):
                type.Contains("Universal")?
                (luminous?new[]{"Universal Render Pipeline/Unlit","Universal Render Pipeline/Lit"}:new[]{"Universal Render Pipeline/Lit","Universal Render Pipeline/Unlit"}):
                (luminous?new[]{"Unlit/Color","Standard"}:new[]{"Standard","Unlit/Color"});
            Shader shader=null;
            foreach(string candidate in choices)
            {
                shader=Shader.Find(candidate);
                if(shader!=null&&shader.isSupported)break;
                shader=null;
            }
            if(shader==null)throw new InvalidOperationException("No supported shader.");
            Material m=new Material(shader){name=name};
            Color c=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
            foreach(string property in new[]{"_Color","_BaseColor","_UnlitColor"})
                if(m.HasProperty(property))m.SetColor(property,c);
            if(luminous)
            {
                if(m.HasProperty("_EmissionColor")){m.SetColor("_EmissionColor",c*1.35f);m.EnableKeyword("_EMISSION");}
                if(m.HasProperty("_EmissiveColor"))m.SetColor("_EmissiveColor",c);
            }
            else foreach(string property in new[]{"_Smoothness","_Glossiness"})
                if(m.HasProperty(property))m.SetFloat(property,0.20f);
            AssetDatabase.CreateAsset(m,folder+"/"+name+".mat");
            return m;
        }
        private static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        private static Transform Group(Transform p,string name,Vector3 pos)
        {
            GameObject o=new GameObject(name);
            Undo.RegisterCreatedObjectUndo(o,"Create "+name);
            Undo.SetTransformParent(o.transform,p,"Parent "+name);
            o.transform.localPosition=pos;o.transform.localRotation=Quaternion.identity;o.transform.localScale=Vector3.one;
            return o.transform;
        }
        private static Transform Box(Transform p,string name,Vector3 pos,Vector3 size,Material m)
        {
            GameObject o=GameObject.CreatePrimitive(PrimitiveType.Cube);
            o.name=name;
            Collider col=o.GetComponent<Collider>();if(col!=null)UnityEngine.Object.DestroyImmediate(col);
            Undo.RegisterCreatedObjectUndo(o,"Create "+name);
            Undo.SetTransformParent(o.transform,p,"Parent "+name);
            o.transform.localPosition=pos;o.transform.localRotation=Quaternion.identity;o.transform.localScale=size;
            o.GetComponent<Renderer>().sharedMaterial=m;
            return o.transform;
        }
    }
}
#endif
