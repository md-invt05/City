using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CityLab.Editor.Construction
{
    public static class ConstructionSiteBuilder
    {
        public const string Prefabs = "Assets/Prefabs/Construction";
        public static Material Material(string name, Color color)
        {
            const string folder = "Assets/Materials/Construction/P12";
            CityAssetCatalog.Folder(folder);
            var path = folder + "/" + name + ".mat";
            var result = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (result) return result;
            result = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name, enableInstancing = true };
            result.SetColor("_BaseColor", color);
            result.SetFloat("_Smoothness", .15f);
            AssetDatabase.CreateAsset(result, path);
            return result;
        }
        public static Transform Node(string name, Transform parent = null) => CityPrefabFactory.Node(name, parent).transform;
        public static GameObject Box(string name, Transform parent, Vector3 position, Vector3 size, Material material, bool collider = true)
            => CityPrefabFactory.Box(name, parent, position, size, material, collider);

        public static void Save(string checkpoint)
        {
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ConstructionPreparation.City)) throw new IOException("Cannot save MainCity.");
            string backup = "Assets/Scenes/Backups/P12_16_" + checkpoint + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".unity";
            if (!AssetDatabase.CopyAsset(ConstructionPreparation.City, backup)) throw new IOException("Cannot save construction checkpoint.");
            AssetDatabase.SaveAssets();
            Debug.Log("CONSTRUCTION_CHECKPOINT: " + checkpoint + ", " + backup);
        }

        [MenuItem("Tools/Construction/03 Build Site Shell")]
        public static void Build()
        {
            ConstructionPreparation.RequireEdit();
            if (EditorSceneManager.GetActiveScene().path != ConstructionPreparation.City) throw new InvalidOperationException("Open MainCity.");
            if (!File.Exists("Documentation/P12_16/Performance_Baseline.md")) throw new InvalidOperationException("Measure baseline first.");
            if (GameObject.Find("ConstructionSite")) throw new InvalidOperationException("Site already exists; refusing to overwrite manual changes.");
            var boundary = GameObject.Find("Environment/DistrictBoundary");
            var wall = boundary.GetComponentsInChildren<BoxCollider>().Single(c => c.transform.position.x > 138 && c.size.z * c.transform.lossyScale.z > 200);
            var root = Node("ConstructionSite");
            var ground = Node("GroundAndAccess", root);
            var gray = Material("Concrete", new Color(.5f, .52f, .53f));
            var soil = Material("CompactedEarth", new Color(.48f, .39f, .27f));
            var dark = Material("ServiceRoad", new Color(.24f, .26f, .28f));
            var yellow = Material("SafetyYellow", new Color(1, .7f, .06f));
            var blue = Material("SiteBlue", new Color(.15f, .36f, .49f));
            var white = Material("Marking", new Color(.87f, .86f, .78f));
            // Existing city ground ends at X=140. Only the connecting apron spans the gap.
            Box("SiteGround_120x110", ground, new Vector3(210, -.5f, 0), new Vector3(120, 1, 110), soil);
            Box("ConnectingApron", ground, new Vector3(145, -.5f, -34), new Vector3(10, 1, 16), soil);
            Box("AccessDrive_8m", ground, new Vector3(136, .025f, -36), new Vector3(44, .05f, 8), dark);
            Box("PedestrianAccess_2m", ground, new Vector3(139, .06f, -29), new Vector3(50, .12f, 2), gray);
            Box("MainDrive_8m", ground, new Vector3(198, .025f, 0), new Vector3(8, .05f, 100), dark);
            Box("GateToMainDrive", ground, new Vector3(176, .025f, -36), new Vector3(36, .05f, 8), dark);
            Box("CrossDrive", ground, new Vector3(220, .025f, 0), new Vector3(36, .05f, 8), dark);
            Box("TruckTurningArea_28x28", ground, new Vector3(235, .025f, -34), new Vector3(28, .05f, 28), dark);
            // Split only the eastern boundary segment; the checkpoint retains the original wall.
            var wallMaterial = wall.GetComponent<Renderer>().sharedMaterial;
            wall.transform.position = new Vector3(139, .5f, 41);
            wall.transform.localScale = new Vector3(.5f, 1, 138);
            Box("BoundaryWall_SouthOfConstructionAccess", boundary.transform, new Vector3(139, .5f, -76), new Vector3(.5f, 1, 68), wallMaterial);
            var fences = Node("Fences", root);
            Fence(fences, new Vector3(150, 0, -55), new Vector3(270, 0, -55), yellow, gray);
            Fence(fences, new Vector3(270, 0, -55), new Vector3(270, 0, 55), yellow, gray);
            Fence(fences, new Vector3(270, 0, 55), new Vector3(150, 0, 55), yellow, gray);
            Fence(fences, new Vector3(150, 0, 55), new Vector3(150, 0, -27), yellow, gray);
            Fence(fences, new Vector3(150, 0, -31), new Vector3(150, 0, -32), yellow, gray);
            Fence(fences, new Vector3(150, 0, -40), new Vector3(150, 0, -55), yellow, gray);
            var zones = Node("WorkZones", root);
            Zone(zones, "ExcavatorLoading", new Vector3(175, .06f, 26), new Vector2(34, 36), yellow);
            Zone(zones, "BulldozerStrip", new Vector3(175, .06f, -12), new Vector2(14, 30), yellow);
            Zone(zones, "CraneCargoStorage", new Vector3(235, .06f, 7), new Vector2(16, 10), yellow);
            Zone(zones, "TruckTurning", new Vector3(235, .06f, -34), new Vector2(28, 28), white);
            var foundation = Node("FoundationAndFrame", root);
            Box("Foundation", foundation, new Vector3(250, .2f, 32), new Vector3(18, .4f, 16), gray);
            foreach (float x in new[] { 242f, 250f, 258f })
                foreach (float z in new[] { 25f, 39f }) Box("Column", foundation, new Vector3(x, 2.3f, z), new Vector3(.45f, 4, .45f), gray);
            foreach (float z in new[] { 25f, 39f }) Box("Beam", foundation, new Vector3(250, 4.5f, z), new Vector3(16.5f, .4f, .4f), gray);
            var amenities = Node("SiteAmenities", root);
            ExistingModel("SiteCabin", CityAssetCatalog.Industrial + "building-a.fbx", amenities, new Vector3(158, 0, -48), 5, 3, gray);
            ExistingModel("StorageContainer", CityAssetCatalog.Industrial + "shipping-container-c.fbx", amenities, new Vector3(258, 0, -10), 6, 2.7f, blue);
            Sign(amenities, new Vector3(151, 0, -25), "CONSTRUCTION\nSITE VEHICLES ONLY\n5 m/s MAX", yellow);
            Sign(amenities, new Vector3(170, 0, -47), "PEDESTRIAN ACCESS\nKEEP CLEAR OF MACHINERY", yellow);
            var reserves = Node("MachineAnchors", root);
            Anchor(reserves, "Excavator", new Vector3(172, 0, 27));
            Anchor(reserves, "Truck", new Vector3(184, 0, 20));
            Anchor(reserves, "Bulldozer", new Vector3(175, 0, -22));
            Anchor(reserves, "TowerCrane", new Vector3(238, 0, 20));
            CityAssetCatalog.Static(ground.gameObject);
            CityAssetCatalog.Static(fences.gameObject);
            CityAssetCatalog.Static(zones.gameObject);
            CityAssetCatalog.Static(foundation.gameObject);
            CityAssetCatalog.Static(amenities.gameObject);
            Save("SiteShell");
            if (SceneView.lastActiveSceneView) SceneView.lastActiveSceneView.LookAt(new Vector3(210, 0, 0), Quaternion.Euler(48, 45, 0), 100);
        }
        static void Anchor(Transform parent, string name, Vector3 point) => Node(name, parent).position = point;
        static void Zone(Transform parent, string name, Vector3 center, Vector2 size, Material material)
        {
            var group = Node(name, parent);
            foreach (float x in new[] { -size.x / 2, size.x / 2 }) Box("ZoneLine", group, center + new Vector3(x, 0, 0), new Vector3(.15f, .015f, size.y), material, false);
            foreach (float z in new[] { -size.y / 2, size.y / 2 }) Box("ZoneLine", group, center + new Vector3(0, 0, z), new Vector3(size.x, .015f, .15f), material, false);
        }
        static void Fence(Transform parent, Vector3 start, Vector3 end, Material accent, Material metal)
        {
            float length = Vector3.Distance(start, end);
            int count = Mathf.CeilToInt(length / 4);
            for (int i = 0; i < count; i++)
            {
                Vector3 a = Vector3.Lerp(start, end, (float)i / count), b = Vector3.Lerp(start, end, (float)(i + 1) / count);
                var segment = Node("FencePanel", parent);
                segment.position = (a + b) / 2;
                segment.rotation = Quaternion.LookRotation(b - a);
                Box("Panel", segment, new Vector3(0, 1.05f, 0), new Vector3(.12f, 2.1f, Vector3.Distance(a, b) - .1f), metal);
                Box("TopMarking", segment, new Vector3(0, 2.12f, 0), new Vector3(.15f, .1f, Vector3.Distance(a, b)), accent, false);
            }
        }
        static void Sign(Transform parent, Vector3 position, string label, Material material)
        {
            var sign = Node("SafetySign", parent); sign.position = position; sign.rotation = Quaternion.Euler(0, -90, 0);
            Box("Post", sign, new Vector3(0, 1, 0), new Vector3(.08f, 2, .08f), material);
            Box("Board", sign, new Vector3(0, 2, 0), new Vector3(2.8f, 1, .1f), material);
            var text = Node("Label", sign).gameObject.AddComponent<TextMesh>();
            text.transform.localPosition = new Vector3(0, 2, -.06f); text.transform.localRotation = Quaternion.Euler(0, 180, 0);
            text.text = label; text.anchor = TextAnchor.MiddleCenter; text.alignment = TextAlignment.Center;
            text.fontSize = 36; text.characterSize = .055f; text.color = Color.black;
        }
        static void ExistingModel(string name, string path, Transform parent, Vector3 position, float width, float maxHeight, Material fallback)
        {
            var node = Node(name, parent); var visual = Node("Visual", node);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(CityAssetCatalog.Required<GameObject>(path), visual);
            var b = CityAssetCatalog.Bounds(visual);
            float scale = Mathf.Min(width / b.size.x, maxHeight / b.size.y);
            model.transform.localScale *= scale;
            b = CityAssetCatalog.Bounds(visual);
            model.transform.localPosition -= new Vector3(b.center.x, b.min.y, b.center.z);
            b = CityAssetCatalog.Bounds(visual);
            foreach (var renderer in visual.GetComponentsInChildren<Renderer>())
                if (renderer.sharedMaterials.Any(m => !m)) renderer.sharedMaterial = fallback;
            CityPrefabFactory.Collider(node, "Collider", b.center, b.size);
            node.position = position;
        }
    }
}
