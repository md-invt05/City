using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using CityLab.Traffic;
namespace CityLab.Editor
{
    [InitializeOnLoad]
    public static class DynamicWalkRegression
    {
        const string Key="DynamicCity.WalkRegression";
        static DynamicWalkRegression(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){SessionState.SetBool(Key,false);new GameObject("Walking regression").AddComponent<DynamicWalkProbe>();}};}
        [MenuItem("Tools/Dynamic City/13 Walking Regression")]
        static void Run(){DynamicCityBuilder.RequireScene();SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
    }
    public sealed class DynamicWalkProbe : MonoBehaviour
    {
        IEnumerator Start()
        {
            yield return null;Application.runInBackground=true;var motor=FindFirstObjectByType<FirstPersonMotor>();motor.ExternalSimulation=true;motor.GetComponent<FirstPersonLook>().enabled=false;motor.GetComponent<CityInputReader>().SetCapture(false);
            foreach(var c in FindObjectsByType<CarAI>(FindObjectsSortMode.None))c.gameObject.SetActive(false);
            foreach(var p in FindObjectsByType<PedestrianAI>(FindObjectsSortMode.None))p.gameObject.SetActive(false);
            foreach(var t in FindObjectsByType<TrainController>(FindObjectsSortMode.None))t.ExternalSimulation=true;
            Physics.SyncTransforms();for(int i=0;i<80;i++)motor.Step(default,.02f);
            var route=new[]{new Vector3(0,0,-8),new Vector3(0,0,0),new Vector3(0,0,21),new Vector3(0,0,36),new Vector3(-28,0,36),new Vector3(-36,0,36),new Vector3(-72,0,36),new Vector3(-72,0,0),new Vector3(-72,0,-36),new Vector3(-102,0,-36),new Vector3(-108,0,-36),new Vector3(-108,0,-72),new Vector3(-36,0,-72),new Vector3(-36,0,0),new Vector3(36,0,0),new Vector3(36,0,-36),new Vector3(72,0,-36),new Vector3(72,0,-64),new Vector3(108,0,-64),new Vector3(108,0,40),new Vector3(98,0,40),new Vector3(96,0,62),new Vector3(72,0,62),new Vector3(72,0,72),new Vector3(36,0,72),new Vector3(36,0,0),new Vector3(36,0,82),new Vector3(-70,0,82),new Vector3(-70,0,94)};
            var results=new List<string>();int fails=0;float travelled=0;
            foreach(var target in route)
            {
                bool arrived=false;float distance=Vector2.Distance(new Vector2(motor.transform.position.x,motor.transform.position.z),new Vector2(target.x,target.z));
                for(int step=0;step<Mathf.CeilToInt(distance/.14f)+250;step++)
                {
                    var delta=target-motor.transform.position;delta.y=0;if(delta.magnitude<.22f){arrived=true;break;}var dir=motor.transform.InverseTransformDirection(delta.normalized);var before=motor.transform.position;
                    motor.Step(new CityInputFrame{Move=new Vector2(dir.x,dir.z),Sprint=true},.02f);travelled+=Vector3.Distance(before,motor.transform.position);if(step%24==0)yield return null;
                }
                results.Add((arrived?"PASS: ":"FAIL: ")+"Walk to "+target+"; actual="+motor.transform.position);if(!arrived)fails++;
            }
            bool platform=motor.transform.position.y>.75f;results.Add((platform?"PASS: ":"FAIL: ")+"Station platform reachable by steps");if(!platform)fails++;
            Directory.CreateDirectory("Documentation/P06_07");File.WriteAllText("Documentation/P06_07/WalkingRegression.md","# Walking regression\n\nTraffic disabled for geometry check. Real FirstPersonMotor.Step / CharacterController, no waypoint teleports.\n\n"+string.Join("\n\n",results)+"\n\nTravelled: "+travelled.ToString("F1")+" m; failures: "+fails);
            if(fails>0)Debug.LogError("DYNAMIC_WALK: failures="+fails);else Debug.Log("DYNAMIC_WALK: PASS; "+travelled.ToString("F1")+" m");EditorApplication.isPlaying=false;
        }
    }
}
