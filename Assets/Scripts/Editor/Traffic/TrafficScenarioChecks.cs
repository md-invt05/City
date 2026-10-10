using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using CityLab.Traffic;
namespace CityLab.Editor
{
    [InitializeOnLoad]
    public static class TrafficScenarioChecks
    {
        const string Key="DynamicCity.Scenarios";
        static TrafficScenarioChecks(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){SessionState.SetBool(Key,false);new GameObject("Focused behavioral checks").AddComponent<TrafficScenarioProbe>();}};}
        [MenuItem("Tools/Dynamic City/11 Focused Behavior Tests")]
        static void Run(){DynamicCityBuilder.RequireScene();SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
    }
    public sealed class TrafficScenarioProbe : MonoBehaviour
    {
        readonly List<string> results=new List<string>();int failures;CarAI car;TrafficRoute street,turn;TrafficLightController lights;
        void Check(bool pass,string message){results.Add((pass?"PASS: ":"FAIL: ")+message);if(!pass)failures++;}
        void Reset(float distance,int approach,int phase=0)
        {
            lights.initialApproach=approach;lights.ResetCycle();if(phase==1)lights.Step(10.01f);
            car.forcedNext=turn;car.Initialize(street,distance,1);Physics.SyncTransforms();
        }
        IEnumerator Advance(float seconds)
        {
            for(int i=0;i<seconds/.02f;i++){car.Step(.02f);Physics.Simulate(.02f);if(i%30==0)yield return null;}
        }
        IEnumerator Start()
        {
            yield return null;Application.runInBackground=true;
            var cars=FindObjectsByType<CarAI>(FindObjectsSortMode.None).OrderBy(c=>c.name).ToArray();car=cars[0];foreach(var c in cars){c.ExternalSimulation=true;if(c!=car)c.gameObject.SetActive(false);}
            foreach(var ped in FindObjectsByType<PedestrianAI>(FindObjectsSortMode.None))ped.ExternalSimulation=true;
            var train=FindFirstObjectByType<TrainController>();if(train)train.ExternalSimulation=true;
            foreach(var light in FindObjectsByType<TrafficLightController>(FindObjectsSortMode.None))light.ExternalSimulation=true;
            street=FindObjectsByType<TrafficRoute>(FindObjectsSortMode.None).First(r=>r.name=="Street_0_1_0");turn=street.end.outgoing.First(r=>r.name.EndsWith("_2_0"));lights=turn.intersection.lights;
            var input=FindFirstObjectByType<CityInputReader>();input.SetCapture(false);var player=FindFirstObjectByType<FirstPersonMotor>();player.ExternalSimulation=true;
            var mode=Physics.simulationMode;Physics.simulationMode=SimulationMode.Script;
            try
            {
                Reset(30,1);yield return Advance(15);float stop=car.Distance;
                Check(car.Route==street&&car.Speed<.05f&&car.LineDistance>=.65f&&car.LineDistance<1,"Red: front bumper stopped before line, gap="+car.LineDistance.ToString("F2"));
                yield return Advance(4);Check(Mathf.Abs(car.Distance-stop)<.01f,"Red: car remains stationary");
                lights.initialApproach=2;lights.ResetCycle();yield return Advance(12);Check(car.Route!=street&&car.Travelled>30,"Green: car resumes and clears intersection");
                Reset(30,2,1);yield return Advance(15);Check(car.Route==street&&car.Speed<.05f,"Yellow with sufficient distance: stops safely");
                Reset(32,2);int steps=0;
                while(steps++<1500 && !(car.LineDistance>1&&car.LineDistance<car.Speed*car.Speed/6f+car.Speed*.3f+.7f)){car.Step(.02f);Physics.Simulate(.02f);if(steps%30==0)yield return null;}
                lights.Step(10.01f);float start=car.Travelled;yield return Advance(3);
                Check(steps<1500&&car.Travelled-start>3&&(car.Route!=street||car.LineDistance<0),"Yellow inside stopping distance: continues without abrupt stop");
                // Block exit with a real second vehicle, not a synthetic sensor response.
                var blocker=cars[1];blocker.gameObject.SetActive(true);blocker.Initialize(turn.end.outgoing[0],2,2);blocker.ExternalSimulation=true;
                Reset(45,2);yield return Advance(15);Check(car.Route==street&&car.Speed<.05f&&car.LineDistance>=.65f,"Blocked exit: does not enter junction on green");
                blocker.gameObject.SetActive(false);
                Reset(20,2);var obstacle=street.Position(42,out var forward);player.Teleport(obstacle+Vector3.up*.03f,Quaternion.LookRotation(forward));Physics.SyncTransforms();
                yield return Advance(12);float gap=Vector3.Distance(car.transform.position,player.transform.position)-car.Length*.5f-.3f;
                Check(car.Speed<.05f&&gap>1.5f&&car.Distance<42,"Player obstacle: sensor stops real car before CharacterController; gap="+gap.ToString("F2"));
                player.Teleport(CityAssetCatalog.Spawn,Quaternion.identity);Physics.SyncTransforms();float before=car.Travelled;yield return Advance(5);Check(car.Travelled-before>3,"Obstacle removed: car resumes");
                lights.initialApproach=1;lights.ResetCycle();
                for(int i=0;i<5;i++){cars[i].gameObject.SetActive(true);cars[i].forcedNext=turn;cars[i].Initialize(street,40-i*7,120+i);}
                for(int step=0;step<1500;step++){for(int i=0;i<5;i++)cars[i].Step(.02f);Physics.Simulate(.02f);if(step%30==0)yield return null;}
                Check(cars.Take(5).All(c=>c.Route==street&&c.Speed<.05f),"Five-car queue: all five actually stop before the same red signal");
                float minGap=999;for(int i=1;i<5;i++)minGap=Mathf.Min(minGap,cars[i-1].Distance-cars[i].Distance-(cars[i-1].Length+cars[i].Length)*.5f);
                Check(minGap>=1.85f,"Five-car queue: minimum bumper gap="+minGap.ToString("F2")+" m");
                var capture=new GameObject("Temporary queue camera");var camera=capture.AddComponent<Camera>();camera.CopyFrom(Camera.main);camera.enabled=false;camera.transform.position=new Vector3(-65,5,-11);camera.transform.LookAt(new Vector3(-46,1,0));
                Directory.CreateDirectory("Documentation/P06_07");CityValidation.Capture(camera,"Documentation/P06_07/Queue_Red.png");Destroy(capture);
                lights.initialApproach=2;lights.ResetCycle();
                for(int step=0;step<1750;step++){for(int i=0;i<5;i++)cars[i].Step(.02f);Physics.Simulate(.02f);if(step%30==0)yield return null;}
                Check(cars.Take(5).All(c=>c.Route!=street),"Five-car queue: every car proceeds through green");
            }
            finally{Physics.simulationMode=mode;}
            Directory.CreateDirectory("Documentation/P06_07");File.WriteAllText("Documentation/P06_07/FocusedBehavior.md","# Focused Play Mode scenarios\n\n"+string.Join("\n\n",results)+"\n\nFailures: "+failures);
            if(failures>0)Debug.LogError("DYNAMIC_SCENARIOS: failures="+failures);else Debug.Log("DYNAMIC_SCENARIOS: PASS");EditorApplication.isPlaying=false;
        }
    }
}
