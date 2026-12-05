using UnityEngine;
namespace CityLab.Construction
{
    // Commands the production controller; never positions cargo or mechanism transforms.
    public sealed class ExcavatorDemoController : MonoBehaviour
    {
        public ExcavatorController machine;
        public TruckController truck;
        public enum Stage { Idle, Preparing, Scooping, Settling, Closing, Raising, Slewing, OpenAboveBed, LowerToBed, Dumping, Unloading, ShakeBack, ShakeOut, LiftClear, Stowing, Completed, Failed }
        public Stage State { get; private set; }
        public string Failure { get; private set; }
        public int Loaded { get; private set; }
        public int Scoops {get;private set;}
        public float LoadedSoil => truck.dumpBed.earthwork ? truck.dumpBed.earthwork.soil.Volume : 0;
        bool SoilMode=>machine.bucket.earthwork;
        float elapsed;
        int shake;
        Vector3 start, truckStart;
        Quaternion rotation, truckRotation;
        void Awake() { start=machine.transform.position; truckStart=truck.transform.position; rotation=machine.transform.rotation; truckRotation=truck.transform.rotation; }
        public bool Running => State!=Stage.Idle && State!=Stage.Completed && State!=Stage.Failed;
        public void ResetDemo() { State=Stage.Idle; elapsed=0; Failure=""; Loaded=0; machine.bucket.CaptureEnabled=true; }
        public bool Begin()
        {
            if(Running) return false;
            if(Vector3.Distance(machine.transform.position,start)>.5f || Quaternion.Angle(machine.transform.rotation,rotation)>3 || Vector3.Distance(truck.transform.position,truckStart)>.5f || Quaternion.Angle(truck.transform.rotation,truckRotation)>3 || truck.Speed>.1f)
            { Fail("Машины не в позиции загрузки. Выполните Reset Demo."); return false; }
            shake=0; Scoops=0; Enter(Stage.Preparing); return true;
        }
        void Enter(Stage state) { State=state; elapsed=0; }
        void Fail(string reason) { Failure=reason; Enter(Stage.Failed); }
        bool Pose(Vector4 target,float dt)
        {
            var d=new Vector4(Mathf.DeltaAngle(machine.Yaw,target.x),target.y-machine.Boom,target.z-machine.Arm,target.w-machine.Curl);
            machine.Step(new ConstructionInputFrame { Brake=true,Platform=Mathf.Clamp(d.x/(20*dt),-1,1),Boom=Mathf.Clamp(-d.y/(15*dt),-1,1),Arm=Mathf.Clamp(d.z/(20*dt),-1,1),Bucket=Mathf.Clamp(d.w/(30*dt),-1,1)},dt);
            return Mathf.Abs(d.x)+Mathf.Abs(d.y)+Mathf.Abs(d.z)+Mathf.Abs(d.w)<.1f;
        }
        public void Tick(float dt)
        {
            if(!Running || machine.scope.Paused) return;
            elapsed+=dt;
            machine.bucket.CaptureEnabled=State==Stage.Scooping || State==Stage.Closing || State==Stage.Raising;
            if(elapsed>25) { Fail("Тайм-аут: "+State+" / "+machine.BlockedReason); return; }
            switch(State)
            {
                case Stage.Preparing: machine.Step(ConstructionInputFrame.Stopped,dt); if(elapsed>=2) Enter(Stage.Scooping); break;
                case Stage.Scooping:
                    if(SoilMode)
                    {
                        // Wide open approach, followed by an inward rake while curling closed.
                        float depth=48+Scoops*1.25f;
                        if(Pose(new Vector4(Scoops%2==0?-4:4,depth,-depth,-65),dt))Enter(Stage.Settling);
                        break;
                    }
                    // Matched progress preserves the calibrated approach through the real pile.
                    if(elapsed<44.5f/15) machine.Step(new ConstructionInputFrame{Brake=true,Boom=-1,Arm=-.75f,Bucket=-30f/44.5f*.5f},dt);
                    else if(Pose(new Vector4(0,44.5f,-44.5f,-30),dt)) Enter(Stage.Settling);
                    break;
                case Stage.Settling: machine.Step(ConstructionInputFrame.Stopped,dt); if(elapsed>=.3f) Enter(Stage.Closing); break;
                case Stage.Closing:
                    if(SoilMode)
                    {
                        float depth=48+Scoops*1.25f;
                        if(Pose(new Vector4(Scoops%2==0?-4:4,depth+3,-depth-6,15),dt))
                        {if(machine.bucket.earthwork.soil.Volume<.03f)Fail("Ковш не набрал грунт: "+machine.bucket.earthwork.soil.Volume);else Enter(Stage.Raising);}
                        break;
                    }
                    machine.Step(new ConstructionInputFrame{Brake=true,Bucket=.5f},dt);
                    if(elapsed>=1) { if(machine.bucket.Count<6) Fail("Внутри ковша меньше шести элементов"); else Enter(Stage.Raising); } break;
                case Stage.Raising: if(Pose(new Vector4(0,15,-15,25),dt)) Enter(Stage.Slewing); break;
                case Stage.Slewing: if(Pose(new Vector4(90,15,-15,25),dt)) Enter(Stage.LowerToBed); break;
                case Stage.LowerToBed: if(Pose(new Vector4(90,20,-20,25),dt))Enter(Stage.Dumping);break;
                case Stage.Dumping: if(Pose(new Vector4(90,20,-20,-85),dt)) Enter(Stage.Unloading); break;
                case Stage.Unloading:
                    machine.Step(ConstructionInputFrame.Stopped,dt);
                    if(SoilMode)
                    {
                        if(elapsed>=3 && machine.bucket.earthwork.soil.Volume<.001f){Scoops++;Loaded=truck.dumpBed.cargo.Count;Enter(Stage.LiftClear);}
                        break;
                    }
                    if(elapsed>=4) { truck.dumpBed.cargo.Refresh(); Loaded=truck.dumpBed.cargo.Count; if(Loaded<6 && shake++<2) Enter(Stage.ShakeBack); else if(Loaded<6 || machine.bucket.Count!=0) Fail("Недостаточно груза в кузове: "+Loaded); else Enter(Stage.LiftClear); } break;
                case Stage.ShakeBack: if(Pose(new Vector4(90,20,-20,-50),dt)) Enter(Stage.ShakeOut); break;
                case Stage.ShakeOut: if(Pose(new Vector4(90,20,-20,-85),dt)) Enter(Stage.Unloading); break;
                case Stage.LiftClear:if(Pose(new Vector4(90,15,-15,-85),dt))Enter(Stage.Stowing);break;
                case Stage.Stowing: if(Pose(Vector4.zero,dt)) Enter(SoilMode&&Scoops<4?Stage.Preparing:Stage.Completed); break;
            }
        }
    }
}
