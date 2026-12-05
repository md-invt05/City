using System;
using System.Collections.Generic;
using System.Linq;
using CityLab.Construction;
using UnityEditor;
using UnityEngine;
namespace CityLab.Editor.Construction
{
    public static class CraneBuilder
    {
        [MenuItem("Tools/Construction/18 Build Working Crane")]
        static void Build()
        {
            ConstructionPreparation.RequireEdit();
            const string path="Assets/Prefabs/Construction/SiteTowerCrane.prefab";
            if(AssetDatabase.LoadAssetAtPath<GameObject>(path))throw new InvalidOperationException("Crane already exists; refusing overwrite.");
            var root=new GameObject("SiteTowerCrane");var tower=ConstructionSiteBuilder.Node("Tower",root.transform);
            var top=ConstructionSiteBuilder.Node("RotatingTop",root.transform);top.localPosition=new Vector3(0,24.21f,0);
            var trolley=ConstructionSiteBuilder.Node("Trolley",top);trolley.localPosition=new Vector3(0,.33f,14.5f);
            var hook=ConstructionSiteBuilder.Node("Hook",root.transform);hook.localPosition=new Vector3(0,15.6f,14.5f);
            var model=UnityEngine.Object.Instantiate(CityAssetCatalog.Required<GameObject>(ConstructionPreparation.Crane));
            model.transform.rotation=Quaternion.Euler(0,90,0);model.transform.position=-(model.transform.rotation*new Vector3(11.004382f,0,0));
            int parts=0;
            foreach(var renderer in model.GetComponentsInChildren<MeshRenderer>())
            {
                string n=renderer.name;
                if(n.StartsWith("Tower hanging hoist fall")||n=="Tower return hoist cable"){UnityEngine.Object.DestroyImmediate(renderer.gameObject);continue;}
                Transform group;
                if(n.StartsWith("Tower hook ")||n=="Tower lower hook block")group=hook;
                else if(n.StartsWith("Trolley retained")||n=="Working jib seated travelling trolley"||n=="Tower trolley return guide seat")group=trolley;
                else if(n.StartsWith("Mast ")||n.StartsWith("Tower continuous mast")||renderer.bounds.max.y<24.05f)group=tower;
                else group=top;
                renderer.transform.SetParent(group,true);parts++;
            }
            UnityEngine.Object.DestroyImmediate(model);
            foreach(var group in new[]{tower,top,trolley,hook})Combine(group);
            CityPrefabFactory.Collider(tower,"MastCollider",new Vector3(0,12,0),new Vector3(1.85f,24,1.85f));
            CityPrefabFactory.Collider(tower,"BaseCollider",new Vector3(0,.32f,0),new Vector3(4.5f,.64f,4.5f));
            var c=root.AddComponent<CraneController>();c.displayName="Башенный кран";c.rotatingTop=top;c.trolley=trolley;
            var body=hook.gameObject.AddComponent<Rigidbody>();body.isKinematic=true;body.interpolation=RigidbodyInterpolation.Interpolate;body.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
            CityPrefabFactory.Collider(hook,"HookCollider",new Vector3(0,.2f,0),new Vector3(.55f,1.1f,.4f));
            c.hook=hook.gameObject.AddComponent<CraneHook>();c.hook.body=body;c.hook.craneRoot=root.transform;
            c.cameraAnchor=ConstructionSiteBuilder.Node("CameraAnchor",root.transform);c.cameraAnchor.localPosition=new Vector3(0,8,0);
            c.exitOffsets=new[]{new Vector3(-4,0,-3),new Vector3(4,0,-3)};
            var metal=ConstructionSiteBuilder.Material("CraneCable",new Color(.08f,.09f,.1f));
            c.ropes=new LineRenderer[2];for(int i=0;i<2;i++){var line=ConstructionSiteBuilder.Node("HoistRope_"+i,root.transform).gameObject.AddComponent<LineRenderer>();line.positionCount=2;line.useWorldSpace=true;line.startWidth=line.endWidth=.036f;line.sharedMaterial=metal;c.ropes[i]=line;}
            var panel=ConstructionSiteBuilder.Box("GroundControl",root.transform,new Vector3(-3,1,-3),new Vector3(.8f,1.1f,.45f),ConstructionSiteBuilder.Material("CraneControl",new Color(.1f,.3f,.4f)));
            top.localRotation=Quaternion.Euler(0,180,0);trolley.localPosition=new Vector3(0,.33f,15);hook.localPosition=new Vector3(0,1.3f,-15);hook.localRotation=Quaternion.Euler(0,180,0);
            for(int i=0;i<2;i++){c.ropes[i].SetPosition(0,trolley.position);c.ropes[i].SetPosition(1,hook.position+Vector3.up*.65f);}
            var prefab=PrefabUtility.SaveAsPrefabAsset(root,path);UnityEngine.Object.DestroyImmediate(root);
            var site=GameObject.Find("ConstructionSite").transform;var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,site);instance.transform.position=new Vector3(238,0,20);
            var load=new GameObject("CraneDemoPallet");var brown=ConstructionSiteBuilder.Material("PalletWood",new Color(.5f,.3f,.15f));
            ConstructionSiteBuilder.Box("Pallet",load.transform,new Vector3(0,-.24f,0),new Vector3(1.6f,.22f,1.4f),brown);
            ConstructionSiteBuilder.Box("SecuredBlocks",load.transform,new Vector3(0,.12f,0),new Vector3(1.35f,.48f,1.15f),ConstructionSiteBuilder.Material("Concrete",Color.gray));
            var rb=load.AddComponent<Rigidbody>();rb.mass=180;rb.interpolation=RigidbodyInterpolation.Interpolate;rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;rb.solverIterations=12;rb.solverVelocityIterations=8;
            var mat=load.AddComponent<ConstructionMaterial>();mat.kind=ConstructionMaterial.Kind.LiftLoad;
            var lift=load.AddComponent<LiftPoint>();lift.material=mat;lift.attachment=ConstructionSiteBuilder.Node("LiftingEye",load.transform);lift.attachment.localPosition=new Vector3(0,.75f,0);
            ConstructionSiteBuilder.Box("LiftingPost",load.transform,new Vector3(0,.54f,0),new Vector3(.08f,.4f,.08f),metal,false);
            var loadPrefab=PrefabUtility.SaveAsPrefabAsset(load,"Assets/Prefabs/Construction/CranePallet.prefab");UnityEngine.Object.DestroyImmediate(load);
            var cargo=(GameObject)PrefabUtility.InstantiatePrefab(loadPrefab,site.Find("PhysicalMaterials"));cargo.transform.position=new Vector3(238,.4f,5);
            var demo=site.gameObject.AddComponent<CraneDemoController>();demo.machine=instance.GetComponent<CraneController>();demo.cargo=cargo.GetComponent<LiftPoint>();
            site.GetComponent<ConstructionDemoController>().crane=demo;
            ConstructionSiteBuilder.Save("CraneFirst");
            System.IO.File.WriteAllText(ConstructionPreparation.Reports+"/CraneRig.md","# Crane derived rig\n\nSource preserved. Bearing = source X 11.004382 / Y 24.21. Native scale retained. Main jib 30 m.\n\nGrouped "+parts+" source mesh parts into "+instance.GetComponentsInChildren<MeshRenderer>().Length+" mesh renderers. Moving groups: top, trolley, hook; tower fixed. Two variable hoist ropes replace original falls.\n");
        }
        static void Combine(Transform group)
        {
            var filters=group.GetComponentsInChildren<MeshFilter>().Where(f=>f.transform.parent==group).ToArray();
            var batches=new Dictionary<Material,List<CombineInstance>>();
            foreach(var filter in filters)
            {
                var materials=filter.GetComponent<MeshRenderer>().sharedMaterials;
                for(int s=0;s<filter.sharedMesh.subMeshCount;s++)
                {
                    var material=materials[Mathf.Min(s,materials.Length-1)];
                    if(!batches.TryGetValue(material,out var list)){list=new List<CombineInstance>();batches.Add(material,list);}
                    list.Add(new CombineInstance{mesh=filter.sharedMesh,subMeshIndex=s,transform=group.worldToLocalMatrix*filter.transform.localToWorldMatrix});
                }
            }
            const string folder="Assets/Art/Construction/TowerCrane/DerivedMeshes";CityAssetCatalog.Folder(folder);int index=0;
            foreach(var batch in batches)
            {
                var mesh=new Mesh{name=group.name+"_"+index,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};mesh.CombineMeshes(batch.Value.ToArray(),true,true);mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,folder+"/"+mesh.name+".asset");
                var node=ConstructionSiteBuilder.Node("Visual_"+index++,group);node.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;node.gameObject.AddComponent<MeshRenderer>().sharedMaterial=batch.Key;
            }
            foreach(var filter in filters)UnityEngine.Object.DestroyImmediate(filter.gameObject);
        }
    }
}
