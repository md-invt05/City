using System;
using System.Collections.Generic;
using System.Linq;
using CityLab.Construction;
using CityLab.Lab;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace CityLab.Editor.Construction
{
    public static class EarthworkSetup
    {
        const string Folder="Assets/Art/Construction/DeformableGround";
        [MenuItem("Tools/Construction/22 Install Local Earthwork Zones")]
        static void Build()
        {
            ConstructionPreparation.RequireEdit();
            if(EditorSceneManager.GetActiveScene().path!=ConstructionPreparation.City)throw new InvalidOperationException("Open MainCity");
            var site=GameObject.Find("ConstructionSite").transform;
            if(site.Find("DeformableGround"))throw new InvalidOperationException("Earthwork already installed; no overwrite");
            ConstructionSiteBuilder.Save("BeforeEarthwork");
            CityAssetCatalog.Folder(Folder);
            var scope=UnityEngine.Object.FindObjectsByType<SceneActivityScope>(FindObjectsSortMode.None).Single(s=>s.gameObject.scene==site.gameObject.scene);
            var parent=ConstructionSiteBuilder.Node("DeformableGround",site);
            var areas=new[]{new Rect(166,30,12,12),new Rect(207,-20,18,14)};
            CreateZone(parent,"ExcavationZone",areas[0],scope);
            CreateZone(parent,"DumpAndLevelingZone",areas[1],scope);
            // Preserve the original object, disabled, and tile only its complement.
            var ground=site.Find("GroundAndAccess/SiteGround_120x110");
            var mat=ground.GetComponent<Renderer>().sharedMaterial;ground.gameObject.SetActive(false);
            var patches=new List<Rect>{new Rect(150,-55,120,110)};
            foreach(var hole in areas)
            {
                var next=new List<Rect>();
                foreach(var p in patches)
                {
                    if(!p.Overlaps(hole)){next.Add(p);continue;}
                    float x0=Mathf.Max(p.xMin,hole.xMin),x1=Mathf.Min(p.xMax,hole.xMax),z0=Mathf.Max(p.yMin,hole.yMin),z1=Mathf.Min(p.yMax,hole.yMax);
                    next.Add(Rect.MinMaxRect(p.xMin,p.yMin,x0,p.yMax));next.Add(Rect.MinMaxRect(x1,p.yMin,p.xMax,p.yMax));
                    next.Add(Rect.MinMaxRect(x0,p.yMin,x1,z0));next.Add(Rect.MinMaxRect(x0,z1,x1,p.yMax));
                }
                patches=next.Where(p=>p.width>.001f&&p.height>.001f).ToList();
            }
            var flat=ConstructionSiteBuilder.Node("GroundOutsideSoilZones",ground.parent);
            foreach(var p in patches)ConstructionSiteBuilder.Box("GroundPatch",flat,new Vector3(p.center.x,-.5f,p.center.y),new Vector3(p.width,1,p.height),mat);
            var excavator=site.GetComponentInChildren<ExcavatorController>();
            var bucket=excavator.bucket;var earth=bucket.gameObject.AddComponent<BucketSoil>();earth.bucket=bucket;bucket.earthwork=earth;
            earth.cuttingEdge=ConstructionSiteBuilder.Node("SoilCuttingEdge",bucket.pocket);earth.cuttingEdge.localPosition=new Vector3(0,-.23f,-.73f);
            earth.soil=Container(bucket.pocket,"BucketSoil",.65f,new Vector3(1,.55f,1.2f),new Vector3(0,-.25f,0));
            foreach(var group in excavator.groups)if(group.target==excavator.bucketTarget)group.cutsSoil=true;
            foreach(var truck in site.GetComponentsInChildren<TruckController>())
            {
                var ts=truck.gameObject.AddComponent<TruckSoil>();ts.bed=truck.dumpBed;truck.dumpBed.earthwork=ts;
                ts.soil=Container(ts.bed.cargo.transform,"TruckSoil",3,new Vector3(1.8f,.75f,2.1f),new Vector3(0,-.4f,0));
                ts.discharge=ConstructionSiteBuilder.Node("SoilDischarge",ts.bed.bed.transform);
                ts.discharge.position=ts.bed.gateAnchor.position-truck.transform.forward*.7f;
            }
            var dozer=site.GetComponentInChildren<BulldozerController>();var bs=dozer.gameObject.AddComponent<BladeSoil>();bs.machine=dozer;dozer.earthwork=bs;dozer.blade.cutsSoil=true;
            bs.edge=ConstructionSiteBuilder.Node("SoilBladeEdge",dozer.bladeTarget);bs.edge.localPosition=new Vector3(0,-.46f,2.6f);
            bs.soil=Container(bs.edge,"BladeSoil",2,new Vector3(3.2f,.65f,.9f),new Vector3(0,0,.4f));
            // Move small brick stock away from the new work surface, preserving every object.
            foreach(var material in site.GetComponentsInChildren<ConstructionMaterial>())
                if(material.name.StartsWith("ManualBrick_"))material.transform.position+=new Vector3(0,0,-4);
            var demo=site.GetComponent<ConstructionDemoController>();
            demo.truck.route=new[]{new Vector3(178.1f,0,34),new Vector3(182,0,41),new Vector3(191,0,44),new Vector3(201,0,41),new Vector3(204,0,30),new Vector3(204,0,3),new Vector3(208,0,-8),new Vector3(224,0,-13)};
            RecordLinks(site);
            ConstructionSiteBuilder.Save("EarthworkZones");
        }
        [MenuItem("Tools/Construction/22b Verify Earthwork References")]
        static void RepairLinks()
        {
            ConstructionPreparation.RequireEdit();var site=GameObject.Find("ConstructionSite").transform;
            foreach(var soil in site.GetComponentsInChildren<BucketSoil>())
            {
                soil.bucket.earthwork=soil;
                var machine=soil.GetComponentInParent<ExcavatorController>();
                if(!machine)machine=site.GetComponentInChildren<ExcavatorController>();
                foreach(var group in machine.groups)if(group.target==machine.bucketTarget)group.cutsSoil=true;
            }
            foreach(var soil in site.GetComponentsInChildren<TruckSoil>())soil.bed.earthwork=soil;
            foreach(var soil in site.GetComponentsInChildren<BladeSoil>()){soil.machine.earthwork=soil;soil.machine.blade.cutsSoil=true;}
            RecordLinks(site);ConstructionSiteBuilder.Save("EarthworkReferences");
        }
        static void RecordLinks(Transform site)
        {
            foreach(var component in site.GetComponentsInChildren<Component>(true))
                if(component && PrefabUtility.IsPartOfPrefabInstance(component))PrefabUtility.RecordPrefabInstancePropertyModifications(component);
        }
        [MenuItem("Tools/Construction/22c Connect Earthwork Demonstration")]
        static void ConnectDemo()
        {
            ConstructionPreparation.RequireEdit();var site=GameObject.Find("ConstructionSite");var demo=site.GetComponent<ConstructionDemoController>();
            var leveling=site.GetComponent<EarthworkLevelingDemo>();if(!leveling)leveling=site.AddComponent<EarthworkLevelingDemo>();
            leveling.machine=demo.bulldozer.machine;leveling.source=demo.truck.machine.dumpBed.earthwork;demo.bulldozer.earthworkDemo=leveling;
            var layer=AssetDatabase.LoadAssetAtPath<TerrainLayer>(Folder+"/Soil.terrainlayer");layer.smoothness=0;layer.metallic=0;EditorUtility.SetDirty(layer);
            ConstructionSiteBuilder.Save("EarthworkDemonstration");
        }
        static SoilContainer Container(Transform parent,string name,float capacity,Vector3 size,Vector3 bottom)
        {
            var node=ConstructionSiteBuilder.Node(name,parent);var container=node.gameObject.AddComponent<SoilContainer>();container.capacity=capacity;container.fullSize=size;container.basePosition=bottom;
            container.visual=ConstructionSiteBuilder.Box("SoilVisual",node,bottom,size,ConstructionSiteBuilder.Material("LooseEarth",new Color(.3f,.19f,.09f)),false).transform;
            container.visual.gameObject.SetActive(false);return container;
        }
        static void CreateZone(Transform parent,string name,Rect rect,SceneActivityScope scope)
        {
            var data=new TerrainData{heightmapResolution=129,size=new Vector3(rect.width,5,rect.height)};
            var height=new float[129,129];for(int z=0;z<129;z++)for(int x=0;x<129;x++)height[z,x]=.4f;
            data.SetHeights(0,0,height);AssetDatabase.CreateAsset(data,Folder+"/"+name+".asset");
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/EarthTexture.asset");
            if(!texture)
            {
                texture=new Texture2D(64,64){name="EarthTexture",wrapMode=TextureWrapMode.Repeat};
                for(int y=0;y<64;y++)for(int x=0;x<64;x++)
                {float grain=.85f+Mathf.PerlinNoise(x*.43f,y*.43f)*.3f;texture.SetPixel(x,y,new Color(.38f*grain,.25f*grain,.13f*grain));}
                texture.Apply();AssetDatabase.CreateAsset(texture,Folder+"/EarthTexture.asset");
            }
            var layer=AssetDatabase.LoadAssetAtPath<TerrainLayer>(Folder+"/Soil.terrainlayer");
            if(!layer){layer=new TerrainLayer{diffuseTexture=texture,tileSize=new Vector2(3,3)};AssetDatabase.CreateAsset(layer,Folder+"/Soil.terrainlayer");}
            data.terrainLayers=new[]{layer};
            var go=Terrain.CreateTerrainGameObject(data);go.name=name;go.transform.SetParent(parent);go.transform.position=new Vector3(rect.x,-2,rect.y);
            var terrain=go.GetComponent<Terrain>();terrain.heightmapPixelError=3;terrain.drawInstanced=true;
            var material=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/SoilTerrain.mat");
            if(!material){material=new Material(Shader.Find("Universal Render Pipeline/Terrain/Lit"));AssetDatabase.CreateAsset(material,Folder+"/SoilTerrain.mat");}
            terrain.materialTemplate=material;go.AddComponent<DeformableTerrain>().scope=scope;
        }
    }
}
