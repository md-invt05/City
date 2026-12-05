using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CityLab.Editor.Construction
{
    [InitializeOnLoad]
    public static class ConstructionPerformance
    {
        const string Key = "Construction.Performance";
        static ConstructionPerformance()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredPlayMode) return;
                var label = SessionState.GetString(Key, "");
                if (string.IsNullOrEmpty(label)) return;
                SessionState.EraseString(Key);
                new GameObject("Construction performance probe").AddComponent<ConstructionPerformanceProbe>().Label = label;
            };
        }
        [MenuItem("Tools/Construction/02 Measure Baseline")]
        static void Baseline() => Run("Baseline");
        [MenuItem("Tools/Construction/90 Measure Completed Site")]
        static void Completed() => Run("CompletedSite");
        [MenuItem("Tools/Construction/91 Measure Control Backup")]
        static void Control()
        {
            ConstructionPreparation.RequireEdit();
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Backups/P12_16_BeforeConstruction.unity");
            Run("ControlBackup");
        }
        static void Run(string label)
        {
            ConstructionPreparation.RequireEdit();
            if (label!="ControlBackup" && UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene().path != ConstructionPreparation.City)
                throw new System.InvalidOperationException("Open MainCity first.");
            if (label == "Baseline" && GameObject.Find("ConstructionSite"))
                throw new System.InvalidOperationException("Cannot measure pre-construction baseline after adding the site.");
            Application.runInBackground = true; EditorApplication.isPaused = false;
            SessionState.SetString(Key, label);
            EditorApplication.isPlaying = true;
        }
    }

    public sealed class ConstructionPerformanceProbe : MonoBehaviour
    {
        public string Label;
        readonly List<string> results = new List<string>();
        Camera view;
        RenderTexture target, original;
        void OnEnable() { Application.runInBackground = true; EditorApplication.update += Pump; }
        void OnDisable()
        {
            EditorApplication.update -= Pump;
            if (view) view.targetTexture = original;
            if (target) { RenderTexture.ReleaseTemporary(target); target = null; }
        }
        void Pump() { if (EditorApplication.isPlaying) EditorApplication.QueuePlayerLoopUpdate(); }
        IEnumerator Measure(string name, Vector3 position, Vector3 angles)
        {
            view.transform.SetPositionAndRotation(position, Quaternion.Euler(angles));
            float start = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - start < 5) yield return null;
            var samples = new List<float>();
            float previous = Time.realtimeSinceStartup;
            start = previous;
            while (Time.realtimeSinceStartup - start < 12)
            {
                yield return null;
                float now = Time.realtimeSinceStartup;
                samples.Add((now - previous) * 1000);
                previous = now;
            }
            float fps = samples.Count / (Time.realtimeSinceStartup - start);
            samples.Sort();
            results.Add(name + ": " + fps.ToString("F2") + " FPS, p95=" + samples[Mathf.FloorToInt((samples.Count - 1) * .95f)].ToString("F2") + " ms");
        }
        IEnumerator Start()
        {
            yield return null;
            Application.runInBackground = true;
            var player = FindFirstObjectByType<FirstPersonMotor>();
            player.ExternalSimulation = true;
            var input = player.GetComponent<CityInputReader>();
            input.Suspended = true;
            input.SetCapture(false);
            player.GetComponent<FirstPersonLook>().enabled = false;
            view = Camera.main;
            original = view.targetTexture;
            target = RenderTexture.GetTemporary(1920, 1080, 24);
            view.targetTexture = target;
            yield return Measure("City view", new Vector3(0, 1.9f, -34), new Vector3(0, 30, 0));
            yield return Measure("Site view", new Vector3(151, 1.9f, -35), new Vector3(0, 48, 0));
            if(Label=="CompletedSite")
            {
                var demo=FindFirstObjectByType<CityLab.Construction.ConstructionDemoController>();demo.UseDemoCamera=false;
                if(demo.RunFull()) yield return Measure("Site view working demo",new Vector3(151,1.9f,-35),new Vector3(0,48,0));
                else results.Add("Working demo could not start.");
            }
            Directory.CreateDirectory(ConstructionPreparation.Reports);
            File.WriteAllText(ConstructionPreparation.Reports + "/Performance_" + Label + ".md",
                "# " + Label + " — Unity Editor, 1920×1080 render target\n\n" +
                "5 s warmup + 12 s measurement per fixed viewpoint; normal time scale; urban traffic remains enabled. Editor wall-clock measurements, not standalone-build performance.\n\n" + string.Join("\n\n", results));
            Debug.Log("CONSTRUCTION_PERFORMANCE_" + Label + ": " + string.Join("; ", results));
            EditorApplication.isPlaying = false;
        }
    }
}
