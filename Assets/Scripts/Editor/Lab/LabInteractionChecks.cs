using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using CityLab.Lab;

namespace CityLab.Editor
{
    [InitializeOnLoad]
    public static class LabInteractionChecks
    {
        static LabInteractionChecks()
        {
            EditorApplication.playModeStateChanged += state => {
                if(state==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("Lab.Interactions",false))
                {SessionState.SetBool("Lab.Interactions",false);new GameObject("Lab interaction checks").AddComponent<LabInteractionProbe>();}
            };
        }
        [MenuItem("Tools/Portal Lab/5 Test One Pickup and Furniture")]
        static void Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode first");
            EditorSceneManager.SaveOpenScenes();EditorSceneManager.OpenScene(PortalLabBuilder.LabPath,OpenSceneMode.Single);
            SessionState.SetBool("Lab.Interactions",true);EditorApplication.isPlaying=true;
        }
    }
    public sealed class LabInteractionProbe:MonoBehaviour
    {
        readonly List<string> results=new List<string>();int failures;
        void Check(bool pass,string label){results.Add((pass?"PASS: ":"FAIL: ")+label);if(!pass)failures++;}
        void OnEnable()=>EditorApplication.update+=Pump;
        void OnDisable()=>EditorApplication.update-=Pump;
        void Pump(){if(EditorApplication.isPlaying)EditorApplication.QueuePlayerLoopUpdate();}
        IEnumerator Start()
        {
            Application.runInBackground=true;yield return null;
            var player=SceneTransitionService.Instance.Player;player.ExternalSimulation=true;
            player.GetComponent<FirstPersonLook>().enabled=false;player.GetComponent<CityInputReader>().SetCapture(false);
            var view=player.GetComponentInChildren<Camera>();var interaction=player.GetComponent<PlayerInteraction>();var pickup=player.GetComponent<PlayerPickup>();
            var item=FindObjectsByType<PickupObject>(FindObjectsSortMode.None).Single(p=>p.name=="Pickup_00");
            var offset=PortalLabBuilder.Offset;
            player.Teleport(offset+new Vector3(-10,.05f,-4),Quaternion.identity);
            yield return new WaitForSeconds(.5f);
            view.transform.LookAt(item.Body.worldCenterOfMass);
            Check(ReferenceEquals(interaction.FindTarget(),item),"Camera ray selects the real pickup on a table");
            interaction.Interact();Check(pickup.Held==item,"Interact picks up exactly one object");
            yield return new WaitForSeconds(1);
            Check(Vector3.Distance(item.Body.worldCenterOfMass,view.transform.position)<1.9f,"Spring brings item within reach without parenting");
            Check(item.transform.parent && item.transform.parent.name=="Pickups","Held object stays in source scene hierarchy");
            for(int i=0;i<20;i++){player.Step(new CityInputFrame{Move=Vector2.down},.02f);yield return new WaitForFixedUpdate();}
            Check(item.Body.linearVelocity.magnitude<=4.1f,"Carry speed is bounded");
            interaction.Interact();Check(!pickup.Held&&item.Body.useGravity,"Second Interact releases and restores gravity");
            Check(item.GetComponentsInChildren<Collider>().All(c=>!Physics.GetIgnoreCollision(c,player.Body)),"Player collision pairs restored after release");
            yield return new WaitForSeconds(1);
            Check(item.transform.position.y>-.1f,"Released item remains above floor");
            // Test occlusion through the same nearest-hit query used by live input.
            player.Teleport(offset+new Vector3(-10,.05f,-4),Quaternion.identity);view.transform.LookAt(item.Body.worldCenterOfMass);
            var obstacle=GameObject.CreatePrimitive(PrimitiveType.Cube);obstacle.transform.position=view.transform.position+view.transform.forward*.4f;obstacle.transform.localScale=Vector3.one*.3f;
            Physics.SyncTransforms();Check(interaction.FindTarget()==null,"An intervening solid blocks interaction");Destroy(obstacle);
            var table=FindObjectsByType<MovableFurniture>(FindObjectsSortMode.None).First(f=>f.name=="Table_00");
            Check(table.GetComponent<PickupObject>()==null,"Heavy furniture cannot be picked up");
            Vector3 before=table.transform.position;
            player.Teleport(before+new Vector3(-2,.05f,0),Quaternion.identity);
            for(int i=0;i<65;i++){player.Step(new CityInputFrame{Move=Vector2.right},.02f);yield return new WaitForFixedUpdate();}
            float displacement=Vector3.Distance(before,table.transform.position);
            var push=player.GetComponent<PlayerFurniturePush>();
            Check(displacement>.1f&&displacement<3,"CharacterController pushes selected furniture (distance="+displacement.ToString("F3")+", player="+player.transform.position+", contacts="+(push?push.FurnitureContacts:-1)+", normal="+(push?push.LastContactNormal:Vector3.zero)+")");
            Check(Vector3.Dot(table.transform.up,Vector3.up)>.99f&&table.GetComponent<Rigidbody>().linearVelocity.magnitude<2,"Furniture stays upright with bounded speed");
            Directory.CreateDirectory("Documentation/P08_09");File.WriteAllText("Documentation/P08_09/SinglePickup.md","# Single pickup and furniture\n\n"+string.Join("\n\n",results)+"\n\nFailures: "+failures);
            if(failures==0)Debug.Log("LAB_INTERACTION_CHECK PASS");else Debug.LogError("LAB_INTERACTION_CHECK failures="+failures);
            EditorApplication.isPlaying=false;
        }
    }
}
