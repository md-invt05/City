using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace CityLab.Editor.Construction
{
    // Art-only checkpoint. Runtime hydraulic constraints and working colliders are
    // deliberately not represented as complete by this intermediate rig prefab.
    public static class ExcavatorRigBuilder
    {
        public const string Path = "Assets/Prefabs/Construction/VisualRigs/ExcavatorRig.prefab";
        [MenuItem("Tools/Construction/07b Build Excavator Visual Rig")]
        static void Build()
        {
            ConstructionPreparation.RequireEdit();
            if (!File.ReadAllText(ConstructionPreparation.Reports + "/TruckChecks.md").TrimEnd().EndsWith("Failures: 0"))
                throw new InvalidOperationException("Complete truck checks first.");
            if (AssetDatabase.LoadAssetAtPath<GameObject>(Path)) throw new InvalidOperationException("Rig already exists; not overwriting.");
            CityAssetCatalog.Folder("Assets/Prefabs/Construction/VisualRigs");
            var holder = new GameObject("Temporary normalization");
            var root = new GameObject("ExcavatorRig");
            try
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(CityAssetCatalog.Required<GameObject>(ConstructionPreparation.Excavator));
                PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                model.transform.SetParent(holder.transform, true);
                var parts = model.GetComponentsInChildren<MeshRenderer>().ToDictionary(r => r.name.Replace("Excavator_", ""));
                var tracks = parts["Tracs"].bounds;
                float scale = 3 / tracks.size.z;
                var rotation = Quaternion.Euler(0, 90, 0);
                holder.transform.SetPositionAndRotation(-(rotation * (new Vector3(tracks.center.x, tracks.min.y, tracks.center.z) * scale)), rotation);
                holder.transform.localScale = Vector3.one * scale;
                var before = parts.ToDictionary(p => p.Key, p => p.Value.bounds);
                Transform Pivot(string name, Transform parent, Vector3 world)
                {
                    var result = ConstructionSiteBuilder.Node(name, parent); result.position = world; return result;
                }
                var chassis = Pivot("Base", root.transform, Vector3.zero);
                var upper = Pivot("UpperBody", chassis, parts["Turn_Base"].bounds.center);
                Vector3 boomAxis = parts["Axle_02"].bounds.center;
                // Axle_02 is an outside cap: its Y/Z give the hinge line, while the
                // arm's centre plane gives X. This is not the centre of the boom mesh.
                boomAxis.x = parts["Arm_Long_01"].bounds.center.x;
                var boom = Pivot("BoomPivot", upper, boomAxis);
                var arm = Pivot("ArmPivot", boom, parts["Axle_06"].bounds.center);
                var bucket = Pivot("BucketPivot", arm, parts["Axle_09"].bounds.center);
                var hydraulics = Pivot("HydraulicVisuals_ToArticulate", upper, Vector3.zero);
                var groups = new Dictionary<Transform, string[]> {
                    {chassis, new[] {"Base", "Tracs", "Idlers"}},
                    {upper, new[] {"Body", "Turn_Base", "Door_Handle", "Exhaust", "Filter", "Lights", "Axle_01"}},
                    {boom, new[] {"Arm_Long_01", "Arm_Long_02", "Axle_02", "Axle_03", "Axle_04"}},
                    {arm, new[] {"Arm_Short", "Axle_05", "Axle_06", "Axle_07"}},
                    {bucket, new[] {"Bucket", "Arm_Bucket", "Axle_08", "Axle_09"}},
                    {hydraulics, new[] {"Cylinder_01", "Cylinder_02", "Cylinder_03"}}
                };
                var assigned = new HashSet<string>();
                foreach (var group in groups)
                {
                    var visual = ConstructionSiteBuilder.Node("Visual", group.Key);
                    foreach (var name in group.Value)
                    {
                        if (!assigned.Add(name)) throw new InvalidOperationException("Duplicate rig part: " + name);
                        parts[name].transform.SetParent(visual, true);
                    }
                }
                if (assigned.Count != 26 || assigned.Count != parts.Count) throw new InvalidOperationException("Incomplete mesh assignment.");
                foreach (var pair in parts)
                {
                    var b = before[pair.Key]; var a = pair.Value.bounds;
                    if (Vector3.Distance(a.center, b.center) > .001f || Vector3.Distance(a.size, b.size) > .001f)
                        throw new InvalidOperationException("Reparenting changed geometry: " + pair.Key);
                    if (pair.Value.sharedMaterials.Any(m => !m || !m.shader || !m.shader.isSupported))
                        throw new InvalidOperationException("Invalid material: " + pair.Key);
                }
                foreach (var pivot in new[] { chassis, upper, boom, arm, bucket })
                    if (Vector3.Distance(pivot.localScale, Vector3.one) > .0001f) throw new InvalidOperationException("Non-unit controlling pivot.");
                PrefabUtility.SaveAsPrefabAsset(root, Path);
                var report = new StringBuilder("# Excavator art rig checkpoint\n\nNOT a playable excavator yet. Hydraulic visuals, hollow bucket physics, collision constraints, capture/release, and runtime controls remain to implement and test.\n\n");
                report.AppendLine("PASS: all 26 original meshes assigned exactly once; original world-space geometry preserved within 1 mm.\n\nPASS: all materials assigned; controlling pivots and prefab root have unit scale.\n");
                foreach (var pivot in new[] { upper, boom, arm, bucket }) report.AppendLine(pivot.name + ": " + pivot.position.ToString("F4") + "\n");
                report.AppendLine("Boom uses the Axle_02 shaft line; Arm uses Axle_06; bucket uses Axle_09. Boom's two long mesh sections remain one group. Verify motion ranges and cylinder endpoints before adding to the scene.");
                File.WriteAllText(ConstructionPreparation.Reports + "/ExcavatorRigChecks.md", report.ToString());
                AssetDatabase.SaveAssets();
                Debug.Log("EXCAVATOR_RIG: 26 meshes preserved; unit-scale pivots; art-only prefab saved.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(holder);
                UnityEngine.Object.DestroyImmediate(root);
            }
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
        }
    }
}
