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
    public static class EarthworkCycleChecks
    {
        const string Key="Construction.EarthworkCycle";
        static EarthworkCycleChecks(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){SessionState.SetBool(Key,false);new GameObject("Earthwork cycle probe").AddComponent<EarthworkCycleProbe>();}};}
        [MenuItem("Tools/Construction/24 Check Earthwork Loading and Dump")]
        static void Run(){ConstructionPreparation.RequireEdit();Application.runInBackground=true;EditorApplication.isPaused=false;SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
    }
    public sealed class EarthworkCycleProbe:MonoBehaviour
    {
        public string Progress;
        readonly List<string> report=new List<string>();
        void OnEnable(){Application.runInBackground=true;EditorApplication.update+=Pump;}
        void OnDisable()=>EditorApplication.update-=Pump;
        void Pump(){if(EditorApplication.isPlaying)EditorApplication.QueuePlayerLoopUpdate();}
        IEnumerator Start()
        {
            Time.timeScale=2;
            yield return new WaitForSeconds(2);
            var demo=FindFirstObjectByType<ConstructionDemoController>();
            demo.RunFull();float end=Time.time+650;string last="";int frame=0;
            while(demo.IsDemoRunning&&Time.time<end)
            {
                var b=demo.excavator.machine.bucket.earthwork;var t=demo.truck.machine.dumpBed.earthwork;
                Progress=demo.Message+" bucket="+b.soil.Volume.ToString("F3")+" truck="+t.soil.Volume.ToString("F3");
                var state=demo.excavator.State+"/"+demo.excavator.Scoops+"/"+demo.truck.State+"/"+(demo.bulldozer.earthworkDemo?demo.bulldozer.earthworkDemo.State.ToString():"");
                if(state!=last)
                {
                    report.Add(Progress+" edge="+b.cuttingEdge.position.ToString("F2")+" localBed="+t.bed.cargo.transform.InverseTransformPoint(b.cuttingEdge.position).ToString("F2")+" discharge="+t.discharge.position.ToString("F2"));
                    last=state;
                    if(demo.excavator.State==ExcavatorDemoController.Stage.Unloading || demo.excavator.State==ExcavatorDemoController.Stage.Settling || demo.truck.State==TruckDemoController.Stage.Dumping || (demo.bulldozer.earthworkDemo&&demo.bulldozer.earthworkDemo.State==EarthworkLevelingDemo.Phase.Settle))
                        CityValidation.Capture(Camera.main,ConstructionPreparation.Reports+"/EarthworkStage_"+(frame++)+".png");
                    File.WriteAllText(ConstructionPreparation.Reports+"/EarthworkCycleDevelopment.md","# Development — running\n\n"+string.Join("\n\n",report));
                }
                yield return null;
            }
            report.Add("RESULT: "+demo.Message+" angles="+demo.excavator.machine.Boom+","+demo.excavator.machine.Arm+","+demo.excavator.machine.Curl);
            foreach(var zone in DeformableTerrain.Active)
            {zone.Statistics(out var min,out var max,out var mean,out var variance);report.Add(zone.name+" volume="+zone.VolumeChange+" min="+min+" max="+max+" mean="+mean+" variance="+variance);}
            File.WriteAllText(ConstructionPreparation.Reports+"/EarthworkCycleDevelopment.md","# Development — not final acceptance\n\n"+string.Join("\n\n",report));
            Time.timeScale=1;EditorApplication.isPlaying=false;
        }
    }
}
