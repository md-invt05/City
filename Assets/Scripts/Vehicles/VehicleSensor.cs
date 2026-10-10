using UnityEngine;
namespace CityLab.Traffic
{
    public sealed class VehicleSensor : MonoBehaviour
    {
        readonly RaycastHit[] hits=new RaycastHit[32];
        public float ObstacleDistance(CarAI car,float range)
        {
            float closest=range;
            foreach(var other in CarAI.Active)
            {
                if(other==car||!other.Route)continue;
                float gap=float.PositiveInfinity;
                if(other.Route==car.Route && other.Distance>car.Distance)gap=other.Distance-car.Distance;
                else if(other.Route==car.Next)gap=car.Route.Length-car.Distance+other.Distance;
                else if(car.Next&&car.Next.end.outgoing.Length==1&&other.Route==car.Next.end.outgoing[0])gap=car.Route.Length-car.Distance+car.Next.Length+other.Distance;
                closest=Mathf.Min(closest,gap-car.Length*.5f-other.Length*.5f);
            }
            // Sweep a narrow body corridor along the upcoming curve, including non-traffic obstacles.
            float start=car.Length*.5f;
            for(float s=start;s<range+start;s+=2)
            {
                Vector3 a=car.LookAhead(s),b=car.LookAhead(s+2),dir=b-a;float len=dir.magnitude;
                if(len<.001f)continue;
                int count=Physics.BoxCastNonAlloc(a+Vector3.up*.65f,new Vector3(.78f,.38f,.05f),dir/len,hits,Quaternion.LookRotation(dir),len,~0,QueryTriggerInteraction.Ignore);
                for(int i=0;i<count;i++)
                {
                    var hit=hits[i];if(!hit.collider||hit.collider.transform.IsChildOf(car.transform))continue;
                    closest=Mathf.Min(closest,s-start+hit.distance);
                }
                if(closest<s-start)break;
            }
            return Mathf.Max(0,closest);
        }
    }
}
