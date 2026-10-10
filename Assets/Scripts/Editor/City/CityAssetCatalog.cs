using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CityLab.Editor
{
    public static class CityAssetCatalog
    {
        public const string ScenePath = "Assets/Scenes/P04_05_City.unity";
        public const string Prefabs = "Assets/Prefabs/City";
        public const string Materials = "Assets/Materials/City/P04";
        public const string Roads = "Assets/Art/Roads/CityRoads/Models/";
        public const string Suburban = "Assets/Art/City/Suburban/Models/";
        public const string Modular = "Assets/Art/City/ModularBuildings/Models/";
        public const string Industrial = "Assets/Art/City/Industrial/Models/";
        public static readonly float[] StreetsX = { -108, -36, 36, 108 };
        public static readonly float[] StreetsZ = { -72, 0, 72 };
        public static readonly Vector3 Spawn = new Vector3(0, 0.4f, -34);

        public static void Folder(string path)
        {
            path = path.Replace('\\', '/');
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            Folder(parent); AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
        public static T Required<T>(string path) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new FileNotFoundException("Required city asset missing: " + path);
            return asset;
        }
        public static Material Material(string name, Color color, float smoothness = 0.2f)
        {
            Folder(Materials);
            string path = Materials + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material) return material;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) throw new InvalidOperationException("URP Lit unavailable");
            material = new Material(shader) { name = name, enableInstancing = true };
            material.SetColor("_BaseColor", color); material.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
        public static Bounds Bounds(Transform root)
        {
            Bounds bounds = default; bool first = true;
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!filter.sharedMesh) continue;
                var local = filter.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = local.center + Vector3.Scale(local.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var point = root.InverseTransformPoint(filter.transform.TransformPoint(corner));
                    if (first) { bounds = new Bounds(point, Vector3.zero); first = false; } else bounds.Encapsulate(point);
                }
            }
            if (first) throw new InvalidOperationException("No mesh in " + root.name);
            return bounds;
        }
        public static void Static(GameObject root)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.OccluderStatic);
        }
    }
}
