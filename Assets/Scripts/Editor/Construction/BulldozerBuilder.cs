using System;
using System.IO;
using System.Linq;
using CityLab.Construction;
using UnityEditor;
using UnityEngine;
namespace CityLab.Editor.Construction
{
    public static class BulldozerBuilder
    {
        [MenuItem("Tools/Construction/10 Build Bulldozer")]
        static void Build()
        {
            ConstructionPreparation.RequireEdit();
            if(!File.ReadAllText(ConstructionPreparation.Reports+"/ExcavatorChecks.md").TrimEnd().EndsWith("Failures: 0"))throw new InvalidOperationException("Excavator loading must pass first.");
            const string path="Assets/Prefabs/Construction/SiteBulldozer.prefab";
            if(AssetDatabase.LoadAssetAtPath<GameObject>(path))throw new InvalidOperationException("Bulldozer already exists.");
            ConstructionSiteBuilder.Save("ExcavatorVerified");
            var root=new GameObject("SiteBulldozer");var visual=ConstructionSiteBuilder.Node("Visual",root.transform);
            var model=(GameObject)PrefabUtility.InstantiatePrefab(CityAssetCatalog.Required<GameObject>(ConstructionPreparation.Dozer),visual);
            PrefabUtility.UnpackPrefabInstance(model,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
            var body=root.AddComponent<Rigidbody>();body.mass=10000;body.centerOfMass=new Vector3(0,.65f,0);body.constraints=RigidbodyConstraints.FreezeRotationX|RigidbodyConstraints.FreezeRotationZ;body.interpolation=RigidbodyInterpolation.Interpolate;body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;body.angularDamping=1;
            var shape=CityPrefabFactory.Collider(root.transform,"TracksCollider",new Vector3(0,.55f,-.2f),new Vector3(2.7f,1.1f,4.15f));shape.sharedMaterial=AssetDatabase.LoadAssetAtPath<PhysicsMaterial>("Assets/Materials/Construction/P12/TrackedChassis.physicMaterial");
            CityPrefabFactory.Collider(root.transform,"CabinCollider",new Vector3(0,1.95f,-.65f),new Vector3(1.65f,2.2f,2));
            var controller=root.AddComponent<BulldozerController>();controller.displayName="Бульдозер";controller.chassis=body;controller.drive=root.AddComponent<TrackedDrive>();controller.drive.body=body;controller.drive.maxSpeed=2;
            controller.cameraAnchor=ConstructionSiteBuilder.Node("CameraAnchor",root.transform);controller.cameraAnchor.localPosition=new Vector3(0,2.7f,0);
            controller.bladeTarget=ConstructionSiteBuilder.Node("BladePivot",root.transform);controller.bladeTarget.localPosition=new Vector3(0,.52f,.2f);
            var proxy=ConstructionSiteBuilder.Node("BladePhysics",root.transform);proxy.position=controller.bladeTarget.position;
            var bladeRenderers=model.GetComponentsInChildren<MeshRenderer>().Where(r=>r.name=="blade"||r.name=="blade-angle").ToArray();
            if(bladeRenderers.Length!=2)throw new InvalidOperationException("Expected separate blade and linkage meshes.");
            foreach(var renderer in bladeRenderers)renderer.transform.SetParent(proxy,true);
            var bladeBody=proxy.gameObject.AddComponent<Rigidbody>();bladeBody.isKinematic=true;bladeBody.interpolation=RigidbodyInterpolation.Interpolate;bladeBody.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
            var plate=CityPrefabFactory.Collider(proxy,"BladeFace",new Vector3(0,.21f,2.45f),new Vector3(3.75f,1.35f,.24f));
            var arms=CityPrefabFactory.Collider(proxy,"PushArms",new Vector3(0,.18f,1),new Vector3(1.7f,.25f,1.9f));
            controller.blade=proxy.gameObject.AddComponent<KinematicWorkGroup>();controller.blade.body=bladeBody;controller.blade.target=controller.bladeTarget;controller.blade.machineRoot=root.transform;controller.blade.shapes=new[]{plate,arms};
            var prefab=PrefabUtility.SaveAsPrefabAsset(root,path);UnityEngine.Object.DestroyImmediate(root);
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,GameObject.Find("ConstructionSite").transform);instance.transform.position=new Vector3(175,.06f,-22);
            ConstructionSiteBuilder.Save("BulldozerFirst");
        }
    }
}
