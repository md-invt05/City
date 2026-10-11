using UnityEngine;
namespace CityLab.Lab
{
    public sealed class PlayerInteraction : MonoBehaviour
    {
        public Camera view;
        public IInteractable Target { get; private set; }
        CityInputReader input; PlayerPickup pickup;
        readonly RaycastHit[] hits = new RaycastHit[64];
        void Awake() { input = GetComponent<CityInputReader>(); pickup = GetComponent<PlayerPickup>(); if (!view) view = GetComponentInChildren<Camera>(); }
        public IInteractable FindTarget()
        {
            // Downward rays can re-enter the top of the player's capsule.
            // Ignore only our own colliders, then respect the nearest world obstacle.
            int count = Physics.RaycastNonAlloc(view.transform.position, view.transform.forward, hits, 2.5f, ~0, QueryTriggerInteraction.Ignore);
            if (count == hits.Length) return null; // Fail closed if the query is saturated.
            Collider nearest = null; float distance = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
                if (!hits[i].collider.transform.IsChildOf(transform) && hits[i].distance < distance)
                { nearest = hits[i].collider; distance = hits[i].distance; }
            if (nearest)
                foreach (var component in nearest.GetComponentsInParent<MonoBehaviour>()) if (component is IInteractable item) return item;
            return null;
        }
        void Update() { Target = input.Suspended ? null : FindTarget(); if (input.InteractPressed) Interact(); }
        public void Interact() { if (pickup.Held) pickup.TryRelease(); else FindTarget()?.Interact(this); }
    }
}
