using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CityLab.Editor
{
    public static class CityFinishing
    {
        static readonly Vector3[] Directions={Vector3.right,Vector3.forward,Vector3.left,Vector3.back};
        // Editor CPU mesh sampling, independent of the intentionally simplified colliders.
        public static float SurfaceHeight(Transform visual,Vector3 point)
        {
            float top=float.NegativeInfinity;
            foreach(var filter in visual.GetComponentsInChildren<MeshFilter>())
            {
                var mesh=filter.sharedMesh;if(!mesh)continue;
                var vertices=mesh.vertices;var triangles=mesh.triangles;
                for(int i=0;i<triangles.Length;i+=3)
                {
                    var a=filter.transform.TransformPoint(vertices[triangles[i]]);
                    var b=filter.transform.TransformPoint(vertices[triangles[i+1]]);
                    var c=filter.transform.TransformPoint(vertices[triangles[i+2]]);
                    float den=(b.z-c.z)*(a.x-c.x)+(c.x-b.x)*(a.z-c.z);
                    if(Mathf.Abs(den)<.000001f)continue;
                    float u=((b.z-c.z)*(point.x-c.x)+(c.x-b.x)*(point.z-c.z))/den;
                    float v=((c.z-a.z)*(point.x-c.x)+(a.x-c.x)*(point.z-c.z))/den;
                    float w=1-u-v;
                    if(u>=-.0001f&&v>=-.0001f&&w>=-.0001f)top=Mathf.Max(top,u*a.y+v*b.y+w*c.y);
                }
            }
            return top;
        }
        public static bool[] Ports(Transform tile)
        {
            return Directions.Select(d=>{
                float h=SurfaceHeight(tile.Find("Visual"),tile.position+d*5.98f);
                return Mathf.Abs(h-.12f)<.025f;
            }).ToArray();
        }

        [MenuItem("Tools/City Lab/7 Align Junctions and Finish")]
        public static void Align()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode");
            var junctions=GameObject.Find("Roads/Intersections").transform;
            int changed=0;
            foreach(Transform tile in junctions)
            {
                bool[] expected={tile.position.x<107,tile.position.z<71,tile.position.x>-107,tile.position.z>-71};
                float original=tile.eulerAngles.y; bool found=false;
                foreach(float angle in new[]{0f,90f,180f,270f})
                {
                    tile.rotation=Quaternion.Euler(0,angle,0);
                    if(!Ports(tile).SequenceEqual(expected))continue;
                    found=true;if(Mathf.Abs(Mathf.DeltaAngle(original,angle))>.1f)changed++;
                    // Recreate collider approximation from the actual visual surface. Only owned collider children change.
                    var colliders=tile.Find("Colliders");
                    for(int i=colliders.childCount-1;i>=0;i--)UnityEngine.Object.DestroyImmediate(colliders.GetChild(i).gameObject);
                    CityPrefabFactory.Collider(colliders,"RoadSurface",new Vector3(0,.06f,0),new Vector3(12,.12f,12));
                    // Merge each scanline's raised regions into long boxes, avoiding collisions above open lanes.
                    for(int row=0;row<24;row++)
                    {
                        int begin=-1;
                        for(int col=0;col<=24;col++)
                        {
                            Vector3 local=new Vector3(-5.75f+col*.5f,0,-5.75f+row*.5f);
                            bool raised=col<24&&SurfaceHeight(tile.Find("Visual"),tile.TransformPoint(local))>.20f;
                            if(raised&&begin<0)begin=col;
                            if(!raised&&begin>=0)
                            {
                                CityPrefabFactory.Collider(colliders,"CurbStrip",new Vector3(-6+(begin+col)*.25f,.18f,-5.75f+row*.5f),new Vector3((col-begin)*.5f,.12f,.5f));begin=-1;
                            }
                        }
                    }
                    break;
                }
                if(!found){tile.rotation=Quaternion.Euler(0,original,0);throw new InvalidOperationException("No matching road ports: "+tile.name);}
            }
            RenderSettings.fogStartDistance=240;RenderSettings.fogEndDistance=600;
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            Debug.Log("CITY_JUNCTIONS: matched physical mesh ports at 12 junctions; rotated "+changed);
        }

        [MenuItem("Tools/City Lab/8 Ground Props and Final Save")]
        public static void GroundProps()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode");
            foreach(string name in new[]{"StreetLight","StopSign","StreetSign","TrafficSignal"})
            {
                string path=CityAssetCatalog.Prefabs+"/Props/"+name+".prefab";
                var root=PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var points=root.GetComponentsInChildren<MeshFilter>().SelectMany(f=>f.sharedMesh.vertices.Select(v=>root.transform.InverseTransformPoint(f.transform.TransformPoint(v)))).Where(v=>v.y<.3f).ToArray();
                    if(points.Length==0)throw new InvalidOperationException("No pole base vertices: "+name);
                    var capsule=root.GetComponentInChildren<CapsuleCollider>();
                    capsule.center=new Vector3((points.Min(v=>v.x)+points.Max(v=>v.x))*.5f,capsule.center.y,(points.Min(v=>v.z)+points.Max(v=>v.z))*.5f);
                    PrefabUtility.SaveAsPrefabAsset(root,path);
                }
                finally{PrefabUtility.UnloadPrefabContents(root);}
            }
            foreach(Transform prop in GameObject.Find("StreetProps").transform)
                if(prop.name=="Bench"&&prop.position.z>0)prop.position=new Vector3(prop.position.x,.08f,prop.position.z);
            foreach(Transform tree in GameObject.Find("Vegetation").transform)
                if(Mathf.Abs(tree.position.x)>114||Mathf.Abs(tree.position.z)>78)tree.position=new Vector3(tree.position.x,0,tree.position.z);
            var court=GameObject.Find("Environment/PedestrianPaths/ParkCourt");
            court.transform.position=new Vector3(0,.1225f,36);court.transform.localScale=new Vector3(12,.245f,12);
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            CityAssetCatalog.Folder("Assets/Scenes/Backups");
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(),"Assets/Scenes/Backups/P04_05_Verified_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity",true);
            Debug.Log("CITY_FINISH: pole colliders aligned to stems; park furniture grounded; court surface separated; checkpoint saved.");
        }
    }
}
