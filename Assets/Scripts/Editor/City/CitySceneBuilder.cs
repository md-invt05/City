using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CityLab.Editor
{
    public static class CitySceneBuilder
    {
        static Transform Root(string name) => GameObject.Find(name)?.transform ?? CityPrefabFactory.Node(name).transform;
        static Transform Group(string name, Transform parent) => parent.Find(name) ?? CityPrefabFactory.Node(name,parent).transform;
        static Material Ground => CityAssetCatalog.Material("Ground",new Color(.34f,.47f,.29f));
        static Material Walk => CityAssetCatalog.Material("Pavement",new Color(.64f,.67f,.66f));
        static Material Lawn => CityAssetCatalog.Material("Lawn",new Color(.39f,.55f,.29f));
        static Material Plaza => CityAssetCatalog.Material("PlazaStone",new Color(.74f,.70f,.59f));
        static void Queue(Action action)
        {
            try { if(EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode first."); action(); }
            catch(Exception ex) { Debug.LogException(ex); }
        }
        static void RequireCity()
        {
            if(EditorSceneManager.GetActiveScene().path!=CityAssetCatalog.ScenePath) throw new InvalidOperationException("Open P04_05_City first.");
        }
        static void Save(string checkpoint)
        {
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(),CityAssetCatalog.ScenePath);
            CityAssetCatalog.Folder("Assets/Scenes/Backups");
            string path="Assets/Scenes/Backups/P04_05_"+checkpoint+"_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity";
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(),path,true);
            Debug.Log("CITY_CHECKPOINT: "+checkpoint+" saved at "+path);
        }

        [MenuItem("Tools/City Lab/1 Build Skeleton")]
        public static void SkeletonMenu() => Queue(() => Skeleton(false));
        [MenuItem("Tools/City Lab/Rebuild Skeleton With Scene Backup")]
        public static void RebuildMenu() => Queue(() =>
        {
            RequireCity(); Save("BeforeExplicitRebuild"); Skeleton(true);
        });
        static void Skeleton(bool explicitRebuild)
        {
            if(File.Exists(CityAssetCatalog.ScenePath) && !explicitRebuild) throw new InvalidOperationException("City scene already exists. Default build never overwrites it.");
            if(EditorSceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("Save pending scene changes first.");
            if(!AssetDatabase.LoadAssetAtPath<GameObject>(CityAssetCatalog.Prefabs+"/Player/Player.prefab")) CityPrefabFactory.CreateAll();
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            foreach(var name in new[]{"Environment","Roads","Buildings","StreetProps","Vegetation","TrafficInfrastructure","FutureDynamicObjects","Lighting","UI"}) Root(name);
            var environment=Root("Environment");
            CityPrefabFactory.Box("Ground_280x220",environment,new Vector3(0,-.5f,0),new Vector3(280,1,220),Ground);
            // A low visible perimeter wall makes the playable boundary understandable.
            var border=Group("DistrictBoundary",environment);
            foreach(float x in new[]{-139f,139f}) CityPrefabFactory.Box("BoundaryWall",border,new Vector3(x,.5f,0),new Vector3(.5f,1,220),Walk);
            foreach(float z in new[]{-109f,109f}) CityPrefabFactory.Box("BoundaryWall",border,new Vector3(0,.5f,z),new Vector3(278,1,.5f),Walk);
            BuildRoads(); Lighting();
            var player=CityPrefabFactory.Instance("Player","Player",null,CityAssetCatalog.Spawn);
            var hud=Root("UI").gameObject.AddComponent<WalkthroughHUD>(); hud.Configure(player.GetComponent<CityInputReader>());
            Reserve("ConstructionReserve",new Vector3(78,0,40),new Vector3(28,1,32),new Color(1,.6f,.1f));
            Reserve("PortalReserve",new Vector3(10,.24f,-32),new Vector3(6,3,6),Color.cyan);
            Reserve("RailReserve",new Vector3(0,0,98),new Vector3(230,1,10),Color.yellow);
            CityAssetCatalog.Static(environment.gameObject);
            EditorSceneManager.SaveScene(scene,CityAssetCatalog.ScenePath);
            EditorBuildSettings.scenes = new[]{ new EditorBuildSettingsScene(CityAssetCatalog.ScenePath,true) }
                .Concat(EditorBuildSettings.scenes.Where(s=>s.path!=CityAssetCatalog.ScenePath && !s.path.Contains("/Backups/"))).ToArray();
            Save("Skeleton");
            if(SceneView.lastActiveSceneView) SceneView.lastActiveSceneView.LookAt(new Vector3(0,0,0),Quaternion.Euler(55,-25,0),175);
        }

        static void Reserve(string name,Vector3 position,Vector3 size,Color color)
        {
            var go=CityPrefabFactory.Node(name,Root("FutureDynamicObjects")); go.transform.position=position;
            var marker=go.AddComponent<CitySiteMarker>();marker.size=size;marker.color=color;
        }
        static void Lighting()
        {
            var sun=CityPrefabFactory.Node("Sun",Root("Lighting")); sun.transform.rotation=Quaternion.Euler(48,-35,0);
            var light=sun.AddComponent<Light>();light.type=LightType.Directional;light.color=new Color(1,.94f,.82f);light.intensity=1.65f;light.shadows=LightShadows.Soft;
            sun.AddComponent<UniversalAdditionalLightData>(); RenderSettings.sun=light;
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.68f,.78f,.88f);RenderSettings.ambientEquatorColor=new Color(.55f,.59f,.58f);RenderSettings.ambientGroundColor=new Color(.32f,.36f,.30f);
            var sky=new Material(Shader.Find("Skybox/Procedural"));sky.name="P04_DaySky";sky.SetFloat("_SunSize",.035f);sky.SetFloat("_AtmosphereThickness",.9f);
            sky.SetColor("_SkyTint",new Color(.51f,.58f,.65f));sky.SetColor("_GroundColor",new Color(.35f,.40f,.33f));
            string skyPath=CityAssetCatalog.Materials+"/DaySky.mat";
            if(!AssetDatabase.LoadAssetAtPath<Material>(skyPath)) AssetDatabase.CreateAsset(sky,skyPath);else UnityEngine.Object.DestroyImmediate(sky);
            RenderSettings.skybox=AssetDatabase.LoadAssetAtPath<Material>(skyPath);
            RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogStartDistance=150;RenderSettings.fogEndDistance=420;RenderSettings.fogColor=new Color(.68f,.78f,.81f);
            const string profilePath="Assets/Settings/P04_CityVolume.asset";
            var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if(!profile)
            {
                profile=ScriptableObject.CreateInstance<VolumeProfile>();AssetDatabase.CreateAsset(profile,profilePath);
                var tonemap=profile.Add<Tonemapping>(true);tonemap.mode.value=TonemappingMode.ACES;AssetDatabase.AddObjectToAsset(tonemap,profile);
                var grading=profile.Add<ColorAdjustments>(true);grading.postExposure.value=.35f;grading.saturation.value=5;AssetDatabase.AddObjectToAsset(grading,profile);
            }
            var volume=CityPrefabFactory.Node("Global Volume",Root("Lighting")).AddComponent<Volume>();volume.isGlobal=true;volume.sharedProfile=profile;
        }

        static void BuildRoads()
        {
            var streets=Group("Streets",Root("Roads"));var junctions=Group("Intersections",Root("Roads"));
            var sidewalks=Group("Sidewalks",Root("Roads")); Group("Parking",Root("Roads"));
            foreach(float z in CityAssetCatalog.StreetsZ)
            for(int x=-96;x<=96;x+=12)
                if(!CityAssetCatalog.StreetsX.Contains(x)) CityPrefabFactory.Instance("Roads","RoadStraight",streets,new Vector3(x,0,z));
            foreach(float x in CityAssetCatalog.StreetsX)
            for(int z=-60;z<=60;z+=12)
                if(!CityAssetCatalog.StreetsZ.Contains(z)) CityPrefabFactory.Instance("Roads","RoadStraight",streets,new Vector3(x,0,z),90);
            var markers=Group("JunctionMarkers",Root("TrafficInfrastructure"));var lanes=Group("LaneAnchors",Root("TrafficInfrastructure"));
            Group("Signs",Root("TrafficInfrastructure"));Group("Signals",Root("TrafficInfrastructure"));
            for(int ix=0;ix<4;ix++) for(int iz=0;iz<3;iz++)
            {
                float x=CityAssetCatalog.StreetsX[ix],z=CityAssetCatalog.StreetsZ[iz];
                bool east=ix<3,north=iz<2,west=ix>0,south=iz>0;
                string kind;float yaw;
                if(ix>0&&ix<3&&iz==1){kind="RoadCross";yaw=0;}
                else if((ix==0||ix==3)&&(iz==0||iz==2))
                {kind="RoadBend";yaw=ix==0?(iz==0?90:180):(iz==0?0:270);}
                else {kind="RoadT";yaw=!south?0:!north?180:!west?90:270;}
                var tile=CityPrefabFactory.Instance("Roads",kind,junctions,new Vector3(x,0,z),yaw);tile.name=$"Junction_{ix}_{iz}_{kind}";
                var marker=CityPrefabFactory.Node($"Junction_{ix}_{iz}",markers);marker.transform.position=new Vector3(x,.12f,z);
                marker.AddComponent<CitySiteMarker>().size=new Vector3(12,.1f,12);
                Vector3[] dirs={Vector3.right,Vector3.forward,Vector3.left,Vector3.back};bool[] exits={east,north,west,south};
                var laneGroup=CityPrefabFactory.Node(marker.name,lanes).transform;
                for(int d=0;d<4;d++) if(exits[d])
                {
                    var direction=dirs[d];var right=Vector3.Cross(Vector3.up,direction);
                    foreach(bool inbound in new[]{true,false})
                    {
                        var go=CityPrefabFactory.Node($"{d}_"+(inbound?"In_StopLine":"Out"),laneGroup);
                        go.transform.position=new Vector3(x,.14f,z)+direction*6+right*(inbound?-1.8f:1.8f);
                        go.transform.rotation=Quaternion.LookRotation(inbound?-direction:direction);
                        go.AddComponent<CitySiteMarker>().size=new Vector3(.2f,.1f,1);
                    }
                }
            }
            // Each block receives four 1.8 m extensions, abutting the 1.2 m sidewalks in the road models.
            foreach(float cx in new[]{-72f,0f,72f}) foreach(float cz in new[]{-36f,36f})
            {
                for(int t=-24;t<=24;t+=12)
                {
                    foreach(float side in new[]{-1f,1f})
                    {
                        CityPrefabFactory.Instance("Roads","Sidewalk",sidewalks,new Vector3(cx+t,0,cz+side*29.1f));
                        var vertical=CityPrefabFactory.Instance("Roads","Sidewalk",sidewalks,new Vector3(cx+side*29.1f,0,cz+t*.94f),90);
                        vertical.transform.localScale=new Vector3(.94f,1,1);
                    }
                }
            }
            CityAssetCatalog.Static(Root("Roads").gameObject);
        }

        [MenuItem("Tools/City Lab/2 Build Districts")]
        public static void DistrictMenu() => Queue(() =>
        {
            RequireCity();if(Root("Buildings").childCount>0) throw new InvalidOperationException("Districts already exist; refusing duplicate placement.");
            Residential("Block_NW",-72,36,0);Residential("Block_SW",-72,-36,7);
            Civic();Park();Mixed();Industrial();Parking();
            CityAssetCatalog.Static(Root("Buildings").gameObject);CityAssetCatalog.Static(Root("Environment").gameObject);
            Save("Districts");
        });
        static Transform Block(string name,float x,float z,Material surface)
        {
            var root=CityPrefabFactory.Node(name,Root("Buildings")).transform;root.position=new Vector3(x,0,z);
            CityPrefabFactory.Box(name+"_Surface",Root("Environment"),new Vector3(x,.04f,z),new Vector3(56.4f,.08f,56.4f),surface);
            return root;
        }
        static void Path(string name,Vector3 position,Vector3 size,Material material=null)
        {CityPrefabFactory.Box(name,Group("PedestrianPaths",Root("Environment")),position,size,material?material:Walk);}
        static void Residential(string name,float cx,float cz,int offset)
        {
            var parent=Block(name,cx,cz,Lawn); int count=0;
            foreach(float x in new[]{-21f,-7f,7f,21f}) foreach(float z in new[]{-21f,-7f,7f,21f})
            {
                string type="House_"+(char)('A'+((count+offset)%16));
                float yaw=z<0?0:180;
                var house=CityPrefabFactory.Instance("Buildings",type,parent,new Vector3(x,.08f,z),yaw);house.name=$"Home_{++count:00}_{type}";
            }
            // Continuous lanes between gardens connect every row to the street sidewalks.
            foreach(float v in new[]{-14f,0,14f})
            {
                Path(name+"_WalkEW",new Vector3(cx,.12f,cz+v),new Vector3(56.4f,.24f,2));
                Path(name+"_WalkNS",new Vector3(cx+v,.12f,cz),new Vector3(2,.24f,56.4f));
            }
        }
        static void Civic()
        {
            var parent=Block("Block_SC",0,-36,Plaza);
            var positions=new[]{new Vector2(-21,-20),new Vector2(21,-20),new Vector2(-21,0),new Vector2(21,0),new Vector2(-21,20),new Vector2(21,20),new Vector2(-7,20),new Vector2(7,20)};
            for(int i=0;i<positions.Length;i++) CityPrefabFactory.Instance("Buildings","Civic_"+(char)('A'+i%4),parent,new Vector3(positions[i].x,.08f,positions[i].y),positions[i].x<0?90:270);
            Path("CivicSquare",new Vector3(0,.12f,-34),new Vector3(28,.24f,20),Plaza);
            Path("SquareNorthAccess",new Vector3(0,.12f,-16),new Vector3(3,.24f,16),Plaza);
        }
        static void Park()
        {
            var parent=Block("Block_NC",0,36,Lawn);
            foreach(float x in new[]{-20f,20f}) CityPrefabFactory.Instance("Buildings","Pavilion",parent,new Vector3(x,.08f,20),180);
            Path("ParkPromenade_NS",new Vector3(0,.12f,36),new Vector3(4,.24f,56.4f));
            Path("ParkPromenade_EW",new Vector3(0,.12f,36),new Vector3(56.4f,.24f,4));
            Path("ParkCourt",new Vector3(0,.12f,36),new Vector3(12,.24f,12),Plaza);
            foreach(float z in new[]{-15f,15f}) Path("ParkCrossWalk",new Vector3(0,.12f,36+z),new Vector3(48,.24f,2));
        }
        static void Mixed()
        {
            var parent=Block("Block_SE",72,-36,Plaza);int count=0;
            foreach(float x in new[]{-21f,21f}) foreach(float z in new[]{-21f,-7f,7f,21f})
                CityPrefabFactory.Instance("Buildings","Civic_"+(char)('A'+count++%4),parent,new Vector3(x,.08f,z),x<0?90:270);
            foreach(float x in new[]{-7f,7f}) CityPrefabFactory.Instance("Buildings","Pavilion",parent,new Vector3(x,.08f,21),180);
            Path("EastCourtyard",new Vector3(72,.12f,-30),new Vector3(24,.24f,28),Plaza);
        }
        static void Industrial()
        {
            var sand=CityAssetCatalog.Material("ReserveGravel",new Color(.62f,.53f,.36f));
            var parent=Block("Block_NE",72,36,Walk);
            for(int i=0;i<4;i++) CityPrefabFactory.Instance("Buildings","Industrial_"+i,parent,new Vector3(-21,.08f,-21+14*i),90);
            CityPrefabFactory.Box("FutureSite_EmptyLot",Root("Environment"),new Vector3(78,.075f,40),new Vector3(28,.15f,32),sand);
            Path("SiteAccess_6m",new Vector3(100,.06f,40),new Vector3(16,.12f,6),CityAssetCatalog.Material("ParkingAsphalt",new Color(.22f,.25f,.27f)));
            foreach(float z in new[]{24f,56f}) for(float x=65.5f;x<92;x+=3) CityPrefabFactory.Instance("Props","Fence",Root("StreetProps"),new Vector3(x,.15f,z));
            for(float z=25.5f;z<56;z+=3)
            {
                CityPrefabFactory.Instance("Props","Fence",Root("StreetProps"),new Vector3(64,.15f,z),90);
                if(z<36||z>44) CityPrefabFactory.Instance("Props","Fence",Root("StreetProps"),new Vector3(92,.15f,z),90);
            }
        }
        static void Parking()
        {
            ParkingLot("CivicParking",new Vector3(0,0,-56),0);
            ParkingLot("EastParking",new Vector3(72,0,-56),0);
            ParkingLot("WestParking",new Vector3(-127,0,-36),90);
        }
        static void ParkingLot(string name,Vector3 position,float yaw)
        {
            var parent=CityPrefabFactory.Node(name,Group("Parking",Root("Roads"))).transform;parent.position=position;parent.rotation=Quaternion.Euler(0,yaw,0);
            var asphalt=CityAssetCatalog.Material("ParkingAsphalt",new Color(.22f,.25f,.27f));
            CityPrefabFactory.Box("ParkingSurface",parent,new Vector3(0,.10f,0),new Vector3(23,.2f,12),asphalt);
            for(int i=0;i<8;i++) CityPrefabFactory.Instance("Roads","ParkingBay",parent,new Vector3(-9.45f+i*2.7f,.205f,2.5f));
            CityPrefabFactory.Box("AccessLane",parent,new Vector3(0,.06f,-11),new Vector3(6,.12f,10),asphalt);
        }

        [MenuItem("Tools/City Lab/3 Dress District")]
        public static void DressMenu() => Queue(() =>
        {
            RequireCity();if(Root("Vegetation").childCount>0) throw new InvalidOperationException("Decoration already exists.");
            Dress();CityAssetCatalog.Static(Root("StreetProps").gameObject);CityAssetCatalog.Static(Root("Vegetation").gameObject);CityAssetCatalog.Static(Root("TrafficInfrastructure").gameObject);
            CityFinishing.Align();CityFinishing.GroundProps();
            Save("Final");
        });
        static void Dress()
        {
            int tree=0;
            Action<float,float> plant=(x,z)=>{var go=CityPrefabFactory.Instance("Vegetation",tree%3==0?"TreeLarge":"TreeSmall",Root("Vegetation"),new Vector3(x,.08f,z),(tree*47)%360);go.name="Tree_"+(++tree).ToString("000");};
            // Forty perimeter trees, clear of the northern railway reserve and western parking entrance.
            for(int i=0;i<14;i++){plant(-117+i*18,-94);plant(-117+i*18,86);}
            foreach(float x in new[]{-127f,127f}) foreach(float z in new[]{-76f,-58f,-10f,12f,34f,58f}) plant(x,z);
            foreach(float cx in new[]{-72f,0f,72f}) foreach(float cz in new[]{-36f,36f})
            {
                foreach(float x in new[]{-27.4f,27.4f}) foreach(float z in new[]{-8.5f,8.5f}) plant(cx+x,cz+z);
                plant(cx-8.5f,cz-27.4f);plant(cx+8.5f,cz+27.4f);
            }
            foreach(float x in new[]{-22f,-12f,12f,22f}) foreach(float z in new[]{-23f,-9f,9f}) plant(x,36+z);
            foreach(float x in new[]{-15f,-7f,7f,15f}) foreach(float z in new[]{-21f,22f}) plant(x,36+z);
            foreach(float x in new[]{-9f,9f}) foreach(float z in new[]{-9f,9f}) plant(x,36+z);
            // 100 trees total.
            var props=Root("StreetProps");
            for(int i=0;i<12;i++)
            {
                bool park=i<8;float x=park?(i%2==0?-5:5):(-10+(i-8)*6.5f);
                float z=park?(14+(i/2)*13):-38;
                CityPrefabFactory.Instance("Props","Bench",props,new Vector3(x,.24f,z),park?(x<0?90:270):0);
            }
            int lamps=0;
            foreach(float z in new[]{-72f,0f,72f}) foreach(float x in new[]{-90f,-54f,-18f,18f,54f,90f})
                CityPrefabFactory.Instance("Props","StreetLight",props,new Vector3(x,.24f,z+(z==72?-5.6f:5.6f)),z==72?180:0).name="Lamp_"+(++lamps);
            foreach(float x in new[]{-108f,-36f,36f,108f}) foreach(float z in new[]{-54f,-18f,18f,54f})
                CityPrefabFactory.Instance("Props","StreetLight",props,new Vector3(x+(x==108?-5.6f:5.6f),.24f,z),x==108?270:90).name="Lamp_"+(++lamps);
            foreach(float x in new[]{-7f,7f}) foreach(float z in new[]{18f,36f,54f})
                CityPrefabFactory.Instance("Props","StreetLight",props,new Vector3(x,.08f,z),x<0?90:270).name="Lamp_"+(++lamps);
            foreach(float x in new[]{-36f,36f}) foreach(float sx in new[]{-1f,1f}) foreach(float sz in new[]{-1f,1f})
                CityPrefabFactory.Instance("Props","TrafficSignal",Group("Signals",Root("TrafficInfrastructure")),new Vector3(x+sx*5.5f,.24f,sz*5.5f),sx==sz?0:180);
            foreach(float x in new[]{-108f,108f}) foreach(float z in new[]{0f})
                CityPrefabFactory.Instance("Props","StopSign",Group("Signs",Root("TrafficInfrastructure")),new Vector3(x+(x<0?7:-7),.24f,z+5.5f),x<0?90:270);
            foreach(float x in new[]{-36f,36f}) foreach(float z in new[]{-72f,72f})
                CityPrefabFactory.Instance("Props","StreetSign",Group("Signs",Root("TrafficInfrastructure")),new Vector3(x+6.7f,.24f,z+(z<0?6.7f:-6.7f)));
            foreach(float z in new[]{16f,28f}) CityPrefabFactory.Instance("Props","Container",props,new Vector3(61,.08f,z),90);
            foreach(var p in new[]{new Vector3(-30,.24f,-30),new Vector3(31,.24f,-56),new Vector3(98,.24f,59)}) CityPrefabFactory.Instance("Props","Dumpster",props,p);
            // Short garden boundaries sit inside their lots; intersections of pedestrian paths remain open.
            foreach(float cx in new[]{-72f}) foreach(float cz in new[]{-36f,36f})
            foreach(float x in new[]{-21f,-7f,7f,21f}) foreach(float z in new[]{-27f,27f})
                CityPrefabFactory.Instance("Props","Fence",props,new Vector3(cx+x,.08f,cz+z));
        }
    }
}
