using UnityEngine;
namespace CityLab.Construction
{
    public sealed class KinematicWorkGroup : MonoBehaviour
    {
        public Rigidbody body;
        public Transform target, machineRoot;
        public BoxCollider[] shapes;
        public bool cutsSoil;
        public string LastBlocker {get;private set;}
        readonly Collider[] hits = new Collider[128];
        public bool ClearAtTarget()
        {
            LastBlocker="";
            if((body.position-target.position).sqrMagnitude<.00000001f&&Quaternion.Angle(body.rotation,target.rotation)<.001f)return true;
            foreach (var box in shapes)
            {
                Vector3 local = body.transform.InverseTransformPoint(box.transform.TransformPoint(box.center));
                Vector3 center = target.TransformPoint(local);
                Quaternion orientation = target.rotation * Quaternion.Inverse(body.rotation) * box.transform.rotation;
                var half = Vector3.Scale(box.size, box.transform.lossyScale) * .5f;
                int count = Physics.OverlapBoxNonAlloc(center, half * .97f, hits, orientation, ~0, QueryTriggerInteraction.Ignore);
                if (count == hits.Length) return false;
                for (int i = 0; i < count; i++)
                {
                    var other = hits[i];
                    if (other.transform.IsChildOf(machineRoot) || other.GetComponentInParent<ConstructionMaterial>()) continue;
                    if(cutsSoil && other.GetComponent<DeformableTerrain>())continue;
                    // The overlap already uses the oriented box, not an expanded world AABB.
                    LastBlocker=box.name+" -> "+other.name;return false;
                }
            }
            return true;
        }
        public void Move()
        {
            if((body.position-target.position).sqrMagnitude>.00000001f)body.MovePosition(target.position);
            if(Quaternion.Angle(body.rotation,target.rotation)>.001f)body.MoveRotation(target.rotation);
        }
    }
}
