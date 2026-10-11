using UnityEngine;
using CityLab.Lab;

namespace CityLab.Interior
{
    public sealed class FanController : MonoBehaviour, IInteractable
    {
        public Transform rotor;
        public float degreesPerSecond = 720;
        public bool IsOn { get; private set; }
        public float RotationTravel { get; private set; }
        public string Prompt => IsOn ? "E — выключить вентилятор" : "E — включить вентилятор";
        SceneActivityScope scope;
        public bool Running => IsOn && (!scope || !scope.Paused);
        void Awake() => scope = GetComponentInParent<SceneActivityScope>();
        public void Interact(PlayerInteraction player) => SetState(!IsOn);
        public void SetState(bool on) => IsOn = on;
        void FixedUpdate()
        {
            if (!Running || !rotor) return;
            float angle = degreesPerSecond * Time.fixedDeltaTime;
            rotor.Rotate(Vector3.forward, angle, Space.Self); RotationTravel += angle;
        }
    }
}
