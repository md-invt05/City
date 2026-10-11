using System.Collections.Generic;
using UnityEngine;
using CityLab.Lab;

namespace CityLab.Interior
{
    public sealed class FanWindZone : MonoBehaviour
    {
        public FanController fan;
        public float length = 3.5f, width = 1, height = 1, maximumForce = 3, airSpeed = 4;
        readonly Collider[] overlaps = new Collider[128];
        readonly RaycastHit[] hits = new RaycastHit[64];
        readonly HashSet<Rigidbody> visited = new HashSet<Rigidbody>();

        public Vector3 ForceFor(PickupObject item)
        {
            if (!fan || !fan.Running || !item || item.IsHeld) return Vector3.zero;
            var body = item.Body;
            if (body.isKinematic || body.mass > 1 || body.mass <= 0) return Vector3.zero;
            Vector3 p = transform.InverseTransformPoint(body.worldCenterOfMass);
            if (p.z < 0 || p.z > length || Mathf.Abs(p.x) > width * .5f || Mathf.Abs(p.y) > height * .5f) return Vector3.zero;
            Vector3 delta = body.worldCenterOfMass - transform.position;
            int count = Physics.RaycastNonAlloc(transform.position, delta.normalized, hits, delta.magnitude, ~0, QueryTriggerInteraction.Ignore);
            if (count == hits.Length) return Vector3.zero;
            for (int i = 0; i < count; i++)
            {
                var hit = hits[i].collider;
                if (hit.attachedRigidbody != body && !hit.transform.IsChildOf(fan.transform)) return Vector3.zero;
            }
            float radial = Mathf.Clamp01(1 - Mathf.Max(Mathf.Abs(p.x) / (width * .5f), Mathf.Abs(p.y) / (height * .5f)));
            float relative = Mathf.Clamp01(1 - Vector3.Dot(body.linearVelocity, transform.forward) / airSpeed);
            return transform.forward * maximumForce * (1 - p.z / length) * radial * relative;
        }
        void FixedUpdate()
        {
            if (!fan || !fan.Running) return;
            visited.Clear();
            int count = Physics.OverlapBoxNonAlloc(transform.position + transform.forward * (length * .5f), new Vector3(width, height, length) * .5f, overlaps, transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var body = overlaps[i].attachedRigidbody;
                if (!body || !visited.Add(body)) continue;
                var item = body.GetComponent<PickupObject>();
                if (item) body.AddForce(ForceFor(item), ForceMode.Force);
            }
        }
        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan; Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(Vector3.forward * length * .5f, new Vector3(width, height, length));
        }
    }
}
