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
    public static class TruckDemoChecks
    {
        const string Key="Construction.TruckDemo";
        static TruckDemoChecks(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){SessionState.SetBool(Key,false);new GameObject("Truck demo acceptance").AddComponent<TruckDemoProbe>();}};}
        [MenuItem("Tools/Construction/15 Test Loading and Truck Demo")]
        static void Run(){ConstructionPreparation.RequireEdit();Application.runInBackground=true;EditorApplication.isPaused=false;SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
    }
    public sealed class TruckDemoProbe:MonoBehaviour
    {
        public string Progress;
        void OnEnable(){Application.runInBackground=true;EditorApplication.update+=Pump;}
        void OnDisable()=>EditorApplication.update-=Pump;
        void Pump(){if(EditorApplication.isPlaying)EditorApplication.QueuePlayerLoopUpdate();}
        IEnumerator Start()
        {
            yield return null;yield return new WaitForSeconds(2);
            var d=FindFirstObjectByType<ConstructionDemoController>();var report=new List<string>();int failures=0;
            void Check(bool ok,string message){report.Add((ok?"PASS: ":"FAIL: ")+message);if(!ok)failures++;}
            var materials=FindObjectsByType<ConstructionMaterial>(FindObjectsSortMode.None);int count=materials.Length;
            Check(d.RunTruck(),"Combined loading and truck demo starts");
            float end=Time.time+220;
            while(d.IsDemoRunning&&Time.time<end){Progress=d.Message;yield return null;}
            Check(d.truck.State==TruckDemoController.Stage.Completed,"Completed: "+d.Message);
            Check(d.truck.InitialCargo>=6,"Actual excavator cargo: "+d.truck.InitialCargo);
            Check(d.truck.Travelled>=20,"Transport distance: "+d.truck.Travelled.ToString("F2"));
            Check(d.truck.machine.dumpBed.cargo.Count==0,"Gravity discharge empties bed");
            Check(materials.All(m=>!m.Captured&&!m.Body.isKinematic&&!m.transform.IsChildOf(d.truck.machine.transform)),"Materials remain free physical objects");
            Check(FindObjectsByType<ConstructionMaterial>(FindObjectsSortMode.None).Length==count,"Quantity conserved");
            Check(materials.All(m=>m.Body.position.y>-.3f&&m.Body.linearVelocity.magnitude<12),"No runaway or fallen materials");
            report.Add("Truck final: "+d.truck.machine.transform.position.ToString("F2")+"; waypoint="+d.truck.Waypoint);
            File.WriteAllText(ConstructionPreparation.Reports+"/TruckDemoChecks.md","# Runtime loading + truck demo\n\n"+string.Join("\n\n",report)+"\n\nFailures: "+failures);
            Debug.Log("TRUCK_DEMO_CHECKS: Failures="+failures);EditorApplication.isPlaying=false;
        }
    }
}
