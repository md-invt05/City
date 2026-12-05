using UnityEngine;
namespace CityLab.Construction
{
    public sealed class ExcavatorController : ConstructionMachine
    {
        public TrackedDrive drive;
        public Transform upper, boom, arm, bucketTarget;
        public KinematicWorkGroup[] groups;
        public HydraulicLink[] hydraulics;
        public ExcavatorBucket bucket;
        public float Yaw { get; private set; }
        public float Boom { get; private set; }
        public float Arm { get; private set; }
        public float Curl { get; private set; }
        public bool Working { get; private set; }
        public override bool CanExit => base.CanExit && !Working;
        public override string Controls => "WASD — гусеницы • Q/R — платформа • T/G — стрела • Y/H — рукоять • U/J — ковш";
        public override string Status => "В ковше: " + bucket.Count + "/12 • Стрела " + Boom.ToString("F0") + "° • Рукоять " + Arm.ToString("F0") + "° • Ковш " + Curl.ToString("F0") + "°";
        protected override void Awake()
        {
            base.Awake();
            var colliders = GetComponentsInChildren<Collider>();
            for (int i = 0; i < colliders.Length; i++) for (int j = i + 1; j < colliders.Length; j++) Physics.IgnoreCollision(colliders[i], colliders[j]);
        }
        void Pose(float yaw, float b, float a, float c)
        {
            upper.localRotation = Quaternion.Euler(0, yaw, 0);
            boom.localRotation = Quaternion.Euler(b, 0, 0);
            arm.localRotation = Quaternion.Euler(a, 0, 0);
            bucketTarget.localRotation = Quaternion.Euler(c, 0, 0);
        }
        public void ResetDemo()
        {
            bucket.ResetDemo(); Yaw = Boom = Arm = Curl = 0; Working = false; Pose(0,0,0,0);
            foreach (var link in hydraulics) link.Refresh();
        }
        public override void Step(ConstructionInputFrame frame, float dt)
        {
            if (scope && scope.Paused) return;
            dt = Mathf.Clamp(dt, 0, .05f); BlockedReason = "";
            drive.Step(frame.Drive, frame.Steer, frame.Brake, dt);
            float y = Yaw + Mathf.Clamp(frame.Platform, -1, 1) * 20 * dt;
            float b = Mathf.Clamp(Boom - frame.Boom * 15 * dt, -20, 65);
            float a = Mathf.Clamp(Arm + frame.Arm * 20 * dt, -70, 65);
            // Positive input curls the teeth inward/up; negative input opens outward/down.
            float c = Mathf.Clamp(Curl + frame.Bucket * 30 * dt, -95, 45);
            Pose(y, b, a, c);
            bool clear = true;
            string obstruction="";
            foreach (var group in groups) if (!group.ClearAtTarget()) { clear = false; obstruction=group.LastBlocker;break; }
            Working = clear && (Mathf.Abs(y - Yaw) + Mathf.Abs(b - Boom) + Mathf.Abs(a - Arm) + Mathf.Abs(c - Curl) > .001f);
            if (clear) { Yaw = y; Boom = b; Arm = a; Curl = c; }
            else { Pose(Yaw, Boom, Arm, Curl); BlockedReason = "Рабочая часть упирается в препятствие: "+obstruction; }
            foreach (var group in groups) group.Move();
            foreach (var link in hydraulics) link.Refresh();
            bucket.Step(clear ? frame.Bucket : 0, dt);
        }
    }
}
