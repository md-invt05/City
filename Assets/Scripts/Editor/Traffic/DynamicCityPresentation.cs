using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using CityLab.Traffic;
namespace CityLab.Editor
{
    public static class DynamicCityPresentation
    {
        [MenuItem("Tools/Dynamic City/10 Capture Views")]
        public static void Capture()
        {
            Directory.CreateDirectory("Documentation/P06_07");var go=new GameObject("Temporary documentation camera"){hideFlags=HideFlags.HideAndDontSave};var camera=go.AddComponent<Camera>();camera.CopyFrom(Camera.main);camera.enabled=false;
            try
            {
                var movingTrain=Object.FindFirstObjectByType<TrainController>();float trainX=movingTrain?movingTrain.transform.position.x:-70;
                Vector3[] positions={new Vector3(173,180,-210),new Vector3(-51,3,-7),new Vector3(2,2.1f,28),new Vector3(trainX+25,7,87)};
                Vector3[] targets={new Vector3(0,0,5),new Vector3(-35,1,0),new Vector3(0,1,45),new Vector3(trainX,2,98)};
                string[] names={"Overview","Traffic","Pedestrians","Train"};
                for(int i=0;i<positions.Length;i++){camera.transform.position=positions[i];camera.transform.LookAt(targets[i]);camera.fieldOfView=i==0?55:70;CityValidation.Capture(camera,"Documentation/P06_07/"+names[i]+".png");}
            }
            finally{Object.DestroyImmediate(go);}
            var train=Object.FindFirstObjectByType<TrainController>();var rails=GameObject.Find("Railway/Tracks");
            string report="Train meshes:\n";
            if(train)foreach(var f in train.GetComponentsInChildren<MeshFilter>())if(f.name.StartsWith("Wheel")||f.name=="Body")report+=f.name+" "+f.GetComponent<Renderer>().bounds+"\n";
            if(rails)foreach(var f in rails.GetComponentsInChildren<MeshFilter>())report+="Rail mesh "+f.name+" "+f.GetComponent<Renderer>().bounds+"\n";
            File.WriteAllText("Documentation/P06_07/VisualDimensions.txt",report);
            Debug.Log("DYNAMIC_CAPTURE: four views saved");
        }
    }
}
