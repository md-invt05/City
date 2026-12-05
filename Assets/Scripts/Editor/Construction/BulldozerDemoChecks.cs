using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CityLab.Construction;
using UnityEditor;
using UnityEngine;
namespace CityLab.Editor.Construction
{
    [InitializeOnLoad]public static class BulldozerDemoChecks
    {
        const string Key="Construction.DozerDemo";
        static BulldozerDemoChecks(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){SessionState.SetBool(Key,false);new GameObject("Dozer demo acceptance").AddComponent<DozerDemoProbe>();}};}
        [MenuItem("Tools/Construction/17 Test Bulldozer Demo")]
        static void Run(){ConstructionPreparation.RequireEdit();Application.runInBackground=true;EditorApplication.isPaused=false;SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
    }
    public sealed class DozerDemoProbe:MonoBehaviour
    {
        void OnEnable(){Application.runInBackground=true;EditorApplication.update+=Pump;}
        void OnDisable()=>EditorApplication.update-=Pump;
        void Pump(){if(EditorApplication.isPlaying)EditorApplication.QueuePlayerLoopUpdate();}
        IEnumerator Start()
        {
            yield return null;yield return new WaitForSeconds(2);
            var d=FindFirstObjectByType<ConstructionDemoController>();var report=new List<string>();int failures=0;
            void Check(bool ok,string message){report.Add((ok?"PASS: ":"FAIL: ")+message);if(!ok)failures++;}
            for(int cycle=1;cycle<=2;cycle++)
            {
                Check(d.RunBulldozer(),"Cycle "+cycle+" starts");float end=Time.time+100;
                while(d.IsDemoRunning&&Time.time<end)yield return null;
                Check(d.bulldozer.State==BulldozerDemoController.Stage.Completed,d.Message);
                Check(d.bulldozer.Pushed>=5,"At least five independent materials pushed 5m: "+d.bulldozer.Pushed);
                Check(d.bulldozer.materials.All(m=>!m.Body.isKinematic&&!m.Captured&&!m.transform.IsChildOf(d.bulldozer.machine.transform)),"Materials moved only by physical contact");
                d.ResetDemo();while(d.IsDemoRunning)yield return null;yield return new WaitForSeconds(2);
            }
            var m=d.bulldozer.machine;m.ExternalSimulation=true;var before=m.transform.forward;float until=Time.time+4;
            while(Time.time<until){m.Step(new ConstructionInputFrame{Steer=1},Time.fixedDeltaTime);yield return new WaitForFixedUpdate();}
            float angle=Vector3.Angle(before,m.transform.forward);Check(angle>15,"Chassis turns in place: "+angle.ToString("F2"));
            var camera=Camera.main;var eye=m.transform.position+new Vector3(9,6,10);camera.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(m.transform.position+Vector3.up-eye));CityValidation.Capture(camera,ConstructionPreparation.Reports+"/BulldozerDemo.png");
            File.WriteAllText(ConstructionPreparation.Reports+"/BulldozerDemoChecks.md","# Runtime bulldozer demo, two cycles with Reset\n\n"+string.Join("\n\n",report)+"\n\nFailures: "+failures);Debug.Log("DOZER_DEMO_CHECKS: Failures="+failures);EditorApplication.isPlaying=false;
        }
    }
}
