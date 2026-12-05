using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CityLab.Construction;
using UnityEditor;
using UnityEngine;
namespace CityLab.Editor.Construction
{
    [InitializeOnLoad]public static class CraneDemoChecks
    {
        const string Key="Construction.CraneDemo";
        static CraneDemoChecks(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){SessionState.SetBool(Key,false);new GameObject("Crane demo acceptance").AddComponent<CraneDemoProbe>();}};}
        [MenuItem("Tools/Construction/19 Test Three Crane Demos")]
        static void Run(){ConstructionPreparation.RequireEdit();Application.runInBackground=true;EditorApplication.isPaused=false;SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
    }
    public sealed class CraneDemoProbe:MonoBehaviour
    {
        public string Progress;
        void OnEnable(){Application.runInBackground=true;EditorApplication.update+=Pump;}
        void OnDisable()=>EditorApplication.update-=Pump;
        void Pump(){if(EditorApplication.isPlaying)EditorApplication.QueuePlayerLoopUpdate();}
        IEnumerator Start()
        {
            yield return null;yield return new WaitForSeconds(2);
            var d=FindFirstObjectByType<ConstructionDemoController>();var report=new List<string>();int failures=0;
            void Check(bool ok,string message){report.Add((ok?"PASS: ":"FAIL: ")+message);if(!ok)failures++;}
            var crane=d.crane.machine;var cargo=d.crane.cargo.material.Body;
            float mass=cargo.mass;cargo.mass=501;Check(!crane.hook.TryAttach(0),"Refuses load over 500kg");cargo.mass=mass;
            Check(!crane.hook.TryAttach(1),"Refuses moving-hook capture");
            for(int cycle=1;cycle<=3;cycle++)
            {
                int attach=crane.hook.Attaches,release=crane.hook.Releases;
                Check(d.RunCrane(),"Cycle "+cycle+" starts");float end=Time.time+220;var previous=cargo.position;float largest=0;var last=d.crane.State;
                while(d.IsDemoRunning&&Time.time<end)
                {
                    Progress=d.Message;float distance=Vector3.Distance(previous,cargo.position);largest=Mathf.Max(largest,distance);previous=cargo.position;
                    if(d.crane.State!=last){report.Add("Cycle "+cycle+": "+d.crane.State+" cargo="+cargo.position.ToString("F2"));last=d.crane.State;}
                    yield return new WaitForFixedUpdate();
                }
                Check(d.crane.State==CraneDemoController.Stage.Completed,"Cycle "+cycle+" completes: "+d.Message);
                Check(crane.hook.Attaches==attach+1&&crane.hook.Releases==release+1,"One attach/release, no joint leak");
                Check(d.crane.Lifted>=3,"Real load raised: "+d.crane.Lifted.ToString("F2"));
                Check(Vector2.Distance(new Vector2(cargo.position.x,cargo.position.z),new Vector2(250,32))<.5f,"Cargo delivered to foundation: "+cargo.position.ToString("F2"));
                Check(!cargo.isKinematic&&!d.crane.cargo.Attached&&cargo.GetComponents<FixedJoint>().Length==0,"Free dynamic cargo after release");
                Check(largest<.35f,"No position jump per physics step: "+largest.ToString("F3"));
                if(cycle==1){var camera=Camera.main;var eye=new Vector3(269,18,3);camera.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(new Vector3(246,8,26)-eye));CityValidation.Capture(camera,ConstructionPreparation.Reports+"/CraneDelivery.png");}
                d.ResetDemo();while(d.IsDemoRunning)yield return null;yield return new WaitForSeconds(2);
            }
            var block=GameObject.CreatePrimitive(PrimitiveType.Cube);block.name="Test hook obstacle";block.transform.position=crane.hook.body.position+Vector3.right;block.transform.localScale=new Vector3(.2f,2,2);Physics.SyncTransforms();
            Check(!crane.hook.ClearMovement(crane.hook.body.position+Vector3.right*2),"Hook sweep rejects obstacle");Destroy(block);
            File.WriteAllText(ConstructionPreparation.Reports+"/CraneDemoChecks.md","# Three runtime crane cycles with Reset\n\n"+string.Join("\n\n",report)+"\n\nFailures: "+failures);Debug.Log("CRANE_DEMO_CHECKS: Failures="+failures);EditorApplication.isPlaying=false;
        }
    }
}
