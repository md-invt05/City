using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using CityLab.Lab;
using CityLab.Traffic;

namespace CityLab.Editor
{
    [InitializeOnLoad]
    public static class PortalLabChecks
    {
        const string Pending="PortalLab.Checks";
        static PortalLabChecks()
        {
            EditorApplication.playModeStateChanged+=state=>
            {
                if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Pending,false))
                {SessionState.SetBool(Pending,false);new GameObject("Portal lab checks").AddComponent<PortalLabProbe>();}
            };
        }
        [MenuItem("Tools/Portal Lab/2 Test Portals and Shell")]
        static void Run()=>Start(PortalLabBuilder.CityPath);
        [MenuItem("Tools/Portal Lab/3 Test Direct Lab Start")]
        static void Direct()=>Start(PortalLabBuilder.LabPath);
        static void Start(string path)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode first");
            EditorSceneManager.SaveOpenScenes();EditorSceneManager.OpenScene(path,OpenSceneMode.Single);
            SessionState.SetBool(Pending,true);EditorApplication.isPlaying=true;
        }
    }
    public sealed class PortalLabProbe:MonoBehaviour
    {
        readonly List<string> results=new List<string>();int failures;SceneTransitionService session;FirstPersonMotor motor;
        void Check(bool pass,string message){results.Add((pass?"PASS: ":"FAIL: ")+message);if(!pass)failures++;}
        void OnEnable(){EditorApplication.update+=Pump;}
        void OnDisable(){EditorApplication.update-=Pump;}
        void Pump(){if(EditorApplication.isPlaying)EditorApplication.QueuePlayerLoopUpdate();}
        IEnumerator Cross()
        {
            int before=session.CompletedTransitions;var scope=session.Current;
            motor.Teleport(scope.arrival.position,scope.arrival.rotation);motor.ExternalSimulation=true;
            float until=Time.realtimeSinceStartup+1.2f;while(Time.realtimeSinceStartup<until)yield return null;
            var portal=scope.gameObject.scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<PortalController>()).First();
            float deadline=Time.realtimeSinceStartup+15;
            while(session.CompletedTransitions==before&&Time.realtimeSinceStartup<deadline)
            {
                if(!session.Busy)
                {
                    var delta=portal.transform.position-motor.transform.position;delta.y=0;
                    var local=motor.transform.InverseTransformDirection(delta.normalized);
                    motor.Step(new CityInputFrame{Move=new Vector2(local.x,local.z)},.02f);
                }
                yield return new WaitForFixedUpdate();
            }
            while(session.Busy&&Time.realtimeSinceStartup<deadline)yield return null;
            Check(session.CompletedTransitions==before+1,"Walk into portal switches exactly once: "+scope.gameObject.scene.name+" -> "+session.Current.gameObject.scene.name);
            Check(!session.TryTravel(scope.gameObject.scene.name),"Immediate repeat is rejected by cooldown");
            Check(Vector3.Distance(motor.transform.position,session.Current.arrival.position)<.2f,"Spawn matches destination marker");
            Check(FindObjectsByType<FirstPersonMotor>(FindObjectsSortMode.None).Length==1&&FindObjectsByType<Camera>(FindObjectsSortMode.None).Count(c=>c.enabled)==1&&FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Count(a=>a.enabled)==1,"Exactly one player, camera and AudioListener");
        }
        IEnumerator Start()
        {
            Application.runInBackground=true;yield return null;
            session=SceneTransitionService.Instance;motor=session.Player;motor.ExternalSimulation=true;motor.GetComponent<FirstPersonLook>().enabled=false;motor.GetComponent<CityInputReader>().SetCapture(false);
            bool direct=session.Current.isLaboratory;
            if(direct){Check(motor.transform.position.x>980,"Direct Lab start creates player at lab spawn");yield return Cross();}
            var cars=FindObjectsByType<CarAI>(FindObjectsSortMode.None);float initialTravel=cars.Sum(c=>c.Travelled);
            for(int i=0;i<5;i++)
            {
                yield return Cross();
                if(!session.Current.isLaboratory)break;
                var positions=cars.Select(c=>c.transform.position).ToArray();var distances=cars.Select(c=>c.Travelled).ToArray();
                var otherActors=FindObjectsByType<PedestrianAI>(FindObjectsSortMode.None).Select(p=>p.transform).Concat(FindObjectsByType<TrainController>(FindObjectsSortMode.None).Select(t=>t.transform)).ToArray();
                var actorPositions=otherActors.Select(t=>t.position).ToArray();
                float until=Time.realtimeSinceStartup+.5f;while(Time.realtimeSinceStartup<until)yield return null;
                Check(cars.Select((c,index)=>Vector3.Distance(c.transform.position,positions[index])<.001f&&Mathf.Abs(c.Travelled-distances[index])<.001f).All(v=>v),"City cars remain frozen while laboratory is active");
                Check(otherActors.Select((t,index)=>Vector3.Distance(t.position,actorPositions[index])<.001f).All(v=>v),"Pedestrians and train remain frozen in laboratory");
                Check(cars.All(c=>c.gameObject.activeInHierarchy),"Paused cars stay active and keep their intersection reservations");
                if(i==0)
                {
                    for(int k=0;k<80;k++)motor.Step(default,.02f);
                    Check(motor.Body.isGrounded&&motor.transform.position.y>-.1f,"Lab spawn settles on floor");
                    motor.Teleport(PortalLabBuilder.Offset+new Vector3(8,.05f,8),Quaternion.identity);
                    for(int k=0;k<160;k++){motor.Step(new CityInputFrame{Move=Vector2.up},.02f);if(k%20==0)yield return null;}
                    Check(motor.transform.position.z<10.8f&&motor.transform.position.z>10,"North wall blocks walking");
                    motor.Teleport(PortalLabBuilder.Offset+new Vector3(-10,-11,-6),Quaternion.identity);motor.Step(default,.02f);
                    Check(Vector3.Distance(motor.transform.position,session.Current.arrival.position)<.1f,"Fall recovery uses lab spawn, not city spawn");
                }
                yield return Cross();
            }
            Check(cars.Sum(c=>c.Travelled)>initialTravel+5,"Traffic resumes after returning to city");
            Check(cars.All(c=>c.RedEntries==0),"No red-light entries after repeated pause and resume");
            Directory.CreateDirectory("Documentation/P08_09");string name=direct?"DirectStart":"Portals";
            File.WriteAllText("Documentation/P08_09/"+name+".md","# "+name+"\n\n"+string.Join("\n\n",results)+"\n\nFailures: "+failures);
            if(failures>0)Debug.LogError("PORTAL_LAB_CHECK: "+name+" failures="+failures);else Debug.Log("PORTAL_LAB_CHECK: "+name+" PASS");EditorApplication.isPlaying=false;
        }
    }
}
