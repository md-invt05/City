using System;
using System.Collections.Generic;
using System.Linq;
using CityLab.Construction;
using UnityEditor;
using UnityEngine;
namespace CityLab.Editor.Construction
{
    public static class WorkingExcavatorBuilder
    {
        const string Path = "Assets/Prefabs/Construction/SiteExcavator.prefab";
        static Transform Node(string name, Transform parent) => ConstructionSiteBuilder.Node(name, parent);
        static BoxCollider Box(Transform parent, string name, Vector3 center, Vector3 size)
            => CityPrefabFactory.Collider(parent, name, center, size);
        static void Beam(Transform group, string name, Vector3 a, Vector3 b, float width)
        {
            var box = Box(group, name, Vector3.zero, new Vector3(width, Vector3.Distance(a,b), width));
            box.transform.position = (a+b)/2; box.transform.rotation = Quaternion.FromToRotation(Vector3.up, b-a);
        }
        [MenuItem("Tools/Construction/08 Build Working Excavator")]
        static void Build()
        {
            ConstructionPreparation.RequireEdit();
            if (AssetDatabase.LoadAssetAtPath<GameObject>(Path)) throw new InvalidOperationException("Excavator already exists.");
            var root = (GameObject)PrefabUtility.InstantiatePrefab(CityAssetCatalog.Required<GameObject>(ExcavatorRigBuilder.Path));
            PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            root.name = "SiteExcavator";
            var chassis = root.AddComponent<Rigidbody>(); chassis.mass = 12000; chassis.centerOfMass = new Vector3(0,.65f,0);
            chassis.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            chassis.interpolation = RigidbodyInterpolation.Interpolate; chassis.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            chassis.linearDamping = .1f; chassis.angularDamping = 1;
            var tracks = Box(root.transform,"TrackCollider",new Vector3(0,.62f,0),new Vector3(3,1.24f,5));
            const string frictionPath = "Assets/Materials/Construction/P12/TrackedChassis.physicMaterial";
            var friction = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(frictionPath);
            if (!friction) { friction = new PhysicsMaterial("TrackedChassis") { staticFriction = .02f, dynamicFriction = .02f, frictionCombine = PhysicsMaterialCombine.Minimum }; AssetDatabase.CreateAsset(friction,frictionPath); }
            tracks.sharedMaterial = friction;
            var controller = root.AddComponent<ExcavatorController>(); controller.displayName = "Экскаватор"; controller.chassis = chassis;
            controller.drive = root.AddComponent<TrackedDrive>(); controller.drive.body = chassis;
            controller.cameraAnchor = Node("CameraAnchor",root.transform); controller.cameraAnchor.localPosition = new Vector3(0,3,0);
            controller.upper = root.transform.Find("Base/UpperBody");
            controller.boom = controller.upper.Find("BoomPivot"); controller.arm = controller.boom.Find("ArmPivot"); controller.bucketTarget = controller.arm.Find("BucketPivot");
            var proxies = Node("WorkingBodies",root.transform);
            var groupList = new List<KinematicWorkGroup>();
            foreach (var target in new[] {controller.upper,controller.boom,controller.arm,controller.bucketTarget})
            {
                var proxy = Node(target.name + "Physics",proxies); proxy.SetPositionAndRotation(target.position,target.rotation);
                target.Find("Visual").SetParent(proxy,true);
                var body = proxy.gameObject.AddComponent<Rigidbody>(); body.isKinematic = true; body.interpolation = RigidbodyInterpolation.Interpolate; body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                var group = proxy.gameObject.AddComponent<KinematicWorkGroup>(); group.body = body; group.target = target; group.machineRoot = root.transform; groupList.Add(group);
            }
            var upperBody = groupList[0].transform;
            var cabin = Box(upperBody,"Cabin",Vector3.zero,new Vector3(2.7f,2.2f,3.7f)); cabin.transform.position = new Vector3(0,2.5f,-.9f);
            Beam(groupList[1].transform,"BoomLower",controller.boom.position,new Vector3(.6496f,4.8001f,.9064f),.65f);
            Beam(groupList[1].transform,"BoomUpper",new Vector3(.6496f,4.8001f,.9064f),controller.arm.position,.65f);
            Beam(groupList[2].transform,"Stick",new Vector3(.6496f,6.65f,3.96f),controller.bucketTarget.position,.42f);
            var bucketBody = groupList[3].transform;
            var floor = Box(bucketBody,"HollowBucketFloor",new Vector3(0,-.6f,-.4f),new Vector3(1.35f,.12f,1.75f)); floor.transform.localRotation = Quaternion.Euler(30,0,0);
            Quaternion floorRotation = Quaternion.Euler(30,0,0);
            foreach (float x in new[]{-.67f,.67f})
            {
                var side = Box(bucketBody,"BucketSide",new Vector3(0,-.6f,-.4f)+floorRotation*new Vector3(x,.33f,0),new Vector3(.1f,.65f,1.75f)); side.transform.localRotation=floorRotation;
            }
            var back = Box(bucketBody,"BucketBack",new Vector3(0,-.6f,-.4f)+floorRotation*new Vector3(0,.33f,.84f),new Vector3(1.35f,.65f,.1f)); back.transform.localRotation=floorRotation;
            var pocket = Node("CaptureInterior",controller.bucketTarget); pocket.localPosition = new Vector3(0,-.297f,-.225f); pocket.localRotation = Quaternion.Euler(30,0,0);
            controller.bucket = root.AddComponent<ExcavatorBucket>(); controller.bucket.pocket = pocket; controller.bucket.pocketSize = new Vector3(1.1f,.55f,1.45f);
            foreach (var group in groupList) group.shapes = group.GetComponentsInChildren<BoxCollider>();
            controller.groups = groupList.ToArray();
            var links = new List<HydraulicLink>();
            var hydraulicVisuals = controller.upper.Find("HydraulicVisuals_ToArticulate/Visual");
            void Hydraulic(string name, Transform firstParent, Vector3 first, Transform secondParent, Vector3 second)
            {
                var start = Node(name+"Start",firstParent); start.position=first;
                var end = Node(name+"End",secondParent); end.position=second;
                var stretch = Node(name+"Link",root.transform); stretch.position=first; stretch.rotation=Quaternion.FromToRotation(Vector3.up,second-first);
                hydraulicVisuals.Find("Excavator_"+name).SetParent(stretch,true);
                var link = stretch.gameObject.AddComponent<HydraulicLink>(); link.start=start; link.end=end; link.restLength=Vector3.Distance(first,second); links.Add(link);
            }
            Hydraulic("Cylinder_01",controller.upper,new Vector3(.65f,2.1743f,-.3243f),controller.boom,new Vector3(.65f,5.0342f,1.9499f));
            Hydraulic("Cylinder_02",controller.boom,new Vector3(.65f,4.8001f,.9064f),controller.arm,new Vector3(.65f,6.7788f,3.9404f));
            Hydraulic("Cylinder_03",controller.arm,new Vector3(.65f,6.77f,4.05f),controller.bucketTarget,new Vector3(.65f,4.8372f,5.5225f));
            controller.hydraulics=links.ToArray();
            var prefab = PrefabUtility.SaveAsPrefabAsset(root,Path); UnityEngine.Object.DestroyImmediate(root);
            var site = GameObject.Find("ConstructionSite").transform;
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab,site); instance.transform.position = new Vector3(172,.04f,27);
            var truck = UnityEngine.Object.FindFirstObjectByType<TruckController>(); truck.transform.position = new Vector3(178.1f,.25f,27); truck.transform.rotation=Quaternion.identity;
            // Real small pile: six pieces per layer, nothing initially placed inside the bucket.
            var soil = site.Find("PhysicalMaterials").GetComponentsInChildren<ConstructionMaterial>().OrderBy(m=>m.name).ToArray();
            for(int i=0;i<soil.Length;i++) soil[i].transform.position = new Vector3(172.65f + (i%3-1)*.34f,.13f+(i/6)*.245f,34.16f+(i%6/3-.5f)*.45f);
            ConstructionSiteBuilder.Save("ExcavatorFirst");
        }
    }
}
