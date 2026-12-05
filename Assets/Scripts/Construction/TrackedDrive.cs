using UnityEngine;
namespace CityLab.Construction
{
    public sealed class TrackedDrive : MonoBehaviour
    {
        public Rigidbody body;
        public float maxSpeed = 1.5f, turnSpeed = 25;
        public float turnGain=5, maxTurnAcceleration=1;
        public void Step(float drive, float steer, bool brake, float dt)
        {
            if (!body || body.isKinematic) return;
            var velocity = body.linearVelocity; velocity.y = 0;
            float speed = brake ? 0 : Mathf.Clamp(drive, -1, 1) * maxSpeed;
            var target = transform.forward * speed;
            var predicted = body.position + target.normalized * (velocity.sqrMagnitude / 3 + 3);
            if (!TruckController.InsideTrainingArea(predicted)) target = Vector3.zero;
            var force=Vector3.ClampMagnitude((target-velocity)*3,2.5f);
            if(force.sqrMagnitude>.000001f)body.AddForce(force,ForceMode.Acceleration);
            float yaw = brake ? 0 : Mathf.Clamp(steer, -1, 1) * turnSpeed * Mathf.Deg2Rad;
            float torque=Mathf.Clamp((yaw-body.angularVelocity.y)*turnGain,-maxTurnAcceleration,maxTurnAcceleration);
            if(Mathf.Abs(torque)>.001f)body.AddTorque(Vector3.up*torque,ForceMode.Acceleration);
        }
    }
}
