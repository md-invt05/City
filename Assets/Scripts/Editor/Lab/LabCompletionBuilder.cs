using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using CityLab.Lab;
using static CityLab.Editor.PortalLabBuilder;

namespace CityLab.Editor
{
    public static class LabCompletionBuilder
    {
        static GameObject PrimitivePickup(string name, PrimitiveType shape, Vector3 size, Color color, float mass)
        {
            var root=Node(name);var visual=GameObject.CreatePrimitive(shape);visual.name="Visual";
            visual.transform.SetParent(root.transform,false);visual.transform.localScale=size;
            visual.transform.localPosition=Vector3.up*(shape==PrimitiveType.Cylinder?size.y:size.y*.5f);
            visual.GetComponent<Renderer>().sharedMaterial=Material(name,color);
            var body=root.AddComponent<Rigidbody>();body.mass=mass;body.linearDamping=.3f;body.angularDamping=.5f;
            body.interpolation=RigidbodyInterpolation.Interpolate;body.maxAngularVelocity=7;
            root.AddComponent<PickupObject>().displayName=name;
            return SavePrefab(root,name);
        }
        static void Label(string text,Transform parent,Vector3 position,float yaw,Color color,float scale=.12f)
        {
            var label=Node("Label_"+text,parent);label.transform.localPosition=position;label.transform.localRotation=Quaternion.Euler(0,yaw,0);
            var mesh=label.AddComponent<TextMesh>();mesh.text=text;mesh.fontSize=64;mesh.characterSize=scale;mesh.anchor=TextAnchor.MiddleCenter;mesh.color=color;
        }
        [MenuItem("Tools/Portal Lab/6 Complete Props and Lighting")]
        static void Complete()
        {
            if(!File.Exists("Documentation/P08_09/SinglePickup.md")||!File.ReadAllText("Documentation/P08_09/SinglePickup.md").Contains("Failures: 0"))
                throw new InvalidOperationException("Single pickup and furniture test must pass first");
            var lab=OpenLab();var root=lab.GetRootGameObjects().Single(r=>r.name=="Laboratory").transform;
            var props=root.Find("Pickups");if(props.childCount!=1)throw new InvalidOperationException("Expected one test object; refusing overwrite");
            var book=PrimitivePickup("Учебник",PrimitiveType.Cube,new Vector3(.3f,.07f,.23f),new Color(.16f,.35f,.65f),.35f);
            var weight=PrimitivePickup("Учебный груз",PrimitiveType.Cube,new Vector3(.22f,.22f,.22f),new Color(.28f,.32f,.38f),3);
            var ball=PrimitivePickup("Мяч",PrimitiveType.Sphere,new Vector3(.26f,.26f,.26f),new Color(.85f,.3f,.12f),.2f);
            var cylinder=PrimitivePickup("Цилиндр",PrimitiveType.Cylinder,new Vector3(.2f,.15f,.2f),new Color(.75f,.63f,.16f),.8f);
            var models=new[]{LabFurnishingBuilder.PickupBox(),book,weight,ball,cylinder};
            for(int i=1;i<24;i++)
            {
                Vector3 position;
                if(i<12)
                {
                    int table=i<10?i:i-2;
                    position=LabFurnishingBuilder.TablePositions[table]+new Vector3(i>=10?.45f:(table>=8?-.35f:0),.78f,0);
                }
                else if(i<18)
                {
                    int cabinet=(i-12)/3,level=(i-12)%3;
                    var parent=root.Find("Furniture/Cabinet_"+cabinet);
                    position=root.InverseTransformPoint(parent.TransformPoint(new Vector3(0,.155f+level*.55f,-.07f)));
                }
                else if(i<20)
                {
                    var parent=root.Find("Furniture/Shelf_"+(i-18));var bounds=CityAssetCatalog.Bounds(parent);
                    position=root.InverseTransformPoint(parent.TransformPoint(new Vector3(0,bounds.max.y+.02f,0)));
                }
                else position=new[]{new Vector3(-12,.03f,8.7f),new Vector3(10,.03f,0),new Vector3(7,.03f,3.8f),new Vector3(2,.03f,-8.5f)}[i-20];
                var item=(GameObject)PrefabUtility.InstantiatePrefab(models[i%models.Length],props);item.name="Pickup_"+i.ToString("00");item.transform.localPosition=position;
            }
            var switchRoot=Node("LightSwitch");Box("Housing",switchRoot.transform,Vector3.zero,new Vector3(.12f,.36f,.25f),Material("SwitchHousing",new Color(.18f,.23f,.27f)));
            Box("Button",switchRoot.transform,new Vector3(.075f,0,0),new Vector3(.04f,.16f,.12f),Material("SwitchButton",new Color(.1f,.65f,.45f)),false);
            switchRoot.AddComponent<LightSwitch>();var switchPrefab=SavePrefab(switchRoot,"LightSwitch");
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(switchPrefab,root);instance.transform.localPosition=new Vector3(-13.8f,1.3f,-6);
            var controller=instance.GetComponent<LightSwitch>();var lighting=root.Find("Lighting");
            controller.lights=lighting.GetComponentsInChildren<Light>();controller.panels=lighting.GetComponentsInChildren<Renderer>();
            controller.onMaterial=Material("PanelOn",new Color(.8f,.92f,1),true);controller.offMaterial=Material("PanelOff",new Color(.12f,.15f,.18f));controller.SetState(true);
            PrefabUtility.RecordPrefabInstancePropertyModifications(controller);
            // Reusable fixture with no real-time shadows. Existing layout remains unchanged.
            var fixture=Node("CeilingFixture");Box("Panel",fixture.transform,Vector3.zero,new Vector3(2,.06f,1),controller.onMaterial,false);
            var fixtureLight=Node("Light",fixture.transform);fixtureLight.transform.localPosition=Vector3.down*.32f;
            var light=fixtureLight.AddComponent<Light>();light.type=LightType.Point;light.range=15;light.intensity=4;light.color=new Color(.82f,.91f,1);light.shadows=LightShadows.None;
            SavePrefab(fixture,"CeilingFixture");
            var decor=Node("Wayfinding",root).transform;
            Label("PHYSICS LAB  /  08-09",decor,new Vector3(0,3.25f,10.8f),0,new Color(.1f,.22f,.28f),.2f);
            Label("WORKBENCHES",decor,new Vector3(-13.8f,2.7f,2),-90,Color.white);
            Label("STORAGE",decor,new Vector3(13.6f,2.9f,0),90,Color.white);
            Label("RETURN TO CITY",decor,new Vector3(-10,3.5f,-9),180,new Color(.3f,.85f,1));
            Label("E  /  LIGHTS",decor,new Vector3(-13.7f,1.8f,-6),-90,Color.white,.08f);
            var strip=Material("FloorGuide",new Color(.08f,.48f,.55f));
            foreach(float x in new[]{-3.1f,3.1f})Box("CentralAreaEdge",decor,new Vector3(x,.003f,0),new Vector3(.055f,.004f,6.2f),strip,false);
            foreach(float z in new[]{-3.1f,3.1f})Box("CentralAreaEdge",decor,new Vector3(0,.003f,z),new Vector3(6.2f,.004f,.055f),strip,false);
            var display=Node("FixedDemonstration",decor).transform;
            Box("Plinth",display,new Vector3(-1,0.35f,10),new Vector3(2,.7f,.65f),Material("DisplayPlinth",new Color(.13f,.2f,.25f)));
            foreach(float x in new[]{-1.65f,-1f,-.35f})Box("Specimen",display,new Vector3(x,.95f,10),new Vector3(.3f,.5f,.3f),Material("Specimen",new Color(.2f,.6f,.65f)));
            EditorSceneManager.MarkSceneDirty(lab);SaveStage("Complete");Debug.Log("PORTAL_LAB: 24 pickups, light switch and laboratory wayfinding saved");
        }
        [MenuItem("Tools/Portal Lab/6b Correct Presentation")]
        static void CorrectPresentation()
        {
            var lab=OpenLab();var root=lab.GetRootGameObjects().Single(r=>r.name=="Laboratory").transform;
            var lightSwitch=root.GetComponentInChildren<LightSwitch>();
            lightSwitch.offMaterial=CityAssetCatalog.Required<Material>("Assets/Materials/Lab/PanelOff.mat");
            lightSwitch.SetState(true);PrefabUtility.RecordPrefabInstancePropertyModifications(lightSwitch);
            foreach(var label in root.GetComponentsInChildren<TextMesh>())
            {
                float yaw=label.text.Contains("PHYSICS")?0:label.text=="STORAGE"?90:label.text=="WORKBENCHES"||label.text.Contains("LIGHTS")?-90:180;
                label.transform.localRotation=Quaternion.Euler(0,yaw,0);
            }
            for(int i=0;i<4;i++)
            {
                var shelf=root.Find("Furniture/Shelf_"+i);shelf.localRotation=Quaternion.Euler(0,-90,0);PrefabUtility.RecordPrefabInstancePropertyModifications(shelf);
            }
            for(int i=2;i<4;i++)
            {
                var cabinet=root.Find("Furniture/Cabinet_"+i);cabinet.localRotation=Quaternion.Euler(0,-90,0);PrefabUtility.RecordPrefabInstancePropertyModifications(cabinet);
            }
            EditorSceneManager.MarkSceneDirty(lab);SaveStage("Presentation");
        }
    }
}
