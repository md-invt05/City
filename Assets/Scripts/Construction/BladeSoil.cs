using UnityEngine;
namespace CityLab.Construction
{
    public sealed class BladeSoil : MonoBehaviour
    {
        public BulldozerController machine;
        public Transform edge;
        public SoilContainer soil;
        public float MovedVolume {get;private set;}
        Vector3 previous;bool sampled;float timer;
        public void ResetSoil(){soil.ResetSoil();MovedVolume=0;timer=0;sampled=false;}
        public void Step(float dt)
        {
            if(!sampled){previous=edge.position;sampled=true;}
            timer+=dt;if(timer<.1f)return;float step=timer;timer=0;
            var point=edge.position;float moved=Vector3.Dot(point-previous,machine.transform.forward);previous=point;
            var zone=DeformableTerrain.At(point);if(!zone)return;
            bool working=machine.Lift<2 && moved>.005f && moved<1;
            if(working)
            {
                float level=Mathf.Max(.06f,point.y);
                foreach(float side in new[]{-1.1f,0,1.1f})
                {
                    var p=point+machine.transform.right*side;
                    float volume=zone.Dig(p,.8f,Mathf.Min(.25f,moved),soil.Free,level);
                    soil.Add(volume);MovedVolume+=volume;
                }
                var destination=point+machine.transform.forward*1.15f;
                soil.Remove(zone.Deposit(destination,2.3f,Mathf.Min(soil.Volume,step*1.8f),level+.15f));
                zone.Smooth(point,1.7f,.08f);
            }
            else if(soil.Volume>0)soil.Remove(zone.Deposit(point+machine.transform.forward*.65f,2.1f,Mathf.Min(soil.Volume,step*1.8f)));
        }
    }
}
