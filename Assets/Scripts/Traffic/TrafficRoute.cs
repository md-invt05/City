using UnityEngine;
namespace CityLab.Traffic
{
    public sealed class TrafficRoute : MonoBehaviour
    {
        public Waypoint start, end;
        public TrafficIntersection intersection;
        public int approach;
        public float speedLimit=8, selectionWeight=1;
        public Vector3[] points=new Vector3[0];
        public float[] distances=new float[0];
        public float Length => distances.Length==0?0:distances[distances.Length-1];
        public void Bake(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int samples=80)
        {
            points=new Vector3[samples+1]; distances=new float[samples+1];
            for(int i=0;i<=samples;i++) { float t=(float)i/samples,u=1-t; points[i]=u*u*u*a+3*u*u*t*b+3*u*t*t*c+t*t*t*d; if(i>0) distances[i]=distances[i-1]+Vector3.Distance(points[i],points[i-1]); }
        }
        public Vector3 Position(float s,out Vector3 forward)
        {
            if(points.Length<2) { forward=transform.forward; return transform.position; }
            s=Mathf.Clamp(s,0,Length);int lo=0,hi=distances.Length-1;
            while(hi-lo>1) { int m=(lo+hi)/2;if(distances[m]<s)lo=m;else hi=m; }
            forward=(points[hi]-points[lo]).normalized;
            return Vector3.Lerp(points[lo],points[hi],Mathf.InverseLerp(distances[lo],distances[hi],s));
        }
        void OnDrawGizmosSelected() { Gizmos.color=intersection?Color.yellow:Color.cyan;for(int i=1;i<points.Length;i++)Gizmos.DrawLine(points[i-1],points[i]); }
    }
}
