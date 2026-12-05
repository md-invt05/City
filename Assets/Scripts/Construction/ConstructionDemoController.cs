using System.Linq;
using CityLab.Lab;
using UnityEngine;
using UnityEngine.InputSystem;
namespace CityLab.Construction
{
    public sealed class ConstructionDemoController : MonoBehaviour
    {
        public ExcavatorDemoController excavator;
        public TruckDemoController truck;
        public BulldozerDemoController bulldozer;
        public CraneDemoController crane;
        public bool UseDemoCamera=true;
        public ConstructionDemoReset reset;
        public bool IsDemoRunning { get; private set; }
        public string Message { get; private set; }="Готово. 1 — погрузка экскаватором; F6 — сброс";
        ConstructionMachine[] machines;
        bool[] previousExternal;
        CityInputReader input; FirstPersonMotor motor; FirstPersonLook look; CharacterController capsule;
        bool oldInput,oldMotor,oldLook,oldCapsule;
        Camera view; Vector3 cameraPosition; Quaternion cameraRotation;
        bool chainTruck, truckPhase, dozerPhase, cranePhase, full;
        void Awake() { machines=GetComponentsInChildren<ConstructionMachine>(); previousExternal=new bool[machines.Length]; }
        bool Acquire()
        {
            if(CityLab.EngineInspection.EngineInspectionSession.Current)return false;
            if(IsDemoRunning || reset.Busy || machines.Any(m=>m.Controlled || m.scope.Paused)) return false;
            motor=FindFirstObjectByType<FirstPersonMotor>();
            if(!motor) return false;
            var pickup=motor.GetComponent<PlayerPickup>(); if(pickup && !pickup.TryRelease()) { Message="Сначала безопасно отпустите предмет"; return false; }
            input=motor.GetComponent<CityInputReader>(); look=motor.GetComponent<FirstPersonLook>(); capsule=motor.GetComponent<CharacterController>(); view=Camera.main;
            oldInput=input.Suspended;oldMotor=motor.ExternalSimulation;oldLook=look.enabled;oldCapsule=capsule.enabled;
            cameraPosition=view.transform.localPosition;cameraRotation=view.transform.localRotation;
            input.Suspended=true;motor.ExternalSimulation=true;look.enabled=false;capsule.enabled=false;input.SetCapture(false);
            for(int i=0;i<machines.Length;i++) { previousExternal[i]=machines[i].ExternalSimulation;machines[i].ExternalSimulation=true;machines[i].DemoOwned=true; }
            IsDemoRunning=true;return true;
        }
        void Release()
        {
            if(!IsDemoRunning) return;
            for(int i=0;i<machines.Length;i++) { machines[i].Input=ConstructionInputFrame.Stopped;machines[i].ExternalSimulation=previousExternal[i];machines[i].DemoOwned=false; }
            view.transform.localPosition=cameraPosition;view.transform.localRotation=cameraRotation;
            input.Suspended=oldInput;motor.ExternalSimulation=oldMotor;look.enabled=oldLook;capsule.enabled=oldCapsule;
            IsDemoRunning=false;
            excavator.machine.bucket.CaptureEnabled=true;
        }
        public bool RunExcavator()
        {
            if(!Acquire()) return false;
            chainTruck=truckPhase=dozerPhase=cranePhase=full=false;
            if(!excavator.Begin()) { Message=excavator.Failure;Release();return false; }
            return true;
        }
        public bool RunTruck()
        {
            if(!truck || !Acquire()) return false;
            chainTruck=true;truckPhase=dozerPhase=cranePhase=full=false;
            truck.machine.dumpBed.cargo.Refresh();
            if(truck.machine.dumpBed.earthwork?truck.machine.dumpBed.earthwork.soil.Volume>=.1f:truck.machine.dumpBed.cargo.Count>=6) { truckPhase=true; if(!truck.Begin()) { Message=truck.Failure;Release();return false; } }
            else if(!excavator.Begin()) { Message=excavator.Failure;Release();return false; }
            return true;
        }
        public bool RunBulldozer()
        {
            if(!bulldozer||!Acquire())return false;
            dozerPhase=true;chainTruck=truckPhase=cranePhase=full=false;
            if(!bulldozer.Begin()){Message=bulldozer.Failure;Release();return false;}return true;
        }
        public bool RunCrane()
        {
            if(!crane||!Acquire())return false;cranePhase=true;chainTruck=truckPhase=dozerPhase=full=false;
            if(!crane.Begin()){Message=crane.Failure;Release();return false;}return true;
        }
        public bool RunFull(){if(!crane||!bulldozer||!RunTruck())return false;full=true;return true;}
        public bool ResetDemo()
        {
            if(reset.Busy) return false;
            if(!IsDemoRunning && !Acquire()) return false;
            excavator.ResetDemo();if(truck)truck.ResetDemo();if(bulldozer)bulldozer.ResetDemo();if(crane)crane.ResetDemo(); chainTruck=truckPhase=dozerPhase=cranePhase=full=false; reset.Begin(); Message="Reset: восстановление исходного состояния";return true;
        }
        void Update()
        {
            var k=Keyboard.current; if(k==null || machines.Any(m=>m.scope.Paused)) return;
            if(k.f6Key.wasPressedThisFrame) ResetDemo();
            else if(k.digit1Key.wasPressedThisFrame) RunExcavator();
            else if(k.digit2Key.wasPressedThisFrame) RunTruck();
            else if(k.digit3Key.wasPressedThisFrame) RunBulldozer();
            else if(k.digit4Key.wasPressedThisFrame) RunCrane();
            else if(k.f5Key.wasPressedThisFrame)RunFull();
        }
        void FixedUpdate()
        {
            if(!IsDemoRunning || machines.Any(m=>m.scope.Paused)) return;
            if(reset.Busy) { reset.Tick(); if(!reset.Busy) { Message="Idle — сброс завершён"; Release(); } return; }
            if(cranePhase)
            {
                crane.Tick(Time.fixedDeltaTime);
                foreach(var machine in machines)if(machine!=crane.machine)machine.Step(ConstructionInputFrame.Stopped,Time.fixedDeltaTime);
                Message="Crane Demo: "+crane.State+" • подъём: "+crane.Lifted.ToString("F1")+" м";
                if(!crane.Running){if(crane.State==CraneDemoController.Stage.Failed)Message=crane.Failure;else if(full)Message="Full Construction Demo — Completed";Release();}return;
            }
            if(dozerPhase)
            {
                bulldozer.Tick(Time.fixedDeltaTime);
                foreach(var machine in machines)if(machine!=bulldozer.machine)machine.Step(ConstructionInputFrame.Stopped,Time.fixedDeltaTime);
                Message="Bulldozer Demo: "+(bulldozer.earthworkDemo?bulldozer.earthworkDemo.State.ToString():bulldozer.State.ToString())+" • проходов: "+bulldozer.Pushed;
                if(!bulldozer.Running){if(bulldozer.State==BulldozerDemoController.Stage.Failed)Message=bulldozer.Failure;else if(full){dozerPhase=false;cranePhase=true;if(crane.Begin())return;}Release();}return;
            }
            if(truckPhase)
            {
                truck.Tick(Time.fixedDeltaTime);
                foreach(var machine in machines) if(machine!=truck.machine) machine.Step(ConstructionInputFrame.Stopped,Time.fixedDeltaTime);
                Message="Truck Demo: "+truck.State+" • путь: "+truck.Travelled.ToString("F1")+" м • точка "+truck.Waypoint;
                if(!truck.Running) { if(truck.State==TruckDemoController.Stage.Failed) Message=truck.Failure;else if(full){truckPhase=false;dozerPhase=true;if(bulldozer.Begin())return;}Release(); }return;
            }
            excavator.Tick(Time.fixedDeltaTime);
            foreach(var machine in machines) if(machine!=excavator.machine) machine.Step(ConstructionInputFrame.Stopped,Time.fixedDeltaTime);
            Message="Excavator Demo: "+excavator.State+" • ковшей: "+excavator.Scoops+" • грунт: "+excavator.LoadedSoil.ToString("F2")+" м³";
            if(!excavator.Running)
            {
                if(chainTruck && excavator.State==ExcavatorDemoController.Stage.Completed) { truckPhase=true;if(truck.Begin())return;Message=truck.Failure; }
                else if(excavator.State==ExcavatorDemoController.Stage.Failed) Message=excavator.Failure;
                Release();
            }
        }
        void LateUpdate()
        {
            if(!UseDemoCamera || !IsDemoRunning || reset.Busy || machines.Any(m=>m.scope.Paused)) return;
            Vector3 target=excavator.machine.transform.position+new Vector3(3,2,3),eye=excavator.machine.transform.position+new Vector3(13,9,13);
            if(excavator.machine.bucket.earthwork)
            {
                bool digging=excavator.State==ExcavatorDemoController.Stage.Preparing||excavator.State==ExcavatorDemoController.Stage.Scooping||excavator.State==ExcavatorDemoController.Stage.Settling||excavator.State==ExcavatorDemoController.Stage.Closing;
                target=digging?new Vector3(172.6f,.1f,33.6f):excavator.truck.transform.position+Vector3.up*1.8f;
                eye=target+(digging?new Vector3(6,4,3):new Vector3(5,4,-6));
            }
            if(truckPhase) { target=truck.machine.transform.position+Vector3.up*1.5f;eye=target+new Vector3(10,8,-12); }
            if(dozerPhase){target=bulldozer.machine.transform.position+new Vector3(0,1,3);eye=target+new Vector3(9,6,9);}
            if(cranePhase){target=crane.machine.hook.body.position;eye=crane.machine.transform.position+new Vector3(23,15,-26);}
            view.transform.position=Vector3.Lerp(view.transform.position,eye,1-Mathf.Exp(-4*Time.deltaTime));
            view.transform.rotation=Quaternion.Slerp(view.transform.rotation,Quaternion.LookRotation(target-view.transform.position),1-Mathf.Exp(-4*Time.deltaTime));
        }
        void OnGUI()
        {
            if(machines==null || machines.Any(m=>m.scope && m.scope.Paused)) return;
            GUI.Box(new Rect(18,250,530,215),"CONSTRUCTION DEMO\n"+Message);
            GUI.enabled=!IsDemoRunning;
            if(GUI.Button(new Rect(30,300,245,28),"1 — Excavator Demo")) RunExcavator();
            if(truck && GUI.Button(new Rect(30,335,245,28),"2 — Loading + Truck Demo")) RunTruck();
            if(bulldozer && GUI.Button(new Rect(30,370,245,28),"3 — Bulldozer Demo"))RunBulldozer();
            if(crane && GUI.Button(new Rect(285,335,245,28),"4 — Crane Demo"))RunCrane();
            if(crane && bulldozer && GUI.Button(new Rect(285,370,245,28),"F5 — Full Construction Demo"))RunFull();
            GUI.enabled=!reset.Busy;
            if(GUI.Button(new Rect(285,300,245,28),"F6 — Reset Demo")) ResetDemo();
            GUI.enabled=true;
        }
    }
}
