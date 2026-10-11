using UnityEngine;
namespace CityLab.Lab
{
    public sealed class PlayerFurniturePush : MonoBehaviour
    {
        public int FurnitureContacts { get; private set; }
        public Vector3 LastContactNormal { get; private set; }
        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            var body = hit.rigidbody;
            // Grounded walking includes the motor's downward adhesion velocity.
            // Reject floor/top contacts by contact normal, not by that movement slope.
            if (!body || body.isKinematic || !body.GetComponent<MovableFurniture>() || Mathf.Abs(hit.normal.y) > .7f) return;
            FurnitureContacts++; LastContactNormal = hit.normal;
            var direction = Vector3.ProjectOnPlane(hit.moveDirection, Vector3.up).normalized;
            float speed = Vector3.Dot(body.linearVelocity, direction);
            if (speed < 1.2f) body.AddForce(direction * Mathf.Min(.25f, 1.2f - speed), ForceMode.VelocityChange);
        }
    }
}
