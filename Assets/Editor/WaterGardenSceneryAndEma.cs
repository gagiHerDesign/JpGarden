#if UNITY_EDITOR
// Place in Assets/Editor. Open the existing WaterGarden scene.
// Tools > Water Garden > Add Pavilion Landscape and Ema
// Designed to work with the original builder, First Person and Open Water add-ons.
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Joy.WaterGarden
{
    internal static class WaterGardenSceneryAndEma
    {
        private const string Menu = "Tools/Water Garden/Add Pavilion Landscape and Ema";
        private const string SceneryName = "07 Distant pavilion, islands and mountains";
        private const string EmaName = "Ema rack";
        private static string assetFolder;
        private static Mesh roofMesh;
        private static Mesh plaqueMesh;

        [MenuItem(Menu, true)]
        private static bool CanApply() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem(Menu)]
        private static void Apply()
        {
            if (PrefabStageUtility.GetCurrentPrefabStage() != null)
            {
                EditorUtility.DisplayDialog("Water Garden", "Exit Prefab Mode first.", "OK");
                return;
            }
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded) return;
            Transform garden = null;
            foreach (GameObject obj in scene.GetRootGameObjects())
                if (obj.name == "Water Garden") { garden = obj.transform; break; }
            if (garden == null)
            {
                EditorUtility.DisplayDialog("Water Garden", "Open the generated WaterGarden.unity scene first.", "OK");
                return;
            }
            Transform pondGroup = garden.Find("01 Pond and stepping stones");
            Transform pond = pondGroup == null ? null : pondGroup.Find("Pond");
            Transform station = garden.Find("04 Wind chime listening spot");
            if (station == null) station = garden.Find("04 Ema listening spot");
            if (garden.Find(SceneryName) != null || (station != null && station.Find(EmaName) != null))
            {
                EditorUtility.DisplayDialog("Water Garden", "The landscape and ema update is already present.", "OK");
                return;
            }
            if (pond == null || station == null)
            {
                EditorUtility.DisplayDialog("Water Garden", "The original Pond or Wind chime listening spot could not be found. No changes made.", "OK");
                return;
            }

            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Build pavilion landscape and ema");
            try
            {
                string unique = AssetDatabase.GenerateUniqueAssetPath("Assets/WaterGardenScenery");
                string guid = AssetDatabase.CreateFolder("Assets", System.IO.Path.GetFileName(unique));
                assetFolder = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(assetFolder)) throw new InvalidOperationException("Could not create scenery asset folder.");

                Material gold = Paint("Pavilion warm gold", 0xC69B51);
                Material goldLight = Paint("Pavilion pale gold", 0xE6C47C);
                Material wood = Paint("Dark lacquered wood", 0x3F322B);
                Material roof = Paint("Roof charcoal", 0x343C3D);
                Material roofEdge = Paint("Roof edge bronze", 0x786044);
                Material cream = Paint("Shoji panels", 0xF3DDB0);
                Material red = Paint("Ema vermilion", 0xAD3828);
                Material plaque = Paint("Ema natural cedar", 0xDDBE87);
                Material stone = Paint("Island stone", 0x75827D);
                Material moss = Paint("Island moss", 0x62774A);
                Material pineDark = Paint("Pine deep green", 0x344F41);
                Material pineLight = Paint("Pine sunlit green", 0x6C814B);
                Material mountainNear = Paint("Mountains foreground sage", 0x536C60);
                Material mountainFar = Paint("Mountains distant blue", 0x869895);
                Material mountainMid = Paint("Mountains middle jade", 0x6E8477);
                roofMesh = SaveMesh("Layered pavilion roof", MakeRoof());
                plaqueMesh = SaveMesh("Five-sided ema plaque", MakePlaque());

                // Keep the open-water base. This works even if the earlier open-water add-on was skipped.
                Undo.RecordObject(pond, "Extend water");
                Vector3 scale = pond.localScale;
                pond.localScale = new Vector3(Mathf.Max(1000f, Mathf.Abs(scale.x)), scale.y, Mathf.Max(1000f, Mathf.Abs(scale.z)));
                Hide(pondGroup.Find("Ground"));
                Transform details = garden.Find("05 Lanterns, water details and trees");
                if (details != null)
                    foreach (Transform child in details)
                        if (child.name.StartsWith("Pine silhouette", StringComparison.Ordinal)) Hide(child);

                // The public walking route ends by the former chime station.
                foreach (Transform child in pondGroup)
                    if (child.name.StartsWith("Stepping stone ", StringComparison.Ordinal) && child.localPosition.z > 5.5f)
                        Hide(child);

                // Preserve the original island and station transform (including references to it).
                // Hide all prior chime geometry; the new rack takes the same place.
                foreach (Transform child in station)
                    if (child.name != "Island") Hide(child);
                Undo.RecordObject(station.gameObject, "Rename listening station");
                station.name = "04 Ema listening spot";
                Transform ema = Group(station, EmaName, V(0,0,0));
                ema.localRotation = Quaternion.Euler(0,-90,0); // face toward the central walking path
                BuildEma(ema, red, wood, roof, plaque, goldLight);

                Transform scenery = Group(garden, SceneryName, Vector3.zero);
                Transform distant = Group(scenery, "Golden waterside pavilion (scenery only)", V(0,0,26));
                BuildPavilion(distant, gold, goldLight, wood, roof, roofEdge, cream, stone);

                Transform islands = Group(scenery, "Distant pine islands", Vector3.zero);
                Island(islands, V(-10,0,14), 5.8f, 3.8f, 1.10f, stone, moss, wood, pineDark, pineLight, 11);
                Island(islands, V(13,0,19), 6.9f, 4.7f, 1.40f, stone, moss, wood, pineDark, pineLight, 24);
                Island(islands, V(-18,0,31), 8.8f, 5.2f, 1.70f, stone, moss, wood, pineDark, pineLight, 37);
                Island(islands, V(19,0,37), 7.8f, 4.2f, 1.65f, stone, moss, wood, pineDark, pineLight, 48);

                Transform hills = Group(scenery, "Layered mountain skyline", Vector3.zero);
                // Overlapping irregular, low-poly silhouettes: distant pale ridges behind darker foothills.
                Mountain(hills, V(-53,-1,115), V(79,27,35), mountainFar, 101);
                Mountain(hills, V(2,-1,130), V(95,36,42), mountainFar, 102);
                Mountain(hills, V(68,-1,120), V(90,30,37), mountainFar, 103);
                Mountain(hills, V(-52,-1,82), V(70,20,35), mountainMid, 104);
                Mountain(hills, V(9,-1,90), V(84,23,40), mountainMid, 105);
                Mountain(hills, V(59,-1,88), V(66,21,31), mountainMid, 106);
                Mountain(hills, V(-34,-1,66), V(46,12,25), mountainNear, 107);
                Mountain(hills, V(36,-1,70), V(50,14,29), mountainNear, 108);

                // Physics-only perimeter, no visible walls. Stops first-person users from walking
                // into the background. Ema/island at z=4.6 remains comfortably inside the route.
                Transform limits = Group(garden, "08 Walkable area boundaries (invisible)", Vector3.zero);
                Wall(limits, "End of route beyond ema", V(0,2,6.25f), V(10.4f,4,0.25f));
                Wall(limits, "Start boundary", V(0,2,-12.5f), V(10.4f,4,0.25f));
                Wall(limits, "Left boundary", V(-5.2f,2,-3.125f), V(0.25f,4,19));
                Wall(limits, "Right boundary", V(5.2f,2,-3.125f), V(0.25f,4,19));

                foreach (Camera camera in garden.GetComponentsInChildren<Camera>(true))
                {
                    if (camera.farClipPlane >= 400f) continue;
                    Undo.RecordObject(camera, "Extend landscape view");
                    camera.farClipPlane = 400f;
                }
                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(scene);
                Undo.CollapseUndoOperations(undoGroup);
                Selection.activeGameObject = ema.gameObject;
            }
            catch (Exception error)
            {
                Undo.RevertAllDownToGroup(undoGroup);
                Debug.LogException(error);
                EditorUtility.DisplayDialog("Water Garden", "Update failed. Scene changes were reverted. A generated asset folder may remain. Check Console.", "OK");
                return;
            }
            EditorUtility.DisplayDialog("Water Garden ready", "Pavilion, islands, mountains and ema added. The walkable area ends at the ema station.\n\nSave the scene (Cmd+S), then press Play.", "OK");
        }

        private static void BuildEma(Transform p, Material red, Material wood, Material roof, Material cedar, Material paper)
        {
            foreach (float x in new[]{-0.75f,0.75f})
            {
                Box(p,"Vermilion upright",V(x,0.99f,0),V(0.115f,1.70f,0.115f),red,true);
                Box(p,"Dark timber foot",V(x,0.17f,0),V(0.30f,0.15f,0.56f),wood,true);
                foreach (float z in new[]{-0.20f,0.20f})
                {
                    Box(p,"Short support",V(x,0.40f,z),V(0.09f,0.48f,0.09f),red,true);
                    Beam(p,"Angled brace",V(x,0.30f,z),V(x,0.65f,0),0.075f,red,true);
                }
            }
            for (int row=0;row<3;row++)
            {
                float y=1.48f-row*0.35f;
                Box(p,"Hanging rail "+(row+1),V(0,y,0),V(1.58f,0.06f,0.07f),red,true);
                int count=row==1?5:4;
                for (int i=0;i<count;i++)
                {
                    float x=(i-(count-1)*0.5f)*0.28f + (row==2?0.05f:0f);
                    Transform charm=Group(p,"Ema "+(row+1)+"-"+(i+1),V(x,y-0.13f,0.055f));
                    charm.localRotation=Quaternion.Euler(0,0,(i%3-1)*5f);
                    Box(charm,"Hanging cord",V(0,0.095f,0),V(0.016f,0.12f,0.016f),wood,false);
                    MeshObject(charm,"Five-sided wood wish plaque",plaqueMesh,V(0,-0.015f,0),V(0.22f,0.20f,0.035f),cedar);
                    // Small decorative red gate mark, facing the visitor; avoids baked text or textures.
                    Box(charm,"Seal upper stroke",V(0,0.015f,0.020f),V(0.082f,0.013f,0.005f),red,false);
                    Box(charm,"Seal cross stroke",V(0,-0.008f,0.020f),V(0.068f,0.010f,0.005f),red,false);
                    foreach(float sx in new[]{-0.022f,0.022f})
                        Box(charm,"Seal post",V(sx,-0.031f,0.020f),V(0.009f,0.045f,0.005f),red,false);
                }
            }
            Box(p,"Roof support beam",V(0,1.83f,0),V(1.84f,0.12f,0.13f),wood,true);
            // Two pitched roof slopes like the reference rack.
            Transform a=Box(p,"Roof front slope",V(0,1.99f,0.23f),V(2.03f,0.085f,0.61f),roof,true);
            a.localRotation=Quaternion.Euler(28,0,0);
            Transform b=Box(p,"Roof rear slope",V(0,1.99f,-0.23f),V(2.03f,0.085f,0.61f),roof,true);
            b.localRotation=Quaternion.Euler(-28,0,0);
            Box(p,"Roof ridge cap",V(0,2.14f,0),V(2.08f,0.09f,0.12f),wood,true);
            foreach(float z in new[]{-0.49f,0.49f})
                Box(p,"Roof eave trim",V(0,1.85f,z),V(2.08f,0.075f,0.065f),wood,true);
        }

        private static void BuildPavilion(Transform p, Material gold, Material light, Material wood, Material roof, Material bronze, Material cream, Material stone)
        {
            Box(p,"Low waterside stone foundation",V(0,0.20f,0),V(9.8f,0.50f,7.7f),stone,false);
            Box(p,"Raised wooden deck",V(0,0.57f,0),V(9.35f,0.36f,7.05f),wood,false);
            PavilionFloor(p,"Lower pavilion",0.78f,2.26f,7.9f,5.65f,cream,wood,light);
            Roof(p,"First sweeping tiled roof",3.05f,10.5f,7.9f,1.10f,roof,bronze);
            PavilionFloor(p,"Golden middle pavilion",3.42f,1.95f,6.50f,4.55f,gold,wood,light);
            Roof(p,"Second sweeping tiled roof",5.43f,8.8f,6.7f,0.96f,roof,bronze);
            PavilionFloor(p,"Golden upper pavilion",5.91f,1.52f,4.5f,3.20f,light,wood,gold);
            Roof(p,"Crowning roof",7.46f,6.5f,5.0f,1.03f,roof,bronze);
            Box(p,"Top ridge",V(0,8.48f,0),V(2.9f,0.14f,0.22f),roof,false);
            Cylinder(p,"Golden ornamental finial",V(0,8.67f,0),0.14f,0.36f,gold,false);
            Sphere(p,"Finial ornament",V(0,8.93f,0),V(0.22f,0.25f,0.22f),light);
        }

        private static void PavilionFloor(Transform parent,string name,float bottom,float height,float width,float depth,Material panel,Material wood,Material trim)
        {
            Transform p=Group(parent,name,V(0,bottom,0));
            Box(p,"Interior core",V(0,height/2,0),V(width-0.12f,height,depth-0.12f),panel,false);
            for (int face=0;face<4;face++)
            {
                bool front=face<2;
                float sign=face%2==0?-1f:1f;
                float span=front?width:depth;
                int bays=front?5:4;
                float fixedCoord=sign*(front?depth:width)*0.5f;
                for(int i=0;i<=bays;i++)
                {
                    float t=-span/2+i*span/bays;
                    Box(p,"Timber column",front?V(t,height/2,fixedCoord):V(fixedCoord,height/2,t),V(0.10f,height+0.06f,0.10f),wood,false);
                }
                foreach(float h in new[]{0.07f,height*0.42f,height-0.10f})
                    Box(p,"Horizontal framing",front?V(0,h,fixedCoord):V(fixedCoord,h,0),front?V(span,0.07f,0.11f):V(0.11f,0.07f,span),wood,false);
                float balcony= fixedCoord+sign*0.38f;
                Box(p,"Balcony rail",front?V(0,0.60f,balcony):V(balcony,0.60f,0),front?V(span+0.76f,0.075f,0.07f):V(0.07f,0.075f,span+0.76f),trim,false);
                for (int i=0;i<=bays*2;i++)
                {
                    float t=-(span+0.65f)/2+i*(span+0.65f)/(bays*2);
                    Box(p,"Balcony baluster",front?V(t,0.32f,balcony):V(balcony,0.32f,t),V(0.045f,0.60f,0.045f),trim,false);
                }
            }
            Box(p,"Balcony platform",V(0,0.01f,0),V(width+0.86f,0.14f,depth+0.86f),wood,false);
        }

        private static void Roof(Transform p,string name,float y,float w,float d,float h,Material roof,Material trim)
        {
            Box(p,name+" eave trim",V(0,y,0),V(w*1.015f,0.13f,d*1.015f),trim,false);
            MeshObject(p,name,roofMesh,V(0,y+0.06f,0),V(w,h,d),roof);
        }

        private static void Island(Transform parent,Vector3 pos,float width,float depth,float treeHeight,Material rock,Material moss,Material bark,Material pine,Material leaves,int seed)
        {
            var r=new System.Random(seed);
            Transform p=Group(parent,"Small rocky pine island",pos);
            Sphere(p,"Rocky island base",V(0,-0.08f,0),V(width,0.80f,depth),rock);
            Sphere(p,"Mossy crest",V(0,0.13f,0),V(width*0.84f,0.55f,depth*0.80f),moss);
            for(int i=0;i<10;i++)
            {
                float a=i*2*Mathf.PI/10f;
                float rx=0.45f*width*Mathf.Cos(a), rz=0.45f*depth*Mathf.Sin(a);
                float f=0.45f+(float)r.NextDouble()*0.55f;
                Transform b=Sphere(p,"Shore boulder",V(rx,0.02f,rz),V(f,f*0.62f,f*0.77f),rock);
                b.localRotation=Quaternion.Euler(0,i*37,12);
            }
            Pine(p,V(-width*0.16f,0.30f,0.08f),treeHeight*2.1f,bark,pine,leaves,seed);
            Pine(p,V(width*0.21f,0.28f,-depth*0.15f),treeHeight*1.45f,bark,pine,leaves,seed+1);
        }

        private static void Pine(Transform parent,Vector3 pos,float h,Material bark,Material dark,Material light,int seed)
        {
            Transform p=Group(parent,"Sculpted Japanese pine",pos);
            p.localRotation=Quaternion.Euler(0,seed*41f,0);
            Vector3 mid=V(0.14f*h,h*0.48f,0.02f*h), crown=V(-0.08f*h,h,0.06f*h);
            Beam(p,"Curved trunk lower",Vector3.zero,mid,h*0.08f,bark,false);
            Beam(p,"Curved trunk upper",mid,crown,h*0.05f,bark,false);
            for(int i=0;i<4;i++)
            {
                float side=i%2==0?-1f:1f;
                float y=h*(0.50f+i*0.14f);
                float reach=h*(0.52f-i*0.08f);
                Vector3 from=V(0.05f*h,y,0), to=V(side*reach,y+0.07f*h,(i%2==0?1:-1)*0.14f*h);
                Beam(p,"Pine branch",from,to,h*0.035f,bark,false);
                Sphere(p,"Flattened foliage pad",to+V(0,0.08f*h,0),V(h*0.77f,h*0.21f,h*0.52f),i%2==0?dark:light);
                Sphere(p,"Foliage highlight",to+V(0,0.12f*h,0.08f*h),V(h*0.47f,h*0.20f,h*0.37f),light);
            }
            Sphere(p,"Pine crown",crown,V(h*0.58f,h*0.23f,h*0.48f),dark);
        }

        private static void Mountain(Transform p,Vector3 pos,Vector3 size,Material m,int seed)
        {
            // Irregular radial rings form a gentle, asymmetric mountain rather than a primitive cone.
            const int n=24;
            var r=new System.Random(seed);
            var vertices=new Vector3[3*n+1];
            float[] radii=new float[n];
            for(int i=0;i<n;i++) radii[i]=0.82f+(float)r.NextDouble()*0.30f;
            for(int ring=0;ring<3;ring++)
            {
                float radius=ring==0?0.5f:ring==1?0.34f:0.16f;
                float y=ring==0?0f:ring==1?0.44f:0.79f;
                for(int i=0;i<n;i++)
                {
                    float a=2*Mathf.PI*i/n;
                    vertices[ring*n+i]=V(Mathf.Cos(a)*radius*radii[i]+ring*0.025f, y+(ring==0?0:(float)r.NextDouble()*0.12f),Mathf.Sin(a)*radius*radii[i]);
                }
            }
            vertices[3*n]=V(0.09f,1,0.05f);
            var tris=new System.Collections.Generic.List<int>();
            for(int ring=0;ring<2;ring++) for(int i=0;i<n;i++)
            {
                int j=(i+1)%n, a=ring*n+i,b=ring*n+j,c=(ring+1)*n+i,d=(ring+1)*n+j;
                tris.AddRange(new[]{a,c,b,b,c,d});
            }
            for(int i=0;i<n;i++) tris.AddRange(new[]{2*n+i,3*n,2*n+(i+1)%n});
            Mesh mesh=new Mesh { name="Mountain "+seed, vertices=vertices, triangles=tris.ToArray() };
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            mesh=SaveMesh("Mountain "+seed,mesh);
            MeshObject(p,"Mountain ridge "+seed,mesh,pos,size,m);
        }

        private static Mesh MakeRoof()
        {
            // Low eave, middle slope, narrow ridge: three tiered rings with individually flat faces.
            Vector3[][] rings={
                Ring(0.50f,0.50f,0),Ring(0.40f,0.37f,0.16f),Ring(0.21f,0.025f,1f)
            };
            var v=new System.Collections.Generic.List<Vector3>();
            var t=new System.Collections.Generic.List<int>();
            for(int k=0;k<2;k++) for(int i=0;i<4;i++)
            {
                int j=(i+1)%4;
                Quad(v,t,rings[k][i],rings[k+1][i],rings[k+1][j],rings[k][j]);
            }
            Quad(v,t,rings[2][3],rings[2][2],rings[2][1],rings[2][0]);
            Quad(v,t,rings[0][0],rings[0][1],rings[0][2],rings[0][3]);
            Mesh m=new Mesh { vertices=v.ToArray(), triangles=t.ToArray() };
            m.RecalculateNormals();m.RecalculateBounds();return m;
        }
        private static Vector3[] Ring(float x,float z,float y)=>new[]{V(-x,y,-z),V(x,y,-z),V(x,y,z),V(-x,y,z)};
        private static void Quad(System.Collections.Generic.List<Vector3> v,System.Collections.Generic.List<int> t,Vector3 a,Vector3 b,Vector3 c,Vector3 d)
        {
            int n=v.Count;v.AddRange(new[]{a,b,c,d});t.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
        }
        private static Mesh MakePlaque()
        {
            Vector2[] outline={new Vector2(-0.5f,-0.5f),new Vector2(0.5f,-0.5f),new Vector2(0.5f,0.21f),new Vector2(0,0.50f),new Vector2(-0.5f,0.21f)};
            var v=new System.Collections.Generic.List<Vector3>();
            var t=new System.Collections.Generic.List<int>();
            for(int side=0;side<2;side++)
            {
                int n=v.Count;float z=side==0?0.5f:-0.5f;
                foreach(Vector2 p in outline) v.Add(V(p.x,p.y,z));
                for(int i=1;i<4;i++) t.AddRange(side==0?new[]{n,n+i,n+i+1}:new[]{n,n+i+1,n+i});
            }
            for(int i=0;i<5;i++)
            {
                Vector2 a=outline[i],b=outline[(i+1)%5];
                Quad(v,t,V(a.x,a.y,-0.5f),V(b.x,b.y,-0.5f),V(b.x,b.y,0.5f),V(a.x,a.y,0.5f));
            }
            Mesh m=new Mesh{vertices=v.ToArray(),triangles=t.ToArray()};m.RecalculateNormals();m.RecalculateBounds();return m;
        }

        private static Mesh SaveMesh(string name,Mesh mesh)
        {
            mesh.name=name;
            AssetDatabase.CreateAsset(mesh,assetFolder+"/"+name+".asset");
            return mesh;
        }
        private static Material Paint(string name,int rgb)
        {
            var pipeline=GraphicsSettings.currentRenderPipeline;
            string type=pipeline==null?"":pipeline.GetType().Name;
            string[] shaders=type.Contains("HDRender")?new[]{"HDRP/Lit","HDRP/Unlit"}:
                type.Contains("Universal")?new[]{"Universal Render Pipeline/Lit","Universal Render Pipeline/Unlit"}:
                new[]{"Standard","Unlit/Color"};
            Shader shader=null;
            foreach(string candidate in shaders)
            {
                shader=Shader.Find(candidate);
                if(shader!=null && shader.isSupported) break;
                shader=null;
            }
            if(shader==null)throw new InvalidOperationException("No supported shader for "+type);
            Material m=new Material(shader){name=name};
            Color c=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
            foreach(string key in new[]{"_Color","_BaseColor","_UnlitColor"})if(m.HasProperty(key))m.SetColor(key,c);
            foreach(string key in new[]{"_Smoothness","_Glossiness"})if(m.HasProperty(key))m.SetFloat(key,0.15f);
            AssetDatabase.CreateAsset(m,assetFolder+"/"+name+".mat");
            return m;
        }
        private static void Hide(Transform t)
        {
            if(t==null||!t.gameObject.activeSelf)return;
            Undo.RecordObject(t.gameObject,"Hide "+t.name);t.gameObject.SetActive(false);
        }
        private static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        private static Transform Group(Transform parent,string name,Vector3 pos)
        {
            GameObject o=new GameObject(name);
            Undo.RegisterCreatedObjectUndo(o,"Create "+name);
            Undo.SetTransformParent(o.transform,parent,"Parent "+name);
            o.transform.localPosition=pos;o.transform.localRotation=Quaternion.identity;o.transform.localScale=Vector3.one;
            return o.transform;
        }
        private static Transform Primitive(Transform p,PrimitiveType type,string name,Vector3 pos,Vector3 scale,Material m,bool collision)
        {
            GameObject o=GameObject.CreatePrimitive(type);
            o.name=name;
            // The distant scenery is noninteractive: remove primitive colliders before registering creation.
            if(!collision){Collider c=o.GetComponent<Collider>();if(c!=null)UnityEngine.Object.DestroyImmediate(c);}
            Undo.RegisterCreatedObjectUndo(o,"Create "+name);
            Undo.SetTransformParent(o.transform,p,"Parent "+name);
            o.transform.localPosition=pos;o.transform.localRotation=Quaternion.identity;o.transform.localScale=scale;
            o.GetComponent<Renderer>().sharedMaterial=m;return o.transform;
        }
        private static Transform Box(Transform p,string name,Vector3 pos,Vector3 scale,Material m,bool col)
            =>Primitive(p,PrimitiveType.Cube,name,pos,scale,m,col);
        private static Transform Sphere(Transform p,string name,Vector3 pos,Vector3 scale,Material m)
            =>Primitive(p,PrimitiveType.Sphere,name,pos,scale,m,false);
        private static Transform Cylinder(Transform p,string name,Vector3 pos,float diameter,float height,Material m,bool col)
            =>Primitive(p,PrimitiveType.Cylinder,name,pos,V(diameter,height/2,diameter),m,col);
        private static void Beam(Transform p,string name,Vector3 a,Vector3 b,float dia,Material m,bool col)
        {
            Transform t=Cylinder(p,name,(a+b)*0.5f,dia,(b-a).magnitude,m,col);
            t.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);
        }
        private static void MeshObject(Transform parent,string name,Mesh mesh,Vector3 pos,Vector3 scale,Material material)
        {
            Transform t=Group(parent,name,pos);t.localScale=scale;
            Undo.AddComponent<MeshFilter>(t.gameObject).sharedMesh=mesh;
            Undo.AddComponent<MeshRenderer>(t.gameObject).sharedMaterial=material;
        }
        private static void Wall(Transform parent,string name,Vector3 pos,Vector3 size)
        {
            Transform t=Group(parent,name,pos);
            Undo.AddComponent<BoxCollider>(t.gameObject).size=size;
        }
    }
}
#endif
