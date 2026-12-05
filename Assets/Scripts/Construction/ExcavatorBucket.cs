using System.Collections.Generic;
using UnityEngine;
namespace CityLab.Construction
{
    public sealed class ExcavatorBucket : MonoBehaviour
    {
        public Transform pocket;
        public Vector3 pocketSize = new Vector3(1.1f, .7f, 1.2f);
        public int capacity = 12;
        public BucketSoil earthwork;
        public int Count => held.Count;
        public int TotalCaptured { get; private set; }
        public int TotalReleased { get; private set; }
        public bool CaptureEnabled { get; set; } = true;
        sealed class Held
        {
            public ConstructionMaterial item; public Vector3 localPosition; public Quaternion localRotation;
            public bool gravity; public CollisionDetectionMode mode; public Transform parent;
        }
        readonly List<Held> held = new List<Held>();
        readonly Collider[] hits = new Collider[64];
        Vector3 previous;
        void Awake() => previous = pocket.position;
        public void ResetDemo()
        {
            foreach (var entry in held)
            {
                var body = entry.item.Body;
                body.isKinematic = false; body.useGravity = entry.gravity; body.collisionDetectionMode = entry.mode;
                body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero;
                entry.item.Captured = false;
            }
            held.Clear(); TotalCaptured = TotalReleased = 0; previous = pocket.position;
        }
        public void Step(float closeCommand, float dt)
        {
            if(earthwork) earthwork.Step(closeCommand,dt);
            Vector3 velocity = Vector3.ClampMagnitude((pocket.position - previous) / Mathf.Max(dt, .001f), 3);
            previous = pocket.position;
            if (CaptureEnabled && closeCommand > .05f && Vector3.Dot(pocket.up, Vector3.up) > .3f)
            {
                int count = Physics.OverlapBoxNonAlloc(pocket.position, pocketSize * .5f, hits, pocket.rotation, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < count && held.Count < capacity; i++)
                {
                    var item = hits[i].GetComponentInParent<ConstructionMaterial>();
                    if (!item || item.Captured || item.kind == ConstructionMaterial.Kind.LiftLoad || item.Body.isKinematic) continue;
                    Vector3 point = pocket.InverseTransformPoint(item.Body.worldCenterOfMass);
                    if (Mathf.Abs(point.x) > pocketSize.x / 2 || Mathf.Abs(point.y) > pocketSize.y / 2 || Mathf.Abs(point.z) > pocketSize.z / 2) continue;
                    held.Add(new Held { item = item, localPosition = pocket.InverseTransformPoint(item.Body.position), localRotation = Quaternion.Inverse(pocket.rotation) * item.Body.rotation, gravity = item.Body.useGravity, mode = item.Body.collisionDetectionMode, parent = item.transform.parent });
                    item.Captured = true; item.Body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative; item.Body.isKinematic = true;
                    TotalCaptured++;
                }
            }
            // This bucket is open at its tooth edge (pocket -Z), not through its back.
            // Opening outward tilts that edge down; never flip the entire bowl over.
            bool release = closeCommand < -.05f && Vector3.Dot(-pocket.forward, Vector3.down) > .5f;
            for (int i = held.Count - 1; i >= 0; i--)
            {
                var entry = held[i]; var body = entry.item.Body;
                if (release)
                {
                    body.isKinematic = false; body.useGravity = entry.gravity; body.collisionDetectionMode = entry.mode;
                    body.linearVelocity = velocity; body.angularVelocity = Vector3.zero; body.WakeUp();
                    entry.item.Captured = false; held.RemoveAt(i); TotalReleased++;
                }
                else
                {
                    body.MovePosition(pocket.TransformPoint(entry.localPosition)); body.MoveRotation(pocket.rotation * entry.localRotation);
                }
            }
        }
    }
}
