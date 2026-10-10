using UnityEngine;
namespace CityLab.Traffic
{
    public sealed class VehicleWheels : MonoBehaviour
    {
        public Transform[] wheels=new Transform[0];
        public bool[] front=new bool[0];
        public float radius=.3f,wheelbase=2;
        Quaternion[] rest;float spin;CarAI car;
        void Awake(){car=GetComponent<CarAI>();rest=new Quaternion[wheels.Length];for(int i=0;i<wheels.Length;i++)rest[i]=wheels[i].localRotation;}
        void LateUpdate()
        {
            if(!car||!car.Route)return;spin=(spin+car.Speed*Time.deltaTime/radius*Mathf.Rad2Deg)%360;
            var ahead=car.LookAhead(1)-car.LookAhead(0);float steer=Mathf.Clamp(Vector3.SignedAngle(transform.forward,ahead,Vector3.up)*wheelbase,-32,32);
            for(int i=0;i<wheels.Length;i++)if(wheels[i])wheels[i].localRotation=rest[i]*Quaternion.Euler(0,i<front.Length&&front[i]?steer:0,0)*Quaternion.AngleAxis(spin,Vector3.right);
        }
    }
}
