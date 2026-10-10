using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace CityLab.Editor
{
    public static class CityPrefabFactory
    {
        public static GameObject Node(string name, Transform parent = null)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); return go;
        }
        public static GameObject Box(string name, Transform parent, Vector3 center, Vector3 size, Material material, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name; go.transform.SetParent(parent, false);
            go.transform.localPosition = center; go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = material;
            if (!collider) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }
        public static BoxCollider Collider(Transform parent, string name, Vector3 center, Vector3 size)
        {
            var go = Node(name, parent); go.transform.localPosition = center;
            var c = go.AddComponent<BoxCollider>(); c.size = size; return c;
        }
        static GameObject Save(GameObject root, string category)
        {
            string dir = CityAssetCatalog.Prefabs + "/" + category;
            CityAssetCatalog.Folder(dir);
            string path = dir + "/" + root.name + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path)) throw new InvalidOperationException("Refusing to overwrite prefab: " + path);
            if (category != "Player") CityAssetCatalog.Static(root);
            var saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return saved;
        }
        public static GameObject Instance(string category, string name, Transform parent, Vector3 position, float yaw = 0)
        {
            var prefab = CityAssetCatalog.Required<GameObject>(CityAssetCatalog.Prefabs + "/" + category + "/" + name + ".prefab");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.localPosition = position; go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            return go;
        }

        public static GameObject Model(string name, string source, string category, float height, float maxFootprint, string colliderKind)
        {
            var root = Node(name);
            var visual = Node("Visual", root.transform);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(CityAssetCatalog.Required<GameObject>(source), visual.transform);
            var bounds = CityAssetCatalog.Bounds(visual.transform);
            float scale = height / bounds.size.y;
            if (maxFootprint > 0) scale = Mathf.Min(scale, maxFootprint / Mathf.Max(bounds.size.x, bounds.size.z));
            model.transform.localScale *= scale;
            model.transform.localPosition -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z) * scale;
            bounds = CityAssetCatalog.Bounds(root.transform);
            var physics = Node("Colliders", root.transform).transform;
            if (colliderKind == "building")
                Collider(physics, "MainVolume", new Vector3(0, bounds.size.y * 0.42f, 0), new Vector3(bounds.size.x * 0.90f, bounds.size.y * 0.84f, bounds.size.z * 0.90f));
            else if (colliderKind == "post" || colliderKind == "tree")
            {
                var capsule = Node(colliderKind == "tree" ? "Trunk" : "Pole", physics).AddComponent<CapsuleCollider>();
                capsule.radius = colliderKind == "tree" ? 0.24f : 0.12f;
                capsule.height = colliderKind == "tree" ? 2.5f : Mathf.Min(height, 3.2f);
                capsule.center = Vector3.up * capsule.height / 2;
            }
            else if (colliderKind == "box") Collider(physics, "Obstacle", bounds.center, bounds.size);
            return Save(root, category);
        }

        public static void CreateAll()
        {
            for (int i = 0; i < 16; i++)
                Model("House_" + (char)('A' + i), CityAssetCatalog.Suburban + "building-type-" + (char)('a' + i) + ".fbx", "Buildings", 6.4f + (i % 3) * 0.4f, 10.8f, "building");
            for (int i = 0; i < 4; i++)
                Model("Civic_" + (char)('A' + i), CityAssetCatalog.Modular + "building-sample-tower-" + (char)('a' + i) + ".fbx", "Buildings", 12 + i * 1.8f, 11.5f, "building");
            Model("Pavilion", CityAssetCatalog.Modular + "building-sample-house-a.fbx", "Buildings", 6, 9, "building");
            string[] factoryModels = { "building-a", "building-d", "building-l", "building-q" };
            for (int i = 0; i < 4; i++) Model("Industrial_" + i, CityAssetCatalog.Industrial + factoryModels[i] + ".fbx", "Buildings", 9 + i, 10, "building");
            Model("TreeSmall", CityAssetCatalog.Suburban + "tree-small.fbx", "Vegetation", 4.5f, 4, "tree");
            Model("TreeLarge", CityAssetCatalog.Suburban + "tree-large.fbx", "Vegetation", 6, 5.5f, "tree");
            Model("StreetLight", CityAssetCatalog.Roads + "light-curved.fbx", "Props", 6.5f, 0, "post");
            Model("StopSign", CityAssetCatalog.Roads + "road-sign-stop.fbx", "Props", 2.5f, 0, "post");
            Model("StreetSign", CityAssetCatalog.Roads + "road-sign-street.fbx", "Props", 2.8f, 0, "post");
            Model("TrafficSignal", CityAssetCatalog.Roads + "traffic-light.fbx", "Props", 3.4f, 0, "post");
            Model("Container", CityAssetCatalog.Industrial + "shipping-container-a.fbx", "Props", 2.5f, 6, "box");
            Model("Dumpster", CityAssetCatalog.Roads + "dumpster.fbx", "Props", 1.25f, 2, "box");
            CreateRoad("RoadStraight", "road-straight", new[] { true, false, true, false });
            CreateRoad("RoadCross", "road-crossroad-path", new[] { true, true, true, true });
            CreateRoad("RoadT", "road-intersection-path", new[] { true, true, true, false });
            CreateRoad("RoadBend", "road-bend", new[] { false, true, true, false });
            CreateSimplePrefabs(); CreatePlayer();
            AssetDatabase.SaveAssets();
        }

        // Directions in model space: east, north, west, south. road-bend connects west+north.
        static void CreateRoad(string name, string modelName, bool[] open)
        {
            var root = Node(name);
            var visual = Node("Visual", root.transform);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(CityAssetCatalog.Required<GameObject>(CityAssetCatalog.Roads + modelName + ".fbx"), visual.transform);
            model.transform.localScale = Vector3.one * 12;
            var physics = Node("Colliders", root.transform).transform;
            Collider(physics, "RoadSurface", new Vector3(0, .06f, 0), new Vector3(12, .12f, 12));
            // Flat sidewalks: corners and closed sides, matching straight/T/cross models.
            if (name != "RoadBend")
            {
                for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                    Collider(physics, "SidewalkCorner", new Vector3(x * 5.4f, .18f, z * 5.4f), new Vector3(1.2f, .12f, 1.2f));
                for (int i = 0; i < 4; i++)
                    if (!open[i]) Collider(physics, "SidewalkEdge", i % 2 == 0 ? new Vector3(i == 0 ? 5.4f : -5.4f, .18f, 0) : new Vector3(0, .18f, i == 1 ? 5.4f : -5.4f), i % 2 == 0 ? new Vector3(1.2f, .12f, 9.6f) : new Vector3(9.6f, .12f, 1.2f));
            }
            else
            {
                // Rounded curb collision is approximated by short tangential boxes (no MeshCollider).
                for (int segment = 0; segment < 12; segment++)
                {
                    float angle = (segment + .5f) * Mathf.PI / 24;
                    float radius = 11.4f;
                    var curb = Collider(physics, "OuterCurb", new Vector3(-6 + Mathf.Cos(angle) * radius, .18f, 6 - Mathf.Sin(angle) * radius), new Vector3(1.2f, .12f, 1.51f));
                    curb.transform.localRotation = Quaternion.Euler(0, angle * Mathf.Rad2Deg, 0);
                }
            }
            Save(root, "Roads");
        }

        static void CreateSimplePrefabs()
        {
            var pavement = CityAssetCatalog.Material("Pavement", new Color(.64f, .67f, .66f));
            var timber = CityAssetCatalog.Material("Timber", new Color(.49f, .28f, .12f));
            var metal = CityAssetCatalog.Material("StreetMetal", new Color(.12f, .20f, .22f));
            var stripe = CityAssetCatalog.Material("Markings", new Color(.92f, .91f, .80f));
            var root = Node("Sidewalk");
            Box("Visual", root.transform, new Vector3(0,.12f,0), new Vector3(12,.24f,1.8f), pavement, false);
            Collider(Node("Colliders",root.transform).transform,"WalkSurface",new Vector3(0,.12f,0),new Vector3(12,.24f,1.8f));
            Save(root,"Roads");
            root = Node("Bench"); var visual = Node("Visual",root.transform).transform;
            for(int i=0;i<3;i++) Box("SeatSlat",visual,new Vector3(0,.48f,-.22f+i*.22f),new Vector3(1.9f,.09f,.17f),timber,false);
            for(int i=0;i<2;i++) Box("BackSlat",visual,new Vector3(0,.79f+i*.19f,.32f),new Vector3(1.9f,.14f,.07f),timber,false);
            foreach(float x in new[]{-.7f,.7f}) Box("Leg",visual,new Vector3(x,.23f,0),new Vector3(.10f,.46f,.52f),metal,false);
            Collider(Node("Colliders",root.transform).transform,"BenchBody",new Vector3(0,.5f,.02f),new Vector3(1.95f,1,.72f)); Save(root,"Props");
            root=Node("Fence"); visual=Node("Visual",root.transform).transform;
            foreach(float x in new[]{-1.5f,1.5f}) Box("Post",visual,new Vector3(x,.65f,0),new Vector3(.12f,1.3f,.12f),metal,false);
            for(int i=0;i<2;i++) Box("Rail",visual,new Vector3(0,.4f+i*.55f,0),new Vector3(3,.09f,.08f),metal,false);
            Collider(Node("Colliders",root.transform).transform,"FenceBody",new Vector3(0,.65f,0),new Vector3(3,1.3f,.15f)); Save(root,"Props");
            root=Node("ParkingBay"); visual=Node("Visual",root.transform).transform;
            foreach(float x in new[]{-1.35f,1.35f}) Box("Line",visual,new Vector3(x,.005f,0),new Vector3(.07f,.01f,5.2f),stripe,false);
            Box("EndLine",visual,new Vector3(0,.005f,2.6f),new Vector3(2.7f,.01f,.07f),stripe,false); Save(root,"Roads");
        }

        static void CreatePlayer()
        {
            var root=Node("Player"); root.tag="Player";
            var controller=root.AddComponent<CharacterController>();
            controller.height=1.8f; controller.radius=.3f; controller.center=new Vector3(0,.9f,0);
            controller.stepOffset=.3f; controller.skinWidth=.035f; controller.slopeLimit=45; controller.minMoveDistance=0;
            var input=root.AddComponent<CityInputReader>(); input.Configure(CityAssetCatalog.Required<InputActionAsset>("Assets/InputSystem_Actions.inputactions"));
            root.AddComponent<FirstPersonMotor>(); var look=root.AddComponent<FirstPersonLook>();
            var camera=Node("Main Camera",root.transform); camera.tag="MainCamera"; camera.transform.localPosition=Vector3.up*1.65f;
            var c=camera.AddComponent<Camera>(); c.fieldOfView=70; c.nearClipPlane=.05f; c.farClipPlane=450;
            c.backgroundColor=new Color(.62f,.77f,.87f); c.clearFlags=CameraClearFlags.Skybox;
            c.allowHDR=true; c.allowMSAA=true;
            var data=camera.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing=true; data.antialiasing=AntialiasingMode.FastApproximateAntialiasing;
            camera.AddComponent<AudioListener>(); look.Configure(camera.transform);
            Save(root,"Player");
        }
    }
}
