using System.Linq;
using UnityEngine;
namespace CityLab.Construction
{
    // Explicit user reset only. Working demos cannot invoke this to fake cargo transfer.
    public sealed class ConstructionDemoReset : MonoBehaviour
    {
        struct BodyState { public Rigidbody body; public Vector3 position; public Quaternion rotation; public bool kinematic, gravity; public CollisionDetectionMode mode; }
        BodyState[] bodies;
        Collider[] colliders;
        bool[] colliderEnabled;
        int wait;
        public bool Busy => wait>0;
        void Start()
        {
            bodies=GetComponentsInChildren<Rigidbody>(true).Select(b=>new BodyState{body=b,position=b.position,rotation=b.rotation,kinematic=b.isKinematic,gravity=b.useGravity,mode=b.collisionDetectionMode}).ToArray();
            colliders=GetComponentsInChildren<Collider>(true); colliderEnabled=colliders.Select(c=>c.enabled).ToArray();
        }
        public void Begin()
        {
            if(bodies==null || Busy) return;
            foreach(var c in colliders) c.enabled=false;
            foreach(var zone in GetComponentsInChildren<DeformableTerrain>())zone.ResetTerrain();
            foreach(var soil in GetComponentsInChildren<BucketSoil>())soil.ResetSoil();
            foreach(var soil in GetComponentsInChildren<TruckSoil>())soil.ResetSoil();
            foreach(var soil in GetComponentsInChildren<BladeSoil>())soil.ResetSoil();
            foreach(var e in GetComponentsInChildren<ExcavatorController>()) e.ResetDemo();
            foreach(var d in GetComponentsInChildren<BulldozerController>()) d.ResetDemo();
            foreach(var c in GetComponentsInChildren<CraneController>()) c.ResetDemo();
            foreach(var b in bodies)
            {
                if(!b.body.isKinematic) { b.body.linearVelocity=Vector3.zero; b.body.angularVelocity=Vector3.zero; }
                b.body.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative; b.body.isKinematic=true;
                b.body.position=b.position; b.body.rotation=b.rotation;
                b.body.transform.SetPositionAndRotation(b.position,b.rotation);
            }
            foreach(var t in GetComponentsInChildren<TruckController>()) t.ResetDemo();
            Physics.SyncTransforms(); wait=3;
        }
        public void Tick()
        {
            if(wait==0 || --wait>0) return;
            foreach(var b in bodies) { b.body.isKinematic=b.kinematic; b.body.useGravity=b.gravity; b.body.collisionDetectionMode=b.mode; if(!b.kinematic) b.body.WakeUp(); }
            for(int i=0;i<colliders.Length;i++) colliders[i].enabled=colliderEnabled[i];
            Physics.SyncTransforms();
        }
    }
}
