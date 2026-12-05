using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace CityLab.Editor.Construction
{
    public static class ExcavatorGeometryReview
    {
        [MenuItem("Tools/Construction/07 Review Excavator Geometry")]
        static void Review()
        {
            ConstructionPreparation.RequireEdit();
            var reportPath = ConstructionPreparation.Reports + "/TruckChecks.md";
            if (!File.Exists(reportPath) || !File.ReadAllText(reportPath).TrimEnd().EndsWith("Failures: 0"))
                throw new InvalidOperationException("Truck checks must pass before progressing to excavator.");
            ConstructionSiteBuilder.Save("TruckVerified");
            var holder = new GameObject("Temporary excavator geometry review");
            GameObject cameraObject = null;
            try
            {
                var model = UnityEngine.Object.Instantiate(CityAssetCatalog.Required<GameObject>(ConstructionPreparation.Excavator));
                model.transform.SetParent(holder.transform, true);
                var tracks = model.GetComponentsInChildren<Renderer>().Single(r => r.name == "Excavator_Tracs").bounds;
                float scale = 3 / tracks.size.z;
                Vector3 offset = new Vector3(tracks.center.x, tracks.min.y, tracks.center.z);
                Quaternion rotation = Quaternion.Euler(0, 90, 0);
                holder.transform.SetPositionAndRotation(new Vector3(210, 0, -20) - rotation * (offset * scale), rotation);
                holder.transform.localScale = Vector3.one * scale;
                var text = new StringBuilder("# Excavator normalized geometry review\n\nChassis width: 3 m. Forward is +Z. No source import settings changed. Positions are relative to the normalized chassis ground origin (210,0,-20).\n\n");
                var renderers = holder.GetComponentsInChildren<Renderer>();
                var bounds = renderers[0].bounds;
                foreach (var renderer in renderers)
                {
                    bounds.Encapsulate(renderer.bounds);
                    text.AppendLine(renderer.name + ": center=" + (renderer.bounds.center - new Vector3(210, 0, -20)).ToString("F4") + "; size=" + renderer.bounds.size.ToString("F4"));
                }
                File.WriteAllText(ConstructionPreparation.Reports + "/ExcavatorGeometry.md", text.ToString());
                cameraObject = new GameObject("Temporary review camera");
                var camera = cameraObject.AddComponent<Camera>(); camera.CopyFrom(UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).First(c => c != camera));
                camera.enabled = false;
                foreach (var entry in new[] { ("Side", new Vector3(12, 3, 0)), ("Front", new Vector3(7, 4, 11)), ("Top", new Vector3(0, 15, 1)) })
                {
                    camera.transform.SetPositionAndRotation(bounds.center + entry.Item2, Quaternion.LookRotation(-entry.Item2));
                    CityValidation.Capture(camera, ConstructionPreparation.Reports + "/ExcavatorReview" + entry.Item1 + ".png");
                }
            }
            finally
            {
                if (cameraObject) UnityEngine.Object.DestroyImmediate(cameraObject);
                UnityEngine.Object.DestroyImmediate(holder);
            }
            // Temporary review objects are deliberately never saved into MainCity.
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
            Debug.Log("EXCAVATOR_GEOMETRY_REVIEW: normalized dimensions and three views saved; no machinery added yet.");
        }
    }
}
