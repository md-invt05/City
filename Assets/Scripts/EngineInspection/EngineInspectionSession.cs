using System.Collections.Generic;
using CityLab.Construction;
using CityLab.Lab;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CityLab.EngineInspection
{
    public sealed class EngineInspectionSession : MonoBehaviour
    {
        public static EngineInspectionSession Current {get;private set;}
        public TruckEngineService service;
        public GameObject stage;
        public Transform model;
        public EngineInspectionHUD hud;
        public bool IsOpen {get;private set;}
        public string Message {get;private set;}
        public EngineInspectionPart Selected {get;private set;}
        public bool Guidance {get;set;}
        public string GuideText
        {
            get
            {
                var s=service.state;
                if(s.ValveTrainInspected&&s.OilChecked&&s.Assembled)return "Проверка завершена: крышка закреплена, щуп установлен. Можно запускать двигатель.";
                if(!s.mechanism.Stopped)return "1. Нажмите «Стоп» и дождитесь полной остановки.";
                if(!s.ValveTrainInspected)
                {
                    for(int i=0;i<4;i++)if(!s.BoltLoose(i))return "2. Открутите четыре болта крышки по очереди.";
                    return "3. Поднимите крышку клапанов.";
                }
                if(!s.OilChecked)return "4. Осмотрите клапаны, затем извлеките щуп и проверьте уровень.";
                if(s.DipstickRemoved)return "5. Уровень проверен. Верните масляный щуп на место.";
                if(s.CoverRemoved)return "6. Установите крышку клапанов.";
                return "7. Затяните все четыре болта крышки, затем запустите двигатель.";
            }
        }
        PlayerInteraction interaction;CityInputReader input;FirstPersonMotor motor;FirstPersonLook look;
        Camera view;Transform parent;Vector3 cameraPosition;Quaternion cameraRotation;
        float fov,near,far;int mask;CameraClearFlags clear;Color background;
        bool oldInput,oldMotor,oldLook,oldInteraction,oldCapture,oldKinematic;
        readonly List<(Behaviour component,bool enabled)> hidden=new List<(Behaviour,bool)>();
        float yaw=35,pitch=25,distance=5.4f;Vector3 target=new Vector3(0,1.25f,0);
        int openedFrame;bool dipstickView;
        public bool TryOpen(PlayerInteraction player)
        {
            var truck=service.truck;var transition=SceneTransitionService.Instance;
            var demo=truck.GetComponentInParent<ConstructionDemoController>();
            if(Current || !player || !truck.scope || truck.scope.Paused || truck.Controlled || truck.DemoOwned || !truck.CanExit || (demo&&demo.IsDemoRunning) || (transition&&transition.Busy))
            {Message="Осмотр доступен после остановки техники и окончания демонстрации.";return false;}
            // Even programmatic entry respects the physical access distance.
            var access=truck.GetComponentInChildren<EngineInspectionAccess>();
            if(!access || Vector3.Distance(player.transform.position,access.transform.position)>3.5f)
            {Message="Подойдите к передней части учебного грузовика №2.";return false;}
            input=player.GetComponent<CityInputReader>();motor=player.GetComponent<FirstPersonMotor>();look=player.GetComponent<FirstPersonLook>();
            var control=player.GetComponent<ConstructionControlSession>();
            if(input.Suspended || (control&&control.Active))return false;
            var pickup=player.GetComponent<PlayerPickup>();if(pickup&&!pickup.TryRelease()){Message="Безопасно отпустите предмет перед осмотром.";return false;}
            interaction=player;view=player.view?player.view:player.GetComponentInChildren<Camera>();if(!view)return false;
            parent=view.transform.parent;cameraPosition=view.transform.localPosition;cameraRotation=view.transform.localRotation;
            fov=view.fieldOfView;near=view.nearClipPlane;far=view.farClipPlane;mask=view.cullingMask;clear=view.clearFlags;background=view.backgroundColor;
            oldInput=input.Suspended;oldMotor=motor.ExternalSimulation;oldLook=look.enabled;oldInteraction=player.enabled;oldCapture=input.Captured;
            look.SynchronizePitchFromView();
            oldKinematic=truck.chassis.isKinematic;
            Current=this;IsOpen=true;openedFrame=Time.frameCount;
            truck.Input=ConstructionInputFrame.Stopped;truck.chassis.isKinematic=true;
            input.Suspended=true;motor.ExternalSimulation=true;look.enabled=false;player.enabled=false;input.SetCapture(false);
            hidden.Clear();
            foreach(var root in truck.gameObject.scene.GetRootGameObjects())foreach(var behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
                if(behaviour is WalkthroughHUD || behaviour is CityLab.Traffic.DynamicCityHUD || behaviour is ConstructionDemoController)Hide(behaviour);
            var interactionHud=player.GetComponent<InteractionHUD>();if(interactionHud)Hide(interactionHud);
            stage.SetActive(true);view.transform.SetParent(null,true);view.cullingMask=1<<LayerMask.NameToLayer("EngineInspection");
            view.clearFlags=CameraClearFlags.SolidColor;view.backgroundColor=new Color(.025f,.04f,.06f);view.fieldOfView=43;view.nearClipPlane=.03f;view.farClipPlane=40;
            Selected=null;Message="";SetView(0);return true;
        }
        void Hide(Behaviour component){hidden.Add((component,component.enabled));component.enabled=false;}
        public void Close()
        {
            if(!IsOpen)return;
            service.state.mechanism.Halt();
            if(view)
            {
                view.transform.SetParent(parent,false);view.transform.localPosition=cameraPosition;view.transform.localRotation=cameraRotation;
                view.fieldOfView=fov;view.nearClipPlane=near;view.farClipPlane=far;view.cullingMask=mask;view.clearFlags=clear;view.backgroundColor=background;
            }
            stage.SetActive(false);
            if(service.truck.chassis)service.truck.chassis.isKinematic=oldKinematic;
            foreach(var entry in hidden)if(entry.component)entry.component.enabled=entry.enabled;
            hidden.Clear();
            if(motor)motor.ExternalSimulation=oldMotor;if(look)look.enabled=oldLook;if(interaction)interaction.enabled=oldInteraction;
            if(input){input.Suspended=oldInput;input.SetCapture(oldCapture&&Application.isFocused);}
            IsOpen=false;if(Current==this)Current=null;
        }
        void OnDisable()=>Close();
        void OnApplicationFocus(bool focused){if(!focused&&IsOpen)service.state.mechanism.Stop();}
        void Update()
        {
            if(!IsOpen)return;
            if(!service.truck.scope || service.truck.scope.Paused){Close();return;}
            if(Time.frameCount>openedFrame && Keyboard.current?.escapeKey.wasPressedThisFrame==true){Close();return;}
            service.state.Step(Time.deltaTime);service.state.mechanism.Step(Time.deltaTime);
            if(!Application.isFocused || Mouse.current==null)return;
            var mouse=Mouse.current;
            if(!hud.OwnsPointer(mouse.position.ReadValue()))
            {
                if(mouse.rightButton.isPressed){var d=mouse.delta.ReadValue();yaw+=d.x*.2f;pitch=Mathf.Clamp(pitch-d.y*.2f,5,70);}
                distance=Mathf.Clamp(distance-mouse.scroll.ReadValue().y*.002f,1.5f,7);
                if(mouse.leftButton.wasPressedThisFrame)
                {
                    SelectAt(mouse.position.ReadValue());
                }
            }
        }
        void LateUpdate(){if(IsOpen)PlaceCamera();}
        public EngineInspectionPart SelectAt(Vector2 screenPosition)
        {
            if(!IsOpen||hud.OwnsPointer(screenPosition))return Selected;
            Selected=Physics.Raycast(view.ScreenPointToRay(screenPosition),out var hit,30,view.cullingMask,QueryTriggerInteraction.Ignore)?hit.collider.GetComponentInParent<EngineInspectionPart>():null;
            return Selected;
        }
        void PlaceCamera()
        {
            if(dipstickView)target=model.InverseTransformPoint(service.state.dipstick.position)+Vector3.up*.32f;
            var rotation=Quaternion.Euler(pitch,yaw,0);var center=model.TransformPoint(target);
            view.transform.SetPositionAndRotation(center+rotation*Vector3.back*distance,rotation);
        }
        public void SetView(int preset)
        {
            dipstickView=preset==2;yaw=preset==2?0:35;pitch=preset==1?42:preset==2?5:25;
            target=preset==1?new Vector3(0,1.95f,0):preset==2?model.InverseTransformPoint(service.state.dipstick.position)+Vector3.up*.2f:new Vector3(0,1.3f,0);
            distance=preset==1?3.8f:preset==2?1.5f:6.2f;PlaceCamera();
        }
        public bool Act(ServiceAction action)
        {
            bool result=service.state.TryServiceAction(action);
            if(result&&action==ServiceAction.Dipstick)SetView(2);return result;
        }
    }
}
