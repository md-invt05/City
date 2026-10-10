using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace CityLab.Editor
{
    public static class CityValidation
    {
        public const string Output="Documentation/P04_05";
        public static IEnumerable<GameObject> Objects() => EditorSceneManager.GetActiveScene().GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).Select(t=>t.gameObject);
        [MenuItem("Tools/City Lab/4 Validate Scene")]
        public static void Validate()
        {
            if(EditorSceneManager.GetActiveScene().path!=CityAssetCatalog.ScenePath) throw new InvalidOperationException("Open city scene first");
            Physics.SyncTransforms();
            var errors=new List<string>();var notes=new List<string>();
            var objects=Objects().ToArray();
            foreach(var go in objects)
            {
                if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go)>0) errors.Add("Missing script: "+go.name);
                if(PrefabUtility.GetPrefabInstanceStatus(go)==PrefabInstanceStatus.MissingAsset) errors.Add("Missing prefab: "+go.name);
                foreach(var r in go.GetComponents<Renderer>()) foreach(var m in r.sharedMaterials)
                    if(!m || !m.shader || !m.shader.isSupported || m.shader.name.Contains("InternalError")) errors.Add("Missing/unsupported material: "+go.name);
                var f=go.GetComponent<MeshFilter>();if(f&&!f.sharedMesh) errors.Add("Missing mesh: "+go.name);
            }
            if(objects.SelectMany(g=>g.GetComponents<Rigidbody>()).Any()) errors.Add("Unnecessary Rigidbody found");
            if(objects.SelectMany(g=>g.GetComponents<MeshCollider>()).Any()) errors.Add("Unexpected MeshCollider found");
            if(objects.Count(g=>{var c=g.GetComponent<Camera>();return c&&c.enabled;})!=1) errors.Add("Expected exactly one enabled camera");
            if(objects.Count(g=>{var a=g.GetComponent<AudioListener>();return a&&a.enabled;})!=1) errors.Add("Expected exactly one enabled AudioListener");
            var roads=GameObject.Find("Roads").transform;
            var tiles=roads.Find("Streets").Cast<Transform>().Concat(roads.Find("Intersections").Cast<Transform>()).ToArray();
            if(tiles.Length!=97) errors.Add("Expected 97 road modules, found "+tiles.Length);
            // Flood-fill physical road centres. Every tile must connect by exactly one module pitch.
            var reached=new HashSet<Transform>();var queue=new Queue<Transform>();queue.Enqueue(tiles[0]);reached.Add(tiles[0]);
            while(queue.Count>0)
            {
                var a=queue.Dequeue();foreach(var b in tiles)
                    if(!reached.Contains(b)&&Mathf.Abs(Vector3.Distance(a.position,b.position)-12)<.01f){reached.Add(b);queue.Enqueue(b);}
            }
            if(reached.Count!=tiles.Length) errors.Add("Disconnected road modules");
            foreach(var tile in tiles)
            {
                var b=CityAssetCatalog.Bounds(tile);
                if(Mathf.Abs(b.size.x-12)>.03f||Mathf.Abs(b.size.z-12)>.03f) errors.Add("Wrong road module dimensions: "+tile.name+" "+b.size);
            }
            foreach(Transform tile in roads.Find("Intersections"))
            {
                bool[] expected={tile.position.x<107,tile.position.z<71,tile.position.x>-107,tile.position.z>-71};
                if(!CityFinishing.Ports(tile).SequenceEqual(expected))errors.Add("Mesh road ports do not match neighbouring streets: "+tile.name);
            }
            // A 1.8 x 4.5 m reference car must fit along both lanes on every straight road.
            int laneChecks=0;
            foreach(Transform tile in roads.Find("Streets")) foreach(float lane in new[]{-1.8f,1.8f})
            {
                Vector3 center=tile.TransformPoint(new Vector3(0,1.1f,lane));
                foreach(var hit in Physics.OverlapBox(center,new Vector3(2.25f,.6f,.9f),tile.rotation))
                    if(!hit.transform.IsChildOf(roads)&&!hit.GetComponent<CharacterController>()) errors.Add("Obstacle in lane: "+hit.name+" at "+tile.position);
                laneChecks++;
            }
            int buildings=0;var buildingsRoot=GameObject.Find("Buildings").transform;
            foreach(Transform block in buildingsRoot) buildings+=block.childCount;
            if(buildingsRoot.childCount>0&&buildings!=56) errors.Add("Expected 56 buildings, found "+buildings);
            foreach(Transform block in buildingsRoot) foreach(Transform building in block)
            {
                var bounds=CityAssetCatalog.Bounds(building);Vector3 center=building.TransformPoint(bounds.center);
                foreach(float x in CityAssetCatalog.StreetsX) if(Mathf.Abs(center.x-x)<6+Mathf.Max(bounds.extents.x,bounds.extents.z)) errors.Add("Building intersects street: "+building.name);
                foreach(float z in CityAssetCatalog.StreetsZ) if(Mathf.Abs(center.z-z)<6+Mathf.Max(bounds.extents.x,bounds.extents.z)) errors.Add("Building intersects street: "+building.name);
            }
            var player=UnityEngine.Object.FindFirstObjectByType<FirstPersonMotor>();
            if(!player) errors.Add("Player missing");
            else if(!Physics.Raycast(player.transform.position+Vector3.up,Vector3.down,out _,4)) errors.Add("Spawn has no ground");
            notes.Add("Objects: "+objects.Length);notes.Add("Road modules: "+tiles.Length+"; connected: "+reached.Count+"; lane clearance probes: "+laneChecks);
            notes.Add("Buildings: "+buildings+"; blocks: "+buildingsRoot.childCount);
            notes.Add("Trees: "+GameObject.Find("Vegetation").transform.childCount);
            notes.Add("Colliders: "+objects.SelectMany(g=>g.GetComponents<Collider>()).Count());
            notes.Add("Prefab assets: "+AssetDatabase.FindAssets("t:Prefab",new[]{CityAssetCatalog.Prefabs}).Length);
            notes.Add("Rigidbody: 0; MeshCollider: 0 (asserted above)");
            notes.Add("Junction layout: 2 four-way, 6 T, 4 corners. Lane anchors are authoring data only.");
            Directory.CreateDirectory(Output);
            File.WriteAllText(Output+"/EditModeValidation.md","# City structural validation\n\n"+string.Join("\n",notes.Select(s=>"- "+s))+"\n\nErrors: "+errors.Count+"\n"+string.Join("\n",errors));
            if(errors.Count>0) Debug.LogError("CITY_VALIDATION: "+errors.Count+" issues. "+string.Join("; ",errors.Take(6)));
            else Debug.Log("CITY_VALIDATION: PASS. "+string.Join("; ",notes.Take(4)));
        }

        [MenuItem("Tools/City Lab/6 Capture Views")]
        public static void CaptureViews()
        {
            Directory.CreateDirectory(Output);
            var original=Camera.main;
            var go=new GameObject("Temporary documentation camera"){hideFlags=HideFlags.HideAndDontSave};
            var cam=go.AddComponent<Camera>();cam.CopyFrom(original);cam.enabled=false;
            var data=go.AddComponent<UniversalAdditionalCameraData>();data.renderPostProcessing=true;data.antialiasing=AntialiasingMode.FastApproximateAntialiasing;
            try
            {
                cam.transform.position=new Vector3(172,175,-205);cam.transform.LookAt(new Vector3(0,0,3));cam.fieldOfView=55;
                Capture(cam,Output+"/City_Overview.png");
                cam.fieldOfView=70;
                Vector3[] positions={new Vector3(0,1.95f,-34),new Vector3(-72,1.95f,-6.6f),new Vector3(0,1.95f,21),new Vector3(100,1.95f,22)};
                Vector3[] targets={new Vector3(0,4,20),new Vector3(-108,3,0),new Vector3(0,3,60),new Vector3(70,3,42)};
                for(int i=0;i<positions.Length;i++){cam.transform.position=positions[i];cam.transform.LookAt(targets[i]);Capture(cam,Output+"/Walk_"+(i+1)+".png");}
            }
            finally{UnityEngine.Object.DestroyImmediate(go);}
            if(SceneView.lastActiveSceneView) SceneView.lastActiveSceneView.LookAt(Vector3.zero,Quaternion.Euler(55,-30,0),170);
            Debug.Log("CITY_CAPTURE: five 1920x1080 views saved. No overview camera added to gameplay.");
        }
        public static void Capture(Camera camera,string path)
        {
            var rt=RenderTexture.GetTemporary(1920,1080,24,RenderTextureFormat.ARGB32);
            var previous=RenderTexture.active;var oldTarget=camera.targetTexture;
            var image=new Texture2D(1920,1080,TextureFormat.RGB24,false);
            try
            {
                camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;
                image.ReadPixels(new Rect(0,0,1920,1080),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToPNG());
            }
            finally{camera.targetTexture=oldTarget;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.DestroyImmediate(image);}
        }
    }
}
