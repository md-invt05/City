using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CityLab.Construction;
using CityLab.Lab;
using CityLab.Traffic;
using UnityEditor;
using UnityEngine;
namespace CityLab.Editor.Construction
{
    [InitializeOnLoad]public static class ConstructionFinalChecks
    {
        const string Key="Construction.FinalChecks";
        static ConstructionFinalChecks(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){SessionState.SetBool(Key,false);new GameObject("Construction final acceptance").AddComponent<ConstructionFinalProbe>();}};}
        [MenuItem("Tools/Construction/21 Test Full Demo and Regression")]
        static void Run(){ConstructionPreparation.RequireEdit();Application.runInBackground=true;EditorApplication.isPaused=false;SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
        [MenuItem("Tools/Construction/99 Save Final Checkpoint")]
        static void Save(){ConstructionPreparation.RequireEdit();ConstructionSiteBuilder.Save("FinalVerified");}
    }
    public sealed class ConstructionFinalProbe:MonoBehaviour
    {
        public string Progress;
        readonly List<string> report=new List<string>();readonly HashSet<string> errors=new HashSet<string>();int failures;
        void OnEnable(){Application.runInBackground=true;EditorApplication.update+=Pump;Application.logMessageReceived+=Log;}
        void OnDisable(){EditorApplication.update-=Pump;Application.logMessageReceived-=Log;}
        void Pump(){if(EditorApplication.isPlaying)EditorApplication.QueuePlayerLoopUpdate();}
        void Log(string text,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Warning)errors.Add(type+": "+text);}
        void Check(bool ok,string message){report.Add((ok?"PASS: ":"FAIL: ")+message);if(!ok)failures++;}
        IEnumerator Travel(string scene)
        {
            var service=SceneTransitionService.Instance;yield return new WaitForSeconds(1.1f);
            Check(service.TryTravel(scene),"Portal request "+scene);float end=Time.time+30;
            while(service.Busy&&Time.time<end)yield return null;
            Check(service.Current.gameObject.scene.name==scene&&!service.Busy,"Portal arrives "+scene);
        }
        IEnumerator Command(ConstructionMachine m,ConstructionInputFrame frame,float seconds)
        {float end=Time.time+seconds;while(Time.time<end){m.Step(frame,Time.fixedDeltaTime);yield return new WaitForFixedUpdate();}}
        IEnumerator Start()
        {
            yield return null;yield return new WaitForSeconds(2);
            var demo=FindFirstObjectByType<ConstructionDemoController>();var site=demo.transform;
            var materials=site.GetComponentsInChildren<ConstructionMaterial>();
            Check(materials.Length==67,"67 independent construction materials");
            Check(materials.Count(m=>m.kind==ConstructionMaterial.Kind.Soil)==40,"40 soil elements");
            Check(materials.Count(m=>m.kind==ConstructionMaterial.Kind.Stone)==12&&materials.Count(m=>m.kind==ConstructionMaterial.Kind.Brick)==12,"12 stones and 12 bricks");
            Check(materials.Count(m=>m.kind==ConstructionMaterial.Kind.LiftLoad)==3,"Three lift loads");
            Check(site.GetComponentsInChildren<TruckController>().Length==2,"Second truck for manual practice");
            Check(materials.All(m=>!m.GetComponent<PickupObject>()),"Construction cargo cannot be picked up by laboratory interaction");
            var cars=FindObjectsByType<CarAI>(FindObjectsSortMode.None);var pedestrians=FindObjectsByType<PedestrianAI>(FindObjectsSortMode.None);var train=FindFirstObjectByType<TrainController>();var lights=FindObjectsByType<TrafficLightController>(FindObjectsSortMode.None);
            Check(cars.Length==12&&pedestrians.Length==12&&train&&lights.Length==2,"City retains 12 cars, 12 pedestrians, train and both traffic lights");
            bool conflict=false;Check(demo.RunFull(),"Full demo starts");float end=Time.time+360;string previous="";
            while(demo.IsDemoRunning&&Time.time<end)
            {
                Progress=demo.Message;
                foreach(var light in lights)if(Enumerable.Range(0,4).Count(a=>light.State(a)==SignalState.Green)>1)conflict=true;
                if(Progress!=previous){previous=Progress;}
                yield return null;
            }
            Check(demo.Message=="Full Construction Demo — Completed","Full sequence: "+demo.Message);
            Check(demo.excavator.Loaded>=6&&demo.truck.Travelled>=20&&demo.truck.machine.dumpBed.cargo.Count==0,"Loading, transport and gravity discharge");
            Check(demo.bulldozer.Pushed>=5&&demo.crane.Lifted>=3,"Bulldozer push and crane lift");
            Check(materials.All(m=>m.Body.position.y>-.3f&&m.Body.linearVelocity.magnitude<12),"All materials stable above ground");
            Check(!conflict&&cars.All(c=>c.RedEntries==0),"No conflicting greens or red-light entries during full demo");
            Check(cars.All(c=>c.Travelled>10),"All twelve cars moved during demonstration");
            Check(pedestrians.All(p=>p.Travelled>3)&&train.Travelled>100,"Pedestrians and train continue working");
            var camera=Camera.main;var motor=SceneTransitionService.Instance.Player;motor.GetComponent<FirstPersonLook>().enabled=false;
            camera.transform.SetPositionAndRotation(new Vector3(280,80,-80),Quaternion.LookRotation(new Vector3(210,0,0)-new Vector3(280,80,-80)));CityValidation.Capture(camera,ConstructionPreparation.Reports+"/ConstructionOverview.png");
            demo.ResetDemo();while(demo.IsDemoRunning)yield return null;yield return new WaitForSeconds(2);
            foreach(var machine in new ConstructionMachine[]{demo.excavator.machine,demo.bulldozer.machine})
            {
                Progress="Tracks: "+machine.name;machine.ExternalSimulation=true;var track=machine.GetComponentInChildren<TrackMotion>();
                Check(track&&track.left.Length==36&&track.right.Length==36,"Animated belt links: "+machine.name);
                float left=track.LeftTravel,right=track.RightTravel;yield return Command(machine,new ConstructionInputFrame{Drive=1},2);yield return Command(machine,ConstructionInputFrame.Stopped,1);
                Check(track.LeftTravel-left>.5f&&track.RightTravel-right>.5f,"Both belts advance with real chassis movement");
                left=track.LeftTravel;right=track.RightTravel;yield return Command(machine,new ConstructionInputFrame{Drive=-1},2);yield return Command(machine,ConstructionInputFrame.Stopped,1);
                Check(track.LeftTravel-left<-.5f&&track.RightTravel-right<-.5f,"Both belts reverse");
                left=track.LeftTravel;right=track.RightTravel;yield return Command(machine,new ConstructionInputFrame{Steer=1},4);yield return Command(machine,ConstructionInputFrame.Stopped,1);
                Check((track.LeftTravel-left)*(track.RightTravel-right)<0,"Opposite belt motion during turn");machine.ExternalSimulation=false;
            }
            demo.ResetDemo();while(demo.IsDemoRunning)yield return null;yield return new WaitForSeconds(2);
            Progress="Portal roundtrip with crane load";var crane=demo.crane.machine;crane.ExternalSimulation=true;
            Check(crane.hook.TryAttach(0),"Attach real crane load before portal roundtrip");yield return Command(crane,new ConstructionInputFrame{Boom=1},4);yield return Command(crane,ConstructionInputFrame.Stopped,2);
            var hookBefore=crane.hook.body.position;var loadBefore=demo.crane.cargo.material.Body.position;var carDistance=cars.Select(c=>c.Travelled).ToArray();
            yield return Travel("LabInterior");var pausedDistance=cars.Select(c=>c.Travelled).ToArray();yield return new WaitForSeconds(2);
            Check(cars.Select((c,i)=>Mathf.Abs(c.Travelled-pausedDistance[i])<.001f).All(x=>x),"City traffic pauses in laboratory");
            Check(Vector3.Distance(hookBefore,crane.hook.body.position)<.01f&&crane.hook.Load,"Crane pose and attachment preserved while city paused");
            yield return Travel("MainCity");yield return new WaitForSeconds(2);
            Check(crane.hook.Load&&crane.hook.Joint&&!demo.crane.cargo.material.Body.isKinematic&&Vector3.Distance(loadBefore,demo.crane.cargo.material.Body.position)<.1f,"Crane dynamic load and FixedJoint restored after return");
            yield return new WaitForSeconds(12);Check(cars.Select((c,i)=>c.Travelled>pausedDistance[i]+.1f).Any(x=>x),"Traffic resumes after returning");
            Check(FindObjectsByType<FirstPersonMotor>(FindObjectsSortMode.None).Length==1&&FindObjectsByType<Camera>(FindObjectsSortMode.None).Count(c=>c.enabled)==1&&FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Count(c=>c.enabled)==1,"Single player, camera and AudioListener after roundtrip");
            crane.hook.Release();crane.ExternalSimulation=false;
            int missing=0;foreach(var t in site.GetComponentsInChildren<Transform>(true))missing+=GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
            Check(missing==0,"No Missing Script in construction site");
            Check(site.GetComponentsInChildren<Renderer>(true).All(r=>r.sharedMaterials.All(m=>m&&m.shader&&m.shader.isSupported)),"All construction materials and shaders valid");
            Check(site.GetComponentsInChildren<MeshFilter>(true).All(m=>m.sharedMesh),"No missing meshes");
            Check(!EditorBuildSettings.scenes.Any(s=>s.enabled&&s.path.Contains("/Backups/")),"Backups excluded from build");
            Check(errors.Count==0,"No new runtime errors or warnings");foreach(var error in errors)report.Add(error);
            File.WriteAllText(ConstructionPreparation.Reports+"/FinalChecks.md","# Full construction demonstration and regression\n\n"+string.Join("\n\n",report)+"\n\nFailures: "+failures);Debug.Log("CONSTRUCTION_FINAL_CHECKS: Failures="+failures);EditorApplication.isPlaying=false;
        }
    }
}
