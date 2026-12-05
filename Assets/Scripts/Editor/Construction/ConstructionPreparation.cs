using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CityLab.Editor.Construction
{
    public static class ConstructionPreparation
    {
        public const string City = "Assets/Scenes/MainCity.unity";
        public const string Reports = "Documentation/P12_16";
        public const string Excavator = "Assets/Art/Construction/Excavator/Excavator.fbx";
        public const string Crane = "Assets/Art/Construction/TowerCrane/tower-crane.glb";
        public const string Dozer = "Assets/Art/Construction/Demolition/TrackedBulldozer.glb";
        public const string Truck = "Assets/Art/Vehicles/CarKit/Models/truck-flat.fbx";

        public static void RequireEdit()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Save manual scene changes before construction setup.");
        }

        [MenuItem("Tools/Construction/01 Prepare and Audit Models")]
        public static void Prepare()
        {
            RequireEdit();
            Directory.CreateDirectory(Reports);
            CityAssetCatalog.Folder("Assets/Scenes/Backups");
            const string backup = "Assets/Scenes/Backups/P12_16_BeforeConstruction.unity";
            if (!File.Exists(backup) && !AssetDatabase.CopyAsset(City, backup))
                throw new IOException("Cannot create pre-construction checkpoint.");
            MoveModel("Assets/Excavator.fbx", Excavator);
            MoveModel("Assets/tower-crane.glb", Crane);
            EditorSceneManager.OpenScene(City, OpenSceneMode.Single);
            var report = new StringBuilder("# Imported construction models\n\nBounds are Unity metres, before derived-prefab normalization.\n");
            foreach (var path in new[] { Truck, Excavator, Dozer, Crane }) Audit(path, report);
            File.WriteAllText(Reports + "/ModelAudit.md", report.ToString());
            AssetDatabase.SaveAssets();
            Debug.Log("CONSTRUCTION_PREPARATION: checkpoint preserved; model audit written to " + Reports);
        }

        static void MoveModel(string source, string destination)
        {
            CityAssetCatalog.Folder(Path.GetDirectoryName(destination).Replace('\\', '/'));
            if (File.Exists(source) && File.Exists(destination)) throw new IOException("Both source and destination exist: " + destination);
            if (File.Exists(source))
            {
                AssetDatabase.ImportAsset(source, ImportAssetOptions.ForceSynchronousImport);
                var guid = AssetDatabase.AssetPathToGUID(source);
                var error = AssetDatabase.MoveAsset(source, destination);
                if (!string.IsNullOrEmpty(error)) throw new IOException(error);
                if (AssetDatabase.AssetPathToGUID(destination) != guid) throw new IOException("Model GUID changed unexpectedly.");
            }
            AssetDatabase.ImportAsset(destination, ImportAssetOptions.ForceSynchronousImport);
            CityAssetCatalog.Required<GameObject>(destination);
        }

        static void Audit(string path, StringBuilder report)
        {
            var instance = UnityEngine.Object.Instantiate(CityAssetCatalog.Required<GameObject>(path));
            try
            {
                var root = instance.transform;
                var bounds = CityAssetCatalog.Bounds(root);
                report.AppendLine("\n## " + path + "\n");
                report.AppendLine("Bounds: " + bounds.ToString("F4"));
                foreach (var renderer in instance.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var filter = renderer.GetComponent<MeshFilter>();
                    report.AppendLine("- " + renderer.name + ": world bounds " + renderer.bounds.ToString("F4")
                        + "; position " + renderer.transform.position.ToString("F4")
                        + "; scale " + renderer.transform.lossyScale.ToString("F4")
                        + "; vertices " + (filter && filter.sharedMesh ? filter.sharedMesh.vertexCount : 0)
                        + "; materials " + string.Join(", ", renderer.sharedMaterials.Select(m => m ? m.name + " [" + m.shader.name + "]" : "MISSING")));
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(instance); }
        }
    }
}
