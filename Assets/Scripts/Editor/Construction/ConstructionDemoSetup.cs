using System;
using CityLab.Construction;
using UnityEditor;
using UnityEngine;
namespace CityLab.Editor.Construction
{
    public static class ConstructionDemoSetup
    {
        [MenuItem("Tools/Construction/16 Add Bulldozer Demo")]
        static void AddDozer()
        {
            ConstructionPreparation.RequireEdit();var d=UnityEngine.Object.FindFirstObjectByType<ConstructionDemoController>();
            if(d.bulldozer)throw new InvalidOperationException("Bulldozer demo already installed.");
            d.bulldozer=d.gameObject.AddComponent<BulldozerDemoController>();d.bulldozer.machine=UnityEngine.Object.FindFirstObjectByType<BulldozerController>();
            d.bulldozer.materials=new ConstructionMaterial[5];
            var prefab=CityAssetCatalog.Required<GameObject>("Assets/Prefabs/Construction/SoilChunk.prefab");
            var parent=d.transform.Find("PhysicalMaterials");
            for(int i=0;i<5;i++){var o=(GameObject)PrefabUtility.InstantiatePrefab(prefab,parent);o.name="DozerDemoSoil_"+i;o.transform.position=new Vector3(175+(i-2)*.6f,.2f,-18.5f);d.bulldozer.materials[i]=o.GetComponent<ConstructionMaterial>();}
            ConstructionSiteBuilder.Save("BulldozerDemo");
        }
        [MenuItem("Tools/Construction/14 Add Truck Demo")]
        static void AddTruck()
        {
            ConstructionPreparation.RequireEdit();
            var d=UnityEngine.Object.FindFirstObjectByType<ConstructionDemoController>();
            if(d.truck)throw new InvalidOperationException("Truck demo already installed.");
            d.truck=d.gameObject.AddComponent<TruckDemoController>();d.truck.machine=d.excavator.truck;
            ConstructionSiteBuilder.Save("TruckDemo");
        }
        [MenuItem("Tools/Construction/12 Install Demo Controls")]
        static void Install()
        {
            ConstructionPreparation.RequireEdit();
            if(UnityEngine.Object.FindFirstObjectByType<ConstructionDemoController>()) throw new InvalidOperationException("Demo controls already exist; refusing overwrite.");
            var site=GameObject.Find("ConstructionSite");
            var e=site.AddComponent<ExcavatorDemoController>(); e.machine=UnityEngine.Object.FindFirstObjectByType<ExcavatorController>(); e.truck=UnityEngine.Object.FindFirstObjectByType<TruckController>();
            var d=site.AddComponent<ConstructionDemoController>();d.excavator=e;d.reset=site.AddComponent<ConstructionDemoReset>();
            ConstructionSiteBuilder.Save("ExcavatorDemo");
        }
    }
}
