using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using CityLab.Lab;
using CityLab.Traffic;

namespace CityLab.Editor
{
    [InitializeOnLoad]
    public static class LabFinalChecks
    {
        static LabFinalChecks()
        {
            EditorApplication.playModeStateChanged+=state=>{
                if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("Lab.Final",false))
                {SessionState.SetBool("Lab.Final",false);new GameObject("Lab final checks").AddComponent<LabFinalProbe>();}
            };
        }
        [MenuItem("Tools/Portal Lab/7 Test Completed Laboratory")]
        static void Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode first");
            EditorSceneManager.SaveOpenScenes();EditorSceneManager.OpenScene(PortalLabBuilder.LabPath,OpenSceneMode.Single);
            SessionState.SetBool("Lab.Final",true);EditorApplication.isPlaying=true;
        }
        [MenuItem("Tools/Portal Lab/7b Diagnose Pickup Reach")]
        static void Quick(){SessionState.SetBool("Lab.Quick",true);Run();}
        [MenuItem("Tools/Portal Lab/8 Save and Open MainCity")]
        static void Finish()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode first");
            PortalLabBuilder.OpenLab();PortalLabBuilder.SaveStage("Verified");
            var scene=EditorSceneManager.OpenScene(PortalLabBuilder.CityPath,OpenSceneMode.Single);
            scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<SceneActivityScope>()).Single().ApplyEnvironment();
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        }
    }
    public sealed class LabFinalProbe:MonoBehaviour
    {
        readonly List<string> results=new List<string>();int failures;
        SceneTransitionService session;FirstPersonMotor motor;Camera view;PlayerInteraction interaction;PlayerPickup pickup;
        readonly Vector3 offset=PortalLabBuilder.Offset;
        void Check(bool pass,string text){results.Add((pass?"PASS: ":"FAIL: ")+text);if(!pass)failures++;}
        void OnEnable()=>EditorApplication.update+=Pump;
        void OnDisable()=>EditorApplication.update-=Pump;
        void Pump(){if(EditorApplication.isPlaying)EditorApplication.QueuePlayerLoopUpdate();}
        IEnumerator Walk(Vector3 localTarget)
        {
            Vector3 target=offset+localTarget;float timeout=Time.time+12;
            while(Vector3.ProjectOnPlane(target-motor.transform.position,Vector3.up).magnitude>.18f&&Time.time<timeout)
            {
                Vector3 direction=motor.transform.InverseTransformDirection(Vector3.ProjectOnPlane(target-motor.transform.position,Vector3.up).normalized);
                motor.Step(new CityInputFrame{Move=new Vector2(direction.x,direction.z)},.02f);yield return new WaitForFixedUpdate();
            }
            Check(Vector3.ProjectOnPlane(target-motor.transform.position,Vector3.up).magnitude<.25f,"Walk reaches zone "+localTarget);
        }
        IEnumerator Travel(string destination)
        {
            yield return new WaitForSecondsRealtime(1.2f);
            int before=session.CompletedTransitions;Check(session.TryTravel(destination),"Transition request accepted: "+destination);
            float deadline=Time.realtimeSinceStartup+20;
            while(session.Busy&&Time.realtimeSinceStartup<deadline)yield return null;
            Check(!session.Busy&&session.CompletedTransitions==before+1,"Transition completed: "+destination);
        }
        IEnumerator Grab(PickupObject item,Vector3 playerPosition)
        {
            motor.Teleport(playerPosition,Quaternion.identity);view.transform.LookAt(item.Body.worldCenterOfMass);Physics.SyncTransforms();
            yield return new WaitForFixedUpdate();
            var hit=Physics.RaycastAll(view.transform.position,view.transform.forward,2.5f,~0,QueryTriggerInteraction.Ignore).Where(h=>!h.collider.transform.IsChildOf(motor.transform)).OrderBy(h=>h.distance).FirstOrDefault();
            Check(ReferenceEquals(interaction.FindTarget(),item),"Nearest ray can reach "+item.name+" (hit="+(hit.collider?hit.collider.name:"none")+", distance="+Vector3.Distance(view.transform.position,item.Body.worldCenterOfMass).ToString("F2")+", camera="+view.transform.position+", item="+item.Body.worldCenterOfMass+")");
            interaction.Interact();Check(pickup.Held==item,"Pick up "+item.name);
            yield return new WaitForSeconds(.7f);
        }
        IEnumerator Start()
        {
            Application.runInBackground=true;yield return null;
            bool quick=SessionState.GetBool("Lab.Quick",false);SessionState.SetBool("Lab.Quick",false);
            session=SceneTransitionService.Instance;motor=session.Player;motor.ExternalSimulation=true;
            motor.GetComponent<FirstPersonLook>().enabled=false;motor.GetComponent<CityInputReader>().SetCapture(false);
            view=motor.GetComponentInChildren<Camera>();interaction=motor.GetComponent<PlayerInteraction>();pickup=motor.GetComponent<PlayerPickup>();
            var root=session.Current.transform;var items=root.GetComponentsInChildren<PickupObject>();
            var entrance=root.GetComponentsInChildren<CityLab.Interior.DoorController>().FirstOrDefault(d=>d.name=="DoorPivot");
            string output=entrance?"Documentation/P10_11":"Documentation/P08_09";Directory.CreateDirectory(output);
            Check(items.Length==(entrance?27:24),"Expected portable-object count: "+items.Length);
            Check(root.GetComponentsInChildren<MovableFurniture>().Count(f=>f.GetComponent<Rigidbody>().mass==25)==2&&root.GetComponentsInChildren<MovableFurniture>().Count(f=>f.GetComponent<Rigidbody>().mass==7)==4,"Only 2 tables and 4 chairs have movable-furniture bodies");
            Check(root.GetComponentsInChildren<Transform>().All(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)==0),"No Missing Scripts");
            Check(root.GetComponentsInChildren<Renderer>().All(r=>r.sharedMaterials.All(m=>m))&&root.GetComponentsInChildren<MeshFilter>().All(m=>m.sharedMesh),"No empty materials or missing meshes");
            yield return new WaitForSeconds(1);
            Check(items.All(i=>i.transform.position.y>-.08f),"All objects settle above floor");
            // Visit each functional area using the same motor as normal input.
            motor.Teleport(offset+new Vector3(-10,.05f,-6),Quaternion.identity);
            if(entrance)
            {
                view.transform.LookAt(entrance.GetComponent<BoxCollider>().bounds.center);Physics.SyncTransforms();interaction.Interact();
                // Arrival is near the swing sector. Make room by walking, not teleporting through the leaf.
                for(int i=0;i<6;i++){motor.Step(new CityInputFrame{Move=Vector2.down},.02f);yield return new WaitForFixedUpdate();}
                yield return new WaitForSeconds(1.5f);
                Check(entrance.IsOpen,"Open vestibule door through E before walking");
                if(!quick){yield return Walk(new Vector3(-10,0,-3.7f));yield return Walk(new Vector3(-8,0,-3.7f));yield return Walk(new Vector3(-8,0,-3));yield return Walk(new Vector3(0,0,-3));}
            }
            if(!quick)foreach(var point in entrance?new[]{Vector3.zero,new Vector3(-2,0,0),new Vector3(-2,0,6),new Vector3(9,0,6),new Vector3(10,0,3),new Vector3(7,0,3),new Vector3(7,0,-6)}:new[]{new Vector3(-10,0,-5),new Vector3(0,0,-5),Vector3.zero,new Vector3(-2,0,0),new Vector3(-2,0,6),new Vector3(9,0,6),new Vector3(10,0,3),new Vector3(7,0,3),new Vector3(7,0,-6)})yield return Walk(point);
            int[] ids={0,13,18,20};
            foreach(int id in ids)
            {
                if(id==13&&entrance){root.GetComponentInChildren<CityLab.Interior.CabinetController>().SetOpen(true);yield return new WaitForSeconds(1.2f);}
                var item=items.Single(i=>i.name=="Pickup_"+id.ToString("00"));Vector3 p=item.transform.position;
                Vector3 stand=id==13||id==18?p+Vector3.left*1.6f:p+Vector3.back*1.65f;stand.y=.05f;
                yield return Grab(item,stand);
                Check(pickup.TryRelease(),"Safe release "+item.name);
                yield return new WaitForSeconds(.3f);
                Check(item.GetComponentsInChildren<Collider>().All(c=>!Physics.GetIgnoreCollision(c,motor.Body)),"Restore player collisions "+item.name);
            }
            if(quick){File.WriteAllText(output+"/ReachDiagnostics.md",string.Join("\n\n",results));EditorApplication.isPlaying=false;yield break;}
            var wallItem=items.Single(i=>i.name=="Pickup_20");
            Vector3 wallStand=wallItem.transform.position+Vector3.back*1.7f;wallStand.y=.05f;
            yield return Grab(wallItem,wallStand);
            motor.Teleport(offset+new Vector3(-13.15f,.05f,7.3f),Quaternion.Euler(0,-90,0));view.transform.localRotation=Quaternion.identity;
            yield return new WaitForSeconds(2);
            bool penetrates=false;
            foreach(var a in wallItem.GetComponentsInChildren<Collider>())foreach(var b in root.Find("Shell").GetComponentsInChildren<Collider>())
                if(Physics.ComputePenetration(a,a.transform.position,a.transform.rotation,b,b.transform.position,b.transform.rotation,out _,out float depth)&&depth>.02f)penetrates=true;
            Check(pickup.Held==wallItem&&!penetrates&&wallItem.Body.linearVelocity.magnitude<=4.1f,"Holding beside wall does not penetrate shell or accelerate without bound");
            bool releasedBesideWall=pickup.TryRelease();
            if(!releasedBesideWall)
            {
                Check(pickup.Held==wallItem&&pickup.ReleaseBlocked,"Unsafe release beside wall is refused with feedback");
                Check(!session.TryTravel("MainCity")&&!session.Busy,"Portal refuses transition when release is unsafe");
                for(int i=0;i<20;i++){motor.Step(new CityInputFrame{Move=Vector2.down},.02f);yield return new WaitForFixedUpdate();}
                yield return new WaitForSeconds(.8f);
            }
            Check(pickup.TryRelease(),"Safe release after making room beside wall");
            var lightSwitch=root.GetComponentInChildren<LightSwitch>();
            motor.Teleport(offset+new Vector3(-12,.05f,-6),Quaternion.identity);view.transform.LookAt(lightSwitch.transform.position);Physics.SyncTransforms();
            Check(ReferenceEquals(interaction.FindTarget(),lightSwitch),"Switch is reachable through normal camera query");
            interaction.Interact();Check(!lightSwitch.IsOn&&lightSwitch.lights.All(l=>!l.enabled),"E switches main lights off");
            interaction.Interact();Check(lightSwitch.IsOn&&lightSwitch.lights.All(l=>l.enabled),"E switches main lights on");
            motor.Teleport(offset+new Vector3(-1,.05f,-8),Quaternion.identity);view.transform.LookAt(offset+new Vector3(3,1.3f,4));
            yield return new WaitForSeconds(.5f);CityValidation.Capture(view,output+"/Lighting_ON.png");
            lightSwitch.SetState(false);yield return new WaitForSeconds(.5f);CityValidation.Capture(view,output+"/Lighting_OFF.png");
            // No carried object may cross scenes; released objects retain location and switch state.
            var transferItem=items.Single(i=>i.name=="Pickup_21");Vector3 transferStand=transferItem.transform.position+Vector3.back*1.7f;transferStand.y=.05f;
            yield return Grab(transferItem,transferStand);
            Check(pickup.Held==transferItem,"Transfer test begins with an actually held item");
            yield return Travel("MainCity");
            Check(!pickup.Held&&transferItem.gameObject.scene.name=="LabInterior","Portal releases object in original scene");
            Check(items.All(i=>i.Body.isKinematic),"Inactive laboratory physics is frozen");
            var retained=items.Select(i=>i.transform.position).ToArray();
            var cars=FindObjectsByType<CarAI>(FindObjectsSortMode.None);var travelled=cars.Select(c=>c.Travelled).ToArray();
            yield return new WaitForSeconds(12);
            Check(cars.Length==12&&cars.Select((c,i)=>c.Travelled-travelled[i]).Sum()>10,"12-car traffic continues during city visit");
            Check(cars.All(c=>c.RedEntries==0),"No red-light entries in traffic regression");
            Check(items.Select((i,index)=>Vector3.Distance(i.transform.position,retained[index])<.001f).All(v=>v),"Hidden props retain their positions");
            yield return Travel("LabInterior");
            Check(!lightSwitch.IsOn&&lightSwitch.lights.All(l=>!l.enabled),"Switch OFF state survives round trip");
            Check(items.All(i=>!i.Body.isKinematic),"Returning restores dynamic object bodies");
            Check(FindObjectsByType<FirstPersonMotor>(FindObjectsSortMode.None).Length==1&&FindObjectsByType<Camera>(FindObjectsSortMode.None).Count(c=>c.enabled)==1&&FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Count(a=>a.enabled)==1,"One player, camera, and AudioListener after return");
            lightSwitch.SetState(true);
            // Render the real player camera at the requested resolution during frame sampling.
            motor.Teleport(offset+new Vector3(-1,.05f,-8),Quaternion.identity);view.transform.LookAt(offset+new Vector3(3,1.3f,4));
            var rt=RenderTexture.GetTemporary(1920,1080,24);var old=view.targetTexture;view.targetTexture=rt;
            yield return new WaitForSecondsRealtime(3);
            var frames=new List<float>();float deadlineFrames=Time.realtimeSinceStartup+10,last=Time.realtimeSinceStartup;
            while(Time.realtimeSinceStartup<deadlineFrames){yield return null;float now=Time.realtimeSinceStartup;frames.Add(now-last);last=now;}
            view.targetTexture=old;RenderTexture.ReleaseTemporary(rt);frames.Sort();
            results.Add("Performance: 1920x1080 player camera rendered to texture in Editor; "+(1/frames.Average()).ToString("F1",CultureInfo.InvariantCulture)+" average FPS; p95 "+(frames[(int)(frames.Count*.95f)]*1000).ToString("F1",CultureInfo.InvariantCulture)+" ms; "+frames.Count+" samples. Not a standalone-build benchmark.");
            File.WriteAllText(output+"/FinalChecks.md","# Laboratory acceptance\n\n"+string.Join("\n\n",results)+"\n\nFailures: "+failures);
            if(failures==0)Debug.Log("LAB_FINAL_CHECK PASS");else Debug.LogError("LAB_FINAL_CHECK failures="+failures);
            EditorApplication.isPlaying=false;
        }
    }
}
