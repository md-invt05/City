using UnityEngine;
namespace CityLab.Construction
{
    public sealed class BucketSoil : MonoBehaviour
    {
        public ExcavatorBucket bucket;
        public SoilContainer soil;
        public Transform cuttingEdge;
        public float radius=.85f;
        public float TotalDug {get;private set;}
        Vector3 previous;float timer; bool sampled;
        public void ResetSoil(){soil.ResetSoil();TotalDug=0;sampled=false;timer=0;}
        public void Step(float command,float dt)
        {
            if(!sampled){previous=cuttingEdge.position;sampled=true;}
            timer+=dt;if(timer<.1f)return;
            Vector3 point=cuttingEdge.position;float moved=Vector3.Distance(previous,point);previous=point;
            float step=timer;timer=0;
            var zone=DeformableTerrain.At(point);
            bool opening=Vector3.Dot(-bucket.pocket.forward,Vector3.down)>.5f;
            if(moved>.005f && moved<1 && bucket.CaptureEnabled && soil.Free>.00001f && zone)
            {
                float surface=zone.Height(point);
                if(point.y<=surface+.12f && point.y>=surface-.9f)
                {
                    float depth=Mathf.Min(moved*.8f,Mathf.Max(0,surface-point.y+.06f));
                    float dug=zone.Dig(point,radius,depth,soil.Free,point.y-.08f);
                    soil.Add(dug);TotalDug+=dug;
                }
            }
            if(!opening || soil.Volume<=0 || (zone && point.y<zone.Height(point)+.5f))return;
            float amount=Mathf.Min(soil.Volume,step*.65f);
            // Vertical interception by the actual bed opening, not proximity to a truck root.
            foreach(var receiver in TruckSoil.Active)
            {
                if(receiver.Accepts(point)) {soil.Remove(receiver.soil.Add(amount));return;}
            }
            if(zone)soil.Remove(zone.Deposit(point,1.1f,amount));
        }
    }
}
