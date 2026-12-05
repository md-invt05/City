using UnityEngine;
namespace CityLab.Construction
{
    public sealed class DumpBedController : MonoBehaviour
    {
        public Rigidbody bed, tailgate;
        public Transform bedAnchor, gateAnchor;
        public CargoZone cargo;
        public TruckSoil earthwork;
        public float Angle { get; private set; }
        public float GateAngle { get; private set; }
        public bool Moving { get; private set; }
        public void ResetDemo() { Angle = GateAngle = 0; Moving = false; }
        public void Step(float command, bool permitted, float dt)
        {
            float previous = Angle;
            if (permitted) Angle = Mathf.Clamp(Angle + command * 12 * dt, 0, 45);
            // Never close the gate through material remaining in the discharge area.
            float targetGate = Angle > 2 ? 100 : 0;
            bool blocked = false;
            if (targetGate < GateAngle)
                foreach (var hit in Physics.OverlapBox(gateAnchor.position + gateAnchor.up * .35f, new Vector3(1.1f, .5f, .5f), gateAnchor.rotation, ~0, QueryTriggerInteraction.Ignore))
                    if (hit.GetComponentInParent<ConstructionMaterial>()) { blocked = true; break; }
            if (!blocked) GateAngle = Mathf.MoveTowards(GateAngle, targetGate, 70 * dt);
            bed.MovePosition(bedAnchor.position); bed.MoveRotation(bedAnchor.rotation * Quaternion.Euler(-Angle, 0, 0));
            tailgate.MovePosition(gateAnchor.position); tailgate.MoveRotation(gateAnchor.rotation * Quaternion.Euler(-GateAngle, 0, 0));
            Moving = Mathf.Abs(Angle - previous) > .001f || (!blocked && Mathf.Abs(GateAngle - targetGate) > .1f);
            cargo.Refresh();
            if(earthwork)earthwork.Step(dt);
        }
    }
}
