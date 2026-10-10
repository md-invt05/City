using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using CityLab.Traffic;
namespace CityLab.Editor
{
    public static class DynamicCityValidation
    {
        [MenuItem("Tools/Dynamic City/9 Validate Geometry")]
        public static void Validate()
        {
            DynamicCityBuilder.RequireScene();Physics.SyncTransforms();var issues=new HashSet<string>();var routes=Object.FindObjectsByType<TrafficRoute>(FindObjectsSortMode.None);
            var visited=new HashSet<TrafficRoute>();var queue=new Queue<TrafficRoute>();queue.Enqueue(routes[0]);
            while(queue.Count>0){var r=queue.Dequeue();if(!visited.Add(r))continue;foreach(var next in r.end.outgoing)queue.Enqueue(next);}
            if(visited.Count!=routes.Length)issues.Add("Directed graph not strongly reachable from initial node");
            int probes=0;
            foreach(var r in routes)
            {
                for(float s=0;s<=r.Length;s+=.5f)
                {
                    var p=r.Position(s,out var f);var rotation=Quaternion.LookRotation(f);probes++;
                    foreach(var c in Physics.OverlapBox(p+Vector3.up*.85f,new Vector3(.88f,.56f,1.97f),rotation,~0,QueryTriggerInteraction.Ignore))
                        if(!c.GetComponentInParent<CarAI>()&&!c.GetComponentInParent<FirstPersonMotor>())issues.Add("Traffic corridor blocked: "+r.name+" by "+c.name);
                }
            }
            foreach(var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            foreach(var t in root.GetComponentsInChildren<Transform>(true))
            {
                if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)>0)issues.Add("Missing script: "+t.name);
                var filter=t.GetComponent<MeshFilter>();if(filter&&!filter.sharedMesh)issues.Add("Missing mesh: "+t.name);
                var renderer=t.GetComponent<Renderer>();if(renderer&&renderer.sharedMaterials.Any(m=>!m))issues.Add("Missing material: "+t.name);
            }
            Directory.CreateDirectory("Documentation/P06_07");File.WriteAllText("Documentation/P06_07/EditModeValidation.md","# Geometry validation\n\nRoutes: "+routes.Length+"; reachable: "+visited.Count+"; swept-volume probes: "+probes+"\n\n"+string.Join("\n",issues)+"\n\nIssues: "+issues.Count);
            if(issues.Count>0)Debug.LogError("DYNAMIC_GEOMETRY: "+issues.Count+" issues (see report)");else Debug.Log("DYNAMIC_GEOMETRY: PASS; "+probes+" corridor probes");
        }
    }
}
