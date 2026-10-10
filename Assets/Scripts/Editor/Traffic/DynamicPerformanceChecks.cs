using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using CityLab.Traffic;
namespace CityLab.Editor
{
    [InitializeOnLoad]
    public static class DynamicPerformanceChecks
    {
        const string Key="DynamicCity.Performance";
        static DynamicPerformanceChecks(){EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Key,false)){SessionState.SetBool(Key,false);new GameObject("Performance comparison").AddComponent<DynamicPerformanceProbe>();}};}
        [MenuItem("Tools/Dynamic City/12 Performance and Runtime Views")]
        static void Run(){DynamicCityBuilder.RequireScene();SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
    }
    public sealed class DynamicPerformanceProbe : MonoBehaviour
    {
        public string Progress="Starting";
        readonly List<string> report=new List<string>();float measured;
        void OnEnable(){EditorApplication.update+=Pump;}
        void OnDisable(){EditorApplication.update-=Pump;}
        void Pump(){if(EditorApplication.isPlaying)EditorApplication.QueuePlayerLoopUpdate();}
        IEnumerator Measure(string label)
        {
            Progress="Warmup: "+label;
            float warm=Time.realtimeSinceStartup;while(Time.realtimeSinceStartup-warm<3)yield return null;
            Progress="Measure: "+label;var times=new List<float>();float previous=Time.realtimeSinceStartup,start=previous;
            while(Time.realtimeSinceStartup-start<10){yield return null;float now=Time.realtimeSinceStartup;times.Add((now-previous)*1000);previous=now;}
            measured=times.Count/(Time.realtimeSinceStartup-start);times.Sort();report.Add(label+": "+measured.ToString("F1")+" FPS; median="+times[times.Count/2].ToString("F2")+" ms; p95="+times[Mathf.FloorToInt((times.Count-1)*.95f)].ToString("F2")+" ms");
        }
        IEnumerator Start()
        {
            yield return null;Application.runInBackground=true;
            var input=FindFirstObjectByType<CityInputReader>();input.SetCapture(false);
            var player=FindFirstObjectByType<FirstPersonMotor>();player.ExternalSimulation=true;
            var movers=FindObjectsByType<CarAI>(FindObjectsSortMode.None).Select(c=>c.gameObject).Concat(FindObjectsByType<PedestrianAI>(FindObjectsSortMode.None).Select(p=>p.gameObject)).Concat(FindObjectsByType<TrainController>(FindObjectsSortMode.None).Select(t=>t.gameObject)).ToArray();
            var camera=Camera.main;var oldTarget=camera.targetTexture;var rt=RenderTexture.GetTemporary(1920,1080,24);camera.targetTexture=rt;
            foreach(var go in movers)go.SetActive(false);
            yield return Measure("Static P06 scene, dynamic objects disabled");float baseline=measured;
            foreach(var go in movers)go.SetActive(true);
            yield return Measure("12 cars + 12 pedestrians + shuttle train");float active=measured;
            report.Add("FPS decrease relative to matched static scene: "+(100*(1-active/baseline)).ToString("F1")+"%; limit reduction indicated: "+(active<baseline*.8f));
            camera.targetTexture=oldTarget;RenderTexture.ReleaseTemporary(rt);
            DynamicCityPresentation.Capture();
            var peds=FindObjectsByType<PedestrianAI>(FindObjectsSortMode.None);report.Add("Animated pedestrians in Walk state: "+peds.Count(p=>p.animator&&p.animator.GetCurrentAnimatorStateInfo(0).IsName("Walk"))+" / "+peds.Length);
            Directory.CreateDirectory("Documentation/P06_07");File.WriteAllText("Documentation/P06_07/Performance.md","# Unity Editor performance at 1920x1080\n\nSame stationary player camera; 3 s warmup + 10 s sample each. No accelerated physics during timing.\n\n"+string.Join("\n\n",report));
            Debug.Log("DYNAMIC_PERFORMANCE: "+string.Join("; ",report));EditorApplication.isPlaying=false;
        }
    }
}
