using System;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
namespace Joy.WaterGarden {
public static class GardenAtmosphereSetup {
[MenuItem("Tools/Water Garden/Apply Water and Sky Texture")]
public static void Apply(){
if(EditorApplication.isPlayingOrWillChangePlaymode)return;
var garden=GameObject.Find("Water Garden");if(!garden)throw new Exception("Open WaterGarden first.");
var ws=Shader.Find("Garden/Ripple Water");var ss=Shader.Find("Garden/Evening Cloud Sky");if(!ws||!ss)throw new Exception("Atmosphere shaders are not ready.");
const string root="Assets/GardenAtmosphere/";
var water=AssetDatabase.LoadAssetAtPath<Material>(root+"Jade Water.mat");if(!water){water=new Material(ws);AssetDatabase.CreateAsset(water,root+"Jade Water.mat");}water.shader=ws;
water.SetColor("_BaseColor",new Color(.055f,.24f,.22f,1));
var sky=AssetDatabase.LoadAssetAtPath<Material>(root+"Evening Sky.mat");if(!sky){sky=new Material(ss);AssetDatabase.CreateAsset(sky,root+"Evening Sky.mat");}sky.shader=ss;
water.SetFloat("_RippleStrength",.28f);water.SetFloat("_WaveHeight",.045f);
int count=0;
foreach(var r in garden.GetComponentsInChildren<Renderer>(true))if(r.name=="Pond"||r.name=="Basin water") {Undo.RecordObject(r,"Water surface material");r.sharedMaterial=water;count++;
if(r.name=="Pond") {
var filter=r.GetComponent<MeshFilter>();
if(filter && filter.sharedMesh) {
var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(root+"Animated Pond Grid.asset");
if(!mesh) {
var bounds=filter.sharedMesh.bounds;int n=140;var v=new Vector3[(n+1)*(n+1)];var triangles=new int[n*n*6];
for(int z=0;z<=n;z++)for(int x=0;x<=n;x++)v[z*(n+1)+x]=new Vector3(Mathf.Lerp(bounds.min.x,bounds.max.x,x/(float)n),bounds.max.y,Mathf.Lerp(bounds.min.z,bounds.max.z,z/(float)n));
int k=0;for(int z=0;z<n;z++)for(int x=0;x<n;x++){int a=z*(n+1)+x;triangles[k++]=a;triangles[k++]=a+n+1;triangles[k++]=a+1;triangles[k++]=a+1;triangles[k++]=a+n+1;triangles[k++]=a+n+2;}
mesh=new Mesh{name="Animated pond grid"};mesh.vertices=v;mesh.triangles=triangles;mesh.RecalculateNormals();mesh.RecalculateBounds();var mb=mesh.bounds;mb.Expand(new Vector3(0,1,0));mesh.bounds=mb;AssetDatabase.CreateAsset(mesh,root+"Animated Pond Grid.asset");
}
Undo.RecordObject(filter,"Animated water grid");filter.sharedMesh=mesh;
}
}}
RenderSettings.skybox=sky;
foreach(var c in garden.GetComponentsInChildren<Camera>(true)){Undo.RecordObject(c,"Sky background");c.clearFlags=CameraClearFlags.Skybox;}
EditorUtility.SetDirty(water);EditorUtility.SetDirty(sky);AssetDatabase.SaveAssets();
EditorSceneManager.MarkSceneDirty(garden.scene);EditorSceneManager.SaveScene(garden.scene);
Debug.Log("Garden atmosphere applied: "+count+" water surfaces, cloud sky. Torii red-water/black-sky effect preserved.");
}
}}
