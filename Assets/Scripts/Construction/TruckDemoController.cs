using UnityEngine;
namespace CityLab.Construction
{
    public sealed class TruckDemoController : MonoBehaviour
    {
        public TruckController machine;
        public Vector3[] route={new Vector3(178.1f,0,34),new Vector3(182,0,41),new Vector3(191,0,44),new Vector3(201,0,41),new Vector3(206,0,32),new Vector3(206,0,9),new Vector3(213,0,0),new Vector3(226,0,-5)};
        public enum Stage { Idle, Moving, Braking, Raising, Dumping, Lowering, Completed, Failed, Clearing, Parking }
        public Stage State { get; private set; }
        public string Failure { get; private set; }
        public float Travelled { get; private set; }
        public int InitialCargo { get; private set; }
        public int Waypoint { get; private set; }
        float elapsed,stillTime; Vector3 previous,clearStart;
        bool SoilMode=>machine.dumpBed.earthwork;
        float Soil=>SoilMode?machine.dumpBed.earthwork.soil.Volume:0;
        public bool Running=>State!=Stage.Idle&&State!=Stage.Completed&&State!=Stage.Failed;
        public void ResetDemo(){State=Stage.Idle;Waypoint=0;Travelled=0;Failure="";stillTime=0;}
        public bool Begin()
        {
            machine.dumpBed.cargo.Refresh();InitialCargo=machine.dumpBed.cargo.Count;
            if(SoilMode?Soil<.1f:InitialCargo<6){Failure="Сначала загрузите грунт экскаватором";State=Stage.Failed;return false;}
            Waypoint=0;Travelled=0;previous=machine.chassis.position;stillTime=0;Enter(Stage.Moving);return true;
        }
        void Enter(Stage stage){State=stage;elapsed=0;}
        void Fail(string reason){Failure=reason;Enter(Stage.Failed);machine.Step(ConstructionInputFrame.Stopped,Time.fixedDeltaTime);}
        public void Tick(float dt)
        {
            if(!Running||machine.scope.Paused)return;
            elapsed+=dt;float moved=Vector3.Distance(previous,machine.chassis.position);Travelled+=moved;previous=machine.chassis.position;
            if(elapsed>100){Fail("Truck Demo: тайм-аут "+State);return;}
            var frame=ConstructionInputFrame.Stopped;
            switch(State)
            {
                case Stage.Moving:
                    Vector3 delta=route[Waypoint]-machine.chassis.position;delta.y=0;
                    if(Waypoint<route.Length-1&&delta.magnitude<4){Waypoint++;delta=route[Waypoint]-machine.chassis.position;delta.y=0;}
                    if(Waypoint==route.Length-1&&delta.magnitude<1.5f+machine.Speed*machine.Speed/5){Enter(Stage.Braking);break;}
                    float angle=Vector3.SignedAngle(machine.transform.forward,delta,Vector3.up);
                    float desired=Mathf.Abs(angle)>15?2.5f:4;
                    frame=new ConstructionInputFrame{Drive=1,Steer=Mathf.Clamp(angle/30,-1,1),Brake=machine.Speed>desired+.2f};
                    stillTime=machine.Speed<.15f?stillTime+dt:0;
                    if(stillTime>8){Fail("Грузовик заблокирован на маршруте: "+Waypoint);return;}
                    break;
                case Stage.Braking:
                    if(machine.Speed<.08f&&elapsed>1){machine.dumpBed.cargo.Refresh();if(SoilMode?Soil<.1f:machine.dumpBed.cargo.Count<6){Fail("Груз потерян при перевозке");return;}Enter(Stage.Raising);}break;
                case Stage.Raising:frame.Boom=1;if(machine.dumpBed.Angle>=44.9f)Enter(Stage.Dumping);break;
                case Stage.Dumping:if(elapsed>5){machine.dumpBed.cargo.Refresh();if(SoilMode){if(Soil<.001f)Enter(Stage.Lowering);}else if(machine.dumpBed.cargo.Count!=0){Fail("Кузов не опустел");return;}else Enter(Stage.Lowering);}break;
                case Stage.Lowering:frame.Boom=-1;if(machine.dumpBed.Angle<.1f){if(SoilMode){clearStart=machine.transform.position;Enter(Stage.Clearing);}else if(machine.dumpBed.GateAngle<.1f)Enter(Stage.Completed);}break;
                case Stage.Clearing:frame=new ConstructionInputFrame{Drive=.5f,Brake=machine.Speed>1.8f};if(Vector3.Distance(clearStart,machine.transform.position)>8)Enter(Stage.Parking);break;
                case Stage.Parking:if(elapsed>2&&machine.Speed<.1f&&machine.dumpBed.GateAngle<.1f)Enter(Stage.Completed);break;
            }
            machine.Step(frame,dt);
        }
    }
}
