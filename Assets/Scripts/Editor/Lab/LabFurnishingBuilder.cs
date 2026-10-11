using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using CityLab.Lab;
using static CityLab.Editor.PortalLabBuilder;

namespace CityLab.Editor
{
    public static class LabFurnishingBuilder
    {
        const string Source = "Assets/Art/Interior/DIABULUSKIRA/Prefabs/";
        public static readonly Vector3[] TablePositions = {
            new Vector3(-10,0,-2), new Vector3(-6,0,-2),
            new Vector3(-10,0,2), new Vector3(-6,0,2),
            new Vector3(-10,0,6), new Vector3(-6,0,6),
            new Vector3(-2,0,8.2f), new Vector3(4,0,8.2f),
            new Vector3(5,0,-6), new Vector3(9,0,-6)
        };
        static GameObject Instance(GameObject prefab, Transform parent, Vector3 position, string name, float yaw = 0)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = name; go.transform.localPosition = position; go.transform.localRotation = Quaternion.Euler(0,yaw,0); return go;
        }
        static GameObject Imported(string name, string source, float height)
        {
            var root = Node(name); var visual = Node("Visual", root.transform);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(CityAssetCatalog.Required<GameObject>(source), visual.transform);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            foreach (var c in model.GetComponentsInChildren<Collider>()) UnityEngine.Object.DestroyImmediate(c);
            foreach (var b in model.GetComponentsInChildren<Rigidbody>()) UnityEngine.Object.DestroyImmediate(b);
            var bounds = CityAssetCatalog.Bounds(visual.transform); float scale = height / bounds.size.y;
            model.transform.localScale *= scale;
            model.transform.localPosition -= new Vector3(bounds.center.x,bounds.min.y,bounds.center.z)*scale;
            foreach (var t in root.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = false;
            return root;
        }
        static void Collider(Transform root, string name, Vector3 center, Vector3 size)
            => CityPrefabFactory.Collider(root,name,center,size);
        static void Mobile(GameObject root, float mass)
        {
            var body = root.AddComponent<Rigidbody>(); body.mass = mass; body.linearDamping = 2; body.angularDamping = 5;
            body.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            body.interpolation = RigidbodyInterpolation.Interpolate; body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            root.AddComponent<MovableFurniture>();
        }
        static GameObject Table(bool mobile)
        {
            string name = mobile ? "MovableTable" : "WorkTable";
            var root = Imported(name,Source+"Table 001 .prefab",.75f); var b = CityAssetCatalog.Bounds(root.transform);
            var colliders = Node("Colliders",root.transform).transform;
            Collider(colliders,"Top",new Vector3(0,.71f,0),new Vector3(b.size.x,.08f,b.size.z));
            foreach(float x in new[]{-.4f,.4f}) foreach(float z in new[]{-.4f,.4f})
                Collider(colliders,"Leg",new Vector3(b.size.x*x,.34f,b.size.z*z),new Vector3(.09f,.68f,.09f));
            if(mobile)Mobile(root,25);
            Debug.Log($"LAB_DIMENSIONS {name}: {b.size}"); return SavePrefab(root,name);
        }
        static GameObject Chair(bool mobile)
        {
            string name = mobile ? "MovableChair" : "LabChair";
            var root = Imported(name,Source+"Chair 001 .prefab",.9f);var b=CityAssetCatalog.Bounds(root.transform);
            var colliders=Node("Colliders",root.transform).transform;
            Collider(colliders,"Seat",new Vector3(0,.43f,0),new Vector3(b.size.x,.07f,b.size.z*.85f));
            // The imported chair faces +Z, with its back at -Z.
            Collider(colliders,"Back",new Vector3(0,.68f,-b.size.z*.4f),new Vector3(b.size.x,.44f,.07f));
            foreach(float x in new[]{-.35f,.35f})foreach(float z in new[]{-.35f,.35f})
                Collider(colliders,"Leg",new Vector3(b.size.x*x,.2f,b.size.z*z),new Vector3(.055f,.4f,.055f));
            if(mobile)Mobile(root,7);return SavePrefab(root,name);
        }
        static GameObject OpenCabinet()
        {
            var root=Node("OpenCabinet");var visual=Node("Visual",root.transform).transform;
            var wood=Material("CabinetWood",new Color(.36f,.23f,.14f));
            foreach(float x in new[]{-.85f,.85f})Box("Side",visual,new Vector3(x,1.1f,0),new Vector3(.1f,2.2f,.65f),wood);
            Box("Back",visual,new Vector3(0,1.1f,.3f),new Vector3(1.8f,2.2f,.05f),wood);
            foreach(float y in new[]{.1f,.65f,1.2f,1.75f,2.15f})Box("Shelf",visual,new Vector3(0,y,0),new Vector3(1.7f,.07f,.65f),wood);
            return SavePrefab(root,"OpenCabinet");
        }
        static GameObject Wardrobe()
        {
            var root=Imported("ClosedCabinet",Source+"Wardrobe.prefab",2.2f);var b=CityAssetCatalog.Bounds(root.transform);
            Collider(root.transform,"Colliders",b.center,b.size);return SavePrefab(root,"ClosedCabinet");
        }
        static GameObject Shelf()
        {
            var root=Imported("OpenShelf",Source+"Shelf 001.prefab",1.8f);var b=CityAssetCatalog.Bounds(root.transform);
            var physics=Node("Colliders",root.transform).transform;
            // Match the horizontal plank heights from the actual mesh instead of sealing the whole shelf.
            var levels=new System.Collections.Generic.Dictionary<int,Bounds>();
            foreach(var filter in root.GetComponentsInChildren<MeshFilter>())
            {
                var mesh=filter.sharedMesh;var vertices=mesh.vertices;var triangles=mesh.triangles;
                for(int i=0;i<triangles.Length;i+=3)
                {
                    Vector3 a=root.transform.InverseTransformPoint(filter.transform.TransformPoint(vertices[triangles[i]]));
                    Vector3 c=root.transform.InverseTransformPoint(filter.transform.TransformPoint(vertices[triangles[i+1]]));
                    Vector3 d=root.transform.InverseTransformPoint(filter.transform.TransformPoint(vertices[triangles[i+2]]));
                    if(Mathf.Abs(Vector3.Cross(c-a,d-a).normalized.y)<.99f)continue;
                    int key=Mathf.RoundToInt(a.y*100);
                    if(!levels.TryGetValue(key,out var level))level=new Bounds(a,Vector3.zero);
                    level.Encapsulate(a);level.Encapsulate(c);level.Encapsulate(d);levels[key]=level;
                }
            }
            foreach(var level in levels.Values.Where(v=>v.size.x>b.size.x*.6f&&v.size.z>b.size.z*.5f))
                Collider(physics,"Plank",level.center-Vector3.up*.012f,new Vector3(level.size.x,.025f,level.size.z));
            foreach(float x in new[]{b.min.x+.025f,b.max.x-.025f})
                Collider(physics,"Side",new Vector3(x,b.center.y,0),new Vector3(.05f,b.size.y,b.size.z));
            return SavePrefab(root,"OpenShelf");
        }
        public static GameObject PickupBox()
        {
            string path=Prefabs+"/PickupBox.prefab";var existing=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(existing)return existing;
            var root=Imported("PickupBox","Assets/Art/Vehicles/CarKit/Models/box.fbx",.3f);
            var b=CityAssetCatalog.Bounds(root.transform);Collider(root.transform,"Colliders",b.center,b.size);
            var body=root.AddComponent<Rigidbody>();body.mass=.7f;body.linearDamping=.3f;body.angularDamping=.5f;body.interpolation=RigidbodyInterpolation.Interpolate;
            root.AddComponent<PickupObject>().displayName="Учебная коробка";return SavePrefab(root,"PickupBox");
        }
        [MenuItem("Tools/Portal Lab/4 Add Furniture and One Pickup")]
        public static void Furnish()
        {
            var lab=OpenLab();var root=lab.GetRootGameObjects().Single(r=>r.name=="Laboratory").transform;
            if(root.Find("Furniture"))throw new InvalidOperationException("Furniture exists; refusing duplicate generation");
            var furniture=Node("Furniture",root).transform;
            var table=Table(false);var mobileTable=Table(true);var chair=Chair(false);var mobileChair=Chair(true);
            for(int i=0;i<TablePositions.Length;i++)Instance(i<2?mobileTable:table,furniture,TablePositions[i],"Table_"+i.ToString("00"));
            int index=0;
            foreach(int i in new[]{0,1,2,3,4,5,8,9})foreach(float side in new[]{-1f,1f})
                Instance(i<2?mobileChair:chair,furniture,TablePositions[i]+new Vector3(0,0,side*1.15f),"Chair_"+(index++).ToString("00"),side<0?0:180);
            var cabinet=Wardrobe();var open=OpenCabinet();var shelf=Shelf();
            for(int i=0;i<4;i++)Instance(i<2?open:cabinet,furniture,new Vector3(12.8f,0,-8+i*2.5f),"Cabinet_"+i,i<2?90:-90);
            for(int i=0;i<4;i++)Instance(shelf,furniture,new Vector3(12.8f,0,3+i*2),"Shelf_"+i,-90);
            var props=Node("Pickups",root).transform;
            Instance(PickupBox(),props,TablePositions[0]+new Vector3(0,.78f,0),"Pickup_00");
            var city=SceneManager.GetSceneByPath(CityPath);
            if(!city.isLoaded)city=EditorSceneManager.OpenScene(CityPath,OpenSceneMode.Additive);
            foreach(var player in city.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<FirstPersonMotor>()))
                if(!player.GetComponent<PlayerFurniturePush>())player.gameObject.AddComponent<PlayerFurniturePush>();
            string playerPath=Prefabs+"/InteractivePlayer.prefab";var template=PrefabUtility.LoadPrefabContents(playerPath);
            try{if(!template.GetComponent<PlayerFurniturePush>())template.AddComponent<PlayerFurniturePush>();PrefabUtility.SaveAsPrefabAsset(template,playerPath);}
            finally{PrefabUtility.UnloadPrefabContents(template);}
            EditorSceneManager.MarkSceneDirty(city);EditorSceneManager.MarkSceneDirty(lab);SaveStage("Furniture");
            SceneManager.SetActiveScene(lab);root.GetComponent<SceneActivityScope>().ApplyEnvironment();
            Debug.Log("PORTAL_LAB: 10 tables, 16 chairs, 4 cabinets, 4 shelves and ONE test pickup saved");
        }
    }
}
