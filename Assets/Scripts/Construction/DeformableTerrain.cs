using System.Collections.Generic;
using CityLab.Lab;
using UnityEngine;

namespace CityLab.Construction
{
    // Heights are cached once. Only dirty brush rectangles are uploaded, at most 10 Hz.
    [RequireComponent(typeof(Terrain), typeof(TerrainCollider))]
    public sealed class DeformableTerrain : MonoBehaviour
    {
        public static readonly List<DeformableTerrain> Active = new List<DeformableTerrain>();
        public SceneActivityScope scope;
        public float minimumHeight = -1.9f, maximumHeight = 2.5f;
        public double VolumeChange { get; private set; }
        public int Uploads { get; private set; }
        public int UploadedSamples { get; private set; }
        Terrain surface; TerrainData original, data;
        float[,] heights, initial; int resolution;
        float dx, dz, area, elapsed;
        int minX, minZ, maxX = -1, maxZ = -1;
        readonly Dictionary<Vector2Int, float[,]> buffers = new Dictionary<Vector2Int, float[,]>();
        public Vector3 Size => data ? data.size : GetComponent<Terrain>().terrainData.size;
        public bool Paused => scope && scope.Paused;
        void Awake()
        {
            surface = GetComponent<Terrain>(); original = surface.terrainData;
            data = Instantiate(original); data.name = original.name + " (runtime)";
            surface.terrainData = data; GetComponent<TerrainCollider>().terrainData = data;
            resolution = data.heightmapResolution;
            heights = data.GetHeights(0, 0, resolution, resolution); initial = (float[,])heights.Clone();
            dx = data.size.x / (resolution - 1); dz = data.size.z / (resolution - 1); area = dx * dz;
            ClearDirty();
        }
        void OnEnable() => Active.Add(this);
        void OnDisable() => Active.Remove(this);
        void OnDestroy()
        {
            if (surface) surface.terrainData = original;
            if (data) Destroy(data);
        }
        void LateUpdate()
        {
            surface.drawHeightmap = !Paused;
            if (Paused) return;
            elapsed += Time.deltaTime;
            if (elapsed >= .1f) { Flush(); elapsed = 0; }
        }
        public bool Contains(Vector3 point, float margin = .3f)
        {
            var p = point - transform.position; var s = Size;
            return p.x >= margin && p.z >= margin && p.x <= s.x-margin && p.z <= s.z-margin;
        }
        public static DeformableTerrain At(Vector3 point)
        {
            foreach (var zone in Active) if (!zone.Paused && zone.Contains(point)) return zone;
            return null;
        }
        public float Height(Vector3 point)
        {
            var p = point-transform.position;
            float x = Mathf.Clamp(p.x/dx,0,resolution-1), z = Mathf.Clamp(p.z/dz,0,resolution-1);
            int a = Mathf.Min((int)x,resolution-2), b = Mathf.Min((int)z,resolution-2);
            return transform.position.y + Mathf.Lerp(Mathf.Lerp(heights[b,a],heights[b,a+1],x-a),Mathf.Lerp(heights[b+1,a],heights[b+1,a+1],x-a),z-b)*data.size.y;
        }
        void Bounds(Vector3 point, float radius, out int x0,out int z0,out int x1,out int z1)
        {
            var p=point-transform.position;
            x0=Mathf.Clamp(Mathf.FloorToInt((p.x-radius)/dx),2,resolution-3);
            x1=Mathf.Clamp(Mathf.CeilToInt((p.x+radius)/dx),2,resolution-3);
            z0=Mathf.Clamp(Mathf.FloorToInt((p.z-radius)/dz),2,resolution-3);
            z1=Mathf.Clamp(Mathf.CeilToInt((p.z+radius)/dz),2,resolution-3);
        }
        float Weight(int x,int z,Vector3 point,float radius)
        {
            float a=transform.position.x+x*dx-point.x,b=transform.position.z+z*dz-point.z;
            float t=Mathf.Clamp01(1-(a*a+b*b)/(radius*radius)); return t*t;
        }
        void Set(int x,int z,float worldHeight)
        {
            float value=(worldHeight-transform.position.y)/data.size.y;
            VolumeChange+=(value-heights[z,x])*data.size.y*area;
            heights[z,x]=value;
            minX=Mathf.Min(minX,x); minZ=Mathf.Min(minZ,z);maxX=Mathf.Max(maxX,x);maxZ=Mathf.Max(maxZ,z);
        }
        public float Dig(Vector3 point,float radius,float cutDepth,float capacity,float floor)
        {
            if(Paused || !Contains(point) || capacity<=0 || cutDepth<=0)return 0;
            Bounds(point,radius,out int x0,out int z0,out int x1,out int z1);
            double available=0; floor=Mathf.Max(floor,minimumHeight);
            for(int z=z0;z<=z1;z++)for(int x=x0;x<=x1;x++)
            {
                float h=transform.position.y+heights[z,x]*data.size.y;
                available+=Mathf.Min(Mathf.Max(0,h-floor),cutDepth*Weight(x,z,point,radius))*area;
            }
            if(available<1e-8)return 0;
            float ratio=Mathf.Min(1,capacity/(float)available); double removed=0;
            for(int z=z0;z<=z1;z++)for(int x=x0;x<=x1;x++)
            {
                float h=transform.position.y+heights[z,x]*data.size.y;
                float d=Mathf.Min(Mathf.Max(0,h-floor),cutDepth*Weight(x,z,point,radius))*ratio;
                if(d>0){Set(x,z,h-d);removed+=d*area;}
            }
            return (float)removed;
        }
        public float Deposit(Vector3 point,float radius,float volume,float ceiling=float.PositiveInfinity)
        {
            if(Paused || !Contains(point) || volume<=0)return 0;
            Bounds(point,radius,out int x0,out int z0,out int x1,out int z1);
            float sum=0;ceiling=Mathf.Min(ceiling,maximumHeight);
            for(int z=z0;z<=z1;z++)for(int x=x0;x<=x1;x++)sum+=Weight(x,z,point,radius)*area;
            if(sum<1e-6f)return 0;
            double added=0;
            for(int z=z0;z<=z1;z++)for(int x=x0;x<=x1;x++)
            {
                float h=transform.position.y+heights[z,x]*data.size.y;
                float d=Mathf.Min(Mathf.Max(0,ceiling-h),volume*Weight(x,z,point,radius)/sum);
                if(d>0){Set(x,z,h+d);added+=d*area;}
            }
            return (float)added;
        }
        // Pairwise exchange conserves volume; only the local contact patch is smoothed.
        public void Smooth(Vector3 point,float radius,float strength)
        {
            if(Paused || !Contains(point))return;
            Bounds(point,radius,out int x0,out int z0,out int x1,out int z1);
            for(int z=z0;z<z1;z++)for(int x=x0;x<x1;x++)
            {
                float h=transform.position.y+heights[z,x]*data.size.y;
                float n=transform.position.y+heights[z,x+1]*data.size.y;
                float d=(h-n)*Mathf.Clamp(strength,0,.25f)*Weight(x,z,point,radius);
                if(Mathf.Abs(d)<1e-6f)continue;
                Set(x,z,h-d);Set(x+1,z,n+d);
            }
        }
        public void Flush()
        {
            if(maxX<minX)return;
            var key=new Vector2Int(maxX-minX+1,maxZ-minZ+1);
            if(!buffers.TryGetValue(key,out var patch)){patch=new float[key.y,key.x];if(buffers.Count<64)buffers.Add(key,patch);}
            for(int z=0;z<key.y;z++)for(int x=0;x<key.x;x++)patch[z,x]=heights[minZ+z,minX+x];
            data.SetHeightsDelayLOD(minX,minZ,patch); data.SyncHeightmap();
            Uploads++;UploadedSamples+=key.x*key.y;ClearDirty();
        }
        void ClearDirty(){minX=minZ=resolution;maxX=maxZ=-1;}
        public void ResetTerrain()
        {
            heights=(float[,])initial.Clone();data.SetHeightsDelayLOD(0,0,heights);data.SyncHeightmap();
            VolumeChange=0;ClearDirty();
        }
        public void Statistics(out float minimum,out float maximum,out double mean,out double variance)
        {
            minimum=float.PositiveInfinity;maximum=float.NegativeInfinity;double sum=0,sum2=0;
            foreach(float v in heights){float h=transform.position.y+v*data.size.y;minimum=Mathf.Min(minimum,h);maximum=Mathf.Max(maximum,h);sum+=h;sum2+=h*h;}
            mean=sum/heights.Length;variance=sum2/heights.Length-mean*mean;
        }
    }
}
