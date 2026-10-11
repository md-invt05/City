using UnityEngine;
using CityLab.Lab;

namespace CityLab.Interior
{
    [RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
    public sealed class DoorController : MonoBehaviour, IInteractable
    {
        public float openAngle = 90;
        public float degreesPerSecond = 90;
        public MonoBehaviour interactionOwner;
        public float CurrentAngle { get; private set; }
        public bool TargetOpen { get; private set; }
        public bool Blocked { get; private set; }
        public string BlockingCollider { get; private set; }
        public bool IsOpen => TargetOpen && Mathf.Abs(CurrentAngle - openAngle) < .5f;
        public bool IsClosed => !TargetOpen && Mathf.Abs(CurrentAngle) < .5f;
        public string Prompt => interactionOwner is IInteractable owner ? owner.Prompt :
            Blocked ? "Проход занят. E — изменить направление двери" : TargetOpen ? "E — закрыть дверь" : "E — открыть дверь";
        Rigidbody body;
        BoxCollider leaf;
        Quaternion closedLocalRotation;
        SceneActivityScope scope;
        readonly Collider[] overlaps = new Collider[64];

        void Awake()
        {
            body = GetComponent<Rigidbody>(); leaf = GetComponent<BoxCollider>();
            closedLocalRotation = transform.localRotation;
            scope = GetComponentInParent<SceneActivityScope>();
        }
        public void Interact(PlayerInteraction player)
        {
            if (interactionOwner is IInteractable owner) owner.Interact(player);
            else SetOpen(!TargetOpen);
        }
        public void SetOpen(bool open) { TargetOpen = open; Blocked = false; }
        void FixedUpdate()
        {
            if (scope && scope.Paused) return;
            float next = Mathf.MoveTowards(CurrentAngle, TargetOpen ? openAngle : 0, degreesPerSecond * Time.fixedDeltaTime);
            if (Mathf.Approximately(next, CurrentAngle)) { Blocked = false; return; }
            int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(next - CurrentAngle)));
            for (int i = 1; i <= steps; i++)
            {
                float angle = Mathf.Lerp(CurrentAngle, next, (float)i / steps);
                if (!CanOccupy(angle)) { Blocked = true; return; }
            }
            Blocked = false; BlockingCollider = null; CurrentAngle = next;
            body.MoveRotation(WorldRotation(next));
        }
        Quaternion WorldRotation(float angle) => (transform.parent ? transform.parent.rotation : Quaternion.identity) * closedLocalRotation * Quaternion.Euler(0, angle, 0);
        bool CanOccupy(float angle)
        {
            var rotation = WorldRotation(angle);
            var center = transform.position + rotation * Vector3.Scale(leaf.center, transform.lossyScale);
            var half = Vector3.Scale(leaf.size * .5f, transform.lossyScale) - Vector3.one * .003f;
            int count = Physics.OverlapBoxNonAlloc(center, half, overlaps, rotation, ~0, QueryTriggerInteraction.Ignore);
            if (count == overlaps.Length) return false;
            for (int i = 0; i < count; i++)
            {
                var other = overlaps[i];
                if (!other || other.attachedRigidbody == body || other.transform.IsChildOf(transform)) continue;
                if (Physics.ComputePenetration(leaf, transform.position, rotation, other, other.transform.position, other.transform.rotation, out _, out float depth) && depth > .003f)
                { BlockingCollider = other.name + " at " + other.transform.position + " depth=" + depth; return false; }
            }
            return true;
        }
    }
}
