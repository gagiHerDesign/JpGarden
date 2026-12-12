#if UNITY_EDITOR
// Assets/Editor. Tools > Water Garden > Restrict Walking to Stone Path.
// Non-destructive add-on for the existing First Person controller.
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Joy.WaterGarden
{
    internal static class WaterGardenStonePath
    {
        private const string Menu = "Tools/Water Garden/Restrict Walking to Stone Path";
        private const string BoundaryName = "Stone path invisible boundaries";
        [MenuItem(Menu, true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem(Menu)]
        private static void Run()
        {
            if (PrefabStageUtility.GetCurrentPrefabStage() != null) return;
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded) return;
            Transform garden = null;
            foreach (GameObject obj in scene.GetRootGameObjects())
                if (obj.name == "Water Garden") { garden = obj.transform; break; }
            Transform path = garden == null ? null : garden.Find("01 Pond and stepping stones");
            if (path == null)
            {
                EditorUtility.DisplayDialog("Stone path","Open the generated WaterGarden.unity scene first.","OK");
                return;
            }
            if(path.Find(BoundaryName)!=null)
            {
                EditorUtility.DisplayDialog("Stone path","The stone path already has invisible boundaries.","OK");
                return;
            }
            var stones = new List<Transform>();
            foreach(Transform child in path)
                if(child.gameObject.activeSelf && child.name.StartsWith("Stepping stone ", StringComparison.Ordinal))
                    stones.Add(child);
            stones.Sort((a,b)=>a.localPosition.z.CompareTo(b.localPosition.z));
            if(stones.Count<2)
            {
                EditorUtility.DisplayDialog("Stone path","At least two active stepping stones are required.","OK");
                return;
            }

            // Use the existing path shape. Water remains a solid safety plane only under the
            // gap between adjacent stones: tall invisible side rails keep the player on the route.
            var centers = new List<Vector3>();
            foreach(Transform stone in stones)
            {
                Vector3 pos=stone.localPosition; pos.y=0f; centers.Add(pos);
            }
            Vector3 start=centers[0], end=centers[centers.Count-1];
            Vector3 firstDir=(centers[1]-start).normalized;
            Vector3 lastDir=(end-centers[centers.Count-2]).normalized;
            centers.Insert(0,start-firstDir*0.37f);
            centers.Add(end+lastDir*0.37f);
            const float halfWidth=0.66f;
            const float wallThickness=0.12f;
            const float wallHeight=4.2f;
            var left=new List<Vector3>(); var right=new List<Vector3>();
            for(int i=0;i<centers.Count;i++)
            {
                Vector3 incoming=i==0?firstDir:(centers[i]-centers[i-1]).normalized;
                Vector3 outgoing=i==centers.Count-1?lastDir:(centers[i+1]-centers[i]).normalized;
                Vector3 side=Vector3.Cross(Vector3.up,(incoming+outgoing).normalized);
                if(side.sqrMagnitude<0.1f) side=Vector3.right;
                float correction=Mathf.Max(0.7f,Vector3.Dot(side,Vector3.Cross(Vector3.up,incoming)));
                Vector3 offset=side*(halfWidth+wallThickness*0.5f)/correction;
                left.Add(centers[i]-offset);right.Add(centers[i]+offset);
            }

            Undo.IncrementCurrentGroup();
            int undoGroup=Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Restrict walking to stone path");
            try
            {
                Transform limits=NewGroup(path,BoundaryName);
                for(int i=0;i<centers.Count-1;i++)
                {
                    Wall(limits,"Left invisible rail "+(i+1),left[i],left[i+1],wallHeight,wallThickness);
                    Wall(limits,"Right invisible rail "+(i+1),right[i],right[i+1],wallHeight,wallThickness);
                }
                Wall(limits,"Start cap",left[0],right[0],wallHeight,wallThickness);
                Wall(limits,"End cap",left[left.Count-1],right[right.Count-1],wallHeight,wallThickness);

                // If a player was moved off the route in edit mode, put them back on the
                // first stepping stone so they are never spawned outside the new barriers.
                foreach(CharacterController player in garden.GetComponentsInChildren<CharacterController>(true))
                {
                    Vector3 local=path.InverseTransformPoint(player.transform.position);
                    Vector3 flat=new Vector3(local.x,0f,local.z);
                    float min=float.MaxValue;
                    for(int i=0;i<centers.Count-1;i++)
                    {
                        Vector3 a=centers[i], delta=centers[i+1]-a;
                        float u=Mathf.Clamp01(Vector3.Dot(flat-a,delta)/Mathf.Max(0.0001f,delta.sqrMagnitude));
                        min=Mathf.Min(min,Vector3.Distance(flat,a+u*delta));
                    }
                    float clearance=Mathf.Max(0.1f,halfWidth-player.radius-0.05f);
                    bool insideEnds=Vector3.Dot(flat-centers[0],firstDir)>player.radius
                        && Vector3.Dot(centers[centers.Count-1]-flat,lastDir)>player.radius;
                    if(min>clearance || !insideEnds)
                    {
                        Undo.RecordObject(player.transform,"Move player to first stone");
                        player.transform.position=path.TransformPoint(start+Vector3.up*0.28f);
                    }
                }
                EditorSceneManager.MarkSceneDirty(scene);
                Undo.CollapseUndoOperations(undoGroup);
                Selection.activeObject=limits.gameObject;
            }
            catch(Exception e)
            {
                Undo.RevertAllDownToGroup(undoGroup);Debug.LogException(e);
                EditorUtility.DisplayDialog("Stone path","Setup failed. Check Console.","OK");return;
            }
            EditorUtility.DisplayDialog("Stone path ready",
                "Walking is restricted to the active stepping-stone route. The small gaps can still be crossed. Save (Cmd+S), press Play and click Game view.","OK");
        }

        private static Transform NewGroup(Transform parent,string name)
        {
            GameObject o=new GameObject(name);Undo.RegisterCreatedObjectUndo(o,"Create "+name);
            Undo.SetTransformParent(o.transform,parent,"Parent "+name);
            o.transform.localPosition=Vector3.zero;o.transform.localRotation=Quaternion.identity;o.transform.localScale=Vector3.one;
            return o.transform;
        }
        private static void Wall(Transform parent,string name,Vector3 a,Vector3 b,float height,float thick)
        {
            Vector3 dir=b-a;
            if(dir.sqrMagnitude<0.00001f)return;
            Transform obj=NewGroup(parent,name);
            obj.localPosition=(a+b)*0.5f+Vector3.up*(height*0.5f-0.2f);
            obj.localRotation=Quaternion.LookRotation(dir,Vector3.up);
            BoxCollider col=Undo.AddComponent<BoxCollider>(obj.gameObject);
            col.size=new Vector3(thick,height,dir.magnitude+thick);
        }
    }
}
#endif
