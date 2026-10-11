using UnityEngine;

namespace CityLab.Lab
{
    public sealed class PortalController : MonoBehaviour
    {
        public string destinationScene;
        bool awaitingExit;
        void Update()
        {
            // CharacterController teleport disables its collider, so Unity may omit OnTriggerExit.
            // Re-arm only after the actual player volume is outside the trigger.
            var session = SceneTransitionService.Instance;
            if (awaitingExit && session && session.Player.Body.enabled &&
                !GetComponent<Collider>().bounds.Intersects(session.Player.Body.bounds)) awaitingExit = false;
        }
        void OnTriggerEnter(Collider other)
        {
            var player = other.GetComponentInParent<FirstPersonMotor>();
            if (!player || awaitingExit || !SceneTransitionService.Instance) return;
            awaitingExit = true;
            SceneTransitionService.Instance.TryTravel(destinationScene);
        }
        void OnTriggerExit(Collider other)
        { if (other.GetComponentInParent<FirstPersonMotor>()) awaitingExit = false; }
    }
}
