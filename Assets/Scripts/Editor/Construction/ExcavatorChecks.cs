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
    public static class ExcavatorChecks
    {
        const string Key="Construction.ExcavatorChecks";
        static ExcavatorChecks(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){SessionState.SetBool(Key,false);new GameObject("Excavator check").AddComponent<ExcavatorProbe>();}};}
        [MenuItem("Tools/Construction/09 Test Excavator Loading")]
        static void Run(){ConstructionPreparation.RequireEdit();Application.runInBackground=true;EditorApplication.isPaused=false;SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
    }
    public sealed class ExcavatorProbe:MonoBehaviour
    {
        public string Progress;
        ExcavatorController machine; TruckController truck; int failures;
        readonly List<string> report=new List<string>();
        void OnEnable(){Application.runInBackground=true;EditorApplication.update+=Pump;}
        void OnDisable()=>EditorApplication.update-=Pump;
        void Pump(){if(EditorApplication.isPlaying)EditorApplication.QueuePlayerLoopUpdate();}
        void Check(bool ok,string message){report.Add((ok?"PASS: ":"FAIL: ")+message);if(!ok)failures++;}
        IEnumerator Hold(float duration, ConstructionInputFrame frame)
        {float end=Time.time+duration;while(Time.time<end){machine.Step(frame,Time.fixedDeltaTime);yield return new WaitForFixedUpdate();}}
        IEnumerator Pose(float yaw,float boom,float arm,float curl,float timeout=12)
        {
            float end=Time.time+timeout; int stable=0;
            while(Time.time<end)
            {
                float dy=Mathf.DeltaAngle(machine.Yaw,yaw),db=boom-machine.Boom,da=arm-machine.Arm,dc=curl-machine.Curl;
                if(Mathf.Abs(dy)+Mathf.Abs(db)+Mathf.Abs(da)+Mathf.Abs(dc)<.25f){stable++;if(stable>3)break;}
                var frame=new ConstructionInputFrame{Brake=true,Platform=Mathf.Clamp(dy/(20*Time.fixedDeltaTime),-1,1),Boom=Mathf.Clamp(-db/(15*Time.fixedDeltaTime),-1,1),Arm=Mathf.Clamp(da/(20*Time.fixedDeltaTime),-1,1),Bucket=Mathf.Clamp(-dc/(30*Time.fixedDeltaTime),-1,1)};
                machine.Step(frame,Time.fixedDeltaTime);yield return new WaitForFixedUpdate();
            }
            report.Add("Pose "+Progress+": actual="+new Vector4(machine.Yaw,machine.Boom,machine.Arm,machine.Curl).ToString("F2")+"; pocket="+machine.bucket.pocket.position.ToString("F2")+"; held="+machine.bucket.Count+"; blocked="+machine.BlockedReason);
        }
        void Capture(string name)
        {
            var view=Camera.main;var eye=machine.transform.position+new Vector3(12,8,12);view.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(machine.transform.position+new Vector3(2,2,3)-eye));
            CityValidation.Capture(view,ConstructionPreparation.Reports+"/Excavator_"+name+".png");
        }
        IEnumerator Start()
        {
            yield return null;machine=FindFirstObjectByType<ExcavatorController>();truck=FindFirstObjectByType<TruckController>();machine.ExternalSimulation=true;
            var player=FindFirstObjectByType<FirstPersonMotor>();player.ExternalSimulation=true;player.GetComponent<CityInputReader>().Suspended=true;player.GetComponent<CityInputReader>().SetCapture(false);player.GetComponent<FirstPersonLook>().enabled=false;
            var chunks=FindObjectsByType<ConstructionMaterial>(FindObjectsSortMode.None);int initial=chunks.Length;
            yield return Hold(2,ConstructionInputFrame.Stopped);
            Check(machine.bucket.Count==0,"No capture at a distance in initial raised pose");
            Progress="Lower and scoop";
            // Equal angular progress for boom and stick keeps the bucket approaching the pile, not the cab.
            yield return Hold(44.5f/15,new ConstructionInputFrame{Brake=true,Boom=-1,Arm=-.75f,Bucket=30f/44.5f*.5f});
            yield return Pose(0,44.5f,-44.5f,-30,4);
            yield return Hold(.3f,ConstructionInputFrame.Stopped);
            yield return Hold(.4f,new ConstructionInputFrame{Brake=true,Bucket=.5f});
            Capture("Scoop");
            Check(machine.bucket.Count>=6,"Real pile captured at least six inside elements: "+machine.bucket.Count);
            Check(machine.bucket.Count<=12,"Bucket capacity bounded");
            int captured=machine.bucket.TotalCaptured;
            var carried=chunks.Where(c=>c.Captured).ToArray();
            Progress="Raise";yield return Pose(0,15,-15,-36);Capture("Raise");
            Check(carried.All(c=>c.Captured),"All initially captured elements retained while raising");
            Progress="Slew to truck";yield return Pose(90,15,-15,-36);Capture("OverTruck");
            Check(Mathf.Abs(Mathf.DeltaAngle(machine.Yaw,90))<1,"Platform reaches loading direction");
            Progress="Dump";yield return Pose(90,15,-15,110);yield return Hold(4,ConstructionInputFrame.Stopped);truck.dumpBed.cargo.Refresh();Capture("LoadedTruck");
            Check(machine.bucket.Count==0&&machine.bucket.TotalReleased>=6,"Opening downward releases captured elements");
            Check(truck.dumpBed.cargo.Count>=6,"Truck receives real excavator cargo: "+truck.dumpBed.cargo.Count);
            Check(FindObjectsByType<ConstructionMaterial>(FindObjectsSortMode.None).Length==initial,"Material quantity conserved");
            Check(chunks.All(c=>c.Body.position.y>-.3f&&c.Body.linearVelocity.magnitude<12),"No fallen-through or explosive materials");
            Progress="Stow before chassis checks";yield return Pose(0,0,0,0);
            var initialPosition=machine.chassis.position;
            yield return Hold(2,new ConstructionInputFrame{Drive=1});
            Check(Vector3.Distance(initialPosition,machine.chassis.position)>1,"Tracked chassis moves forward with physics");
            yield return Hold(1,ConstructionInputFrame.Stopped);
            var forwardPosition=machine.chassis.position;
            yield return Hold(2,new ConstructionInputFrame{Drive=-1});
            Check(Vector3.Dot(machine.chassis.position-forwardPosition,machine.transform.forward)<-1,"Tracked chassis reverses");
            yield return Hold(1,ConstructionInputFrame.Stopped);
            var forward=machine.transform.forward;
            yield return Hold(2,new ConstructionInputFrame{Steer=1});
            yield return Hold(1,ConstructionInputFrame.Stopped);
            Check(Vector3.Angle(forward,machine.transform.forward)>15,"Tracked chassis turns in place");
            Check(Vector3.Dot(machine.transform.up,Vector3.up)>.99f&&machine.chassis.position.y>-.1f,"Chassis remains upright and on ground");
            var poseBeforePause=machine.bucket.pocket.position;machine.scope.SetPaused(true);
            yield return Hold(.5f,new ConstructionInputFrame{Boom=-1,Drive=1});
            Check(Vector3.Distance(poseBeforePause,machine.bucket.pocket.position)<.001f,"Excavator respects city pause");
            machine.scope.SetPaused(false);
            foreach(var c in chunks)report.Add(c.name+": "+c.Body.position.ToString("F2")+" captured="+c.Captured+" kinematic="+c.Body.isKinematic+" gravity="+c.Body.useGravity+" velocity="+c.Body.linearVelocity.ToString("F2"));
            File.WriteAllText(ConstructionPreparation.Reports+"/ExcavatorChecks.md","# Excavator loading — actual physics\n\nNo materials placed in bucket or truck by the test. Scene pile is the only source.\n\n"+string.Join("\n\n",report)+"\n\nFailures: "+failures);
            Debug.Log("EXCAVATOR_CHECKS: Failures="+failures);EditorApplication.isPlaying=false;
        }
    }
}
