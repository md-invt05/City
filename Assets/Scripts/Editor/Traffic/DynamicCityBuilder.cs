using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using CityLab.Traffic;
namespace CityLab.Editor
{
    public static class DynamicCityBuilder
    {
        public const string ScenePath="Assets/Scenes/P06_07_DynamicCity.unity";
        public const string Prefabs="Assets/Prefabs/DynamicCity";
        static readonly Vector3[] Directions={Vector3.right,Vector3.forward,Vector3.left,Vector3.back};
        static GameObject Node(string name,Transform parent=null)=>CityPrefabFactory.Node(name,parent);
        public static Material Material(string name,Color color,bool emission=false)
        {
            string dir="Assets/Materials/City/P06";CityAssetCatalog.Folder(dir);string path=dir+"/"+name+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);if(mat)return mat;
            mat=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name,enableInstancing=true};mat.SetColor("_BaseColor",color);
            if(emission){mat.EnableKeyword("_EMISSION");mat.SetColor("_EmissionColor",color*2);}
            AssetDatabase.CreateAsset(mat,path);return mat;
        }
        public static void RequireScene()
        {
            if(EditorApplication.isPlaying||EditorApplication.isCompiling)throw new InvalidOperationException("Edit mode required");
            if(EditorSceneManager.GetActiveScene().path!=ScenePath)throw new InvalidOperationException("Open P06_07_DynamicCity first");
        }
        public static void Save(string stage)
        {
            var scene=EditorSceneManager.GetActiveScene();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            CityAssetCatalog.Folder("Assets/Scenes/Backups");EditorSceneManager.SaveScene(scene,"Assets/Scenes/Backups/P06_07_"+stage+"_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity",true);
        }
        [MenuItem("Tools/Dynamic City/1 Create Single Car Scene")]
        public static void Create()
        {
            if(EditorApplication.isPlaying||EditorSceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Save current scene and exit Play Mode first");
            if(File.Exists(ScenePath))throw new InvalidOperationException("Target scene exists; refusing overwrite");
            if(!AssetDatabase.CopyAsset(CityAssetCatalog.ScenePath,ScenePath))throw new InvalidOperationException("Scene copy failed");
            EditorSceneManager.OpenScene(ScenePath);
            var root=Node("TrafficSystem");BuildGraph(root.transform);var cars=Node("Vehicles",root.transform);
            var prefab=BuildCar("sedan");var car=((GameObject)PrefabUtility.InstantiatePrefab(prefab,cars.transform)).GetComponent<CarAI>();
            var route=UnityEngine.Object.FindObjectsByType<TrafficRoute>(FindObjectsSortMode.None).First(r=>r.name=="Street_0_1_0");
            car.initialRoute=route;car.initialDistance=8;car.seed=67;var p=route.Position(8,out var f);car.transform.SetPositionAndRotation(p,Quaternion.LookRotation(f));
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)}.Concat(EditorBuildSettings.scenes.Where(s=>s.path!=ScenePath)).ToArray();
            Save("SingleCar");Debug.Log("DYNAMIC_CITY: single-car scene created");
        }
        public static GameObject BuildCar(string model)
        {
            CityAssetCatalog.Folder(Prefabs+"/Vehicles");string path=Prefabs+"/Vehicles/Car_"+model+".prefab";
            var existing=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(existing)return existing;
            var root=Node("Car_"+model);var visual=Node("Visual",root.transform);
            var asset=CityAssetCatalog.Required<GameObject>("Assets/Art/Vehicles/CarKit/Models/"+model+".fbx");
            var mesh=(GameObject)PrefabUtility.InstantiatePrefab(asset,visual.transform);var bounds=CityAssetCatalog.Bounds(visual.transform);float scale=1.8f/bounds.size.x;
            mesh.transform.localScale*=scale;mesh.transform.localPosition-=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z)*scale;bounds=CityAssetCatalog.Bounds(root.transform);
            var collider=Node("Colliders",root.transform).AddComponent<BoxCollider>();collider.center=new Vector3(0,bounds.size.y*.5f,0);collider.size=new Vector3(1.76f,bounds.size.y*.9f,bounds.size.z*.96f);
            var body=root.AddComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;body.interpolation=RigidbodyInterpolation.Interpolate;body.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
            var car=root.AddComponent<CarAI>();car.Length=bounds.size.z;
            var wheels=root.AddComponent<VehicleWheels>();wheels.wheels=mesh.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("wheel",StringComparison.OrdinalIgnoreCase)&&t.GetComponent<MeshFilter>()).ToArray();
            wheels.front=wheels.wheels.Select(t=>t.name.Contains("front")).ToArray();
            if(wheels.wheels.Length>0){var filter=wheels.wheels[0].GetComponent<MeshFilter>();wheels.radius=filter.sharedMesh.bounds.extents.y*scale;}
            foreach(var t in root.GetComponentsInChildren<Transform>())GameObjectUtility.SetStaticEditorFlags(t.gameObject,0);
            var result=PrefabUtility.SaveAsPrefabAsset(root,path);UnityEngine.Object.DestroyImmediate(root);return result;
        }
        [MenuItem("Tools/Dynamic City/3 Configure Three Cars")]
        public static void ThreeCars()=>ConfigureCars(3,true);
        [MenuItem("Tools/Dynamic City/4 Configure Five Car Queue")]
        public static void FiveCars()=>ConfigureCars(5,true);
        [MenuItem("Tools/Dynamic City/5 Configure Full Traffic")]
        public static void FullTraffic()=>ConfigureCars(12,false);
        static void ConfigureCars(int count,bool queue)
        {
            RequireScene();var parent=GameObject.Find("TrafficSystem/Vehicles").transform;
            var old=parent.GetComponentsInChildren<CarAI>(true);foreach(var c in old)UnityEngine.Object.DestroyImmediate(c.gameObject);
            var models=new[]{"sedan","hatchback-sports","suv","taxi"};
            var routes=UnityEngine.Object.FindObjectsByType<TrafficRoute>(FindObjectsSortMode.None).Where(r=>r.name.StartsWith("Street_")).OrderBy(r=>r.name).ToArray();
            var cars=new List<CarAI>();
            for(int i=0;i<count;i++)
            {
                var car=((GameObject)PrefabUtility.InstantiatePrefab(BuildCar(models[i%4]),parent)).GetComponent<CarAI>();car.name="Car_"+(i+1).ToString("00")+"_"+models[i%4];
                car.initialRoute=queue?routes.First(r=>r.name=="Street_0_1_0"):routes[(i*3)%routes.Length];car.initialDistance=queue?40-i*7:8+(i%3)*8;car.seed=670+i;
                if(queue)car.forcedNext=car.initialRoute.end.outgoing.First(r=>r.name.EndsWith("_2_0"));
                var p=car.initialRoute.Position(car.initialDistance,out var f);car.transform.SetPositionAndRotation(p,Quaternion.LookRotation(f));cars.Add(car);
            }
            var spawner=parent.GetComponent<TrafficSpawner>()??parent.gameObject.AddComponent<TrafficSpawner>();spawner.pool=cars.ToArray();spawner.activeLimit=count;
            foreach(var light in UnityEngine.Object.FindObjectsByType<TrafficLightController>(FindObjectsSortMode.None))light.initialApproach=light.name.Contains("1_1")?1:3;
            Save(queue?"Queue"+count:"Traffic12");Debug.Log("DYNAMIC_CITY: configured "+count+" cars");
        }
        static void BuildGraph(Transform root)
        {
            var graph=Node("RoadGraph",root);var ins=new Dictionary<string,Waypoint>();var outs=new Dictionary<string,Waypoint>();var junctions=new Dictionary<string,TrafficIntersection>();
            float[] xs=CityAssetCatalog.StreetsX,zs=CityAssetCatalog.StreetsZ;
            for(int x=0;x<4;x++)for(int z=0;z<3;z++)
            {
                string key=x+"_"+z;var node=Node("Junction_"+key,graph.transform);node.transform.position=new Vector3(xs[x],.12f,zs[z]);
                var j=node.AddComponent<TrafficIntersection>();junctions[key]=j;
                bool corner=(x==0||x==3)&&(z==0||z==2);j.mandatoryStop=!corner;
                if((x==1||x==2)&&z==1){j.lights=node.AddComponent<TrafficLightController>();j.lights.junction=j;j.lights.initialApproach=x==1?1:3;j.mandatoryStop=false;}
                for(int d=0;d<4;d++)
                {
                    int nx=x+(d==0?1:d==2?-1:0),nz=z+(d==1?1:d==3?-1:0);if(nx<0||nx>3||nz<0||nz>2)continue;
                    var anchors=GameObject.Find("TrafficInfrastructure/LaneAnchors/Junction_"+key);
                    foreach(bool inbound in new[]{true,false})
                    {
                        var source=anchors.transform.Find(d+"_"+(inbound?"In_StopLine":"Out"));var wp=Node(d+(inbound?"_In":"_Out"),node.transform).AddComponent<Waypoint>();
                        wp.transform.SetPositionAndRotation(source.position+Vector3.down*.02f,source.rotation);(inbound?ins:outs)[key+"_"+d]=wp;
                        if(inbound&&!corner)
                        {
                            var stripe=CityPrefabFactory.Box("StopLine_"+d,node.transform,Vector3.zero,new Vector3(3.3f,.015f,.16f),Material("RoadWhite",Color.white),false);
                            stripe.transform.SetPositionAndRotation(wp.transform.position+Vector3.up*.025f,wp.transform.rotation);
                        }
                    }
                }
            }
            foreach(var pair in ins)
            {
                string[] parts=pair.Key.Split('_');int x=int.Parse(parts[0]),z=int.Parse(parts[1]),d=int.Parse(parts[2]);string key=x+"_"+z;
                var j=junctions[key];var choices=new List<TrafficRoute>();
                for(int exit=0;exit<4;exit++)if(exit!=d&&outs.TryGetValue(key+"_"+exit,out var target))
                {
                    var route=Node("Turn_"+key+"_"+d+"_"+exit,j.transform).AddComponent<TrafficRoute>();route.start=pair.Value;route.end=target;route.approach=d;
                    // Corners have no conflicting movements and need no reservation.
                    route.intersection=((x==0||x==3)&&(z==0||z==2))?null:j;
                    bool straight=(d+2)%4==exit;route.speedLimit=straight?6:3;route.selectionWeight=straight?2:1;
                    var a=pair.Value.transform.position;var b=target.transform.position;float handle=straight?4:Vector3.Distance(a,b)*.55f;
                    route.Bake(a,a+pair.Value.transform.forward*handle,b-target.transform.forward*handle,b);choices.Add(route);
                }
                pair.Value.outgoing=choices.ToArray();
            }
            foreach(var pair in outs)
            {
                var p=pair.Key.Split('_');int x=int.Parse(p[0]),z=int.Parse(p[1]),d=int.Parse(p[2]);int nx=x+(d==0?1:d==2?-1:0),nz=z+(d==1?1:d==3?-1:0);
                var end=ins[nx+"_"+nz+"_"+((d+2)%4)];var route=Node("Street_"+pair.Key,graph.transform).AddComponent<TrafficRoute>();route.start=pair.Value;route.end=end;
                Vector3 a=pair.Value.transform.position,b=end.transform.position;route.Bake(a,Vector3.Lerp(a,b,1f/3),Vector3.Lerp(a,b,2f/3),b);pair.Value.outgoing=new[]{route};
            }
            foreach(var j in junctions.Values)if(j.lights)BuildSignals(j);
        }
        static void BuildSignals(TrafficIntersection junction)
        {
            // Retain original decorative poles in P04, replace only their scene instances in P06.
            var existing=GameObject.Find("TrafficInfrastructure/Signals");if(existing)existing.SetActive(false);
            var lamps=new List<SignalLamp>();
            for(int d=0;d<4;d++)
            {
                var node=Node("Signal_"+d,junction.transform);var travel=-Directions[d];var right=Vector3.Cross(Vector3.up,travel);
                node.transform.position=junction.transform.position+Directions[d]*6.7f+right*5.2f;node.transform.rotation=Quaternion.LookRotation(-travel);
                var dark=Material("SignalHousing",new Color(.035f,.04f,.05f));
                CityPrefabFactory.Box("Pole",node.transform,new Vector3(0,1.5f,0),new Vector3(.12f,3,.12f),dark);
                CityPrefabFactory.Box("Housing",node.transform,new Vector3(0,3.05f,0),new Vector3(.48f,1.25f,.25f),dark);
                var lamp=node.AddComponent<SignalLamp>();lamp.approach=d;lamp.offMaterial=Material("SignalOff",new Color(.09f,.1f,.1f));lamp.redMaterial=Material("SignalRed",Color.red,true);lamp.yellowMaterial=Material("SignalYellow",Color.yellow,true);lamp.greenMaterial=Material("SignalGreen",Color.green,true);
                Renderer Lens(string name,float y){var lens=GameObject.CreatePrimitive(PrimitiveType.Sphere);lens.name=name;lens.transform.SetParent(node.transform,false);lens.transform.localPosition=new Vector3(0,y,.15f);lens.transform.localScale=new Vector3(.3f,.3f,.08f);UnityEngine.Object.DestroyImmediate(lens.GetComponent<Collider>());return lens.GetComponent<Renderer>();}
                lamp.red=Lens("Red",3.45f);lamp.yellow=Lens("Yellow",3.05f);lamp.green=Lens("Green",2.65f);lamp.Show(SignalState.Red);lamps.Add(lamp);
            }
            junction.lights.lamps=lamps.ToArray();
        }
    }
}
