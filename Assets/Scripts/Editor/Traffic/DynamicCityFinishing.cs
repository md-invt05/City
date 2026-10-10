using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using CityLab.Traffic;
namespace CityLab.Editor
{
    public static class DynamicCityFinishing
    {
        [MenuItem("Tools/Dynamic City/14 Final Save")]
        public static void FinalSave()
        {
            DynamicCityBuilder.RequireScene();var hud=GameObject.Find("UI");var old=hud.GetComponent<WalkthroughHUD>();if(old)old.enabled=false;
            if(!hud.GetComponent<DynamicCityHUD>())hud.AddComponent<DynamicCityHUD>();
            DynamicCityValidation.Validate();DynamicCityBuilder.Save("Verified");
            if(SceneView.lastActiveSceneView)SceneView.lastActiveSceneView.LookAt(new Vector3(0,0,15),Quaternion.Euler(55,-30,0),180);
            Debug.Log("DYNAMIC_CITY: saved verified P06 scene; P04 preserved");
        }
        [MenuItem("Tools/Dynamic City/8 Fit Railway and Signs")]
        public static void Fit()
        {
            DynamicCityBuilder.RequireScene();var railway=GameObject.Find("Railway").transform;
            if(railway.Find("FittedTrack"))throw new InvalidOperationException("Track already fitted");
            // These are exclusively the new P06 rail instances, not source assets or P04 objects.
            var tracks=railway.Find("Tracks");tracks.gameObject.SetActive(false);tracks.name="OriginalRailModules_Disabled";
            var fitted=CityPrefabFactory.Node("FittedTrack",railway).transform;var steel=DynamicCityBuilder.Material("RailSteel",new Color(.33f,.36f,.38f));
            var sleeper=DynamicCityBuilder.Material("Sleepers",new Color(.39f,.36f,.31f));
            foreach(float z in new[]{97.25f,98.75f})CityPrefabFactory.Box("Rail",fitted,new Vector3(0,.295f,z),new Vector3(230,.09f,.07f),steel);
            // One combined mesh for 354 sleepers, instead of hundreds of independent renderers.
            var cube=GameObject.CreatePrimitive(PrimitiveType.Cube);var source=cube.GetComponent<MeshFilter>().sharedMesh;var combine=new List<CombineInstance>();
            for(float x=-114.5f;x<115;x+=.65f)combine.Add(new CombineInstance{mesh=source,transform=Matrix4x4.TRS(new Vector3(x,.225f,98),Quaternion.identity,new Vector3(.22f,.05f,2.65f))});
            var mesh=new Mesh{name="RailSleepers"};mesh.CombineMeshes(combine.ToArray());UnityEngine.Object.DestroyImmediate(cube);
            CityAssetCatalog.Folder("Assets/Art/Roads/RailwayGenerated");AssetDatabase.CreateAsset(mesh,"Assets/Art/Roads/RailwayGenerated/Sleepers.asset");
            var ties=CityPrefabFactory.Node("Sleepers",fitted);ties.AddComponent<MeshFilter>().sharedMesh=mesh;ties.AddComponent<MeshRenderer>().sharedMaterial=sleeper;
            foreach(Transform child in railway)if(child.name=="TrackFence")
            {
                child.GetComponent<Renderer>().enabled=false;
                float z=child.position.z;
                foreach(float y in new[]{.65f,1.25f})CityPrefabFactory.Box("FenceRail",fitted,new Vector3(0,y,z),new Vector3(230,.08f,.08f),steel,false);
                for(float x=-115;x<=115;x+=5)CityPrefabFactory.Box("FencePost",fitted,new Vector3(x,.8f,z),new Vector3(.08f,1.6f,.08f),steel,false);
            }
            CityAssetCatalog.Static(fitted.gameObject);
            // Move only the two P06 tree instances obstructing station access, retaining all trees.
            foreach(Transform tree in GameObject.Find("Vegetation").transform)
                if(Mathf.Abs(tree.position.z-86)<.1f&&(Mathf.Abs(tree.position.x+70)<3||Mathf.Abs(tree.position.x-70)<3))tree.position+=Vector3.right*5;
            var signs=CityPrefabFactory.Node("StopSigns_P06",GameObject.Find("TrafficSystem").transform).transform;
            var prefab=CityAssetCatalog.Required<GameObject>("Assets/Prefabs/City/Props/StopSign.prefab");
            foreach(var junction in UnityEngine.Object.FindObjectsByType<TrafficIntersection>(FindObjectsSortMode.None).Where(j=>j.mandatoryStop))
            foreach(var wp in junction.GetComponentsInChildren<Waypoint>().Where(w=>w.name.EndsWith("_In")))
            {
                var sign=(GameObject)PrefabUtility.InstantiatePrefab(prefab,signs);var right=Vector3.Cross(Vector3.up,wp.transform.forward);sign.transform.position=wp.transform.position+right*3.8f-wp.transform.forward*.8f+Vector3.up*.12f;sign.transform.rotation=Quaternion.LookRotation(-wp.transform.forward);
            }
            DynamicCityBuilder.Save("FittedRailway");Debug.Log("DYNAMIC_CITY: single-gauge track fitted at wheel height; station accesses and stop signs aligned");
        }
    }
}
