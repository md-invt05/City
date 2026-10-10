using System;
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
    public static class DynamicCityChecks
    {
        const string Pending="DynamicCity.Checks";
        static DynamicCityChecks(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Pending,false)){SessionState.SetBool(Pending,false);new GameObject("TrafficValidation").AddComponent<TrafficPlayProbe>();}};}
        [MenuItem("Tools/Dynamic City/2 Test Current Stage")]
        public static void Run(){DynamicCityBuilder.RequireScene();SessionState.SetBool(Pending,true);EditorApplication.isPlaying=true;}
    }
    public sealed class TrafficPlayProbe : MonoBehaviour
    {
        readonly List<string> results=new List<string>();int failures;
        void Check(bool condition,string text){results.Add((condition?"PASS: ":"FAIL: ")+text);if(!condition)failures++;}
        IEnumerator Start()
        {
            Application.runInBackground=true;yield return null;
            var input=FindFirstObjectByType<CityInputReader>();if(input)input.SetCapture(false);
            var cars=FindObjectsByType<CarAI>(FindObjectsSortMode.None);var lights=FindObjectsByType<TrafficLightController>(FindObjectsSortMode.None);
            var routes=FindObjectsByType<TrafficRoute>(FindObjectsSortMode.None);
            var pedestrians=FindObjectsByType<PedestrianAI>(FindObjectsSortMode.None);var train=FindFirstObjectByType<TrainController>();
            Check(routes.Length>50,"Saved directed lane graph present: "+routes.Length);
            Check(routes.All(r=>r.Length>0&&r.start&&r.end&&r.end.outgoing.Length>0),"No disconnected route endpoints");
            Check(routes.All(r=>r.end.outgoing.All(n=>Vector3.Distance(r.points[r.points.Length-1],n.points[0])<.01f)),"All route endpoints coincide");
            foreach(var car in cars)car.ExternalSimulation=true;foreach(var light in lights)light.ExternalSimulation=true;
            foreach(var ped in pedestrians)ped.ExternalSimulation=true;if(train)train.ExternalSimulation=true;
            var priorMode=Physics.simulationMode;Physics.simulationMode=SimulationMode.Script;Physics.SyncTransforms();
            int overlap=0,discontinuity=0,conflict=0,peakQueue=0,trainJumps=0,pedOffRoute=0;float duration=cars.Length==1?180:600;
            Vector3 trainPrevious=train?train.transform.position:Vector3.zero;
            var previous=cars.Select(c=>c.transform.position).ToArray();var priorSpeeds=new float[cars.Length];
            try
            {
                for(int step=0;step<duration/.02f;step++)
                {
                    foreach(var light in lights){light.Step(.02f);if(Enumerable.Range(0,4).Count(d=>light.State(d)==SignalState.Green)>1)conflict++;}
                    foreach(var car in cars)car.Step(.02f);foreach(var ped in pedestrians)ped.Step(.02f);if(train)train.Step(.02f);Physics.Simulate(.02f);
                    peakQueue=Mathf.Max(peakQueue,cars.Count(c=>c.Speed<.05f));
                    if(train){if(Vector3.Distance(trainPrevious,train.transform.position)>.125f)trainJumps++;trainPrevious=train.transform.position;}
                    if(step%30==0)foreach(var ped in pedestrians)
                    {
                        float nearest=999;
                        for(int k=0;k<ped.waypoints.Length;k++){var a=ped.waypoints[k];var b=ped.waypoints[(k+1)%ped.waypoints.Length];var p=ped.transform.position;p.y=a.y;b.y=a.y;float t=Mathf.Clamp01(Vector3.Dot(p-a,b-a)/(b-a).sqrMagnitude);nearest=Mathf.Min(nearest,Vector3.Distance(p,Vector3.Lerp(a,b,t)));}
                        if(nearest>.5f)pedOffRoute++;
                    }
                    for(int i=0;i<cars.Length;i++)
                    {
                        float distance=Vector3.Distance(previous[i],cars[i].transform.position);if(distance>.22f)discontinuity++;
                        previous[i]=cars[i].transform.position;priorSpeeds[i]=cars[i].Speed;
                        for(int j=i+1;j<cars.Length;j++)
                        {
                            var a=cars[i].GetComponentInChildren<BoxCollider>();var b=cars[j].GetComponentInChildren<BoxCollider>();
                            if(Physics.ComputePenetration(a,a.transform.position,a.transform.rotation,b,b.transform.position,b.transform.rotation,out _,out float depth)&&depth>.025f)overlap++;
                        }
                    }
                    if(step%30==0)yield return null;
                }
                Check(conflict==0,"No conflicting green phases (violations="+conflict+")");
                Check(discontinuity==0,"No position jumps (violations="+discontinuity+")");
                Check(overlap==0,"No car collider overlap (violations="+overlap+")");
                Check(cars.Sum(c=>c.RedEntries)==0,"No front bumper crossed stop line on red: "+cars.Sum(c=>c.RedEntries));
                results.Add("Maximum simultaneously stopped cars: "+peakQueue);
                foreach(var c in cars){Check(c.Travelled>150,c.name+" travelled "+c.Travelled.ToString("F1")+" m; turns="+c.TurnsCompleted+"; signal stops="+c.SignalStops+"; final="+c.StopReason+"; route="+c.Route.name+"; s="+c.Distance.ToString("F2")+"; gap="+c.LeaderGap.ToString("F2"));}
                Check(cars.Sum(c=>c.SignalStops)>0,"Cars actually stopped at traffic signal");
                Check(cars.Sum(c=>c.TurnsCompleted)>0,"Cars completed intersection movements");
                foreach(var ped in pedestrians)Check(ped.Travelled>100&&ped.WaypointsReached>3,ped.name+" walked="+ped.Travelled.ToString("F1")+" m; waypoints="+ped.WaypointsReached+"; position="+ped.transform.position);
                Check(pedOffRoute==0,"Pedestrians remain in designated pedestrian corridors; violations="+pedOffRoute);
                if(train){Check(train.Arrivals>=6,"Train completed three return cycles; arrivals="+train.Arrivals);Check(train.MaxStopError<=.25f,"Train maximum stop error="+train.MaxStopError);Check(trainJumps==0,"Train has no position jumps; violations="+trainJumps);}
            }
            finally{Physics.simulationMode=priorMode;}
            string stage=train?"Final":pedestrians.Length>0?"Pedestrians":cars.Length==1?"SingleCar":"Traffic"+cars.Length;Directory.CreateDirectory("Documentation/P06_07");
            File.WriteAllText("Documentation/P06_07/PlayMode_"+stage+".md","# "+stage+"\n\nSimulated seconds: "+duration+"\n\n"+string.Join("\n\n",results)+"\n\nFailures: "+failures);
            if(failures>0)Debug.LogError("DYNAMIC_CITY_CHECK: "+stage+" failures="+failures);else Debug.Log("DYNAMIC_CITY_CHECK: "+stage+" PASS");
            EditorApplication.isPlaying=false;
        }
    }
}
