using System;
using System.Linq;
using CityLab.Construction;
using UnityEditor;
using UnityEngine;

namespace CityLab.Editor.Construction
{
    public static class ConstructionTruckBuilder
    {
        const string TruckPath = ConstructionSiteBuilder.Prefabs + "/SiteDumpTruck.prefab";
        static Transform Node(string name, Transform parent = null) => ConstructionSiteBuilder.Node(name, parent);
        static GameObject Box(string name, Transform parent, Vector3 position, Vector3 size, Material material) => ConstructionSiteBuilder.Box(name, parent, position, size, material);
        static Rigidbody Kinematic(Transform node)
        {
            var body = node.gameObject.AddComponent<Rigidbody>(); body.isKinematic = true; body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative; return body;
        }
        [MenuItem("Tools/Construction/05b Calibrate Bed Friction")]
        static void CalibrateBedFriction()
        {
            ConstructionPreparation.RequireEdit();
            const string path = "Assets/Materials/Construction/P12/SteelBed.physicMaterial";
            var material = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
            if (!material)
            {
                material = new PhysicsMaterial("SteelBed") { staticFriction = .3f, dynamicFriction = .25f, bounciness = 0, frictionCombine = PhysicsMaterialCombine.Minimum };
                AssetDatabase.CreateAsset(material, path);
            }
            var prefab = PrefabUtility.LoadPrefabContents(TruckPath);
            try
            {
                foreach (var collider in prefab.transform.Find("DumpBed").GetComponentsInChildren<Collider>()) collider.sharedMaterial = material;
                foreach (var collider in prefab.transform.Find("Tailgate").GetComponentsInChildren<Collider>()) collider.sharedMaterial = material;
                PrefabUtility.SaveAsPrefabAsset(prefab, TruckPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
            ConstructionSiteBuilder.Save("TruckBedFriction");
        }
        [MenuItem("Tools/Construction/05 Build Test Truck")]
        static void Build()
        {
            ConstructionPreparation.RequireEdit();
            var site = GameObject.Find("ConstructionSite");
            if (!site) throw new InvalidOperationException("Build shell first.");
            if (site.GetComponentInChildren<TruckController>() || AssetDatabase.LoadAssetAtPath<GameObject>(TruckPath))
                throw new InvalidOperationException("Truck already exists; refusing to overwrite.");
            CityAssetCatalog.Folder(ConstructionSiteBuilder.Prefabs);
            var root = Node("SiteDumpTruck");
            var visual = Node("Visual", root);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(CityAssetCatalog.Required<GameObject>(ConstructionPreparation.Truck), visual);
            var sourceBounds = CityAssetCatalog.Bounds(visual);
            model.transform.localScale *= 2.5f / sourceBounds.size.x;
            var body = root.gameObject.AddComponent<Rigidbody>(); body.mass = 6000; body.centerOfMass = new Vector3(0, .65f, 0);
            body.interpolation = RigidbodyInterpolation.Interpolate; body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.linearDamping = .1f; body.angularDamping = 1; body.maxAngularVelocity = 2;
            var controller = root.gameObject.AddComponent<TruckController>(); controller.displayName = "Самосвал"; controller.chassis = body;
            controller.cameraAnchor = Node("CameraAnchor", root); controller.cameraAnchor.localPosition = new Vector3(0, 2, 0);
            var colliders = Node("Colliders", root);
            CityPrefabFactory.Collider(colliders, "Chassis", new Vector3(0, .8f, -.1f), new Vector3(2, .35f, 3.7f));
            CityPrefabFactory.Collider(colliders, "Cabin", new Vector3(0, 1.55f, 1.15f), new Vector3(2.1f, 1.2f, 1.4f));
            string[] names = { "wheel-back-left", "wheel-back-right", "wheel-front-left", "wheel-front-right" };
            controller.wheels = new WheelCollider[4]; controller.wheelVisuals = new Transform[4];
            var wheelRoot = Node("WheelVisuals", root);
            // Unpack only the new derived visual; source FBX and import settings remain untouched.
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            for (int i = 0; i < names.Length; i++)
            {
                var wheel = model.GetComponentsInChildren<Transform>().Single(t => t.name == names[i]);
                var bounds = wheel.GetComponent<Renderer>().bounds;
                var pivot = Node(names[i] + "_Pivot", wheelRoot); pivot.position = bounds.center;
                wheel.SetParent(pivot, true);
                controller.wheelVisuals[i] = pivot;
                var colliderNode = Node(names[i] + "_Suspension", root); colliderNode.position = bounds.center;
                var wc = colliderNode.gameObject.AddComponent<WheelCollider>(); wc.radius = bounds.extents.y;
                wc.mass = 40; wc.suspensionDistance = .25f; wc.wheelDampingRate = 1; wc.forceAppPointDistance = .2f;
                wc.suspensionSpring = new JointSpring { spring = 90000, damper = 12000, targetPosition = .5f };
                var forward = wc.forwardFriction; forward.stiffness = 1.4f; wc.forwardFriction = forward;
                var sideways = wc.sidewaysFriction; sideways.stiffness = 1.7f; wc.sidewaysFriction = sideways;
                wc.ConfigureVehicleSubsteps(5, 8, 12);
                controller.wheels[i] = wc; controller.wheelRadius = wc.radius;
            }
            var yellow = ConstructionSiteBuilder.Material("MachineYellow", new Color(.95f, .61f, .06f));
            var bedAnchor = Node("BedAnchor", root); bedAnchor.localPosition = new Vector3(0, 1.2f, -2.05f);
            var bed = Node("DumpBed", root); bed.localPosition = bedAnchor.localPosition;
            var dump = root.gameObject.AddComponent<DumpBedController>(); controller.dumpBed = dump;
            dump.bed = Kinematic(bed); dump.bedAnchor = bedAnchor;
            Box("BedFloor", bed, new Vector3(0, 0, 1.15f), new Vector3(2.15f, .12f, 2.3f), yellow);
            Box("LeftSide", bed, new Vector3(-1.04f, .39f, 1.15f), new Vector3(.12f, .7f, 2.3f), yellow);
            Box("RightSide", bed, new Vector3(1.04f, .39f, 1.15f), new Vector3(.12f, .7f, 2.3f), yellow);
            Box("FrontSide", bed, new Vector3(0, .39f, 2.25f), new Vector3(2.15f, .7f, .12f), yellow);
            dump.gateAnchor = Node("GateAnchor", bed);
            var gate = Node("Tailgate", root); gate.position = dump.gateAnchor.position;
            dump.tailgate = Kinematic(gate);
            Box("GatePanel", gate, new Vector3(0, .39f, -.05f), new Vector3(2.15f, .7f, .12f), yellow);
            var cargo = Node("CargoZone", bed); cargo.localPosition = new Vector3(0, .55f, 1.13f);
            dump.cargo = cargo.gameObject.AddComponent<CargoZone>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(root.gameObject, TruckPath);
            UnityEngine.Object.DestroyImmediate(root.gameObject);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, site.transform);
            instance.transform.position = new Vector3(184, .25f, 20);
            instance.GetComponent<ConstructionMachine>().scope = UnityEngine.Object.FindObjectsByType<CityLab.Lab.SceneActivityScope>(FindObjectsSortMode.None).Single(s => !s.isLaboratory);
            BuildTestMaterials(site.transform);
            // Connect both paved access gaps discovered in the shell overview.
            var road = site.transform.Find("GroundAndAccess/GateToMainDrive");
            road.position = new Vector3(176, .025f, -36); road.localScale = new Vector3(36, .05f, 8);
            var connector = Box("TurningAreaConnection", site.transform.Find("GroundAndAccess"), new Vector3(235, .025f, -12), new Vector3(8, .05f, 16), road.GetComponent<Renderer>().sharedMaterial);
            CityAssetCatalog.Static(connector);
            ConstructionSiteBuilder.Save("TestTruck");
        }
        static void BuildTestMaterials(Transform site)
        {
            var parent = Node("PhysicalMaterials", site);
            var material = ConstructionSiteBuilder.Material("SoilChunks", new Color(.32f, .23f, .13f));
            var root = Node("SoilChunk");
            Box("VisualAndCollider", root, Vector3.zero, new Vector3(.27f, .24f, .29f), material);
            var body = root.gameObject.AddComponent<Rigidbody>(); body.mass = 8; body.linearDamping = .05f; body.angularDamping = .8f;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; body.interpolation = RigidbodyInterpolation.Interpolate;
            root.gameObject.AddComponent<ConstructionMaterial>().kind = ConstructionMaterial.Kind.Soil;
            var physicsPath = "Assets/Materials/Construction/P12/SoilFriction.physicMaterial";
            var friction = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(physicsPath);
            if (!friction) { friction = new PhysicsMaterial("SoilFriction") { dynamicFriction = .65f, staticFriction = .8f, bounciness = 0 }; AssetDatabase.CreateAsset(friction, physicsPath); }
            root.GetComponentInChildren<Collider>().sharedMaterial = friction;
            var prefab = PrefabUtility.SaveAsPrefabAsset(root.gameObject, ConstructionSiteBuilder.Prefabs + "/SoilChunk.prefab");
            UnityEngine.Object.DestroyImmediate(root.gameObject);
            for (int i = 0; i < 12; i++)
            {
                var chunk = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                chunk.name = "TestSoil_" + i.ToString("00");
                chunk.transform.position = new Vector3(177 + i % 4 * .4f, .35f, 30 + i / 4 * .4f);
            }
        }
    }
}
