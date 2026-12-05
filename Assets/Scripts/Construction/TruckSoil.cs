using System.Collections.Generic;
using UnityEngine;
namespace CityLab.Construction
{
    public sealed class TruckSoil : MonoBehaviour
    {
        public static readonly List<TruckSoil> Active=new List<TruckSoil>();
        public DumpBedController bed;
        public SoilContainer soil;
        public Transform discharge;
        public float Deposited {get;private set;}
        public Vector3 LastDepositPoint {get;private set;}
        float timer;
        void OnEnable()=>Active.Add(this);
        void OnDisable()=>Active.Remove(this);
        public bool Accepts(Vector3 point)
        {
            if(bed.Angle>5)return false;
            var local=bed.cargo.transform.InverseTransformPoint(point);
            return Mathf.Abs(local.x)<bed.cargo.size.x*.55f && Mathf.Abs(local.z)<bed.cargo.size.z*.55f && local.y>-.5f && local.y<4;
        }
        public void ResetSoil(){soil.ResetSoil();Deposited=timer=0;}
        public void Step(float dt)
        {
            timer+=dt;if(timer<.1f)return;float step=timer;timer=0;
            if(bed.Angle<25 || bed.GateAngle<60 || soil.Volume<=0)return;
            var zone=DeformableTerrain.At(discharge.position);if(!zone)return;
            float amount=zone.Deposit(discharge.position,1.15f+Mathf.Min(.8f,Deposited*.15f),Mathf.Min(soil.Volume,step*.7f));
            soil.Remove(amount);Deposited+=amount;if(amount>0)LastDepositPoint=discharge.position;
        }
    }
}
