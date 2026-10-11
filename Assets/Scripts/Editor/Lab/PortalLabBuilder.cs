using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using CityLab.Lab;

namespace CityLab.Editor
{
    public static class PortalLabBuilder
    {
        public const string CityPath = "Assets/Scenes/MainCity.unity";
        public const string LabPath = "Assets/Scenes/LabInterior.unity";
        public const string Prefabs = "Assets/Prefabs/PortalLab";
        public static readonly Vector3 Offset = new Vector3(1000, 0, 0);
        public static GameObject Node(string name, Transform parent = null) => CityPrefabFactory.Node(name, parent);
        public static Material Material(string name, Color color, bool emissive = false)
        {
            string folder = "Assets/Materials/Lab"; CityAssetCatalog.Folder(folder);
            string path = folder + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path); if (material) return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name, enableInstancing = true };
            material.SetColor("_BaseColor", color);
            if (emissive) { material.EnableKeyword("_EMISSION"); material.SetColor("_EmissionColor", color * 2); }
            AssetDatabase.CreateAsset(material, path); return material;
        }
        public static GameObject Box(string name, Transform parent, Vector3 center, Vector3 size, Material material, bool collider = true)
            => CityPrefabFactory.Box(name, parent, center, size, material, collider);
        public static GameObject SavePrefab(GameObject root, string name)
        {
            CityAssetCatalog.Folder(Prefabs); string path = Prefabs + "/" + name + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path)) throw new InvalidOperationException("Prefab already exists: " + path);
            var result = PrefabUtility.SaveAsPrefabAsset(root, path); UnityEngine.Object.DestroyImmediate(root); return result;
        }
        public static void SaveStage(string stage)
        {
            EditorSceneManager.SaveOpenScenes(); AssetDatabase.SaveAssets();
            CityAssetCatalog.Folder("Assets/Scenes/Backups");
            var lab = SceneManager.GetSceneByPath(LabPath);
            if (lab.isLoaded) EditorSceneManager.SaveScene(lab, "Assets/Scenes/Backups/P08_09_" + stage + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".unity", true);
        }
        public static Scene OpenLab()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode first");
            var lab = SceneManager.GetSceneByPath(LabPath);
            if (!lab.isLoaded) lab = EditorSceneManager.OpenScene(LabPath, OpenSceneMode.Additive);
            SceneManager.SetActiveScene(lab); return lab;
        }
        static void ConfigurePlayer(GameObject player)
        {
            if (!player.GetComponent<PlayerPickup>()) player.AddComponent<PlayerPickup>();
            if (!player.GetComponent<PlayerInteraction>()) player.AddComponent<PlayerInteraction>();
            if (!player.GetComponent<InteractionHUD>()) player.AddComponent<InteractionHUD>();
        }
        [MenuItem("Tools/Portal Lab/1 Create Shell and Portals")]
        public static void CreateShell()
        {
            if (EditorApplication.isPlaying || SceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("Save scene and exit Play Mode");
            if (File.Exists(LabPath)) throw new InvalidOperationException("Lab exists; refusing overwrite");
            if (!File.Exists(CityPath))
            {
                string error = AssetDatabase.MoveAsset("Assets/Scenes/P06_07_DynamicCity.unity", CityPath);
                if (!string.IsNullOrEmpty(error)) throw new InvalidOperationException(error);
            }
            var city = EditorSceneManager.OpenScene(CityPath, OpenSceneMode.Single);
            var player = UnityEngine.Object.FindFirstObjectByType<FirstPersonMotor>().gameObject;
            ConfigurePlayer(player);
            var playerTemplate = UnityEngine.Object.Instantiate(player); playerTemplate.name = "InteractivePlayer";
            playerTemplate.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var playerPrefab = SavePrefab(playerTemplate, "InteractivePlayer");
            var cityRoot = Node("PortalCitySession"); var scope = cityRoot.AddComponent<SceneActivityScope>();
            scope.skybox = RenderSettings.skybox; scope.sun = RenderSettings.sun; scope.ambientMode = RenderSettings.ambientMode;
            scope.ambientSky = RenderSettings.ambientSkyColor; scope.ambientEquator = RenderSettings.ambientEquatorColor; scope.ambientGround = RenderSettings.ambientGroundColor;
            scope.fog = RenderSettings.fog; scope.fogColor = RenderSettings.fogColor; scope.fogStart = RenderSettings.fogStartDistance; scope.fogEnd = RenderSettings.fogEndDistance;
            scope.arrival = Node("CityReturnPoint", cityRoot.transform).transform; scope.arrival.SetPositionAndRotation(new Vector3(10, .29f, -35.5f), Quaternion.Euler(0,180,0));
            var cityBootstrap = cityRoot.AddComponent<PlayerSessionBootstrap>(); cityBootstrap.playerPrefab = playerPrefab; cityBootstrap.scope = scope;
            var portalPrefab = CreatePortalPrefab();
            var cityPortal = (GameObject)PrefabUtility.InstantiatePrefab(portalPrefab, cityRoot.transform);
            cityPortal.name = "Portal_ToLaboratory"; cityPortal.transform.position = new Vector3(10,.24f,-32); cityPortal.GetComponent<PortalController>().destinationScene = "LabInterior";
            EditorSceneManager.MarkSceneDirty(city); EditorSceneManager.SaveScene(city);

            var lab = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(lab);
            var root = Node("Laboratory"); root.transform.position = Offset;
            var labScope = root.AddComponent<SceneActivityScope>(); labScope.isLaboratory = true; labScope.ambientMode = AmbientMode.Flat; labScope.ambientSky = new Color(.018f,.025f,.04f);
            labScope.arrival = Node("LabSpawnPoint",root.transform).transform; labScope.arrival.localPosition = new Vector3(-10,.05f,-6);
            var bootstrap = root.AddComponent<PlayerSessionBootstrap>(); bootstrap.playerPrefab = playerPrefab; bootstrap.scope = labScope;
            var shell = Node("Shell",root.transform).transform;
            var floor = Material("Floor",new Color(.28f,.34f,.38f)); var wall = Material("Wall",new Color(.72f,.78f,.8f));
            Box("Floor",shell,new Vector3(0,-.15f,0),new Vector3(28,.3f,22),floor);
            Box("Ceiling",shell,new Vector3(0,4.35f,0),new Vector3(28,.3f,22),wall);
            Box("SouthWall",shell,new Vector3(0,2.1f,-11),new Vector3(28,4.2f,.25f),wall);
            foreach(float x in new[]{-14f,14f}) Box("SideWall",shell,new Vector3(x,2.1f,0),new Vector3(.25f,4.2f,22),wall);
            for(int i=0;i<7;i++)
            {
                var visual=Node("WindowModule_"+i,shell);
                var model=(GameObject)PrefabUtility.InstantiatePrefab(CityAssetCatalog.Required<GameObject>("Assets/Art/City/BuildingKit/Models/wall-window-wide-square.fbx"),visual.transform);
                var b=CityAssetCatalog.Bounds(visual.transform);var scale=new Vector3(4/b.size.x,4.2f/b.size.y,.25f/b.size.z);
                model.transform.localScale=Vector3.Scale(model.transform.localScale,scale);model.transform.localPosition=-Vector3.Scale(new Vector3(b.center.x,b.min.y,b.center.z),scale);
                visual.transform.localPosition=new Vector3(-12+i*4,0,11);visual.transform.localRotation=Quaternion.Euler(0,180,0);
                var collider=visual.AddComponent<BoxCollider>();collider.center=new Vector3(0,2.1f,0);collider.size=new Vector3(4,4.2f,.25f);
            }
            // Neutral backdrop outside windows, not a second city.
            Box("ExteriorBackdrop",root.transform,new Vector3(0,1.8f,15),new Vector3(40,12,.2f),Material("WindowBackdrop",new Color(.15f,.24f,.32f)),false);
            var labPortal=(GameObject)PrefabUtility.InstantiatePrefab(portalPrefab,root.transform);labPortal.name="Portal_ToCity";labPortal.transform.localPosition=new Vector3(-10,0,-9);labPortal.GetComponent<PortalController>().destinationScene="MainCity";
            var lights=Node("Lighting",root.transform);
            foreach(float x in new[]{-8f,0f,8f})foreach(float z in new[]{-5f,5f})
            {
                var go=Node("MainLight",lights.transform);go.transform.localPosition=new Vector3(x,3.8f,z);
                var light=go.AddComponent<Light>();light.type=LightType.Point;light.range=15;light.intensity=4;light.color=new Color(.82f,.91f,1);light.shadows=LightShadows.None;
                Box("CeilingPanel",lights.transform,new Vector3(x,4.12f,z),new Vector3(2,.06f,1),Material("PanelOn",new Color(.8f,.92f,1),true),false);
            }
            var emergency=Node("EmergencyLight",root.transform);emergency.transform.localPosition=new Vector3(-10,2.5f,-7);var e=emergency.AddComponent<Light>();e.type=LightType.Point;e.range=12;e.intensity=.5f;e.color=new Color(.2f,.5f,1);
            labScope.ApplyEnvironment();EditorSceneManager.SaveScene(lab,LabPath);
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(CityPath,true),new EditorBuildSettingsScene(LabPath,true)}.Concat(EditorBuildSettings.scenes.Where(s=>s.path!=CityPath&&s.path!=LabPath&&s.path!="Assets/Scenes/P06_07_DynamicCity.unity")).ToArray();
            SaveStage("Shell");SceneManager.SetActiveScene(city);scope.ApplyEnvironment();
            Debug.Log("PORTAL_LAB: shell and paired portals saved; city renamed without duplication");
        }
        static GameObject CreatePortalPrefab()
        {
            var root=Node("Portal");var frame=Material("PortalFrame",new Color(.08f,.14f,.2f));var glow=Material("PortalGlow",new Color(.05f,.65f,1),true);
            foreach(float x in new[]{-1.35f,1.35f})Box("Pillar",root.transform,new Vector3(x,1.6f,0),new Vector3(.3f,3.2f,.4f),frame);
            Box("Lintel",root.transform,new Vector3(0,3.15f,0),new Vector3(3,.3f,.4f),frame);
            Box("PortalSurface",root.transform,new Vector3(0,1.4f,0),new Vector3(2.35f,2.8f,.04f),glow,false);
            var trigger=root.AddComponent<BoxCollider>();trigger.isTrigger=true;trigger.center=new Vector3(0,1.3f,0);trigger.size=new Vector3(2,2.6f,.8f);
            var body=root.AddComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;root.AddComponent<PortalController>();
            return SavePrefab(root,"Portal");
        }
    }
}
