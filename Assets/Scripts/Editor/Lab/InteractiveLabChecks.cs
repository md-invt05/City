using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using CityLab.Lab;
using CityLab.Interior;

namespace CityLab.Editor
{
    [InitializeOnLoad]
    public static class InteractiveLabChecks
    {
        static InteractiveLabChecks()
        {
            EditorApplication.playModeStateChanged+=state=>{
                if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("InteractiveLab.Pending",false))
                {SessionState.SetBool("InteractiveLab.Pending",false);new GameObject("Interactive lab checks").AddComponent<InteractiveLabProbe>();}
            };
        }
        [MenuItem("Tools/Interactive Lab/2 Test Entrance")]
        static void Entrance()=>Run("Entrance");
        [MenuItem("Tools/Interactive Lab/4 Test Cabinet")]
        static void Cabinet()=>Run("Cabinet");
        [MenuItem("Tools/Interactive Lab/6 Test Fan Rotation")]
        static void Fan()=>Run("FanRotation");
        [MenuItem("Tools/Interactive Lab/8 Test One Wind Sample")]
        static void Wind()=>Run("WindSingle");
        [MenuItem("Tools/Interactive Lab/10 Test Three Wind Samples")]
        static void WindThree()=>Run("WindThree");
        [MenuItem("Tools/Interactive Lab/12 Test Blinds")]
        static void Blinds()=>Run("Blinds");
        [MenuItem("Tools/Interactive Lab/13 Test Integration and Capture")]
        static void Integration()=>Run("Integration");
        public static void Run(string stage)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode first");
            EditorSceneManager.SaveOpenScenes();EditorSceneManager.OpenScene(PortalLabBuilder.LabPath,OpenSceneMode.Single);
            SessionState.SetString("InteractiveLab.Stage",stage);SessionState.SetBool("InteractiveLab.Pending",true);EditorApplication.isPlaying=true;
        }
    }
    public sealed class InteractiveLabProbe:MonoBehaviour
    {
        readonly List<string> results=new List<string>();int failures;
        FirstPersonMotor player;PlayerInteraction interaction;Camera view;
        readonly Vector3 offset=PortalLabBuilder.Offset;
        void OnEnable()=>EditorApplication.update+=Pump;
        void OnDisable()=>EditorApplication.update-=Pump;
        void Pump(){if(EditorApplication.isPlaying)EditorApplication.QueuePlayerLoopUpdate();}
        void Check(bool pass,string text){results.Add((pass?"PASS: ":"FAIL: ")+text);if(!pass)failures++;}
        void Aim(Vector3 point){view.transform.LookAt(point);Physics.SyncTransforms();}
        IEnumerator Start()
        {
            Application.runInBackground=true;yield return null;
            player=SceneTransitionService.Instance.Player;player.ExternalSimulation=true;player.GetComponent<FirstPersonLook>().enabled=false;player.GetComponent<CityInputReader>().SetCapture(false);
            interaction=player.GetComponent<PlayerInteraction>();view=player.GetComponentInChildren<Camera>();
            string stage=SessionState.GetString("InteractiveLab.Stage","Entrance");
            yield return Entrance();
            if(stage=="Cabinet")yield return Cabinet();
            if(stage=="FanRotation")yield return FanRotation();
            if(stage=="WindSingle"||stage=="WindThree")yield return Wind(stage=="WindThree");
            if(stage=="Blinds")yield return Blinds();
            if(stage=="Integration"){yield return Blinds();yield return Integration();}
            Directory.CreateDirectory("Documentation/P10_11");File.WriteAllText("Documentation/P10_11/"+stage+".md","# "+stage+"\n\n"+string.Join("\n\n",results)+"\n\nFailures: "+failures);
            if(failures==0)Debug.Log("INTERACTIVE_LAB_CHECK "+stage+" PASS");else Debug.LogError("INTERACTIVE_LAB_CHECK "+stage+" failures="+failures);
            EditorApplication.isPlaying=false;
        }
        IEnumerator Entrance()
        {
            var door=FindObjectsByType<DoorController>(FindObjectsSortMode.None).Single(d=>d.name=="DoorPivot");
            player.Teleport(offset+new Vector3(-10,.05f,-6.5f),Quaternion.identity);
            Aim(door.GetComponent<BoxCollider>().bounds.center);Check(ReferenceEquals(interaction.FindTarget(),door),"E ray reaches entrance leaf");
            interaction.Interact();yield return new WaitForSeconds(1.5f);
            Check(door.IsOpen,"Entrance opens to 90 degrees (actual="+door.CurrentAngle+", blocker="+door.BlockingCollider+")");
            for(int i=0;i<35;i++){player.Step(new CityInputFrame{Move=Vector2.up},.02f);yield return new WaitForFixedUpdate();}
            Check(player.transform.position.z> -4.1f,"CharacterController walks through open entrance");
            Aim(door.GetComponent<BoxCollider>().bounds.center);Check(ReferenceEquals(interaction.FindTarget(),door),"Opened leaf remains interactable from hall");
            interaction.Interact();yield return new WaitForSeconds(1.5f);Check(door.IsClosed,"Entrance closes with collider active");
            for(int i=0;i<20;i++){player.Step(new CityInputFrame{Move=Vector2.down},.02f);yield return new WaitForFixedUpdate();}
            Check(player.transform.position.z> -4.45f,"Closed entrance blocks walking");
            var obstacle=GameObject.CreatePrimitive(PrimitiveType.Cube);obstacle.name="Door sweep obstacle";
            obstacle.transform.position=offset+new Vector3(-10.1f,1,-5.2f);obstacle.transform.localScale=new Vector3(.3f,1.7f,.3f);Physics.SyncTransforms();
            door.SetOpen(true);yield return new WaitForSeconds(1.5f);
            Check(door.Blocked&&!door.IsOpen,"Opening stops at obstacle rather than clipping through it");
            var leaf=door.GetComponent<BoxCollider>();var block=obstacle.GetComponent<Collider>();
            Check(!Physics.ComputePenetration(leaf,leaf.transform.position,leaf.transform.rotation,block,block.transform.position,block.transform.rotation,out _,out float depth)||depth<.005f,"Blocked leaf does not penetrate obstacle");
            Destroy(obstacle);yield return new WaitForSeconds(1.5f);Check(door.IsOpen,"Door continues after obstacle is removed");
            var walls=door.transform.parent.parent.GetComponentsInChildren<Collider>().Where(c=>!c.transform.IsChildOf(door.transform)&&!c.isTrigger);
            Check(walls.All(c=>!Physics.ComputePenetration(leaf,leaf.transform.position,leaf.transform.rotation,c,c.transform.position,c.transform.rotation,out _,out float d)||d<.005f),"Open leaf clears vestibule walls");
        }
        IEnumerator Cabinet()
        {
            var cabinet=FindFirstObjectByType<CabinetController>();var pickup=player.GetComponent<PlayerPickup>();
            var item=FindObjectsByType<PickupObject>(FindObjectsSortMode.None).Single(p=>p.name=="Pickup_13");
            player.Teleport(offset+new Vector3(10.6f,.05f,-8),Quaternion.identity);
            Aim(cabinet.doors[0].GetComponent<BoxCollider>().bounds.center);
            Check(interaction.FindTarget() is DoorController,"Ray reaches cabinet leaf");
            Check(!item.CanPickup&&!pickup.Take(item),"Closed cabinet blocks direct Take, independently of raycast");
            foreach(var door in cabinet.doors)door.GetComponent<Collider>().enabled=false;
            Check(!pickup.Take(item),"Closed cabinet still blocks Take with door colliders disabled");
            foreach(var door in cabinet.doors)door.GetComponent<Collider>().enabled=true;
            interaction.Interact();yield return new WaitForSeconds(.25f);Check(!cabinet.IsOpen&&!item.CanPickup,"Opening cabinet is not yet accessible");
            yield return new WaitForSeconds(1.2f);
            Check(cabinet.IsOpen,"Both cabinet leaves open ("+string.Join(",",cabinet.doors.Select(d=>d.CurrentAngle+":"+d.BlockingCollider))+")");
            Aim(item.Body.worldCenterOfMass);Check(ReferenceEquals(interaction.FindTarget(),item),"Open cabinet item is reachable through normal ray");
            interaction.Interact();Check(pickup.Held==item,"Same item can be picked up when cabinet is open");
            Check(!cabinet.SetOpen(false)&&cabinet.ClosingRefused,"Closing is refused while held item remains inside");
            yield return new WaitForSeconds(1);
            Check(!cabinet.Contains(item.Body.worldCenterOfMass),"Spring carries selected item out of cabinet");
            // Carry the object clear of the closing sweep instead of dropping it under the leaf.
            for(int i=0;i<15;i++){player.Step(new CityInputFrame{Move=Vector2.left},.02f);yield return new WaitForFixedUpdate();}
            yield return new WaitForSeconds(.8f);
            Check(pickup.TryRelease(),"Cabinet item can be safely released outside");
            cabinet.SetOpen(false);yield return new WaitForSeconds(1.2f);
            Check(cabinet.doors.All(d=>d.IsClosed),"Cabinet closes again ("+string.Join(",",cabinet.doors.Select(d=>d.CurrentAngle+":"+d.BlockingCollider))+")");
            Check(item.CanPickup,"Removed item remains available when cabinet closes");
            // Controlled test fixture: restore an object to the shelf to test spatial registration.
            item.Body.position=cabinet.transform.TransformPoint(new Vector3(0,.72f,-.07f));item.Body.linearVelocity=Vector3.zero;Physics.SyncTransforms();
            Check(!item.CanPickup&&!pickup.Take(item),"Returned item becomes protected again");
            var foreign=FindObjectsByType<PickupObject>(FindObjectsSortMode.None).Single(p=>p.name=="Pickup_21");
            foreign.Body.position=cabinet.transform.TransformPoint(new Vector3(.35f,1.3f,-.07f));foreign.Body.linearVelocity=Vector3.zero;Physics.SyncTransforms();
            Check(!foreign.CanPickup&&!pickup.Take(foreign),"A different object placed inside is also protected");
        }
        IEnumerator FanRotation()
        {
            var fan=FindFirstObjectByType<FanController>();
            player.Teleport(offset+new Vector3(2,.05f,-6),Quaternion.identity);
            Aim(fan.transform.position+Vector3.up);
            Check(ReferenceEquals(interaction.FindTarget(),fan),"E reaches fan housing");
            var housing=fan.rotor.parent.Find("FanHousing");var rotation=housing.rotation;
            interaction.Interact();yield return new WaitForSeconds(1);
            Check(fan.IsOn&&fan.RotationTravel>650,"Fan ON rotates the extracted seven-blade rotor");
            Check(Quaternion.Angle(rotation,housing.rotation)<.01f,"Fan housing remains stationary");
            interaction.Interact();float angle=fan.RotationTravel;yield return new WaitForSeconds(.4f);
            Check(!fan.IsOn&&Mathf.Approximately(angle,fan.RotationTravel),"Fan OFF stops rotor");
        }
        IEnumerator Wind(bool multiple)
        {
            var fan=FindFirstObjectByType<FanController>();var wind=fan.GetComponentInChildren<FanWindZone>();
            var items=FindObjectsByType<PickupObject>(FindObjectsSortMode.None).Where(p=>p.name.StartsWith("WindSample_")).OrderBy(p=>p.name).ToArray();
            Check(items.Length==(multiple?3:1),"Expected wind sample count");
            player.Teleport(offset+new Vector3(2,.05f,-8),Quaternion.identity);fan.SetState(false);
            var positions=items.Select(p=>p.Body.position).ToArray();var rotations=items.Select(p=>p.Body.rotation).ToArray();
            yield return new WaitForSeconds(2);
            Check(items.Select((p,i)=>Mathf.Abs(p.Body.position.x-positions[i].x)<.03f).All(v=>v),"OFF samples remain on table without horizontal propulsion");
            for(int i=0;i<items.Length;i++){items[i].Body.position=positions[i];items[i].Body.rotation=rotations[i];items[i].Body.linearVelocity=Vector3.zero;items[i].Body.angularVelocity=Vector3.zero;}
            Physics.SyncTransforms();fan.SetState(true);
            Check(wind.ForceFor(items[0]).x>0,"ON applies force along +X");
            yield return new WaitForSeconds(4);
            Check(items.Select((p,i)=>p.Body.position.x-positions[i].x>.5f).All(v=>v),"ON moves all samples along table: "+string.Join(", ",items.Select((p,i)=>p.name+" dx="+(p.Body.position.x-positions[i].x)+" force="+wind.ForceFor(p).magnitude)));
            Check(items.Any(p=>p.Body.position.y<.5f),"Airflow can push sample off table");
            fan.SetState(false);
            // Controlled stationary fixtures isolate attenuation and obstruction from gravity/contact friction.
            var item=items[0];item.Body.useGravity=false;item.Body.position=wind.transform.TransformPoint(new Vector3(0,-.09f,1));item.Body.linearVelocity=Vector3.zero;Physics.SyncTransforms();fan.SetState(true);
            float near=wind.ForceFor(item).magnitude;
            item.Body.position=wind.transform.TransformPoint(new Vector3(0,-.09f,2.8f));Physics.SyncTransforms();float far=wind.ForceFor(item).magnitude;
            Check(near>far&&far>0,"Force attenuates with axial distance");
            item.Body.position=wind.transform.TransformPoint(new Vector3(.4f,-.09f,1));Physics.SyncTransforms();Check(wind.ForceFor(item).magnitude<near,"Force attenuates away from flow axis");
            item.Body.position=wind.transform.TransformPoint(new Vector3(0,-.09f,1));item.Body.linearVelocity=wind.transform.forward*4+Vector3.down*5;Physics.SyncTransforms();
            Check(wind.ForceFor(item)==Vector3.zero&&item.Body.linearVelocity.y==-5,"Air-speed limit does not clamp falling velocity");item.Body.linearVelocity=Vector3.zero;
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="Wind test barrier";wall.transform.position=wind.transform.position+wind.transform.forward*.5f;wall.transform.localScale=new Vector3(.08f,1,1);Physics.SyncTransforms();
            Check(wind.ForceFor(item)==Vector3.zero,"Solid barrier blocks airflow");Destroy(wall);yield return null;
            item.Body.mass=2;Check(wind.ForceFor(item)==Vector3.zero,"Heavy pickups excluded");item.Body.mass=.05f;
            var pickup=player.GetComponent<PlayerPickup>();Check(pickup.Take(item)&&wind.ForceFor(item)==Vector3.zero,"Held pickups excluded");pickup.TryRelease();
            item.Body.isKinematic=true;Check(wind.ForceFor(item)==Vector3.zero,"Kinematic bodies excluded");item.Body.isKinematic=false;
            Check(wind.ForceFor(null)==Vector3.zero,"Non-pickup furniture and player excluded");
            fan.SetState(false);Check(wind.ForceFor(item)==Vector3.zero,"OFF applies no force");
        }
        IEnumerator Blinds()
        {
            var blinds=FindFirstObjectByType<BlindsController>();
            player.Teleport(offset+new Vector3(9.8f,.05f,9.1f),Quaternion.identity);Aim(blinds.transform.Find("Control").position);
            Check(ReferenceEquals(interaction.FindTarget(),blinds),"E ray reaches blind handle at accessible height");
            interaction.Interact();yield return new WaitForSeconds(.3f);
            Check(blinds.CurrentAngle>0&&blinds.CurrentAngle<80,"Blinds move gradually");
            interaction.Interact();yield return new WaitForSeconds(.5f);Check(blinds.CurrentAngle<.1f,"Repeated E reverses moving blinds");
            interaction.Interact();yield return new WaitForSeconds(1);
            Check(Mathf.Abs(blinds.CurrentAngle-80)<.1f&&blinds.slats.Length==16,"All 16 slats open to 80 degrees");
            Check(blinds.slats.All(s=>s.gameObject.activeInHierarchy&&Quaternion.Angle(s.localRotation,Quaternion.Euler(80,0,0))<.1f),"Slats stay visible and rotate synchronously");
            interaction.Interact();yield return new WaitForSeconds(1);Check(blinds.CurrentAngle<.1f,"Blinds fully close");
        }
        void Capture(string name,Vector3 stand,Vector3 target)
        {
            Directory.CreateDirectory("Documentation/P10_11");player.Teleport(offset+stand,Quaternion.identity);Aim(offset+target);
            CityValidation.Capture(view,"Documentation/P10_11/"+name+".png");
        }
        IEnumerator Integration()
        {
            var session=SceneTransitionService.Instance;var scope=session.Current;
            var root=scope.transform;var fan=root.GetComponentInChildren<FanController>();var wind=fan.GetComponentInChildren<FanWindZone>();
            var blinds=root.GetComponentInChildren<BlindsController>();var cabinet=root.GetComponentInChildren<CabinetController>();
            var door=root.GetComponentsInChildren<DoorController>().Single(d=>d.name=="DoorPivot");
            var lightSwitch=root.GetComponentInChildren<LightSwitch>();var items=root.GetComponentsInChildren<PickupObject>();
            Check(items.Length==27,"27 portable items including three wind specimens");
            Check(root.GetComponentsInChildren<Transform>().All(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)==0),"No Missing Scripts");
            Check(root.GetComponentsInChildren<Renderer>().All(r=>r.sharedMaterials.All(m=>m&&m.shader&&m.shader.isSupported))&&root.GetComponentsInChildren<MeshFilter>().All(m=>m.sharedMesh),"Materials and meshes valid");
            Check(root.GetComponentsInChildren<Rigidbody>().All(b=>b.GetComponent<PickupObject>()||b.GetComponent<MovableFurniture>()||b.GetComponent<DoorController>()||b.GetComponent<PortalController>()),"Only pickup, movable-furniture, door and portal-trigger rigidbodies");
            Capture("Cabinet_Closed",new Vector3(10,.05f,-8),new Vector3(12.8f,1.2f,-8));
            cabinet.SetOpen(true);yield return new WaitForSeconds(1.2f);Capture("Cabinet_Open",new Vector3(10,.05f,-8),new Vector3(12.8f,1.2f,-8));
            Capture("Blinds_Closed",new Vector3(8,.05f,7.2f),new Vector3(8,2.15f,10.65f));
            blinds.SetOpen(true);yield return new WaitForSeconds(1);Capture("Blinds_Open",new Vector3(8,.05f,7.2f),new Vector3(8,2.15f,10.65f));
            Capture("Fan_Experiment",new Vector3(6,.05f,-8.4f),new Vector3(3.9f,1,-6));
            // A genuine E interaction while carrying must release, never toggle a mechanism simultaneously.
            var sample=items.Single(p=>p.name=="WindSample_0");var pickup=player.GetComponent<PlayerPickup>();
            player.Teleport(offset+new Vector3(3,.05f,-8),Quaternion.identity);Aim(sample.Body.worldCenterOfMass);
            Check(pickup.Take(sample),"Can hold a light wind specimen");Aim(fan.transform.position+Vector3.up);interaction.Interact();
            Check(!pickup.Held&&!fan.IsOn,"E while carrying releases without switching fan");
            player.Teleport(offset+new Vector3(2,.05f,-6),Quaternion.identity);Aim(fan.transform.position+Vector3.up);interaction.Interact();Check(fan.IsOn,"Normal E enables fan");
            // Freeze mechanisms part-way through their movement, using the production scope.
            cabinet.SetOpen(false);blinds.SetOpen(false);door.SetOpen(false);yield return new WaitForSeconds(.2f);
            scope.SetPaused(true);float doorAngle=door.CurrentAngle,blindAngle=blinds.CurrentAngle,rotorAngle=fan.RotationTravel;
            var leafAngles=cabinet.doors.Select(d=>d.CurrentAngle).ToArray();var frozen=items.Select(p=>p.Body.position).ToArray();
            yield return new WaitForSeconds(.6f);
            Check(doorAngle==door.CurrentAngle&&blindAngle==blinds.CurrentAngle&&rotorAngle==fan.RotationTravel&&cabinet.doors.Select((d,i)=>d.CurrentAngle==leafAngles[i]).All(v=>v),"Scope pause freezes incomplete door, cabinet, blinds and rotor motion");
            Check(wind.ForceFor(sample)==Vector3.zero&&items.Select((p,i)=>Vector3.Distance(p.Body.position,frozen[i])<.001f).All(v=>v),"Paused wind and item physics remain frozen");
            scope.SetPaused(false);yield return new WaitForSeconds(1.5f);
            Check(door.IsClosed&&cabinet.doors.All(d=>d.IsClosed)&&blinds.CurrentAngle<.1f&&fan.RotationTravel>rotorAngle,"All mechanisms resume their previous targets");
            Capture("Entrance_Closed",new Vector3(-10,.05f,-6.5f),new Vector3(-10,1.3f,-4.5f));
            door.SetOpen(true);yield return new WaitForSeconds(1.5f);Capture("Entrance_Open",new Vector3(-10,.05f,-6.5f),new Vector3(-10,1.3f,-4.5f));
            cabinet.SetOpen(true);blinds.SetOpen(true);yield return new WaitForSeconds(1.5f);
            player.Teleport(offset+new Vector3(-12,.05f,-6),Quaternion.identity);Aim(lightSwitch.transform.position);interaction.Interact();Check(!lightSwitch.IsOn,"Existing light interaction works inside vestibule");
            // Enter the actual portal trigger by walking from the arrival area.
            player.Teleport(offset+new Vector3(-10,.05f,-6),Quaternion.identity);int before=session.CompletedTransitions;
            for(int i=0;i<40&&!session.Busy;i++){player.Step(new CityInputFrame{Move=Vector2.down},.02f);yield return new WaitForFixedUpdate();}
            float deadline=Time.realtimeSinceStartup+30;while(session.Busy&&Time.realtimeSinceStartup<deadline)yield return null;
            Check(session.CompletedTransitions==before+1&&session.Current.gameObject.scene.name=="MainCity","Walking into portal returns to city");
            float retainedAngle=fan.RotationTravel;var retained=items.Select(p=>p.Body.position).ToArray();
            var cars=FindObjectsByType<CityLab.Traffic.CarAI>(FindObjectsSortMode.None);var travelled=cars.Select(c=>c.Travelled).ToArray();
            yield return new WaitForSeconds(12);
            Check(scope.Paused&&fan.RotationTravel==retainedAngle&&fan.IsOn&&blinds.TargetOpen&&cabinet.IsOpen,"City visit preserves mechanisms and pauses laboratory");
            Check(items.Select((p,i)=>Vector3.Distance(p.Body.position,retained[i])<.001f).All(v=>v),"Laboratory item positions survive city visit");
            Check(cars.Length==12&&cars.Select((c,i)=>c.Travelled-travelled[i]).Sum()>10&&cars.All(c=>c.RedEntries==0),"12-car traffic resumes without red-light entries");
            // City arrival faces south. Turn north and physically enter its portal again.
            player.Teleport(session.Current.arrival.position,Quaternion.identity);before=session.CompletedTransitions;
            for(int i=0;i<55&&!session.Busy;i++){player.Step(new CityInputFrame{Move=Vector2.up},.02f);yield return new WaitForFixedUpdate();}
            deadline=Time.realtimeSinceStartup+30;while(session.Busy&&Time.realtimeSinceStartup<deadline)yield return null;
            Check(session.CompletedTransitions==before+1&&session.Current==scope,"Walking into city portal returns to laboratory");
            Check(!scope.Paused&&fan.IsOn&&cabinet.IsOpen&&blinds.CurrentAngle>79&&!lightSwitch.IsOn,"Mechanism and light states survive portal round trip");
            Check(items.All(p=>!p.Body.isKinematic),"Returning restores portable rigidbodies");
            Check(FindObjectsByType<FirstPersonMotor>(FindObjectsSortMode.None).Length==1&&FindObjectsByType<Camera>(FindObjectsSortMode.None).Count(c=>c.enabled)==1&&FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Count(a=>a.enabled)==1,"Exactly one player, active camera and AudioListener");
            lightSwitch.SetState(true);fan.SetState(false);
        }
    }
}
