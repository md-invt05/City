using System.Collections.Generic;
using UnityEngine;
namespace CityLab.Traffic
{
    public sealed class TrafficIntersection : MonoBehaviour
    {
        public TrafficLightController lights;
        public bool mandatoryStop;
        readonly List<CarAI> queue=new List<CarAI>();
        CarAI owner;
        public bool Occupied => owner && owner.isActiveAndEnabled;
        public CarAI Owner => owner;
        public void Release(CarAI car) { if(owner==car)owner=null;queue.Remove(car); }
        public bool Request(CarAI car,TrafficRoute turn,float lineDistance,bool exitClear)
        {
            if(owner==car)return true;
            queue.RemoveAll(c=>!c||!c.isActiveAndEnabled);
            if(mandatoryStop&&lineDistance<=1&&car.Speed<=.12f&&!queue.Contains(car))queue.Add(car);
            if(!exitClear||Occupied)return false;
            if(lights)
            {
                var state=lights.State(turn.approach);
                if(state==SignalState.Red)return false;
                if(state==SignalState.Yellow && lineDistance>car.Speed*car.Speed/6f+car.Speed*.3f)return false;
            }
            else if(mandatoryStop)
            {
                if(lineDistance>1 ||car.Speed>.12f)return false;
                if(!queue.Contains(car))queue.Add(car);
                if(queue[0]!=car)return false;
            }
            owner=car;queue.Remove(car);return true;
        }
    }
}
