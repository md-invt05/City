using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using CityLab.Interior;
using static CityLab.Editor.PortalLabBuilder;

namespace CityLab.Editor
{
    public static class InteractiveLabBuilder
    {
        public const string Folder = "Assets/Prefabs/InteractiveLab";
        public static Transform Root()
        {
            var scene=OpenLab();return scene.GetRootGameObjects().Single(r=>r.name=="Laboratory").transform;
        }
        public static GameObject Save(GameObject root,string name)
        {
            CityAssetCatalog.Folder(Folder);string path=Folder+"/"+name+".prefab";
            if(AssetDatabase.LoadAssetAtPath<GameObject>(path))throw new InvalidOperationException("Refusing to overwrite "+path);
            var result=PrefabUtility.SaveAsPrefabAsset(root,path);UnityEngine.Object.DestroyImmediate(root);return result;
        }
        public static void Checkpoint(string stage)
        {
            var scene=Root().gameObject.scene;EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene,"Assets/Scenes/Backups/P10_11_"+stage+"_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity",true);
        }
        public static DoorController AddLeaf(GameObject pivot,Vector3 center,Vector3 size,float angle,float speed)
        {
            var collider=pivot.AddComponent<BoxCollider>();collider.center=center;collider.size=size;
            var body=pivot.AddComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;body.interpolation=RigidbodyInterpolation.Interpolate;body.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
            var door=pivot.AddComponent<DoorController>();door.openAngle=angle;door.degreesPerSecond=speed;return door;
        }
        [MenuItem("Tools/Interactive Lab/1 Add Entrance")]
        static void Entrance()
        {
            var root=Root();if(root.Find("EntranceVestibule"))throw new InvalidOperationException("Entrance already exists");
            var vestibule=Node("EntranceVestibule",root).transform;var wall=CityAssetCatalog.Required<Material>("Assets/Materials/Lab/Wall.mat");
            Box("EastPartition",vestibule,new Vector3(-7,2.1f,-7.75f),new Vector3(.15f,4.2f,6.5f),wall);
            Box("FrontLeft",vestibule,new Vector3(-12.4f,2.1f,-4.5f),new Vector3(3.2f,4.2f,.15f),wall);
            Box("FrontRight",vestibule,new Vector3(-8.1f,2.1f,-4.5f),new Vector3(2.2f,4.2f,.15f),wall);
            Box("Lintel",vestibule,new Vector3(-10,3.3f,-4.5f),new Vector3(1.6f,1.8f,.15f),wall);
            var template=Node("EntranceDoor");var pivot=Node("DoorPivot",template.transform);pivot.transform.localPosition=new Vector3(-.8f,0,-.12f);
            AddLeaf(pivot,new Vector3(.8f,1.2f,0),new Vector3(1.52f,2.32f,.085f),90,90);
            var visual=Node("Visual",pivot.transform);
            var model=(GameObject)PrefabUtility.InstantiatePrefab(CityAssetCatalog.Required<GameObject>("Assets/Art/City/BuildingKit/Models/door-rotate-square-a.fbx"),visual.transform);
            model.transform.localRotation=Quaternion.Euler(0,90,0);
            var b=CityAssetCatalog.Bounds(visual.transform);var scale=new Vector3(1.52f/b.size.x,2.32f/b.size.y,.085f/b.size.z);
            visual.transform.localScale=scale;
            visual.transform.localPosition=new Vector3(.8f,1.2f,0)-Vector3.Scale(b.center,scale);
            var prefab=Save(template,"EntranceDoor");var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,vestibule);instance.transform.localPosition=new Vector3(-10,0,-4.5f);
            Checkpoint("Entrance");Debug.Log("INTERACTIVE_LAB: entrance and vestibule saved");
        }
        [MenuItem("Tools/Interactive Lab/1b Align Entrance Hinge")]
        static void AlignHinge()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode first");
            string path=Folder+"/EntranceDoor.prefab";var prefab=PrefabUtility.LoadPrefabContents(path);
            try{prefab.transform.Find("DoorPivot").localPosition=new Vector3(-.8f,0,-.12f);PrefabUtility.SaveAsPrefabAsset(prefab,path);}
            finally{PrefabUtility.UnloadPrefabContents(prefab);}
            Checkpoint("EntranceHinge");
        }
        [MenuItem("Tools/Interactive Lab/3 Add Cabinet Doors")]
        static void Cabinet()
        {
            var root=Root();var cabinet=root.Find("Furniture/Cabinet_0").gameObject;
            if(cabinet.GetComponent<CabinetController>())throw new InvalidOperationException("Cabinet already configured");
            CityAssetCatalog.Folder(Folder);string path=Folder+"/InteractiveCabinet.prefab";
            if(AssetDatabase.LoadAssetAtPath<GameObject>(path))throw new InvalidOperationException("Cabinet variant exists");
            var control=cabinet.AddComponent<CabinetController>();control.doors=new DoorController[2];
            var material=CityAssetCatalog.Required<Material>("Assets/Materials/Lab/CabinetWood.mat");
            for(int i=0;i<2;i++)
            {
                float side=i==0?-1:1;var pivot=Node(i==0?"LeftHinge":"RightHinge",cabinet.transform);
                pivot.transform.localPosition=new Vector3(side*.85f,.12f,-.405f);
                Vector3 center=new Vector3(-side*.415f,1.0f,0),size=new Vector3(.81f,2.0f,.065f);
                Box("Visual",pivot.transform,center,size,material,false);
                Box("Handle",pivot.transform,center+new Vector3(-side*.28f,0,-.05f),new Vector3(.04f,.23f,.04f),Material("HandleMetal",new Color(.1f,.15f,.2f)),false);
                var door=AddLeaf(pivot,center,size,-side*100,120);door.interactionOwner=control;control.doors[i]=door;
            }
            // Save the augmented instance as a variant; the original OpenCabinet is untouched.
            PrefabUtility.SaveAsPrefabAssetAndConnect(cabinet,path,InteractionMode.AutomatedAction);
            Checkpoint("Cabinet");Debug.Log("INTERACTIVE_LAB: Cabinet_0 variant with paired doors saved");
        }
        [MenuItem("Tools/Interactive Lab/5 Add Fan")]
        static void Fan()
        {
            var root=Root();if(root.Find("FanExperiment"))throw new InvalidOperationException("Fan already exists");
            var template=Node("LaboratoryFan");var control=template.AddComponent<FanController>();
            var dark=Material("FanHousing",new Color(.07f,.09f,.12f));var metal=Material("FanRotor",new Color(.55f,.6f,.65f));
            Box("Base",template.transform,new Vector3(0,.04f,0),new Vector3(.65f,.08f,.55f),dark);
            Box("Stand",template.transform,new Vector3(0,.48f,-.12f),new Vector3(.10f,.88f,.10f),dark);
            var assembly=Node("Assembly",template.transform);assembly.transform.localPosition=Vector3.up;
            foreach(string name in new[]{"FanHousing","FanRotor"})
            {
                var model=(GameObject)PrefabUtility.InstantiatePrefab(CityAssetCatalog.Required<GameObject>("Assets/Art/Interior/LargeFan/"+name+".obj"),assembly.transform);
                model.name=name;foreach(var renderer in model.GetComponentsInChildren<Renderer>())renderer.sharedMaterials=renderer.sharedMaterials.Select(_=>name=="FanRotor"?metal:dark).ToArray();
                if(name=="FanRotor")control.rotor=model.transform;
            }
            // A simple fixed housing collider keeps hands/props out of the spinning blades.
            var housing=assembly.AddComponent<BoxCollider>();housing.center=new Vector3(0,0,-.025f);housing.size=new Vector3(.80f,.80f,.20f);
            var prefab=Save(template,"LaboratoryFan");var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,root);
            instance.name="FanExperiment";instance.transform.localPosition=new Vector3(3.4f,0,-6);instance.transform.localRotation=Quaternion.Euler(0,90,0);
            Checkpoint("FanRotation");
        }
        static GameObject LightSample(string name,float mass,Color color)
        {
            var root=Node(name);Box("Visual",root.transform,Vector3.up*.09f,new Vector3(.18f,.18f,.18f),Material(name,color));
            var body=root.AddComponent<Rigidbody>();body.mass=mass;body.linearDamping=.2f;body.angularDamping=.5f;body.interpolation=RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            root.AddComponent<CityLab.Lab.PickupObject>().displayName="Лёгкий образец "+(mass*1000)+" г";
            return Save(root,name);
        }
        [MenuItem("Tools/Interactive Lab/7 Add Wind and One Sample")]
        static void Wind()
        {
            var root=Root();var instance=root.Find("FanExperiment");
            if(instance.GetComponentInChildren<FanWindZone>())throw new InvalidOperationException("Wind already configured");
            string path=Folder+"/LaboratoryFan.prefab";var prefab=PrefabUtility.LoadPrefabContents(path);
            try
            {
                var outlet=Node("AirOutlet",prefab.transform);outlet.transform.localPosition=new Vector3(0,1,.13f);
                outlet.AddComponent<FanWindZone>().fan=prefab.GetComponent<FanController>();PrefabUtility.SaveAsPrefabAsset(prefab,path);
            }
            finally{PrefabUtility.UnloadPrefabContents(prefab);}
            var props=root.Find("Pickups");props.Find("Pickup_08").localPosition=new Vector3(4.45f,.78f,8.2f);props.Find("Pickup_10").localPosition=new Vector3(9,.78f,-6);
            PrefabUtility.RecordPrefabInstancePropertyModifications(props.Find("Pickup_08"));PrefabUtility.RecordPrefabInstancePropertyModifications(props.Find("Pickup_10"));
            var sample=(GameObject)PrefabUtility.InstantiatePrefab(LightSample("WindSample050",.05f,new Color(.15f,.65f,.8f)),props);
            sample.name="WindSample_0";sample.transform.localPosition=new Vector3(4.65f,.78f,-6);
            Checkpoint("WindSingle");
        }
        [MenuItem("Tools/Interactive Lab/9 Add Remaining Samples")]
        static void Samples()
        {
            if(!System.IO.File.Exists("Documentation/P10_11/WindSingle.md")||!System.IO.File.ReadAllText("Documentation/P10_11/WindSingle.md").Contains("Failures: 0"))throw new InvalidOperationException("Single-sample test must pass first");
            var props=Root().Find("Pickups");if(props.Find("WindSample_1"))throw new InvalidOperationException("Samples already exist");
            for(int i=1;i<3;i++)
            {
                var prefab=LightSample(i==1?"WindSample100":"WindSample150",i==1?.1f:.15f,i==1?new Color(.9f,.6f,.12f):new Color(.6f,.25f,.7f));
                var item=(GameObject)PrefabUtility.InstantiatePrefab(prefab,props);item.name="WindSample_"+i;
                item.transform.localPosition=new Vector3(4.55f,.78f,i==1?-6.2f:-5.8f);
            }
            Checkpoint("WindThree");
        }
        [MenuItem("Tools/Interactive Lab/9b Align Wind Samples")]
        static void AlignSamples()
        {
            var props=Root().Find("Pickups");
            for(int i=0;i<3;i++)
            {
                var item=props.Find("WindSample_"+i);item.localPosition=new Vector3(4.55f,.78f,i==0?-6:i==1?-6.2f:-5.8f);
                PrefabUtility.RecordPrefabInstancePropertyModifications(item);
            }
            Checkpoint("WindAligned");
        }
        [MenuItem("Tools/Interactive Lab/9c Set Sample Surface")]
        static void SampleSurface()
        {
            Root();const string path="Assets/Materials/Lab/WindSampleSurface.physicMaterial";
            var material=AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
            if(!material){material=new PhysicsMaterial("Smooth plastic samples"){staticFriction=.25f,dynamicFriction=.2f,bounciness=0,frictionCombine=PhysicsMaterialCombine.Minimum};AssetDatabase.CreateAsset(material,path);}
            foreach(string name in new[]{"WindSample050","WindSample100","WindSample150"})
            {
                string prefabPath=Folder+"/"+name+".prefab";var prefab=PrefabUtility.LoadPrefabContents(prefabPath);
                try{foreach(var collider in prefab.GetComponentsInChildren<Collider>())collider.sharedMaterial=material;PrefabUtility.SaveAsPrefabAsset(prefab,prefabPath);}
                finally{PrefabUtility.UnloadPrefabContents(prefab);}
            }
            Checkpoint("SampleSurface");
        }
        [MenuItem("Tools/Interactive Lab/11 Add Blinds")]
        static void Blinds()
        {
            var root=Root();if(root.Find("NorthWindowBlinds"))throw new InvalidOperationException("Blinds already exist");
            var template=Node("WindowBlinds");var control=template.AddComponent<BlindsController>();control.slats=new Transform[16];
            var slatMaterial=Material("BlindsSlat",new Color(.7f,.76f,.8f));var frameMaterial=Material("BlindsFrame",new Color(.12f,.2f,.26f));
            for(int i=0;i<16;i++)control.slats[i]=Box("Slat_"+i.ToString("00"),template.transform,new Vector3(0,1.05f+i*.15f,0),new Vector3(3,.146f,.016f),slatMaterial,false).transform;
            foreach(float x in new[]{-1.55f,1.55f})Box("SideFrame",template.transform,new Vector3(x,2.175f,0),new Vector3(.07f,2.55f,.08f),frameMaterial);
            foreach(float y in new[]{.95f,3.4f})Box("FrameRail",template.transform,new Vector3(0,y,0),new Vector3(3.15f,.07f,.08f),frameMaterial);
            Box("Control",template.transform,new Vector3(1.8f,1.2f,-.08f),new Vector3(.15f,.32f,.12f),Material("BlindsControl",new Color(.12f,.65f,.4f)));
            var prefab=Save(template,"WindowBlinds");var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,root);instance.name="NorthWindowBlinds";instance.transform.localPosition=new Vector3(8,0,10.65f);
            Checkpoint("Blinds");
        }
        [MenuItem("Tools/Interactive Lab/14 Finish Presentation and Save")]
        static void Finish()
        {
            var root=Root();
            foreach(var label in root.GetComponentsInChildren<TextMesh>())
                if(label.text.StartsWith("PHYSICS LAB")){label.text="PHYSICS LAB / 10-11";label.characterSize=.1f;label.transform.localPosition=new Vector3(0,3.65f,10.8f);}
            root.GetComponent<CityLab.Lab.SceneActivityScope>().ApplyEnvironment();Checkpoint("Verified");
        }
        [MenuItem("Tools/Interactive Lab/1c Orient Door Visual")]
        static void OrientDoor()
        {
            Root();string path=Folder+"/EntranceDoor.prefab";var prefab=PrefabUtility.LoadPrefabContents(path);
            try
            {
                var visual=prefab.transform.Find("DoorPivot/Visual");var model=visual.GetChild(0);
                visual.localPosition=Vector3.zero;visual.localRotation=Quaternion.identity;visual.localScale=Vector3.one;
                model.localPosition=Vector3.zero;model.localScale=Vector3.one;model.localRotation=Quaternion.Euler(0,90,0);
                var b=CityAssetCatalog.Bounds(visual);var scale=new Vector3(1.52f/b.size.x,2.32f/b.size.y,.085f/b.size.z);
                visual.localScale=scale;visual.localPosition=new Vector3(.8f,1.2f,0)-Vector3.Scale(b.center,scale);
                PrefabUtility.SaveAsPrefabAsset(prefab,path);
            }
            finally{PrefabUtility.UnloadPrefabContents(prefab);}
            Checkpoint("DoorVisual");
        }
    }
}
