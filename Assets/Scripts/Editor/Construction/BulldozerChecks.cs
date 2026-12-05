using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CityLab.Construction;
using UnityEditor;
using UnityEngine;
namespace CityLab.Editor.Construction
{
    [InitializeOnLoad]
    public static class BulldozerChecks
    {
        const string Key="Construction.DozerChecks";
        static BulldozerChecks(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){SessionState.SetBool(Key,false);new GameObject("Bulldozer checks").AddComponent<BulldozerProbe>();}};}
        [MenuItem("Tools/Construction/11 Test Bulldozer Push")]
        static void Run(){ConstructionPreparation.RequireEdit();Application.runInBackground=true;EditorApplication.isPaused=false;SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
    }
    public sealed class BulldozerProbe:MonoBehaviour
    {
        BulldozerController dozer;readonly List<string> report=new List<string>();int failures;
        void OnEnable(){Application.runInBackground=true;EditorApplication.update+=Pump;}
        void OnDisable()=>EditorApplication.update-=Pump;
        void Pump(){if(EditorApplication.isPlaying)EditorApplication.QueuePlayerLoopUpdate();}
        void Check(bool ok,string text){report.Add((ok?"PASS: ":"FAIL: ")+text);if(!ok)failures++;}
        IEnumerator Drive(ConstructionInputFrame frame,float seconds){float end=Time.time+seconds;while(Time.time<end){dozer.Step(frame,Time.fixedDeltaTime);yield return new WaitForFixedUpdate();}}
        IEnumerator Start()
        {
            yield return null;dozer=FindFirstObjectByType<BulldozerController>();dozer.ExternalSimulation=true;
            var player=FindFirstObjectByType<FirstPersonMotor>();player.GetComponent<CityInputReader>().Suspended=true;player.GetComponent<CityInputReader>().SetCapture(false);player.GetComponent<FirstPersonLook>().enabled=false;
            var items=FindObjectsByType<ConstructionMaterial>(FindObjectsSortMode.None).OrderBy(c=>c.name).Take(5).ToArray();
            for(int i=0;i<items.Length;i++){items[i].Body.position=new Vector3(175+(i-2)*.6f,.2f,-18.5f);items[i].Body.linearVelocity=Vector3.zero;}
            Physics.SyncTransforms();yield return Drive(ConstructionInputFrame.Stopped,2);
            var starts=items.Select(c=>c.Body.position).ToArray();
            yield return Drive(new ConstructionInputFrame{Drive=1},7);yield return Drive(ConstructionInputFrame.Stopped,2);
            int pushed=0;for(int i=0;i<items.Length;i++){float distance=items[i].Body.position.z-starts[i].z;Check(distance>=5,items[i].name+" physically pushed "+distance.ToString("F2")+" m");if(distance>=5)pushed++;}
            Check(pushed==5,"Five independent physical materials pushed at least five metres");
            Check(items.All(c=>!c.Captured&&!c.Body.isKinematic&&!c.transform.IsChildOf(dozer.transform)),"No capture, parenting, or material movement script");
            yield return Drive(new ConstructionInputFrame{Brake=true,Boom=1},2);Check(dozer.Lift>=19.5f,"Blade raises");
            yield return Drive(new ConstructionInputFrame{Brake=true,Boom=-1},2);Check(dozer.Lift<.1f,"Blade lowers without cutting ground");
            var start=dozer.chassis.position;yield return Drive(new ConstructionInputFrame{Drive=-1},2);yield return Drive(ConstructionInputFrame.Stopped,1);Check(Vector3.Dot(dozer.chassis.position-start,dozer.transform.forward)<-1,"Reverse works");
            var forward=dozer.transform.forward;yield return Drive(new ConstructionInputFrame{Steer=1},4);yield return Drive(ConstructionInputFrame.Stopped,1);Check(Vector3.Angle(forward,dozer.transform.forward)>15,"Turns in place: "+Vector3.Angle(forward,dozer.transform.forward).ToString("F2")+" degrees");
            Check(items.All(c=>c.Body.position.y>-.2f&&c.Body.linearVelocity.magnitude<10),"Materials remain stable");
            var camera=Camera.main;var eye=dozer.transform.position+new Vector3(9,5,9);camera.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(dozer.transform.position+Vector3.up-eye));CityValidation.Capture(camera,ConstructionPreparation.Reports+"/BulldozerPush.png");
            File.WriteAllText(ConstructionPreparation.Reports+"/BulldozerChecks.md","# Bulldozer physics checks\n\nFive materials are positioned only as initial test conditions. During pushing only contact forces move them.\n\n"+string.Join("\n\n",report)+"\n\nFailures: "+failures);Debug.Log("BULLDOZER_CHECKS: Failures="+failures);EditorApplication.isPlaying=false;
        }
    }
}
