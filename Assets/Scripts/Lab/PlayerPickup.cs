using System.Collections.Generic;
using UnityEngine;
namespace CityLab.Lab
{
    public sealed class PlayerPickup : MonoBehaviour
    {
        public PickupObject Held { get; private set; }
        public bool ReleaseBlocked { get; private set; }
        Transform view; CharacterController player;
        float damping, angularDamping; bool gravity; CollisionDetectionMode collisionMode;
        readonly List<(Collider collider, bool ignored)> ignored = new List<(Collider, bool)>();
        readonly RaycastHit[] hits = new RaycastHit[32];
        void Awake() { view = GetComponentInChildren<Camera>().transform; player = GetComponent<CharacterController>(); }
        public bool Take(PickupObject item)
        {
            if (Held || !item || !item.CanPickup || item.IsHeld || item.Body.isKinematic || item.Body.mass > 3.1f) return false;
            Held = item; item.IsHeld = true; ReleaseBlocked = false; var body = item.Body; damping = body.linearDamping; angularDamping = body.angularDamping; gravity = body.useGravity; collisionMode = body.collisionDetectionMode;
            body.useGravity = false; body.linearDamping = 6; body.angularDamping = 8; body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            foreach (var collider in item.GetComponentsInChildren<Collider>()) { bool old = Physics.GetIgnoreCollision(collider, player); ignored.Add((collider, old)); Physics.IgnoreCollision(collider, player, true); }
            return true;
        }
        void FixedUpdate()
        {
            if (!Held) return;
            var body = Held.Body; float radius = .3f, distance = 1.5f;
            int count = Physics.SphereCastNonAlloc(view.position, radius, view.forward, hits, distance, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++) if (hits[i].collider && !hits[i].collider.transform.IsChildOf(Held.transform) && hits[i].collider != player) distance = Mathf.Min(distance, Mathf.Max(.35f, hits[i].distance - .08f));
            Vector3 target = view.position + view.forward * distance;
            Vector3 acceleration = (target - body.worldCenterOfMass) * 45 - body.linearVelocity * 9;
            body.AddForce(Vector3.ClampMagnitude(acceleration, 40), ForceMode.Acceleration);
            body.linearVelocity = Vector3.ClampMagnitude(body.linearVelocity, 4);
        }
        public bool TryRelease()
        {
            if (!Held) return true;
            foreach (var pair in ignored)
                if (pair.collider && Physics.ComputePenetration(pair.collider, pair.collider.transform.position, pair.collider.transform.rotation, player, player.transform.position, player.transform.rotation, out _, out float depth) && depth > .001f)
                { ReleaseBlocked = true; return false; }
            var body = Held.Body; body.useGravity = gravity; body.linearDamping = damping; body.angularDamping = angularDamping; body.collisionDetectionMode = collisionMode;
            foreach (var pair in ignored) if (pair.collider) Physics.IgnoreCollision(pair.collider, player, pair.ignored);
            ignored.Clear(); Held.IsHeld = false; Held = null; ReleaseBlocked = false; return true;
        }
    }
}
