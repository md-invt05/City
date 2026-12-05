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
    public static class ConstructionDemoChecks
    {
        const string Key="Construction.DemoChecks";
        static ConstructionDemoChecks(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){SessionState.SetBool(Key,false);new GameObject("Demo acceptance").AddComponent<ConstructionDemoProbe>().Trials=SessionState.GetInt(Key+"Trials",3);}};}
        [MenuItem("Tools/Construction/13 Test Three Excavator Demos")]
        static void Run(){StartTrials(3);}
        [MenuItem("Tools/Construction/13b Diagnose One Excavator Demo")]
        static void One()=>StartTrials(1);
        static void StartTrials(int count){ConstructionPreparation.RequireEdit();Application.runInBackground=true;EditorApplication.isPaused=false;SessionState.SetInt(Key+"Trials",count);SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
    }
    public sealed class ConstructionDemoProbe:MonoBehaviour
    {
        public string Progress;
        public int Trials=3;
        readonly List<string> report=new List<string>();int failures;
        void OnEnable(){Application.runInBackground=true;EditorApplication.update+=Pump;}
        void OnDisable()=>EditorApplication.update-=Pump;
        void Pump(){if(EditorApplication.isPlaying)EditorApplication.QueuePlayerLoopUpdate();}
        void Check(bool ok,string message){report.Add((ok?"PASS: ":"FAIL: ")+message);if(!ok)failures++;}
        IEnumerator Start()
        {
            yield return null;yield return new WaitForSeconds(2);
            var demo=FindFirstObjectByType<ConstructionDemoController>();
            int count=FindObjectsByType<ConstructionMaterial>(FindObjectsSortMode.None).Length;
            for(int cycle=1;cycle<=Trials;cycle++)
            {
                Progress="Cycle "+cycle; Check(demo.RunExcavator(),Progress+" starts from actual scene state");
                Check(!demo.RunExcavator(),"Duplicate start refused");
                float end=Time.time+100;
                bool captured=false;
                while(demo.IsDemoRunning && Time.time<end)
                {
                    if(!captured && demo.excavator.State==ExcavatorDemoController.Stage.Unloading){CityValidation.Capture(Camera.main,ConstructionPreparation.Reports+"/ExcavatorLowDump.png");captured=true;}
                    yield return null;
                }
                Check(demo.excavator.State==ExcavatorDemoController.Stage.Completed,Progress+" completes: "+demo.Message);
                Check(demo.excavator.Loaded>=6,Progress+" physical cargo loaded: "+demo.excavator.Loaded);
                Check(demo.excavator.machine.bucket.Count==0,"No recapture during stowing");
                report.Add("Captured="+demo.excavator.machine.bucket.TotalCaptured+" released="+demo.excavator.machine.bucket.TotalReleased);
                foreach(var item in FindObjectsByType<ConstructionMaterial>(FindObjectsSortMode.None)) report.Add(item.name+" truck-local="+demo.excavator.truck.transform.InverseTransformPoint(item.Body.position).ToString("F2"));
                Check(FindObjectsByType<ConstructionMaterial>(FindObjectsSortMode.None).Length==count,"No cargo created/lost");
                Check(FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Count(a=>a.enabled)==1,"One listener");
                Check(demo.ResetDemo(),"Explicit Reset accepted");
                while(demo.IsDemoRunning) yield return null;
                yield return new WaitForSeconds(2);
                Check(demo.excavator.machine.bucket.Count==0,"Reset clears captures");
            }
            File.WriteAllText(ConstructionPreparation.Reports+"/ExcavatorDemoChecks.md","# Three runtime demos with Reset, same Play session\n\n"+string.Join("\n\n",report)+"\n\nFailures: "+failures);
            Debug.Log("EXCAVATOR_DEMO_CHECKS: Failures="+failures);EditorApplication.isPlaying=false;
        }
    }
}
