using System;
using System.IO;
using UnityEditor;
using UnityEngine;
namespace Joy.WaterGarden
{
    [InitializeOnLoad]
    public static class GardenMusicValidation
    {
        const string Flag="GardenMusicValidation.Run";
        static int phase;static double next;static string report;static float initialFmod,initialUnity;
        static GardenMusicValidation(){EditorApplication.playModeStateChanged+=Changed;}
        [MenuItem("Tools/Water Garden/Validate Musical Stones")]
        public static void Run(){SessionState.SetBool(Flag,true);EditorApplication.isPlaying=true;}
        static void Changed(PlayModeStateChange s)
        {
            if(s==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Flag,false))
            {phase=0;next=EditorApplication.timeSinceStartup+2;report="";EditorApplication.update+=Tick;}
            if(s==PlayModeStateChange.ExitingPlayMode)EditorApplication.update-=Tick;
        }
        static void Check(bool ok,string text){if(!ok)throw new Exception(text);report+="PASS: "+text+"\n";}
        static void Move(Vector3 pos,bool back=false)
        {
            var p=UnityEngine.Object.FindAnyObjectByType<WaterGardenFirstPersonController>();var w=p.GetComponent<CharacterController>();
            w.enabled=false;p.transform.position=pos;w.enabled=true;p.view.rotation=Quaternion.LookRotation(back?Vector3.back:Vector3.forward);
        }
        static void Stone(GardenMusicInteractions m,int i)
        {var b=m.cues[i].stone.GetComponent<Collider>().bounds;Move(new Vector3(b.center.x,b.max.y+.06f,b.center.z));}
        static void Tick()
        {
            if(EditorApplication.timeSinceStartup<next)return;
            try
            {
                var m=UnityEngine.Object.FindAnyObjectByType<GardenMusicInteractions>();var t=UnityEngine.Object.FindAnyObjectByType<GardenToriiTurnEffect>();
                if(!m || !m.Ready){next=EditorApplication.timeSinceStartup+.5;return;}
                switch(phase++)
                {
                    case 0:
                        FMODUnity.RuntimeManager.GetBus("bus:/").getVolume(out initialFmod);initialUnity=AudioListener.volume;
                        Check(m.cues.Length==5 && Array.TrueForAll(m.cues,c=>c.eventName!="Taiko"),"Taiko removed from stones");Move(t.torii.position+new Vector3(0,.28f,-1.4f),true);break;
                    case 1:Check(!t.Triggered,"Looking back before crossing does nothing");Move(t.torii.position+new Vector3(0,.28f,1.2f));break;
                    case 2:Check(t.HasCrossed && !t.Triggered,"Forward crossing arms effect without triggering it");Move(t.torii.position+new Vector3(0,.28f,1.2f),true);next=EditorApplication.timeSinceStartup+2.5;return;
                    case 3:
                        Check(t.WhiteoutAlpha==0,"White transition does not begin before taiko finishes");
                        t.Taiko.getDescription(out var drumDescription);drumDescription.getLength(out int drumLength);
                        t.Taiko.setTimelinePosition(Mathf.Max(0,drumLength-700));
                        Check(t.Transformed && t.TaikoStarted,"Looking back changes scene then plays taiko");
                        Check(Camera.main.clearFlags==CameraClearFlags.SolidColor && Camera.main.backgroundColor.maxColorComponent<.01f,"Sky is black");
                        foreach(var r in t.waterRenderers)if(r && r.gameObject.activeInHierarchy)
                        {var c=r.material.GetColor("_BaseColor");Check(c.r>c.g*3 && c.r>c.b*3,r.name+" turns red");}
                        Stone(m,0);break;
                    case 4:Check(m.TriggeredCount==1,"Part1 triggers on entry");Move(m.cues[0].stone.position+new Vector3(0,.2f,-.8f));break;
                    case 5:
                        FMODUnity.RuntimeManager.GetBus("bus:/").getVolume(out float duringFade);
                        Check(t.WhiteoutAlpha>0 && t.WhiteoutAlpha<1 && duringFade<initialFmod && duringFade>0,"Master sound fades gradually with white picture");
                        Check(Mathf.Abs(AudioListener.volume-initialUnity*(1-t.WhiteoutAlpha))<.03f,"Unity audio follows the same fade");
                        Stone(m,0);break;
                    case 6:
                        Check(m.TriggeredCount==1,"Reentry during playback does not stack");
                        m.CurrentChoir.getDescription(out var d);d.getLength(out int len);m.CurrentChoir.setTimelinePosition(Mathf.Max(0,len-1000));
                        next=EditorApplication.timeSinceStartup+1.8;return;
                    case 7:Check(m.CurrentChoirName==null && m.TriggeredCount==1,"Standing still after completion does not replay");Move(m.cues[0].stone.position+new Vector3(0,.2f,-.8f));break;
                    case 8:Stone(m,0);break;
                    case 9:Check(m.TriggeredCount==2 && m.CurrentChoirName=="MainPart1","Leaving and returning after completion replays Part1");Check(t.WhiteoutComplete && t.WhiteoutAlpha==1,"After taiko the view fades completely to white");FMODUnity.RuntimeManager.GetBus("bus:/").getVolume(out float finalVolume);
                        FMODUnity.RuntimeManager.GetBus("bus:/").getMute(out bool finalMute);
                        Check(finalVolume==0 && finalMute && AudioListener.volume==0,"All audio stays silent at the white ending (FMOD="+finalVolume+", muted="+finalMute+", Unity="+AudioListener.volume+")");
                        Finish(true);return;
                }
                next=EditorApplication.timeSinceStartup+.8;
            }catch(Exception e){report+="FAIL: "+e+"\n";Finish(false);}
        }
        static void Finish(bool passed)
        {
            File.WriteAllText("/Users/joy/Documents/Codex/2026-12-11/unity/work/garden-turn-validation.txt",report);
            Debug.Log("Garden turn validation: "+(passed?"PASSED":"FAILED")+"\n"+report);
            SessionState.SetBool(Flag,false);EditorApplication.update-=Tick;EditorApplication.isPlaying=false;
        }
    }
}
