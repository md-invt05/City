using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Editor-only asset preparation. Does not implement any laboratory gameplay.
public static class LabAssetPreparation
{
    static readonly string[] Folders = { "Art/City", "Art/Roads", "Art/Vehicles", "Art/Characters", "Art/Interior", "Art/Construction", "Materials", "Prefabs", "Scripts", "Scenes", "_SourceArchives", "Documentation" };
    static readonly string[,] Packs = {
        { "kenney_building-kit", "City/BuildingKit" },
        { "kenney_car-kit", "Vehicles/CarKit" },
        { "kenney_city-kit-industrial_2.0", "City/Industrial" },
        { "kenney_city-kit-roads", "Roads/CityRoads" },
        { "kenney_city-kit-suburban_20", "City/Suburban" },
        { "kenney_modular-buildings", "City/ModularBuildings" },
        { "building-crane-low-poly", "Construction/Crane" }
    };

    static void Folder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        Folder(Path.GetDirectoryName(path).Replace('\\', '/'));
        AssetDatabase.CreateFolder(Path.GetDirectoryName(path).Replace('\\', '/'), Path.GetFileName(path));
    }

    static void Move(string from, string to)
    {
        if (!File.Exists(from) && !Directory.Exists(from)) return;
        if (File.Exists(to) || Directory.Exists(to)) throw new IOException("Destination exists: " + to);
        Folder(Path.GetDirectoryName(to).Replace('\\', '/'));
        string error = AssetDatabase.MoveAsset(from, to);
        if (!string.IsNullOrEmpty(error)) throw new IOException(error);
    }

    [MenuItem("Tools/Lab Preparation/1 Organize and Import")]
    public static void Prepare()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
        foreach (string f in Folders) Folder("Assets/" + f);
        Move("Assets/DIABULUSKIRA", "Assets/Art/Interior/DIABULUSKIRA");
        Move("Assets/Hodaart", "Assets/Art/Characters/Hodaart");
        Move("Assets/Polyeler", "Assets/Art/Vehicles/Polyeler");
        foreach (string f in Directory.GetFiles("Assets", "*.glb")) Move(f.Replace('\\','/'), "Assets/Art/Construction/Demolition/" + Path.GetFileName(f));
        foreach (string f in Directory.GetFiles("Assets", "demolition*.md")) Move(f.Replace('\\','/'), "Assets/Art/Construction/Demolition/" + Path.GetFileName(f));
        for (int i = 0; i < Packs.GetLength(0); i++)
        {
            string name = Packs[i, 0];
            Move("Assets/" + name + ".zip", "Assets/_SourceArchives/" + name + ".zip");
            string archive = "Assets/_SourceArchives/" + name + ".zip";
            string root = Path.GetFullPath("SourceAssets/Extracted/" + name) + Path.DirectorySeparatorChar;
            Directory.CreateDirectory(root);
            using (var zip = ZipFile.OpenRead(archive))
            foreach (var entry in zip.Entries)
            {
                string target = Path.GetFullPath(Path.Combine(root, entry.FullName));
                if (!target.StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new IOException("Unsafe archive path");
                if (string.IsNullOrEmpty(entry.Name)) { Directory.CreateDirectory(target); continue; }
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                if (!File.Exists(target)) entry.ExtractToFile(target);
                string relative = null;
                if (entry.FullName.StartsWith("Models/FBX format/")) relative = "Models/" + entry.FullName.Substring("Models/FBX format/".Length);
                if (entry.FullName == "License.txt") relative = "License.txt";
                if (name == "building-crane-low-poly") relative = entry.FullName;
                if (relative == null) continue;
                string dest = "Assets/Art/" + Packs[i, 1] + "/" + relative;
                Directory.CreateDirectory(Path.GetDirectoryName(dest));
                if (!File.Exists(dest)) File.Copy(target, dest);
            }
        }
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        AssetDatabase.SaveAssets();
        Debug.Log("LAB_PREP: organization and archive import completed.");
    }

    [MenuItem("Tools/Lab Preparation/2 Prepare Materials")]
    public static void Materials()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!shader) throw new InvalidOperationException("URP Lit shader unavailable");
        foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/Art" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.EndsWith(".mat")) continue;
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat.shader && (mat.shader.name == "Standard" || mat.shader.name == "Standard (Specular setup)"))
            {
                string backup = "SourceAssets/OriginalMaterials/" + path.Substring("Assets/".Length);
                Directory.CreateDirectory(Path.GetDirectoryName(backup));
                if (!File.Exists(backup)) File.Copy(path, backup);
                new UnityEditor.Rendering.Universal.StandardUpgrader(mat.shader.name).Upgrade(mat, UnityEditor.Rendering.MaterialUpgrader.UpgradeFlags.None);
                EditorUtility.SetDirty(mat);
            }
        }
        foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { "Assets/Art" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!(AssetImporter.GetAtPath(path) is ModelImporter importer)) continue;
            bool kenney = path.Contains("/Models/") && !path.Contains("/Hodaart/");
            bool crane = path.Contains("/Crane/");
            if (!kenney && !crane) continue;
            string packRoot = kenney ? path.Substring(0, path.IndexOf("/Models/", StringComparison.Ordinal)) : "Assets/Art/Construction/Crane";
            string materialFolder = "Assets/Materials/" + packRoot.Substring("Assets/Art/".Length);
            Folder(materialFolder);
            Texture texture = AssetDatabase.LoadAssetAtPath<Texture>(kenney ? packRoot + "/Models/Textures/colormap.png" : packRoot + "/textures/grua_TXTR.jpeg");
            var sources = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>()
                .Select(m => new AssetImporter.SourceAssetIdentifier(m))
                .Concat(importer.GetExternalObjectMap().Keys.Where(k => k.type == typeof(Material)))
                .Distinct().ToArray();
            foreach (var source in sources)
            {
                string safe = string.Concat(source.name.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
                string matPath = materialFolder + "/" + safe + ".mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (!mat)
                {
                    mat = new Material(shader) { name = source.name };
                    mat.SetTexture("_BaseMap", texture);
                    mat.SetFloat("_Smoothness", 0.25f);
                    AssetDatabase.CreateAsset(mat, matPath);
                }
                importer.AddRemap(source, mat);
            }
            importer.SaveAndReimport();
        }
        AssetDatabase.SaveAssets();
        Debug.Log("LAB_PREP: model materials prepared.");
    }

    [MenuItem("Tools/Lab Preparation/3 Audit and Save")]
    public static void Audit()
    {
        var report = new StringBuilder("# Unity asset audit\n\n");
        report.AppendLine("Unity: " + Application.unityVersion);
        report.AppendLine("Active scene: " + EditorSceneManager.GetActiveScene().path);
        int issues = 0, models = 0, prefabs = 0, materials = 0;
        foreach (string path in AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/Art/") || p.StartsWith("Assets/Materials/")))
        {
            var main = AssetDatabase.LoadMainAssetAtPath(path);
            if (path.EndsWith(".mat"))
            {
                materials++;
                var m = main as Material;
                if (!m || !m.shader || !m.shader.isSupported || m.shader.name.Contains("InternalErrorShader")) { report.AppendLine("ERROR material: " + path); issues++; }
                else if (!m.shader.name.StartsWith("Universal Render Pipeline/") && !m.shader.name.StartsWith("Shader Graphs/") && !m.shader.name.StartsWith("Skybox/")) report.AppendLine("REVIEW shader " + m.shader.name + ": " + path);
            }
            bool model = path.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".glb", StringComparison.OrdinalIgnoreCase);
            bool prefab = path.EndsWith(".prefab");
            if (!model && !prefab) continue;
            if (model) models++; else prefabs++;
            var go = main as GameObject;
            if (!go) { report.AppendLine("ERROR not imported as GameObject: " + path); issues++; continue; }
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
            {
                int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                if (missing > 0) { report.AppendLine("ERROR missing scripts: " + path + " / " + t.name); issues += missing; }
                foreach (var r in t.GetComponents<Renderer>())
                foreach (var m in r.sharedMaterials)
                {
                    if (!m || !m.shader || !m.shader.isSupported || m.shader.name.Contains("InternalErrorShader")) { report.AppendLine("ERROR renderer material: " + path + " / " + t.name); issues++; }
                    else if (m.shader.name == "Standard" || m.shader.name == "Standard (Specular setup)" || m.shader.name == "Autodesk Interactive") { report.AppendLine("REVIEW renderer shader " + m.shader.name + ": " + path + " / " + m.name); }
                }
                var filter = t.GetComponent<MeshFilter>();
                if (filter && !filter.sharedMesh) { report.AppendLine("ERROR missing mesh: " + path + " / " + t.name); issues++; }
            }
            report.AppendLine("OK asset: " + path + " | renderers=" + go.GetComponentsInChildren<Renderer>(true).Length + " | animations=" + AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Count());
        }
        foreach (string scenePath in AssetDatabase.FindAssets("t:Scene", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath))
        {
            var scene = EditorSceneManager.OpenPreviewScene(scenePath);
            try
            {
                int sceneIssues = 0;
                foreach (var root in scene.GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    sceneIssues += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                    if (PrefabUtility.GetPrefabInstanceStatus(t.gameObject) == PrefabInstanceStatus.MissingAsset) sceneIssues++;
                    foreach (var r in t.GetComponents<Renderer>())
                    foreach (var m in r.sharedMaterials)
                        if (!m || !m.shader || !m.shader.isSupported || m.shader.name.Contains("InternalErrorShader")) sceneIssues++;
                }
                issues += sceneIssues;
                report.AppendLine($"SCENE: {scenePath} | missing scripts/prefabs/materials={sceneIssues}");
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
        report.AppendLine($"\nModels: {models}; prefabs: {prefabs}; material assets: {materials}; errors: {issues}");
        Directory.CreateDirectory("Documentation");
        File.WriteAllText("Documentation/AssetAudit.md", report.ToString());
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveOpenScenes();
        Debug.Log($"LAB_PREP_AUDIT: models={models}, prefabs={prefabs}, materials={materials}, errors={issues}. See Documentation/AssetAudit.md");
    }

    [MenuItem("Tools/Lab Preparation/4 Name Construction Assets")]
    public static void NameConstructionAssets()
    {
        Move("Assets/Art/Construction/Demolition/model.glb", "Assets/Art/Construction/Demolition/TrackedBulldozer.glb");
        Move("Assets/Art/Construction/Demolition/model (1).glb", "Assets/Art/Construction/Demolition/HighReachDemolitionExcavator.glb");
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Tools/Lab Preparation/5 Upgrade Furniture Materials")]
    public static void UpgradeFurniture()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/Art/Interior" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.EndsWith(".mat")) continue;
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat.shader.name != "Autodesk Interactive") continue;
            string backup = "SourceAssets/OriginalMaterials/" + path.Substring("Assets/".Length);
            Directory.CreateDirectory(Path.GetDirectoryName(backup));
            if (!File.Exists(backup)) File.Copy(path, backup);
            new UnityEditor.Rendering.Universal.AutodeskInteractiveUpgrader(mat.shader.name).Upgrade(mat, UnityEditor.Rendering.MaterialUpgrader.UpgradeFlags.None);
            EditorUtility.SetDirty(mat);
        }
        var glass = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/City/BuildingKit/glass.mat");
        if (glass)
        {
            glass.SetFloat("_Surface", 1);
            glass.SetColor("_BaseColor", new Color(1, 1, 1, 0.35f));
            glass.SetFloat("_Smoothness", 0.8f);
            glass.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            glass.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            glass.SetFloat("_ZWrite", 0);
            glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            glass.SetOverrideTag("RenderType", "Transparent");
            glass.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            glass.SetShaderPassEnabled("ShadowCaster", false);
            EditorUtility.SetDirty(glass);
        }
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Tools/Lab Preparation/6 Render Asset Previews")]
    public static void RenderPreviews()
    {
        string[] paths = {
            "Assets/Art/City/Suburban/Models/building-type-a.fbx",
            "Assets/Art/Roads/CityRoads/Models/traffic-light.fbx",
            "Assets/Art/Vehicles/CarKit/Models/truck.fbx",
            "Assets/Art/Vehicles/Polyeler/Simple Train Pack/Prefabs/Train/Train_Type A.prefab",
            "Assets/Art/Characters/Hodaart/HodaartLowPolyCharacterCollection3/Prefabs/Character 01.prefab",
            "Assets/Art/Interior/DIABULUSKIRA/Prefabs/Wardrobe.prefab",
            "Assets/Art/Construction/Crane/source/grua_sketchfab.fbx",
            "Assets/Art/Construction/Demolition/TrackedBulldozer.glb",
            "Assets/Art/Construction/Demolition/HighReachDemolitionExcavator.glb"
        };
        const int size = 320;
        var sheet = new Texture2D(size * 3, size * 3, TextureFormat.RGB24, false);
        var dimensions = new StringBuilder("# Preview bounds (Unity units)\n\n");
        for (int i = 0; i < paths.Length; i++)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(paths[i]);
            if (!asset) throw new IOException("Preview asset missing: " + paths[i]);
            var preview = new PreviewRenderUtility();
            try
            {
                var instance = preview.InstantiatePrefabInScene(asset);
                foreach (var behaviour in instance.GetComponentsInChildren<MonoBehaviour>(true)) if (behaviour) behaviour.enabled = false;
                var renderers = instance.GetComponentsInChildren<Renderer>();
                Bounds bounds = default;
                bool first = true;
                foreach (var r in renderers)
                {
                    Mesh mesh = r is SkinnedMeshRenderer skinned ? skinned.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
                    if (!mesh) continue;
                    for (int corner = 0; corner < 8; corner++)
                    {
                        var b = mesh.bounds;
                        var point = r.transform.TransformPoint(b.center + Vector3.Scale(b.extents, new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1)));
                        if (first) { bounds = new Bounds(point, Vector3.zero); first = false; }
                        else bounds.Encapsulate(point);
                    }
                }
                dimensions.AppendLine(paths[i] + " size=" + bounds.size.ToString("F3") + " center=" + bounds.center.ToString("F3"));
                preview.camera.backgroundColor = new Color(0.13f, 0.16f, 0.2f);
                preview.camera.clearFlags = CameraClearFlags.SolidColor;
                preview.cameraFieldOfView = 35;
                preview.camera.fieldOfView = 35;
                preview.camera.orthographic = true;
                float radius = Mathf.Max(0.001f, bounds.extents.magnitude);
                preview.camera.orthographicSize = radius * 1.1f;
                preview.camera.transform.position = bounds.center + new Vector3(1, 0.65f, -1).normalized * radius * 3.8f;
                preview.camera.transform.LookAt(bounds.center);
                preview.camera.nearClipPlane = radius * 0.01f;
                preview.camera.farClipPlane = radius * 12;
                preview.lights[0].intensity = 1.5f;
                preview.lights[0].transform.rotation = Quaternion.Euler(40, 30, 0);
                preview.lights[1].intensity = 0.8f;
                preview.ambientColor = Color.gray;
                preview.BeginPreview(new Rect(0, 0, size, size), GUIStyle.none);
                preview.Render(true);
                var rendered = preview.EndPreview();
                var previous = RenderTexture.active;
                var resized = RenderTexture.GetTemporary(size, size, 0);
                try
                {
                    Graphics.Blit(rendered, resized);
                    RenderTexture.active = resized;
                    sheet.ReadPixels(new Rect(0, 0, size, size), (i % 3) * size, (2 - i / 3) * size);
                }
                finally { RenderTexture.active = previous; RenderTexture.ReleaseTemporary(resized); }
            }
            finally { preview.Cleanup(); }
        }
        try
        {
            sheet.Apply();
            Directory.CreateDirectory("Documentation");
            File.WriteAllBytes("Documentation/AssetPreviews.png", sheet.EncodeToPNG());
            File.WriteAllText("Documentation/AssetDimensions.md", dimensions.ToString());
        }
        finally { UnityEngine.Object.DestroyImmediate(sheet); }
    }

    [MenuItem("Tools/Lab Preparation/7 Repair Legacy Train Demo")]
    public static void RepairTrainDemo()
    {
        const string path = "Assets/Art/Vehicles/Polyeler/Simple Train Pack/DemoScene/Simple Train Pack_Demo.unity";
        const string backup = "SourceAssets/OriginalScenes/Simple Train Pack_Demo.unity";
        Directory.CreateDirectory(Path.GetDirectoryName(backup));
        if (!File.Exists(backup)) File.Copy(path, backup);
        var active = EditorSceneManager.GetActiveScene();
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            int removed = 0;
            foreach (var root in scene.GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                if (missing == 0) continue;
                if (t.name != "postprocessing" && t.name != "Main Camera") throw new InvalidOperationException("Unexpected missing component: " + t.name);
                removed += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("LAB_PREP: removed " + removed + " unavailable legacy postprocessing components from train demo; original scene backed up.");
        }
        finally
        {
            EditorSceneManager.CloseScene(scene, true);
            EditorSceneManager.SetActiveScene(active);
        }
        Move("Assets/Art/Vehicles/Polyeler/Simple Train Pack/DemoScene/Simple Train Pack_Demo_Profiles/postprocessing Profile.asset", "Assets/_SourceArchives/TrainLegacyPostprocessing.asset.txt");
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Tools/Lab Preparation/8 Normalize Crane Import Scale")]
    public static void NormalizeCrane()
    {
        const string path = "Assets/Art/Construction/Crane/source/grua_sketchfab.fbx";
        const string backup = "SourceAssets/OriginalImportSettings/grua_sketchfab.fbx.meta";
        Directory.CreateDirectory(Path.GetDirectoryName(backup));
        if (!File.Exists(backup)) File.Copy(path + ".meta", backup);
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        importer.globalScale = 1000f;
        importer.SaveAndReimport();
        AssetDatabase.SaveAssets();
    }
}
