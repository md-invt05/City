using UnityEngine;
using CityLab.Lab;

namespace CityLab.Interior
{
    public sealed class BlindsController : MonoBehaviour, IInteractable
    {
        public Transform[] slats;
        public float openAngle = 80, degreesPerSecond = 100;
        public bool TargetOpen { get; private set; }
        public float CurrentAngle { get; private set; }
        public string Prompt => TargetOpen ? "E — закрыть жалюзи" : "E — открыть жалюзи";
        SceneActivityScope scope;
        Quaternion[] closed;
        void Awake()
        {
            scope = GetComponentInParent<SceneActivityScope>();
            closed = new Quaternion[slats.Length];
            for (int i = 0; i < slats.Length; i++) closed[i] = slats[i].localRotation;
        }
        public void Interact(PlayerInteraction player) => SetOpen(!TargetOpen);
        public void SetOpen(bool open) => TargetOpen = open;
        void FixedUpdate()
        {
            if (scope && scope.Paused) return;
            CurrentAngle = Mathf.MoveTowards(CurrentAngle, TargetOpen ? openAngle : 0, degreesPerSecond * Time.fixedDeltaTime);
            for (int i = 0; i < slats.Length; i++) slats[i].localRotation = closed[i] * Quaternion.Euler(CurrentAngle, 0, 0);
        }
    }
}
