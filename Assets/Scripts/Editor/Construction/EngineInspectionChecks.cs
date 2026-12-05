using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CityLab.Construction;
using CityLab.EngineInspection;
using CityLab.Lab;
using CityLab.Traffic;
using UnityEditor;
using UnityEngine;

namespace CityLab.Editor.Construction
{
    [InitializeOnLoad]
    public static class EngineInspectionChecks
    {
        const string Key="EngineInspection.Checks";
        static EngineInspectionChecks(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){SessionState.SetBool(Key,false);new GameObject("Engine inspection acceptance").AddComponent<EngineInspectionProbe>();}};}
        [MenuItem("Tools/Engine Inspection/02 Run Acceptance and Capture")]
        static void Run()
        {
            ConstructionPreparation.RequireEdit();Application.runInBackground=true;EditorApplication.isPaused=false;
            SetResolution(1920,1080);SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;
        }
        public static void SetResolution(int width,int height)
        {
            const BindingFlags flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
            var assembly=typeof(UnityEditor.Editor).Assembly;var sizesType=assembly.GetType("UnityEditor.GameViewSizes");
            var instance=sizesType.BaseType.GetProperty("instance",BindingFlags.Public|BindingFlags.Static|BindingFlags.FlattenHierarchy).GetValue(null);
            var groupType=assembly.GetType("UnityEditor.GameViewSizeGroupType");
            var group=sizesType.GetMethod("GetGroup",flags).Invoke(instance,new[]{Enum.ToObject(groupType,0)});
            var type=group.GetType();int count=(int)type.GetMethod("GetTotalCount",flags).Invoke(group,null),index=-1;
            for(int i=0;i<count;i++)
            {
                var size=type.GetMethod("GetGameViewSize",flags).Invoke(group,new object[]{i});var t=size.GetType();
                if((int)t.GetProperty("width",flags).GetValue(size)==width&&(int)t.GetProperty("height",flags).GetValue(size)==height){index=i;break;}
            }
            if(index<0)
            {
                var sizeType=assembly.GetType("UnityEditor.GameViewSize");var mode=assembly.GetType("UnityEditor.GameViewSizeType");
                var size=Activator.CreateInstance(sizeType,flags,null,new[]{Enum.ToObject(mode,1),(object)width,height,"Engine "+width+"x"+height},null);
                type.GetMethod("AddCustomSize",flags).Invoke(group,new[]{size});index=count;
            }
            var window=EditorWindow.GetWindow(assembly.GetType("UnityEditor.GameView"));window.Show();
            window.GetType().GetProperty("selectedSizeIndex",flags).SetValue(window,index);window.Focus();
        }
    }
    public sealed class EngineInspectionProbe:MonoBehaviour
    {
        const string Folder="Documentation/EngineInspection";
        public string Progress;
        readonly List<string> results=new List<string>();readonly List<string> errors=new List<string>();int failures;
        EngineInspectionSession session;EngineServiceState state;EngineMechanism engine;
        void OnEnable(){Application.runInBackground=true;EditorApplication.update+=Pump;Application.logMessageReceived+=Log;}
        void OnDisable(){EditorApplication.update-=Pump;Application.logMessageReceived-=Log;}
        void Pump(){if(EditorApplication.isPlaying)EditorApplication.QueuePlayerLoopUpdate();}
        void Log(string text,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Warning)errors.Add(text);}
        void Check(bool ok,string text){results.Add((ok?"PASS: ":"FAIL: ")+text);if(!ok)failures++;Save();}
        void Save(){Directory.CreateDirectory(Folder);File.WriteAllText(Folder+"/Acceptance.md","# Engine inspection — runtime checks\n\n"+string.Join("\n\n",results)+"\n\nFailures: "+failures+"\n\nProgress: "+Progress);}
        IEnumerator Act(ServiceAction action)
        {
            Check(session.Act(action),"Service action accepted: "+action);
            float end=Time.realtimeSinceStartup+3;while(state.Busy&&Time.realtimeSinceStartup<end)yield return null;
            Check(!state.Busy,"Service animation completes: "+action);
        }
        IEnumerator Capture(string name)
        {
            yield return new WaitForSecondsRealtime(.6f);
            ScreenCapture.CaptureScreenshot(Folder+"/"+name+".png");
            yield return new WaitForSecondsRealtime(.5f);
            Check(File.Exists(Folder+"/"+name+".png"),"Screenshot with UI: "+name+" ("+Screen.width+"×"+Screen.height+")");
        }
        IEnumerator Start()
        {
            yield return new WaitForSeconds(2);Progress="Approach and interaction";
            Directory.CreateDirectory(Folder);
            session=FindFirstObjectByType<EngineInspectionSession>();state=session.service.state;
            var truck=session.service.truck;var access=truck.GetComponentInChildren<EngineInspectionAccess>();
            var motor=FindFirstObjectByType<FirstPersonMotor>();var input=motor.GetComponent<CityInputReader>();var look=motor.GetComponent<FirstPersonLook>();var interaction=motor.GetComponent<PlayerInteraction>();var camera=interaction.view;
            var demo=truck.GetComponentInParent<ConstructionDemoController>();
            var playerStart=motor.transform.position;var playerRotation=motor.transform.rotation;
            var target=access.transform.position;var foot=target+truck.transform.forward*3.15f;foot.y=.13f;
            motor.Teleport(foot,Quaternion.LookRotation(-truck.transform.forward));look.ResetPitch();motor.ExternalSimulation=true;
            for(int i=0;i<35&&Vector3.ProjectOnPlane(motor.transform.position-target,Vector3.up).magnitude>1.9f;i++)
            {motor.Step(new CityInputFrame{Move=Vector2.up},.02f);yield return new WaitForFixedUpdate();}
            camera.transform.rotation=Quaternion.LookRotation(target-camera.transform.position);
            Check(interaction.FindTarget()==access,"Actual CharacterController approach and nearest-raycast access target");
            motor.ExternalSimulation=false;input.SetCapture(false);
            var oldParent=camera.transform.parent;var oldPosition=camera.transform.localPosition;var oldRotation=camera.transform.localRotation;int oldMask=camera.cullingMask;float oldFov=camera.fieldOfView;
            interaction.Interact();yield return null;engine=state.mechanism;
            Check(session.IsOpen&&input.Suspended&&motor.ExternalSimulation&&!look.enabled&&!interaction.enabled,"E interaction opens inspection with exclusive control");
            if(!session.IsOpen){Finish();yield break;}
            Check(!demo.RunCrane(),"Construction demo refuses camera takeover during inspection");
            Check(!SceneTransitionService.Instance.TryTravel("LabInterior"),"Portal request refused while inspection owns camera");
            Check(FindObjectsByType<Camera>(FindObjectsSortMode.None).Count(c=>c.enabled)==1&&FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Count(c=>c.enabled)==1,"One active camera and AudioListener");
            Physics.SyncTransforms();
            var picked=session.SelectAt(camera.WorldToScreenPoint(state.bolts[0].position+Vector3.up*.025f));
            Check(picked&&picked.action==ServiceAction.Bolt1&&picked.serviceable,"3D screen ray selects the visible first bolt");
            bool rods=true,cam=true,valves=true;
            for(int step=0;step<48;step++)
            {
                engine.Advance(15);
                cam&=Quaternion.Angle(engine.camshaft.localRotation,Quaternion.Euler(0,0,-engine.Angle*.5f))<.01f;
                for(int i=0;i<4;i++)
                {
                    var top=engine.rods[i].localPosition+engine.rods[i].localRotation*Vector3.up*engine.rodLength*.5f;
                    rods&=Vector3.Distance(top,engine.pistons[i].localPosition)<.0001f;
                    for(int v=0;v<2;v++)
                    {
                        float lift=1.85f-engine.valves[i*2+v].localPosition.y;
                        valves&=lift>=-.0001f&&lift<=.1051f;
                        if(engine.Stroke(i)==1||engine.Stroke(i)==2)valves&=Mathf.Abs(lift)<.0001f;
                    }
                }
            }
            Check(rods&&cam&&valves,"720-degree geometry: constant rod length, half-speed cam, valve closure on compression/power");
            Check(!state.TryServiceAction(ServiceAction.Cover),"Cover refuses removal with four tight bolts");
            Check(state.TryStart(),"Assembled engine starts");yield return new WaitForSeconds(2);
            float fast=engine.Rpm;Check(fast>119,"Smooth acceleration reaches teaching speed: "+fast);
            Check(!state.TryServiceAction(ServiceAction.Bolt1)&&!engine.Advance(15),"Disassembly and manual stepping refused while running");
            engine.Slow=true;yield return new WaitForSeconds(1.5f);Check(Mathf.Abs(engine.Rpm-30)<.1f,"Slow motion reaches 30 rpm");
            session.SetView(0);yield return Capture("EngineRunning_1920");
            engine.Stop();yield return new WaitForSeconds(.6f);Check(engine.Stopped,"Engine fully stops before service");
            Progress="Service sequence";
            foreach(ServiceAction action in new[]{ServiceAction.Bolt1,ServiceAction.Bolt2,ServiceAction.Bolt3,ServiceAction.Bolt4})yield return Act(action);
            Check(!state.TryStart(),"Loose bolts block engine start");
            yield return Act(ServiceAction.Cover);Check(state.CoverRemoved&&!state.TryStart(),"Cover lifted; starting interlock active");
            session.SetView(1);yield return Capture("ValveCoverRemoved_1920");
            yield return Act(ServiceAction.Dipstick);yield return new WaitForSeconds(.2f);session.SetView(2);yield return Capture("DipstickLevel_1920");
            session.Close();Check(!state.Assembled,"Disassembly persists outside inspection");
            var control=motor.GetComponent<ConstructionControlSession>();if(!control)control=motor.gameObject.AddComponent<ConstructionControlSession>();
            Check(!control.TryEnter(truck),"Unassembled engine blocks driving session");
            Check(session.TryOpen(interaction)&&state.CoverRemoved&&state.DipstickRemoved,"Reopen preserves removed cover and dipstick");
            yield return Act(ServiceAction.Dipstick);yield return Act(ServiceAction.Cover);
            foreach(ServiceAction action in new[]{ServiceAction.Bolt1,ServiceAction.Bolt2,ServiceAction.Bolt3,ServiceAction.Bolt4})yield return Act(action);
            Check(state.Assembled&&state.TryStart(),"Assembly restores ability to start");
            Check(state.ValveTrainInspected&&state.OilChecked&&session.GuideText.Contains("Проверка завершена"),"Guided inspection reaches completed state after reassembly");
            yield return new WaitForSeconds(1);session.Close();
            Progress="Ten session cycles";
            for(int i=0;i<10;i++)
            {
                Check(session.TryOpen(interaction),"Open cycle "+(i+1));yield return null;session.Close();yield return null;
                Check(camera.transform.parent==oldParent&&Vector3.Distance(camera.transform.localPosition,oldPosition)<.0001f&&Quaternion.Angle(camera.transform.localRotation,oldRotation)<.01f&&camera.cullingMask==oldMask&&Mathf.Abs(camera.fieldOfView-oldFov)<.001f,"Camera restored cycle "+(i+1));
                Check(!input.Suspended&&!motor.ExternalSimulation&&look.enabled&&interaction.enabled&&!truck.chassis.isKinematic,"Input and physics restored cycle "+(i+1));
            }
            Check(session.TryOpen(interaction),"Open for interrupted service animation");
            session.Act(ServiceAction.Bolt1);yield return new WaitForSeconds(.2f);session.Close();
            Check(state.Busy&&!state.Assembled&&session.TryOpen(interaction),"Incomplete bolt animation persists across exit/reentry");
            while(state.Busy)yield return null;yield return Act(ServiceAction.Bolt1);
            session.enabled=false;yield return null;
            Check(!session.IsOpen&&EngineInspectionSession.Current==null&&!input.Suspended&&camera.cullingMask==oldMask,"Disabling session restores camera/input through cleanup");session.enabled=true;
            Progress="1280 UI and performance";EngineInspectionChecks.SetResolution(1280,720);yield return new WaitForSeconds(1);
            Check(session.TryOpen(interaction),"Open at 1280×720");session.SetView(0);yield return Capture("EngineOverview_1280");session.Close();
            EngineInspectionChecks.SetResolution(1920,1080);yield return new WaitForSeconds(1);session.TryOpen(interaction);engine.Slow=false;state.TryStart();yield return new WaitForSeconds(3);
            var cars=FindObjectsByType<CarAI>(FindObjectsSortMode.None);float travelled=cars.Sum(c=>c.Travelled);var timings=new List<float>();float start=Time.realtimeSinceStartup,previous=start;
            while(Time.realtimeSinceStartup-start<8){yield return null;float now=Time.realtimeSinceStartup;timings.Add((now-previous)*1000);previous=now;}
            timings.Sort();results.Add($"PERFORMANCE: {Screen.width}×{Screen.height}, {timings.Count/(Time.realtimeSinceStartup-start):F2} FPS, p95 {timings[(int)((timings.Count-1)*.95f)]:F2} ms (Editor, city traffic active)");
            Check(cars.Length==12&&cars.Sum(c=>c.Travelled)>travelled+10,"All 12 cars remain registered; traffic continues during inspection");
            session.Close();Progress="Drive and portal regression";
            Check(control.TryEnter(truck),"Assembled truck accepts manual control");
            if(control.Active)
            {
                bool external=truck.ExternalSimulation;truck.ExternalSimulation=true;
                var p=truck.transform.position;
                float end=Time.time+2;while(Time.time<end){truck.Step(new ConstructionInputFrame{Drive=.5f},.02f);yield return new WaitForFixedUpdate();}
                end=Time.time+2;while(Time.time<end){truck.Step(ConstructionInputFrame.Stopped,.02f);yield return new WaitForFixedUpdate();}
                truck.Input=ConstructionInputFrame.Stopped;truck.ExternalSimulation=external;
                Check(Vector3.Distance(p,truck.transform.position)>.3f,"Truck drives after completed service: "+Vector3.Distance(p,truck.transform.position).ToString("F2")+" m");Check(control.TryExit(),"Safe vehicle exit after service");
            }
            var transition=SceneTransitionService.Instance;yield return new WaitForSeconds(1.2f);
            Check(transition.TryTravel("LabInterior"),"Portal works after inspection");while(transition.Busy)yield return null;
            yield return new WaitForSeconds(1.2f);Check(transition.TryTravel("MainCity"),"Return to MainCity");while(transition.Busy)yield return null;
            Check(state.Assembled&&!session.IsOpen&&EngineInspectionSession.Current==null,"Service state survives portal roundtrip, no camera ownership leak");
            motor.Teleport(playerStart,playerRotation);look.ResetPitch();
            Check(demo.enabled&&!demo.IsDemoRunning&&demo.RunCrane(),"Construction demo can acquire control after inspection");
            if(demo.IsDemoRunning){demo.ResetDemo();float end=Time.time+4;while(demo.IsDemoRunning&&Time.time<end)yield return null;}
            foreach(var renderer in session.stage.GetComponentsInChildren<Renderer>(true))Check(renderer.sharedMaterials.All(m=>m&&m.shader&&m.shader.isSupported),"Supported materials: "+renderer.name);
            Check(errors.Count==0,"No new warnings/errors: "+string.Join("; ",errors.Distinct()));
            Finish();
        }
        void Finish(){Progress="Completed";Save();Debug.Log("ENGINE_INSPECTION_CHECKS: Failures="+failures);EditorApplication.isPlaying=false;}
    }
}
