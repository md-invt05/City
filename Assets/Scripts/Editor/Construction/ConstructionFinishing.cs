using System;
using System.Linq;
using CityLab.Construction;
using UnityEditor;
using UnityEngine;
namespace CityLab.Editor.Construction
{
    public static class ConstructionFinishing
    {
        [MenuItem("Tools/Construction/20 Add Tracks and Working Stockyard")]
        static void Build()
        {
            ConstructionPreparation.RequireEdit();var site=GameObject.Find("ConstructionSite").transform;
            if(site.Find("StockyardDetails"))throw new InvalidOperationException("Stockyard already finished; refusing duplicate installation.");
            AddTracks("Assets/Prefabs/Construction/SiteExcavator.prefab",false);
            AddTracks("Assets/Prefabs/Construction/SiteBulldozer.prefab",true);
            var physical=site.Find("PhysicalMaterials");
            var soil=CityAssetCatalog.Required<GameObject>("Assets/Prefabs/Construction/SoilChunk.prefab");
            for(int i=0;i<23;i++)
            {
                var item=(GameObject)PrefabUtility.InstantiatePrefab(soil,physical);item.name="ManualSoil_"+i;
                item.transform.localScale=Vector3.one*1.65f;item.transform.position=new Vector3(183.5f+i%5*.48f,.24f+i/15*.42f,17+(i/5%3)*.5f);item.GetComponent<Rigidbody>().mass=2;
            }
            var stone=SmallPrefab("SiteStone",new Vector3(.48f,.38f,.42f),new Color(.39f,.41f,.42f),8,ConstructionMaterial.Kind.Stone);
            var brick=SmallPrefab("SiteBrick",new Vector3(.5f,.22f,.28f),new Color(.65f,.25f,.12f),2.5f,ConstructionMaterial.Kind.Brick);
            for(int i=0;i<12;i++)
            {
                var a=(GameObject)PrefabUtility.InstantiatePrefab(stone,physical);a.name="ManualStone_"+i;a.transform.position=new Vector3(183+i%4*.65f,.22f+(i/8)*.4f,-15+(i/4%2)*.65f);
                var b=(GameObject)PrefabUtility.InstantiatePrefab(brick,physical);b.name="ManualBrick_"+i;b.transform.position=new Vector3(219+i%4*.6f,.14f,-15+i/4*.4f);
            }
            var pallet=CityAssetCatalog.Required<GameObject>("Assets/Prefabs/Construction/CranePallet.prefab");
            for(int i=0;i<2;i++)
            {
                var cargo=(GameObject)PrefabUtility.InstantiatePrefab(pallet,physical);cargo.name=i==0?"ManualConcreteLoad":"ManualSteelLoad";
                cargo.transform.position=i==0?new Vector3(231,.4f,8):new Vector3(244,.4f,8);cargo.GetComponent<Rigidbody>().mass=i==0?300:150;
                // Distinct derived visuals; do not modify the shared pallet prefab.
                var block=cargo.transform.Find("SecuredBlocks");block.GetComponent<Renderer>().sharedMaterial=ConstructionSiteBuilder.Material(i==0?"PrecastConcrete":"StructuralSteel",i==0?new Color(.6f,.62f,.6f):new Color(.25f,.32f,.36f));
            }
            var detail=ConstructionSiteBuilder.Node("StockyardDetails",site);
            var concrete=ConstructionSiteBuilder.Material("Concrete",Color.gray);var timber=ConstructionSiteBuilder.Material("PalletWood",new Color(.5f,.3f,.15f));
            var steel=ConstructionSiteBuilder.Material("StructuralSteel",new Color(.25f,.32f,.36f));var soilMat=ConstructionSiteBuilder.Material("CompactedEarth",new Color(.48f,.39f,.27f));
            // Bulk stocks outside driving/demo lanes; repeated structures share materials.
            for(int rack=0;rack<4;rack++)
            {
                var group=ConstructionSiteBuilder.Node("TimberRack_"+rack,detail);group.position=new Vector3(254+rack%2*6,0,-25-rack/2*8);
                for(int row=0;row<4;row++)for(int col=0;col<5;col++)ConstructionSiteBuilder.Box("Timber",group,new Vector3((col-2)*.28f,.2f+row*.25f,0),new Vector3(.24f,.22f,4.5f),timber,false);
                CityPrefabFactory.Collider(group,"StackCollider",new Vector3(0,.55f,0),new Vector3(1.5f,1.1f,4.5f));
            }
            for(int i=0;i<6;i++)
            {
                var group=ConstructionSiteBuilder.Node("PrecastStock_"+i,detail);group.position=new Vector3(211+i%3*5,0,-43+i/3*5);
                for(int row=0;row<3;row++)ConstructionSiteBuilder.Box("Slab",group,new Vector3(0,.2f+row*.4f,0),new Vector3(3.2f,.32f,2),concrete);
            }
            for(int i=0;i<5;i++)
            {
                var mound=GameObject.CreatePrimitive(PrimitiveType.Sphere);mound.name="BulkEarthReserve_"+i;mound.transform.SetParent(detail);mound.transform.position=new Vector3(160+i%2*6,.05f,6+i/2*6);mound.transform.localScale=new Vector3(5,2,5);mound.GetComponent<Renderer>().sharedMaterial=soilMat;
                // Separate static bulk stock, not falsely advertised as scoopable terrain.
            }
            for(int i=0;i<6;i++)ConstructionSiteBuilder.Box("SteelBeamStock",detail,new Vector3(261,.2f+i%3*.3f,-1+i/3*3),new Vector3(.45f,.24f,7),steel);
            // More legible building shell while retaining the crane's open landing bay at 250/32.
            for(int i=0;i<5;i++)ConstructionSiteBuilder.Box("FoundationInfill",detail,new Vector3(242+i*3.4f,1.05f,39),new Vector3(3,.9f,.3f),concrete);
            for(int i=0;i<6;i++)
            {
                var group=ConstructionSiteBuilder.Node("ScaffoldBay_"+i,detail);group.position=new Vector3(261,0,24+i*3);
                foreach(float x in new[]{-1f,1f})foreach(float z in new[]{-1.3f,1.3f})ConstructionSiteBuilder.Box("Pole",group,new Vector3(x,2,z),new Vector3(.06f,4,.06f),steel,false);
                ConstructionSiteBuilder.Box("Platform",group,new Vector3(0,2,0),new Vector3(2.2f,.1f,2.8f),timber);
                CityPrefabFactory.Collider(group,"ScaffoldCollider",new Vector3(0,1,0),new Vector3(2.2f,2,2.8f));
            }
            // A second truck is for manual practice; demo references remain the original explicit vehicle.
            var spare=(GameObject)PrefabUtility.InstantiatePrefab(CityAssetCatalog.Required<GameObject>("Assets/Prefabs/Construction/SiteDumpTruck.prefab"),site);
            spare.name="ManualPracticeTruck";spare.transform.position=new Vector3(231,.25f,-35);spare.transform.rotation=Quaternion.Euler(0,90,0);spare.GetComponent<TruckController>().displayName="Учебный грузовик №2 (ручной режим)";
            Label(detail,"MANUAL LOADING\nLOOSE SOIL / STONE",new Vector3(189,0,18));
            Label(detail,"BULK STOCK\nSTATIC RESERVE",new Vector3(157,0,0));
            Label(detail,"CRANE LIFT LOADS\n180 / 300 / 150 kg",new Vector3(227,0,10));
            Label(detail,"TRUCK DUMP ZONE",new Vector3(227,0,-3));
            Label(detail,"MANUAL TRUCK 2\nE - ENTER",new Vector3(231,0,-40));
            var anchor=ConstructionSiteBuilder.Node("DemoLoadPosition",site);anchor.position=new Vector3(178.1f,0,27);
            anchor=ConstructionSiteBuilder.Node("DemoDumpPosition",site);anchor.position=new Vector3(222,0,-3);
            CityAssetCatalog.Static(detail.gameObject);
            int count=site.GetComponentsInChildren<ConstructionMaterial>().Length;if(count!=67)throw new InvalidOperationException("Expected 67 materials, got "+count);
            ConstructionSiteBuilder.Save("WorkingStockyard");
        }
        static GameObject SmallPrefab(string name,Vector3 size,Color color,float mass,ConstructionMaterial.Kind kind)
        {
            var root=new GameObject(name);ConstructionSiteBuilder.Box("Visual",root.transform,Vector3.zero,size,ConstructionSiteBuilder.Material(name,color));
            var rb=root.AddComponent<Rigidbody>();rb.mass=mass;rb.interpolation=RigidbodyInterpolation.Interpolate;rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            root.AddComponent<ConstructionMaterial>().kind=kind;
            var prefab=PrefabUtility.SaveAsPrefabAsset(root,"Assets/Prefabs/Construction/"+name+".prefab");UnityEngine.Object.DestroyImmediate(root);return prefab;
        }
        static void AddTracks(string path,bool dozer)
        {
            var root=PrefabUtility.LoadPrefabContents(path);
            try
            {
                if(root.GetComponentInChildren<TrackMotion>())return;
                var node=ConstructionSiteBuilder.Node("AnimatedTrackLinks",root.transform);var motion=node.gameObject.AddComponent<TrackMotion>();motion.machine=root.GetComponent<ConstructionMachine>();
                if(dozer){motion.side=1.08f;motion.centerY=.54f;motion.centerZ=-.21f;motion.radius=.49f;motion.halfStraight=1.47f;}
                motion.left=new Transform[36];motion.right=new Transform[36];
                var material=ConstructionSiteBuilder.Material("TrackLinks",new Color(.19f,.2f,.21f));
                float spacing=(4*motion.halfStraight+2*Mathf.PI*motion.radius)/36;
                for(int i=0;i<36;i++)foreach(bool left in new[]{true,false})
                {
                    var link=ConstructionSiteBuilder.Box((left?"L":"R")+i,node,Vector3.zero,new Vector3(dozer?.5f:.7f,.065f,spacing*.8f),material,false).transform;
                    (left?motion.left:motion.right)[i]=link;
                }
                motion.Refresh();PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
        }
        static void Label(Transform parent,string text,Vector3 position)
        {
            var node=ConstructionSiteBuilder.Node("ZoneLabel",parent);node.position=position;
            ConstructionSiteBuilder.Box("Post",node,new Vector3(0,1,0),new Vector3(.1f,2,.1f),ConstructionSiteBuilder.Material("StructuralSteel",Color.gray));
            var label=ConstructionSiteBuilder.Node("Text",node).gameObject.AddComponent<TextMesh>();label.text=text;label.fontSize=36;label.characterSize=.11f;label.anchor=TextAnchor.MiddleCenter;label.alignment=TextAlignment.Center;label.color=Color.white;label.transform.localPosition=Vector3.up*2.1f;label.transform.localRotation=Quaternion.Euler(0,180,0);
        }
    }
}
