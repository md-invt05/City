using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CityLab.Editor
{
    [InitializeOnLoad]
    public static class CityPlayModeChecks
    {
        const string Pending="CityLab.RunPlayChecks";
        static CityPlayModeChecks()
        {
            EditorApplication.playModeStateChanged+=state=>
            {
                if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Pending,false))
                {
                    SessionState.SetBool(Pending,false);
                    new GameObject("Temporary Play Mode validation").AddComponent<CityPlayProbe>();
                }
            };
        }
        [MenuItem("Tools/City Lab/5 Run Play Mode Checks")]
        public static void Run()
        {
            if(EditorApplication.isPlaying) throw new InvalidOperationException("Already in Play Mode");
            if(UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene().path!=CityAssetCatalog.ScenePath) throw new InvalidOperationException("Open city scene first");
            SessionState.SetBool(Pending,true);EditorApplication.isPlaying=true;
        }
    }

    public sealed class CityPlayProbe : MonoBehaviour
    {
        readonly List<string> results=new List<string>();
        FirstPersonMotor motor;
        int failures;
        float walked;
        string stage;
        void Check(bool pass,string description)
        {results.Add((pass?"PASS: ":"FAIL: ")+description);if(!pass) failures++;}

        IEnumerator Start()
        {
            Application.runInBackground=true;
            motor=FindFirstObjectByType<FirstPersonMotor>();
            stage=GameObject.Find("Vegetation").transform.childCount>0?"Final":GameObject.Find("Buildings").transform.childCount>0?"Districts":"Skeleton";
            motor.ExternalSimulation=true;motor.GetComponent<FirstPersonLook>().enabled=false;
            motor.GetComponent<CityInputReader>().SetCapture(false);
            yield return null;Physics.SyncTransforms();
            for(int i=0;i<80;i++) motor.Step(default,.02f);
            Check(motor.Body.isGrounded&&motor.transform.position.y>-.2f,"Spawn settles on ground");
            // Continuous walk: town square, park, western residences, outer streets, east courtyard, industry.
            var route=new[]{new Vector3(0,0,-8),new Vector3(0,0,0),new Vector3(0,0,21),new Vector3(0,0,36),new Vector3(-28,0,36),
                new Vector3(-36,0,36),new Vector3(-72,0,36),new Vector3(-72,0,0),new Vector3(-72,0,-36),new Vector3(-102,0,-36),
                new Vector3(-108,0,-36),new Vector3(-108,0,-72),new Vector3(-36,0,-72),new Vector3(-36,0,0),new Vector3(36,0,0),
                new Vector3(36,0,-36),new Vector3(72,0,-36),new Vector3(72,0,-64),new Vector3(108,0,-64),new Vector3(108,0,40),
                new Vector3(98,0,40),new Vector3(96,0,62),new Vector3(72,0,62),new Vector3(72,0,72),new Vector3(36,0,72),new Vector3(36,0,0)};
            foreach(var target in route) yield return WalkTo(target);
            // Real side collision against a wall, building and garden/site fence.
            var wall=GameObject.Find("Environment/DistrictBoundary").GetComponentsInChildren<BoxCollider>().First();
            yield return BlockedBy(wall,"district boundary");
            var building=GameObject.Find("Buildings").GetComponentsInChildren<BoxCollider>().FirstOrDefault();
            if(building) yield return BlockedBy(building,"building facade");
            var fence=GameObject.Find("StreetProps").GetComponentsInChildren<BoxCollider>().FirstOrDefault(c=>c.name=="FenceBody");
            if(fence) yield return BlockedBy(fence,"fence");
            // The 0.12 m curb transition must be climbed without a jump or teleport.
            motor.Teleport(new Vector3(0,.16f,-.1f),Quaternion.identity);
            yield return WalkTo(new Vector3(0,0,-8));
            Check(motor.transform.position.y>=.19f,"Road-to-sidewalk curb climbed");
            motor.Teleport(new Vector3(0,-11,-34),Quaternion.identity);motor.Step(default,.02f);
            Check(Vector3.Distance(motor.transform.position,CityAssetCatalog.Spawn)<.2f,"Fall recovery returns to spawn");
            motor.Teleport(CityAssetCatalog.Spawn,Quaternion.identity);
            for(int i=0;i<100;i++) motor.Step(default,.02f);
            float idleHeight=motor.transform.position.y;
            for(int i=0;i<100;i++) motor.Step(default,.02f);
            Check(Mathf.Abs(motor.transform.position.y-idleHeight)<.01f,"Standing height stable for two simulated seconds");
            results.Add("Walked distance: "+walked.ToString("F1")+" m; fixed simulation step 0.02 s (24 steps/editor frame). No teleport between route waypoints.");
            // Measure the stationary rendered scene separately from accelerated movement checks.
            var cam=Camera.main;var rt=new RenderTexture(1920,1080,24);rt.Create();var oldTarget=cam.targetTexture;cam.targetTexture=rt;
            float warm=Time.realtimeSinceStartup;
            while(Time.realtimeSinceStartup-warm<3) yield return null;
            var frameTimes=new List<float>();float start=Time.realtimeSinceStartup;
            while(Time.realtimeSinceStartup-start<10){frameTimes.Add(Time.unscaledDeltaTime);yield return null;}
            cam.targetTexture=oldTarget;rt.Release();Destroy(rt);
            frameTimes.Sort();
            results.Add("Editor render measurement: 1920x1080 camera target; 3 s warmup + 10 s sample; "+frameTimes.Count+" frames.");
            results.Add("Mean FPS="+(1f/frameTimes.Average()).ToString("F1")+"; median ms="+(frameTimes[frameTimes.Count/2]*1000).ToString("F2")+"; p95 ms="+(frameTimes[(int)(frameTimes.Count*.95f)]*1000).ToString("F2")+". Editor result, not a standalone build benchmark.");
            Directory.CreateDirectory(CityValidation.Output);
            File.WriteAllText(CityValidation.Output+"/PlayMode_"+stage+".md","# Play Mode checks: "+stage+"\n\n"+string.Join("\n",results)+"\n\nFailures: "+failures);
            if(failures>0) Debug.LogError("CITY_PLAY_CHECKS: "+stage+" failures="+failures);else Debug.Log("CITY_PLAY_CHECKS: "+stage+" PASS; walked "+walked.ToString("F1")+" m");
            EditorApplication.isPlaying=false;
        }
        IEnumerator WalkTo(Vector3 target)
        {
            float initial=Vector2.Distance(new Vector2(motor.transform.position.x,motor.transform.position.z),new Vector2(target.x,target.z));
            int limit=Mathf.CeilToInt(initial/.14f)+160,step=0;
            bool arrived=false;
            for(;step<limit;step++)
            {
                var difference=target-motor.transform.position;difference.y=0;
                if(difference.magnitude<.22f){arrived=true;break;}
                var direction=motor.transform.InverseTransformDirection(difference.normalized);
                var previous=motor.transform.position;
                motor.Step(new CityInputFrame{Move=new Vector2(direction.x,direction.z),Sprint=true},.02f);
                walked+=Vector3.Distance(previous,motor.transform.position);
                if(step%24==0) yield return null;
            }
            Check(arrived&&motor.transform.position.y>-.2f,"Walk to "+target+"; ended "+motor.transform.position.ToString("F2"));
        }
        IEnumerator BlockedBy(BoxCollider obstacle,string label)
        {
            var b=obstacle.bounds;
            // Approach the shorter horizontal axis, staying away from corners.
            bool alongX=b.size.x<b.size.z;
            var outward=alongX?Vector3.right:Vector3.forward;
            float extent=alongX?b.extents.x:b.extents.z;
            Vector3 start=b.center+outward*(extent+1.2f);start.y=.35f;
            motor.Teleport(start,Quaternion.LookRotation(-outward));
            for(int i=0;i<140;i++){motor.Step(new CityInputFrame{Move=Vector2.up},.02f);if(i%24==0)yield return null;}
            float remaining=Vector3.Dot(motor.transform.position-b.center,outward)-extent;
            Check(remaining>.20f&&remaining<.65f,"Collision stops at "+label+"; clearance="+remaining.ToString("F3"));
        }
    }
}
