using System;
using System.IO;
using System.Linq;
using CityLab.Construction;
using CityLab.EngineInspection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CityLab.Editor.Construction
{
    public static class EngineInspectionBuilder
    {
        const string Prefab="Assets/Prefabs/EngineInspection/TruckEngineBay.prefab";
        const string Materials="Assets/Materials/EngineInspection";
        static Material steel, dark, blue, red, yellow, copper, silver, rubber, white;
        static Transform Node(string name,Transform parent,Vector3 position=default)
        {var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=position;return go.transform;}
        static Material Mat(string name,Color color,float metal=0)
        {
            string path=Materials+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m)return m;
            m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name,enableInstancing=true};m.SetColor("_BaseColor",color);m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",.32f);AssetDatabase.CreateAsset(m,path);return m;
        }
        static Transform Shape(string name,Transform parent,PrimitiveType type,Vector3 position,Vector3 size,Material material,bool pick=false)
        {
            var go=GameObject.CreatePrimitive(type);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=position;go.transform.localScale=size;go.GetComponent<Renderer>().sharedMaterial=material;
            if(!pick)UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());return go.transform;
        }
        static Transform Box(string name,Transform parent,Vector3 p,Vector3 size,Material m,bool pick=false)=>Shape(name,parent,PrimitiveType.Cube,p,size,m,pick);
        static Transform Cylinder(string name,Transform parent,Vector3 p,float radius,float length,Material m,bool pick=false)
            =>Shape(name,parent,PrimitiveType.Cylinder,p,new Vector3(radius*2,length*.5f,radius*2),m,pick);
        static Transform Shaft(string name,Transform parent,Vector3 p,float radius,float length,Material m,bool pick=false)
        {var t=Cylinder(name,parent,p,radius,length,m,pick);t.localRotation=Quaternion.Euler(90,0,0);return t;}
        static EngineInspectionPart Part(Transform node,string title,string description,bool service=false,ServiceAction action=default)
        {var p=node.gameObject.AddComponent<EngineInspectionPart>();p.title=title;p.description=description;p.serviceable=service;p.action=action;return p;}
        static void Label(Transform parent,string text,Vector3 position,float size,Color color)
        {
            var label=Node("Label_"+text,parent,position).gameObject.AddComponent<TextMesh>();label.text=text;label.anchor=TextAnchor.MiddleCenter;label.alignment=TextAlignment.Center;label.fontSize=48;label.characterSize=size;label.color=color;label.transform.localRotation=Quaternion.Euler(0,180,0);
        }
        static void Hose(Transform parent,Vector3[] points,Material material)
        {
            for(int i=1;i<points.Length;i++)
            {
                var segment=Cylinder("Hose",parent,(points[i-1]+points[i])*.5f,.045f,Vector3.Distance(points[i-1],points[i]),material);
                segment.localRotation=Quaternion.FromToRotation(Vector3.up,points[i]-points[i-1]);
            }
        }
        [MenuItem("Tools/Engine Inspection/01 Install on Training Truck 2")]
        static void Install()
        {
            ConstructionPreparation.RequireEdit();
            if(EditorSceneManager.GetActiveScene().path!=ConstructionPreparation.City)throw new InvalidOperationException("Open MainCity");
            var truck=GameObject.Find("ManualPracticeTruck").GetComponent<TruckController>();
            if(truck.GetComponent<TruckEngineService>()||AssetDatabase.LoadAssetAtPath<GameObject>(Prefab))throw new InvalidOperationException("Engine inspection already installed; no overwrite");
            string backup="Assets/Scenes/Backups/BeforeEngineInspection_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity";
            if(!AssetDatabase.CopyAsset(ConstructionPreparation.City,backup))throw new InvalidOperationException("Cannot preserve pre-engine scene");
            // Layer 8 was verified unused. Refuse to replace a subsequently assigned layer.
            var manager=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers=manager.FindProperty("layers");var entry=layers.GetArrayElementAtIndex(8);
            if(!string.IsNullOrEmpty(entry.stringValue)&&entry.stringValue!="EngineInspection")throw new InvalidOperationException("Layer 8 is occupied");
            entry.stringValue="EngineInspection";manager.ApplyModifiedProperties();
            CityAssetCatalog.Folder("Assets/Prefabs/EngineInspection");CityAssetCatalog.Folder(Materials);
            steel=Mat("Gunmetal",new Color(.16f,.23f,.28f),.55f);dark=Mat("Frame",new Color(.055f,.075f,.095f),.25f);
            blue=Mat("EngineBlue",new Color(.06f,.38f,.53f),.3f);red=Mat("ValveCover",new Color(.72f,.12f,.08f),.3f);
            yellow=Mat("ServiceYellow",new Color(1,.65f,.07f));copper=Mat("Copper",new Color(.67f,.36f,.16f),.6f);
            silver=Mat("MachinedSteel",new Color(.65f,.73f,.76f),.65f);rubber=Mat("Rubber",new Color(.035f,.045f,.05f));white=Mat("Labels",new Color(.85f,.93f,.96f));
            var bay=BuildBay();
            foreach(var t in bay.GetComponentsInChildren<Transform>(true))t.gameObject.layer=8;
            var prefab=PrefabUtility.SaveAsPrefabAsset(bay.gameObject,Prefab);UnityEngine.Object.DestroyImmediate(bay.gameObject);
            var stage=(GameObject)PrefabUtility.InstantiatePrefab(prefab,truck.transform.parent);
            stage.name="EngineInspectionStage";stage.transform.position=new Vector3(2000,100,0);
            var service=truck.gameObject.AddComponent<TruckEngineService>();var session=truck.gameObject.AddComponent<EngineInspectionSession>();var hud=truck.gameObject.AddComponent<EngineInspectionHUD>();
            service.truck=truck;service.session=session;service.state=stage.GetComponent<EngineServiceState>();
            session.service=service;session.stage=stage;session.model=stage.transform.Find("Engine");session.hud=hud;hud.session=session;
            var access=Node("EngineInspectionAccess",truck.transform,new Vector3(0,1.5f,2.42f));
            var collider=access.gameObject.AddComponent<BoxCollider>();collider.size=new Vector3(1.35f,.75f,.22f);
            access.gameObject.AddComponent<EngineInspectionAccess>().service=service;
            var panel=Box("ServiceBadge",access,Vector3.zero,new Vector3(.65f,.25f,.09f),blue);
            Label(panel,"ENGINE / E",new Vector3(0,0,.07f),.065f,Color.white);
            foreach(var c in truck.GetComponentsInChildren<Component>(true))if(c&&PrefabUtility.IsPartOfPrefabInstance(c))PrefabUtility.RecordPrefabInstancePropertyModifications(c);
            stage.SetActive(false);PrefabUtility.RecordPrefabInstancePropertyModifications(stage);
            EditorSceneManager.MarkSceneDirty(truck.gameObject.scene);EditorSceneManager.SaveScene(truck.gameObject.scene);AssetDatabase.SaveAssets();
            Debug.Log("ENGINE_INSPECTION_INSTALLED: training truck 2, existing camera, pre-change backup: "+backup);
        }
        [MenuItem("Tools/Engine Inspection/03 Calibrate Lighting and Labels")]
        static void Calibrate()
        {
            ConstructionPreparation.RequireEdit();var root=PrefabUtility.LoadPrefabContents(Prefab);
            try
            {
                foreach(var light in root.GetComponentsInChildren<Light>())light.intensity=5;
                foreach(var label in root.GetComponentsInChildren<TextMesh>())
                {
                    label.characterSize=label.text=="MIN"||label.text=="MAX"?.012f:.025f;
                    label.transform.localRotation=Quaternion.identity;
                }
                PrefabUtility.SaveAsPrefabAsset(root,Prefab);
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
            AssetDatabase.SaveAssets();
        }
        [MenuItem("Tools/Engine Inspection/04 Save Verified Checkpoint")]
        static void SaveVerified()
        {
            ConstructionPreparation.RequireEdit();
            var scene=EditorSceneManager.GetActiveScene();
            if(scene.path!=ConstructionPreparation.City)throw new InvalidOperationException("Open MainCity");
            string report="Documentation/EngineInspection/Acceptance.md";
            if(!File.Exists(report)||!File.ReadAllText(report).Contains("Failures: 0")||!File.ReadAllText(report).Contains("Progress: Completed"))throw new InvalidOperationException("Run engine acceptance first");
            EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            string backup="Assets/Scenes/Backups/EngineInspection_Verified_"+DateTime.Now.ToString("yyyyMMdd_HHmmss")+".unity";
            if(!AssetDatabase.CopyAsset(scene.path,backup))throw new IOException("Cannot save engine checkpoint");
            AssetDatabase.SaveAssets();Debug.Log("ENGINE_INSPECTION_VERIFIED: "+backup);
        }
        static Transform BuildBay()
        {
            var root=Node("TruckEngineBay",null);var engine=Node("Engine",root);
            var mechanism=engine.gameObject.AddComponent<EngineMechanism>();
            var state=root.gameObject.AddComponent<EngineServiceState>();state.mechanism=mechanism;
            Box("DisplayFloor",root,new Vector3(0,-.2f,0),new Vector3(8,.12f,7),dark);
            foreach(float x in new[]{-1.18f,1.18f})
            {
                Box("ChassisRail",root,new Vector3(x,.14f,0),new Vector3(.16f,.27f,3.45f),steel);
                Box("BaySide",root,new Vector3(x*1.13f,.5f,.7f),new Vector3(.08f,.65f,2),blue);
            }
            foreach(float z in new[]{-1.55f,1.55f})Box("CrossMember",root,new Vector3(0,.12f,z),new Vector3(2.5f,.2f,.14f),steel);
            // Hood stands clear of the cutaway and does not hide the crank mechanism.
            var hood=Node("RaisedHood",root,new Vector3(0,1.2f,1.8f));hood.localRotation=Quaternion.Euler(-70,0,0);
            Box("HoodPanel",hood,new Vector3(0,0,.65f),new Vector3(2.5f,.1f,1.4f),yellow);
            for(int i=-3;i<=3;i++)Box("HoodRib",hood,new Vector3(i*.3f,-.09f,.65f),new Vector3(.06f,.08f,1.1f),steel);
            var radiator=Box("Radiator",root,new Vector3(0,.76f,1.55f),new Vector3(1.9f,.9f,.15f),steel,true);
            Part(radiator,"Радиатор","Отводит тепло от охлаждающей жидкости. В учебной модели жидкость не симулируется.");
            for(int i=0;i<18;i++)Box("CoolingFin",radiator,new Vector3((i-8.5f)*.052f,0,-.6f),new Vector3(.013f,.85f,.15f),silver);
            var battery=Box("Battery",root,new Vector3(-.95f,.65f,-.8f),new Vector3(.52f,.55f,.65f),rubber,true);
            Part(battery,"Аккумулятор","Обеспечивает питание стартера и электрических систем.");
            foreach(float z in new[]{-.98f,-.62f})Cylinder("Terminal",root,new Vector3(-.95f,.97f,z),.045f,.09f,z<-.8f?red:silver);
            var filter=Cylinder("OilFilter",root,new Vector3(.85f,.75f,-.75f),.18f,.55f,blue,true);Part(filter,"Масляный фильтр","Очищает масло. В этом задании фильтр неподвижен.");
            Hose(root,new[]{new Vector3(.4f,1.5f,.8f),new Vector3(.85f,1.4f,1.1f),new Vector3(.85f,1.1f,1.5f)},rubber);
            Hose(root,new[]{new Vector3(.65f,.7f,-.7f),new Vector3(.9f,.35f,-.5f),new Vector3(.8f,.35f,1.5f)},copper);
            Box("BlockFarWall",engine,new Vector3(.4f,1.15f,0),new Vector3(.1f,.68f,2.15f),blue);
            foreach(float z in new[]{-1.08f,1.08f})Box("BlockEnd",engine,new Vector3(.05f,1.12f,z),new Vector3(.7f,.75f,.08f),blue);
            // Open near side: the teaching section exposes all four connecting rods.
            foreach(float x in new[]{-.39f,.39f})Box("HeadRail",engine,new Vector3(x,1.57f,0),new Vector3(.1f,.13f,2.15f),steel);
            foreach(float z in new[]{-1.04f,-.52f,0,.52f,1.04f})Box("HeadBridge",engine,new Vector3(0,1.57f,z),new Vector3(.78f,.1f,.04f),steel);
            mechanism.crankshaft=Node("Crankshaft",engine,new Vector3(0,.6f,0));Part(mechanism.crankshaft,"Коленчатый вал","Преобразует движение поршней во вращение через шатуны. Два оборота составляют полный рабочий цикл.");
            Shaft("MainShaft",mechanism.crankshaft,Vector3.zero,.075f,2.65f,silver,true);
            Shaft("Flywheel",mechanism.crankshaft,new Vector3(0,0,-1.3f),.37f,.12f,steel,true);
            for(int i=0;i<4;i++)
            {
                float y=i==0||i==3?.21f:-.21f;
                Shaft("CrankPin",mechanism.crankshaft,new Vector3(0,y,mechanism.cylinderZ[i]),.055f,.21f,copper);
                foreach(float z in new[]{mechanism.cylinderZ[i]-.12f,mechanism.cylinderZ[i]+.12f})
                    Box("CrankWeb",mechanism.crankshaft,new Vector3(0,y*.5f,z),new Vector3(.14f,.3f,.07f),steel);
            }
            mechanism.camshaft=Node("Camshaft",engine,new Vector3(0,2.14f,0));Part(mechanism.camshaft,"Распределительный вал","Синхронизирован с коленвалом: один оборот на два оборота коленвала. Управляет фазами клапанов.");
            Shaft("CamShaft",mechanism.camshaft,Vector3.zero,.045f,2.4f,silver,true);
            mechanism.pistons=new Transform[4];mechanism.rods=new Transform[4];mechanism.chambers=new Renderer[4];mechanism.valves=new Transform[8];mechanism.springs=new Transform[8];
            for(int i=0;i<4;i++)
            {
                float z=mechanism.cylinderZ[i];
                var piston=Node("Piston_"+(i+1),engine);mechanism.pistons[i]=piston;
                Cylinder("PistonBody",piston,Vector3.zero,.185f,.23f,silver,true);
                for(int ring=0;ring<3;ring++)Cylinder("PistonRing",piston,new Vector3(0,.055f+ring*.025f,0),.19f,.014f,dark);
                Part(piston,"Поршень "+(i+1),"Движется по геометрии кривошипа и шатуна. Цветная метка показывает текущий такт цилиндра.");
                var rod=Box("ConnectingRod_"+(i+1),engine,Vector3.zero,new Vector3(.065f,.6f,.065f),copper,true);mechanism.rods[i]=rod;Part(rod,"Шатун "+(i+1),"Связывает поршень с шатунной шейкой коленвала. Расстояние между центрами остаётся постоянным.");
                var chamber=Box("CycleIndicator_"+(i+1),engine,new Vector3(-.42f,1.36f,z),new Vector3(.035f,.19f,.27f),white);mechanism.chambers[i]=chamber.GetComponent<Renderer>();
                Label(engine,(i+1).ToString(),new Vector3(-.43f,1.7f,z),.025f,Color.white);
                for(int v=0;v<2;v++)
                {
                    int index=i*2+v;float x=v==0?-.19f:.19f;
                    var valve=Node((v==0?"IntakeValve_":"ExhaustValve_")+(i+1),engine,new Vector3(x,1.85f,z));mechanism.valves[index]=valve;
                    Cylinder("Stem",valve,Vector3.zero,.022f,.4f,silver,true);Cylinder("ValveHead",valve,new Vector3(0,-.2f,0),.085f,.025f,v==0?blue:red);
                    Part(valve,(v==0?"Впускной":"Выпускной")+" клапан "+(i+1),v==0?"Открывается на такте впуска. При сжатии и рабочем ходе закрыт.":"Открывается на такте выпуска. Движение связано с общей фазой двигателя.");
                    var spring=Node("ValveSpring_"+index,engine,new Vector3(x,1.79f,z));mechanism.springs[index]=spring;
                    for(int coil=0;coil<6;coil++)Cylinder("SpringCoil",spring,new Vector3(0,(coil-2.5f)*.035f,0),.045f,.012f,steel);
                    var lobe=Box("CamLobe_"+index,mechanism.camshaft,new Vector3(.045f,0,z+(v==0?-.08f:.08f)),new Vector3(.15f,.08f,.065f),copper);
                    lobe.localRotation=Quaternion.Euler(0,0,i*90+v*90);
                }
            }
            state.cover=Node("ValveCover",engine,new Vector3(0,2.35f,0));
            Box("CoverRoof",state.cover,Vector3.zero,new Vector3(.85f,.09f,2.25f),red,true);
            // Side window keeps the working valve train visible with the cover installed.
            Box("FarFlange",state.cover,new Vector3(.39f,-.15f,0),new Vector3(.06f,.3f,2.25f),red);
            Part(state.cover,"Крышка клапанов","Снимите после остановки двигателя и откручивания четырёх болтов. Разрез сбоку позволяет видеть работающий механизм.",true,ServiceAction.Cover);
            state.bolts=new Transform[4];
            for(int i=0;i<4;i++)
            {
                var bolt=Node("CoverBolt_"+(i+1),state.cover,new Vector3(i%2==0?-.32f:.32f,.08f,i<2?-.88f:.88f));state.bolts[i]=bolt;
                Cylinder("HexHead",bolt,Vector3.zero,.065f,.065f,yellow,true);Cylinder("Thread",bolt,new Vector3(0,-.06f,0),.025f,.1f,silver);
                Part(bolt,"Болт крышки "+(i+1),"Три оборота освобождают крепёж; болт остаётся в крышке и не теряется.",true,(ServiceAction)i);
            }
            state.dipstick=Node("OilDipstick",engine,new Vector3(-.72f,.58f,-.9f));
            Box("DipstickBlade",state.dipstick,new Vector3(0,.35f,0),new Vector3(.07f,.7f,.014f),silver,true);
            var oil=Box("OilLevel",state.dipstick,new Vector3(-.001f,.14f,-.011f),new Vector3(.065f,.17f,.008f),copper);
            foreach(float y in new[]{.08f,.24f})Box("OilMark",state.dipstick,new Vector3(0,y,-.018f),new Vector3(.11f,.015f,.012f),yellow);
            Label(state.dipstick,"MIN",new Vector3(-.15f,.08f,-.02f),.012f,Color.white);Label(state.dipstick,"MAX",new Vector3(-.15f,.24f,-.02f),.012f,Color.white);
            Cylinder("Handle",state.dipstick,new Vector3(0,.76f,0),.08f,.1f,yellow,true);
            Part(state.dipstick,"Масляный щуп","Извлеките при остановленном двигателе. Масляный след между MIN и MAX обозначает нормальный уровень.",true,ServiceAction.Dipstick);
            // Fixed supports and the warm/cool bay lights provide readable depth without changing the city lighting.
            foreach(var p in new[]{new Vector3(-2.5f,4,-2),new Vector3(2,3,1)})
            {
                var lamp=Node("InspectionLight",root,p).gameObject.AddComponent<Light>();lamp.type=LightType.Point;lamp.range=8;lamp.intensity=5;lamp.shadows=LightShadows.None;lamp.cullingMask=1<<8;
            }
            return root;
        }
    }
}
