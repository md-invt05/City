using UnityEngine;
namespace CityLab.Construction
{
    public sealed class CraneHook:MonoBehaviour
    {
        public Rigidbody body;
        public Transform craneRoot;
        public LiftPoint Load {get;private set;}
        public FixedJoint Joint {get;private set;}
        public string Reason {get;private set;}
        public int Attaches {get;private set;}
        public int Releases {get;private set;}
        public bool TryAttach(float speed)
        {
            Reason="";if(Load||speed>.25f){Reason="Остановите крюк перед захватом";return false;}
            LiftPoint best=null;float nearest=.4f;
            foreach(var point in FindObjectsByType<LiftPoint>(FindObjectsSortMode.None))
            {
                var rb=point.material.Body;
                if(point.Attached||point.material.Captured||rb.isKinematic||rb.mass>500)continue;
                float distance=Vector3.Distance(body.position,point.attachment.position);
                if(distance>nearest)continue;
                bool blocked=false;
                foreach(var hit in Physics.RaycastAll(body.position,(point.attachment.position-body.position).normalized,distance,~0,QueryTriggerInteraction.Ignore))
                    if(!hit.collider.transform.IsChildOf(craneRoot)&&hit.rigidbody!=rb)blocked=true;
                if(!blocked){best=point;nearest=distance;}
            }
            if(!best){Reason="Нет свободной точки подъёма в пределах 0,4 м (до 500 кг)";return false;}
            Load=best;best.Attached=true;best.material.Captured=true;
            Joint=best.material.Body.gameObject.AddComponent<FixedJoint>();Joint.connectedBody=body;Joint.autoConfigureConnectedAnchor=false;
            Joint.anchor=best.material.Body.transform.InverseTransformPoint(best.attachment.position);
            Joint.connectedAnchor=body.transform.InverseTransformPoint(best.attachment.position);
            Joint.enableCollision=false;Joint.breakForce=Mathf.Infinity;Joint.breakTorque=Mathf.Infinity;
            best.material.Body.WakeUp();Attaches++;return true;
        }
        public void Release()
        {
            if(Joint)Destroy(Joint);
            Joint=null;if(Load){Load.Attached=false;Load.material.Captured=false;Load.material.Body.WakeUp();Load=null;Releases++;}
        }
        public bool ClearMovement(Vector3 target)
        {
            Vector3 delta=target-body.position;if(delta.sqrMagnitude<.000001f)return true;
            Rigidbody moving=Load?Load.material.Body:body;
            foreach(var hit in moving.SweepTestAll(delta.normalized,delta.magnitude+.025f,QueryTriggerInteraction.Ignore))
            {
                if(hit.collider.transform.IsChildOf(craneRoot)||hit.rigidbody==moving||Vector3.Dot(hit.normal,delta.normalized)>=-.01f)continue;
                Reason="Путь крюка/груза перекрыт: "+hit.collider.name;return false;
            }
            Reason="";return true;
        }
    }
}
