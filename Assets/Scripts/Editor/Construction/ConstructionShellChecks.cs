using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CityLab.Editor.Construction
{
    [InitializeOnLoad]
    public static class ConstructionShellChecks
    {
        const string Key = "Construction.CheckShell";
        static ConstructionShellChecks()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Key, false)) return;
                SessionState.SetBool(Key, false);
                new GameObject("Construction shell check").AddComponent<ConstructionShellProbe>();
            };
        }
        [MenuItem("Tools/Construction/04 Test Site Access")]
        static void Run()
        {
            ConstructionPreparation.RequireEdit();
            if (!GameObject.Find("ConstructionSite")) throw new System.InvalidOperationException("Build site shell first.");
            Application.runInBackground = true; EditorApplication.isPaused = false;
            SessionState.SetBool(Key, true);
            EditorApplication.isPlaying = true;
        }
    }

    public sealed class ConstructionShellProbe : MonoBehaviour
    {
        readonly List<string> report = new List<string>();
        int failures;
        FirstPersonMotor player;
        void OnEnable() { Application.runInBackground = true; EditorApplication.update += Pump; }
        void OnDisable() => EditorApplication.update -= Pump;
        void Pump() { if (EditorApplication.isPlaying) EditorApplication.QueuePlayerLoopUpdate(); }
        void Check(bool pass, string text) { report.Add((pass ? "PASS: " : "FAIL: ") + text); if (!pass) failures++; }
        IEnumerator Walk(Vector3 target)
        {
            float timeout = Time.realtimeSinceStartup + 30;
            while (Vector2.Distance(new Vector2(player.transform.position.x, player.transform.position.z), new Vector2(target.x, target.z)) > .3f && Time.realtimeSinceStartup < timeout)
            {
                var direction = target - player.transform.position; direction.y = 0;
                player.transform.rotation = Quaternion.LookRotation(direction);
                player.Step(new CityInputFrame { Move = Vector2.up, Sprint = true }, Time.fixedDeltaTime);
                yield return new WaitForFixedUpdate();
            }
            Check(Vector3.Distance(new Vector3(player.transform.position.x, 0, player.transform.position.z), new Vector3(target.x, 0, target.z)) < .4f, "CharacterController reached " + target.ToString("F1"));
            Check(player.transform.position.y > -.1f && player.transform.position.y < .8f, "Stable floor at " + player.transform.position.ToString("F2"));
        }
        IEnumerator Start()
        {
            yield return null;
            Application.runInBackground = true;
            player = FindFirstObjectByType<FirstPersonMotor>();
            player.ExternalSimulation = true;
            var input = player.GetComponent<CityInputReader>(); input.Suspended = true; input.SetCapture(false);
            player.GetComponent<FirstPersonLook>().enabled = false;
            var root = GameObject.Find("ConstructionSite");
            var ground = root.transform.Find("GroundAndAccess/SiteGround_120x110").GetComponent<BoxCollider>().bounds;
            Check(Mathf.Abs(ground.min.x - 150) < .01f && Mathf.Abs(ground.max.x - 270) < .01f && Mathf.Abs(ground.size.z - 110) < .01f, "Site bounds 120x110 m");
            Check(!root.GetComponentsInChildren<Rigidbody>().Any(), "Static shell has no Rigidbody");
            Check(!root.GetComponentsInChildren<Transform>().Any(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) > 0), "No missing scripts");
            Check(root.GetComponentsInChildren<Renderer>().All(r => r.sharedMaterials.All(m => m && m.shader && m.shader.isSupported)), "All shell materials assigned and shaders supported");
            Check(!EditorBuildSettings.scenes.Any(s => s.enabled && s.path.Contains("P12_16_")), "Construction backups excluded from build");
            player.Teleport(new Vector3(115.5f, .28f, -29), Quaternion.Euler(0, 90, 0));
            foreach (var point in new[] { new Vector3(155, 0, -29), new Vector3(192, 0, -29), new Vector3(198, 0, -29), new Vector3(198, 0, 26), new Vector3(175, 0, 26), new Vector3(198, 0, 26), new Vector3(198, 0, 0), new Vector3(235, 0, 0), new Vector3(235, 0, -34) })
                yield return Walk(point);
            var camera = Camera.main;
            camera.transform.SetPositionAndRotation(new Vector3(140, 95, -92), Quaternion.LookRotation(new Vector3(210, 0, 0) - new Vector3(140, 95, -92)));
            CityValidation.Capture(camera, ConstructionPreparation.Reports + "/SiteShellOverview.png");
            camera.transform.SetPositionAndRotation(new Vector3(151, 1.9f, -29), Quaternion.Euler(0, 65, 0));
            CityValidation.Capture(camera, ConstructionPreparation.Reports + "/SiteShellEntrance.png");
            File.WriteAllText(ConstructionPreparation.Reports + "/SiteShellChecks.md", "# Construction shell Play Mode checks\n\n" + string.Join("\n\n", report) + "\n\nFailures: " + failures);
            Debug.Log("CONSTRUCTION_SHELL_CHECKS: Failures=" + failures);
            EditorApplication.isPlaying = false;
        }
    }
}
