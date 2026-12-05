using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CityLab.Construction;
using CityLab.Lab;
using UnityEditor;
using UnityEngine;

namespace CityLab.Editor.Construction
{
    [InitializeOnLoad]
    public static class ConstructionTruckChecks
    {
        const string Key = "Construction.TestTruck";
        static ConstructionTruckChecks()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Key, false)) return;
                SessionState.SetBool(Key, false);
                new GameObject("Construction truck checks").AddComponent<ConstructionTruckProbe>();
            };
        }
        [MenuItem("Tools/Construction/06 Test Truck Physics")]
        static void Run()
        {
            ConstructionPreparation.RequireEdit();
            if (!Object.FindFirstObjectByType<TruckController>()) throw new System.InvalidOperationException("Build truck first.");
            Application.runInBackground = true; EditorApplication.isPaused = false;
            SessionState.SetBool(Key, true); EditorApplication.isPlaying = true;
        }
    }
    public sealed class ConstructionTruckProbe : MonoBehaviour
    {
        public string Progress;
        readonly List<string> report = new List<string>();
        int failures;
        TruckController truck;
        void OnEnable() { Application.runInBackground = true; EditorApplication.update += Pump; }
        void OnDisable() => EditorApplication.update -= Pump;
        void Pump() { if (EditorApplication.isPlaying) EditorApplication.QueuePlayerLoopUpdate(); }
        void Check(bool pass, string text) { report.Add((pass ? "PASS: " : "FAIL: ") + text); if (!pass) failures++; }
        void PlaceFixture(Vector3 position, Quaternion rotation)
        {
            // Test setup is a discontinuity, not a kinematic MovePosition sweep.
            // Reset every physics body together so no part traverses the discharged cargo.
            var bodies = truck.GetComponentsInChildren<Rigidbody>();
            var collisions = bodies.Select(b => b.detectCollisions).ToArray();
            foreach (var body in bodies) body.detectCollisions = false;
            truck.chassis.position = position; truck.chassis.rotation = rotation;
            truck.chassis.linearVelocity = Vector3.zero; truck.chassis.angularVelocity = Vector3.zero;
            var dump = truck.dumpBed;
            dump.bed.position = position + rotation * dump.bedAnchor.localPosition;
            dump.bed.rotation = rotation * dump.bedAnchor.localRotation * Quaternion.Euler(-dump.Angle, 0, 0);
            dump.tailgate.position = dump.bed.position + dump.bed.rotation * dump.gateAnchor.localPosition;
            dump.tailgate.rotation = dump.bed.rotation * dump.gateAnchor.localRotation * Quaternion.Euler(-dump.GateAngle, 0, 0);
            Physics.SyncTransforms();
            for (int i = 0; i < bodies.Length; i++) bodies[i].detectCollisions = collisions[i];
        }
        IEnumerator Drive(ConstructionInputFrame input, float seconds, string progress)
        {
            Progress = progress; truck.Input = input;
            float end = Time.time + seconds;
            while (Time.time < end) { truck.Step(input, Time.fixedDeltaTime); yield return new WaitForFixedUpdate(); }
        }
        IEnumerator Start()
        {
            yield return null;
            Application.runInBackground = true;
            truck = FindFirstObjectByType<TruckController>(); truck.ExternalSimulation = true;
            var player = FindFirstObjectByType<FirstPersonMotor>(); player.ExternalSimulation = true;
            var input = player.GetComponent<CityInputReader>(); input.Suspended = true; input.SetCapture(false);
            // Test fixture setup only; all measured movement below uses the production physics controller.
            // Boundary scenario runs before cargo is introduced. Never reposition machinery
            // beside discharged material: PhysX interpolation/contact caches can bridge a reset.
            PlaceFixture(new Vector3(149, .2f, -36), Quaternion.Euler(0, -90, 0));
            yield return Drive(ConstructionInputFrame.Stopped, 3, "Entry-pocket fixture settling");
            yield return Drive(new ConstructionInputFrame { Drive = 1 }, 6, "Automatic boundary braking");
            Check(truck.chassis.position.x >= 143 && truck.chassis.position.x < 149, "Physical boundary braking inside entry pocket: x=" + truck.chassis.position.x.ToString("F3"));
            Check(truck.Speed < .25f && !string.IsNullOrEmpty(truck.BlockedReason), "Boundary holds truck stopped and explains restriction");
            PlaceFixture(new Vector3(184, .35f, -20), Quaternion.identity);
            yield return Drive(ConstructionInputFrame.Stopped, 3, "Suspension settling");
            Check(truck.chassis.position.y > -.15f && truck.chassis.position.y < .5f, "Suspension settled: y=" + truck.chassis.position.y.ToString("F3"));
            Check(truck.wheels.All(w => w.isGrounded), "All four wheels grounded");
            Check(Mathf.Abs(truck.wheelRadius - .5f) < .02f, "Actual normalized wheel radius 0.5 m");
            var chunks = FindObjectsByType<ConstructionMaterial>(FindObjectsSortMode.None).OrderBy(m => m.name).ToArray();
            for (int i = 0; i < 6; i++)
            {
                chunks[i].Body.position = truck.transform.TransformPoint(new Vector3(-.5f + i % 3 * .5f, 1.6f, -1.6f + i / 3 * .65f));
                chunks[i].Body.linearVelocity = Vector3.zero;
            }
            Physics.SyncTransforms();
            yield return Drive(ConstructionInputFrame.Stopped, 3, "Physical test cargo settling");
            Check(truck.dumpBed.cargo.Count >= 6, "Six physical chunks in bed: " + truck.dumpBed.cargo.Count);
            Vector3 start = truck.chassis.position;
            float wheelStart = truck.WheelDegrees;
            yield return Drive(new ConstructionInputFrame { Drive = 1 }, 8, "Forward loaded travel");
            float traveled = Vector3.Distance(start, truck.chassis.position);
            Check(traveled >= 20, "Loaded forward distance=" + traveled.ToString("F2") + " m");
            Check(truck.Speed <= 5.5f, "Forward speed bounded: " + truck.Speed.ToString("F2"));
            Check(!truck.CanExit, "Exit refused while vehicle is moving");
            Check(truck.WheelDegrees > wheelStart + 360, "Wheels rotate from measured forward displacement");
            Check(truck.dumpBed.cargo.Count >= 6, "Cargo retained without attachment: " + truck.dumpBed.cargo.Count);
            Check(chunks.Take(6).All(c => !c.Body.isKinematic && !c.transform.IsChildOf(truck.transform)), "Cargo remains dynamic and independent");
            yield return Drive(ConstructionInputFrame.Stopped, 3, "Braking");
            Check(truck.Speed < .15f, "Truck stops under brakes: " + truck.Speed.ToString("F3"));
            float stoppedAngle = truck.WheelDegrees;
            yield return Drive(ConstructionInputFrame.Stopped, 1, "Wheel stationary check");
            Check(Mathf.Abs(truck.WheelDegrees - stoppedAngle) < 2, "No wheel animation while stationary");
            wheelStart = truck.WheelDegrees;
            yield return Drive(new ConstructionInputFrame { Drive = -1 }, 3, "Reverse");
            Check(truck.WheelDegrees < wheelStart - 30, "Reverse travel reverses wheel spin");
            Check(truck.Speed <= 2.5f, "Reverse speed bounded");
            yield return Drive(ConstructionInputFrame.Stopped, 3, "Stop before turn");
            var direction = truck.transform.forward;
            yield return Drive(new ConstructionInputFrame { Drive = 1, Steer = 1 }, 3, "Steering right");
            Check(Vector3.Angle(direction, truck.transform.forward) > 15, "WheelCollider steering changes vehicle heading");
            Check(truck.wheels[2].steerAngle > 20 && Mathf.Abs(truck.wheels[0].steerAngle) < .1f, "Only front wheels steer");
            yield return Drive(ConstructionInputFrame.Stopped, 3, "Stop before opposite turn");
            direction = truck.transform.forward;
            yield return Drive(new ConstructionInputFrame { Drive = 1, Steer = -1, Boom = 1 }, 3, "Steering left and tipping interlock");
            Check(Vector3.SignedAngle(direction, truck.transform.forward, Vector3.up) < -15, "Left steering turns in the opposite direction");
            Check(truck.dumpBed.Angle < .1f, "Tipping refused without stationary parking brake");
            yield return Drive(ConstructionInputFrame.Stopped, 3, "Stop before tipping");
            yield return Drive(new ConstructionInputFrame { Brake = true, Boom = 1 }, 4, "Raise bed");
            Check(Mathf.Abs(truck.dumpBed.Angle - 45) < .2f, "Bed reaches bounded 45 degree tilt");
            yield return Drive(ConstructionInputFrame.Stopped, 3, "Gravity discharge");
            report.Add("Tilt diagnostics: bedEuler=" + truck.dumpBed.bed.rotation.eulerAngles.ToString("F2") + "; gateEuler=" + truck.dumpBed.tailgate.rotation.eulerAngles.ToString("F2") + "; bedPosition=" + truck.dumpBed.bed.position.ToString("F2"));
            foreach (var chunk in chunks.Take(6)) report.Add(chunk.name + ": localToBed=" + truck.dumpBed.bed.transform.InverseTransformPoint(chunk.Body.position).ToString("F2") + "; velocity=" + chunk.Body.linearVelocity.ToString("F2") + "; sleeping=" + chunk.Body.IsSleeping());
            var dumpView = Camera.main; player.GetComponent<FirstPersonLook>().enabled = false;
            var eye = truck.transform.position + new Vector3(6, 4, -6);
            dumpView.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(truck.transform.position + Vector3.up * 2 - eye));
            CityValidation.Capture(dumpView, ConstructionPreparation.Reports + "/TruckDump.png");
            Check(truck.dumpBed.cargo.Count == 0, "Cargo discharged by gravity: remaining=" + truck.dumpBed.cargo.Count);
            Check(FindObjectsByType<ConstructionMaterial>(FindObjectsSortMode.None).Length == 12, "Material count conserved");
            yield return Drive(new ConstructionInputFrame { Brake = true, Boom = -1 }, 4, "Lower bed");
            yield return Drive(ConstructionInputFrame.Stopped, 2, "Close tailgate");
            yield return Drive(ConstructionInputFrame.Stopped, 2, "Stop for exit checks");
            var session = player.gameObject.AddComponent<ConstructionControlSession>();
            Check(session.TryEnter(truck), "Existing player can enter truck");
            Check(!player.Body.enabled && input.Suspended && player.ExternalSimulation, "Walking and interaction disabled during driving");
            Check(FindObjectsByType<Camera>(FindObjectsSortMode.None).Count(c => c.isActiveAndEnabled) == 1 && FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Count(a => a.isActiveAndEnabled) == 1, "Single camera and AudioListener");
            Check(session.TryExit(), "Safe capsule-tested exit after stopping");
            var before = truck.chassis.position; float bedAngle = truck.dumpBed.Angle;
            truck.scope.SetPaused(true);
            yield return new WaitForSeconds(1);
            Check(Vector3.Distance(before, truck.chassis.position) < .001f && Mathf.Abs(bedAngle - truck.dumpBed.Angle) < .001f, "City scope freezes truck and mechanisms");
            truck.scope.SetPaused(false);
            Check(!truck.chassis.isKinematic, "City resume restores dynamic chassis");
            Check(FindObjectsByType<CityLab.Traffic.CarAI>(FindObjectsSortMode.None).Length == 12, "Twelve urban cars preserved");
            Check(FindObjectsByType<CityLab.Traffic.PedestrianAI>(FindObjectsSortMode.None).Length == 12, "Twelve urban pedestrians preserved");
            Check(FindObjectsByType<CityLab.Traffic.TrainController>(FindObjectsSortMode.None).Length == 1, "City train preserved");
            Check(chunks.All(c => c.transform.position.y > -.3f && c.Body.linearVelocity.magnitude < 15), "No fallen-through or runaway test cargo");
            foreach (var chunk in chunks) report.Add("Final " + chunk.name + ": position=" + chunk.Body.position.ToString("F3") + "; velocity=" + chunk.Body.linearVelocity.ToString("F3"));
            var camera = Camera.main;
            player.GetComponent<FirstPersonLook>().enabled = false;
            camera.transform.SetPositionAndRotation(truck.transform.position + new Vector3(7, 4, -7), Quaternion.LookRotation(truck.transform.position + Vector3.up - (truck.transform.position + new Vector3(7, 4, -7))));
            CityValidation.Capture(camera, ConstructionPreparation.Reports + "/TruckPhysics.png");
            File.WriteAllText(ConstructionPreparation.Reports + "/TruckChecks.md", "# Truck Play Mode checks\n\nCargo is placed in the bed only as test initial conditions. Excavator loading is NOT tested by this scenario.\n\n" + string.Join("\n\n", report) + "\n\nFailures: " + failures);
            Debug.Log("CONSTRUCTION_TRUCK_CHECKS: Failures=" + failures);
            EditorApplication.isPlaying = false;
        }
    }
}
