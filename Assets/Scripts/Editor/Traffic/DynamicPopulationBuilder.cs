using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using CityLab.Traffic;
namespace CityLab.Editor
{
    public static class DynamicPopulationBuilder
    {
        const string Characters="Assets/Art/Characters/Hodaart/HodaartLowPolyCharacterCollection3/";
        const string TrainPack="Assets/Art/Vehicles/Polyeler/Simple Train Pack/Prefabs/";
        static GameObject Node(string name,Transform parent=null)=>CityPrefabFactory.Node(name,parent);
        [MenuItem("Tools/Dynamic City/6 Add Pedestrians")]
        public static void Pedestrians()
        {
            DynamicCityBuilder.RequireScene();if(GameObject.Find("Pedestrians"))throw new InvalidOperationException("Pedestrians already exist; refusing overwrite");
            string folder=DynamicCityBuilder.Prefabs+"/Characters";CityAssetCatalog.Folder(folder);
            var controller=AnimatorController.CreateAnimatorControllerAtPath(folder+"/Pedestrian.controller");controller.AddParameter("Moving",AnimatorControllerParameterType.Bool);
            var sm=controller.layers[0].stateMachine;var idle=sm.AddState("Idle");idle.motion=CityAssetCatalog.Required<AnimationClip>(Characters+"Animations/Idle.anim");
            var walk=sm.AddState("Walk");walk.motion=CityAssetCatalog.Required<AnimationClip>(Characters+"Animations/Walking.anim");sm.defaultState=idle;
            var transition=idle.AddTransition(walk);transition.hasExitTime=false;transition.duration=.15f;transition.AddCondition(AnimatorConditionMode.If,0,"Moving");
            transition=walk.AddTransition(idle);transition.hasExitTime=false;transition.duration=.2f;transition.AddCondition(AnimatorConditionMode.IfNot,0,"Moving");
            var root=Node("Pedestrians");
            for(int i=0;i<12;i++)
            {
                string path=folder+"/Pedestrian_"+(i%4+1)+".prefab";var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if(!prefab)
                {
                    var go=Node("Pedestrian_"+(i%4+1));var visual=Node("Visual",go.transform);
                    var model=(GameObject)PrefabUtility.InstantiatePrefab(CityAssetCatalog.Required<GameObject>(Characters+"Prefabs/Character "+(i%4+1).ToString("00")+".prefab"),visual.transform);
                    foreach(var c in model.GetComponentsInChildren<Collider>())UnityEngine.Object.DestroyImmediate(c);
                    var rs=model.GetComponentsInChildren<SkinnedMeshRenderer>();var bounds=rs[0].bounds;foreach(var r in rs)bounds.Encapsulate(r.bounds);
                    float scale=1.8f/bounds.size.y;visual.transform.localScale=Vector3.one*scale;model.transform.localPosition-=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
                    var cc=go.AddComponent<CharacterController>();cc.height=1.8f;cc.radius=.28f;cc.center=Vector3.up*.9f;cc.skinWidth=.025f;cc.stepOffset=.2f;
                    var ai=go.AddComponent<PedestrianAI>();ai.animator=model.GetComponentInChildren<Animator>();ai.animator.runtimeAnimatorController=controller;ai.animator.applyRootMotion=false;ai.animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
                    prefab=PrefabUtility.SaveAsPrefabAsset(go,path);UnityEngine.Object.DestroyImmediate(go);
                }
                var ped=((GameObject)PrefabUtility.InstantiatePrefab(prefab,root.transform)).GetComponent<PedestrianAI>();ped.name="Pedestrian_"+(i+1).ToString("00");ped.walkingSpeed=1.1f+(i%5)*.1f;
                Vector3 P(float x,float z)=>new Vector3(x,.27f,z);
                if(i<4)ped.waypoints=new[]{P(-.75f,15),P(-.75f,58),P(.75f,58),P(.75f,15)};
                else if(i<8){float z=i<6?36:-36;ped.waypoints=new[]{P(-72.4f,z-12),P(-72.4f,z+12),P(-71.6f,z+12),P(-71.6f,z-12)};}
                else ped.waypoints=new[]{P(-7,-35),P(-7,-27),P(4,-27),P(4,-35)};
                int start=i<4?i:i<8?(i%2)*2:i-8;ped.initialTarget=(start+1)%4;ped.transform.position=ped.waypoints[start];ped.transform.rotation=Quaternion.LookRotation(ped.waypoints[ped.initialTarget]-ped.transform.position);
            }
            DynamicCityBuilder.Save("Pedestrians");Debug.Log("DYNAMIC_CITY: 12 pedestrians added");
        }
        [MenuItem("Tools/Dynamic City/7 Add Shuttle Train")]
        public static void Train()
        {
            DynamicCityBuilder.RequireScene();if(GameObject.Find("Railway"))throw new InvalidOperationException("Railway exists; refusing overwrite");
            var root=Node("Railway");var ground=DynamicCityBuilder.Material("RailBallast",new Color(.29f,.3f,.28f));var steel=DynamicCityBuilder.Material("RailSteel",new Color(.33f,.36f,.38f));var platform=DynamicCityBuilder.Material("Platform",new Color(.55f,.58f,.6f));
            CityPrefabFactory.Box("Ballast",root.transform,new Vector3(0,.1f,98),new Vector3(230,.2f,4),ground);
            var railPrefab=CityAssetCatalog.Required<GameObject>(TrainPack+"Rail/Straight rail.prefab");
            var sample=(GameObject)PrefabUtility.InstantiatePrefab(railPrefab);var rbounds=CityAssetCatalog.Bounds(sample.transform);UnityEngine.Object.DestroyImmediate(sample);
            float segment=rbounds.size.z;var tracks=Node("Tracks",root.transform);
            for(float x=-115+segment*.5f;x<=115-segment*.5f;x+=segment)
            {
                var rail=(GameObject)PrefabUtility.InstantiatePrefab(railPrefab,tracks.transform);rail.transform.rotation=Quaternion.Euler(0,90,0);rail.transform.position=new Vector3(x,.2f-rbounds.min.y,98)-rail.transform.TransformVector(new Vector3(rbounds.center.x,0,rbounds.center.z));
            }
            foreach(float x in new[]{-70f,70f})
            {
                CityPrefabFactory.Box("Platform",root.transform,new Vector3(x,.4f,94.2f),new Vector3(50,.8f,2.4f),platform);
                CityPrefabFactory.Box("PlatformEdge",root.transform,new Vector3(x,.809f,95.25f),new Vector3(50,.018f,.2f),DynamicCityBuilder.Material("SafetyYellow",new Color(1,.75f,.04f)),false);
                // Four shallow steps keep the platform reachable by the existing walking controller.
                for(int i=0;i<4;i++)CityPrefabFactory.Box("PlatformStep",root.transform,new Vector3(x,.1f*(i+1),90.6f+i*.6f),new Vector3(4,.2f*(i+1),.6f),platform);
                CityPrefabFactory.Box("StationAccess",root.transform,new Vector3(x,.12f,87),new Vector3(4,.24f,6.6f),platform);
            }
            foreach(float z in new[]{96f,100f})CityPrefabFactory.Box("TrackFence",root.transform,new Vector3(0,.8f,z),new Vector3(230,1.6f,.08f),steel);
            foreach(float x in new[]{-114f,114f})CityPrefabFactory.Box("BufferStop",root.transform,new Vector3(x,.7f,98),new Vector3(.4f,1,2.8f),steel);
            var train=Node("ShuttleTrain");var visual=Node("Visual",train.transform);
            var source=(GameObject)PrefabUtility.InstantiatePrefab(CityAssetCatalog.Required<GameObject>(TrainPack+"Train/Train_Type A.prefab"));
            var ends=new[]{source.transform.GetChild(0),source.transform.GetChild(1)};float total=0;
            foreach(var original in ends)
            {
                var carriage=UnityEngine.Object.Instantiate(original.gameObject,visual.transform);carriage.name=total==0?"EastCab":"WestCab";carriage.transform.localPosition=Vector3.zero;
                var temporary=Node("BoundsRoot");carriage.transform.SetParent(temporary.transform,false);var b=CityAssetCatalog.Bounds(temporary.transform);carriage.transform.SetParent(visual.transform,false);UnityEngine.Object.DestroyImmediate(temporary);
                float sign=total==0?1:-1;carriage.transform.localPosition=new Vector3(-b.center.x,-b.min.y,sign*(b.size.z*.5f+.15f)-b.center.z);total+=b.size.z;
            }
            UnityEngine.Object.DestroyImmediate(source);var bounds=CityAssetCatalog.Bounds(train.transform);
            if(bounds.size.z>46)throw new InvalidOperationException("Two-cab train exceeds reserve design: "+bounds.size);
            foreach(var t in train.GetComponentsInChildren<Transform>())GameObjectUtility.SetStaticEditorFlags(t.gameObject,0);
            foreach(var c in train.GetComponentsInChildren<Collider>())UnityEngine.Object.DestroyImmediate(c);
            var collider=Node("Colliders",train.transform).AddComponent<BoxCollider>();collider.center=bounds.center;collider.size=bounds.size;
            var rigid=train.AddComponent<Rigidbody>();rigid.isKinematic=true;rigid.useGravity=false;rigid.interpolation=RigidbodyInterpolation.Interpolate;
            var controller=train.AddComponent<TrainController>();controller.wheels=train.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Wheel")).ToArray();
            controller.whiteLight=DynamicCityBuilder.Material("TrainWhite",Color.white,true);controller.redLight=DynamicCityBuilder.Material("TrainRed",Color.red,true);
            Renderer[] Lights(float z)
            {
                return new[]{-.65f,.65f}.Select(x=>CityPrefabFactory.Box("EndLight",visual.transform,new Vector3(x,1.6f,z),new Vector3(.22f,.16f,.08f),controller.whiteLight,false).GetComponent<Renderer>()).ToArray();
            }
            controller.eastLamps=Lights(bounds.max.z+.04f);controller.westLamps=Lights(bounds.min.z-.04f);
            CityAssetCatalog.Folder(DynamicCityBuilder.Prefabs+"/Vehicles");var saved=PrefabUtility.SaveAsPrefabAsset(train,DynamicCityBuilder.Prefabs+"/Vehicles/ShuttleTrain.prefab");UnityEngine.Object.DestroyImmediate(train);
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(saved,root.transform);instance.transform.SetPositionAndRotation(new Vector3(-70,.34f,98),Quaternion.Euler(0,90,0));
            DynamicCityBuilder.Save("Railway");Debug.Log("DYNAMIC_CITY: two-cab shuttle train added; size="+bounds.size+"; rail tile="+rbounds.size);
        }
    }
}
