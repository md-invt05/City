using UnityEngine;
namespace CityLab.Construction
{
    // Route, alignment and passes all use the production tracked drive; no positioning shortcuts.
    public sealed class EarthworkLevelingDemo : MonoBehaviour
    {
        public BulldozerController machine;
        public TruckSoil source;
        public enum Phase { Idle,Travel,Align,Lower,Push,Lift,Reverse,Settle,Complete,Failed }
        public Phase State {get;private set;}
        public string Failure {get;private set;}
        public int Passes {get;private set;}
        public float BeforeMaximum {get;private set;}
        public double BeforeVariance {get;private set;}
        public float AfterMaximum {get;private set;}
        public double AfterVariance {get;private set;}
        Vector3 mound;Vector3[] route;int waypoint;float elapsed;DeformableTerrain zone;
        public bool Running=>State!=Phase.Idle&&State!=Phase.Complete&&State!=Phase.Failed;
        public void ResetDemo(){State=Phase.Idle;Passes=0;Failure="";}
        void Enter(Phase phase){State=phase;elapsed=0;}
        public bool Begin()
        {
            mound=source.LastDepositPoint;zone=DeformableTerrain.At(mound);
            if(!zone||source.Deposited<.1f){Failure="Сначала создайте насыпь грузовиком (2)";Enter(Phase.Failed);return false;}
            zone.Statistics(out _,out var maximum,out _,out var variance);BeforeMaximum=maximum;BeforeVariance=variance;
            route=new[]{new Vector3(175,0,-27),new Vector3(204,0,-27),new Vector3(mound.x,0,-24),new Vector3(mound.x,0,mound.z-7)};
            Passes=waypoint=0;Enter(Phase.Travel);return true;
        }
        ConstructionInputFrame Navigate(Vector3 destination,bool reverse=false)
        {
            var d=destination-machine.transform.position;d.y=0;
            float angle=Vector3.SignedAngle(reverse?-machine.transform.forward:machine.transform.forward,d,Vector3.up);
            return new ConstructionInputFrame{Drive=Mathf.Abs(angle)<15?(reverse?-.65f:.65f):0,Steer=Mathf.Clamp(angle/20,-1,1),Brake=false,Boom=1};
        }
        public void Tick(float dt)
        {
            if(!Running||machine.scope.Paused)return;elapsed+=dt;
            if(elapsed>90){Failure="Выравнивание: тайм-аут "+State+" / "+machine.BlockedReason;Enter(Phase.Failed);return;}
            var frame=ConstructionInputFrame.Stopped;
            switch(State)
            {
                case Phase.Travel:
                    frame=Navigate(route[waypoint]);var delta=route[waypoint]-machine.transform.position;delta.y=0;
                    if(delta.magnitude<.6f){if(++waypoint>=route.Length)Enter(Phase.Align);}break;
                case Phase.Align:
                    float yaw=Mathf.DeltaAngle(machine.transform.eulerAngles.y,0);frame.Steer=Mathf.Clamp(yaw/15,-1,1);frame.Boom=1;frame.Brake=false;
                    if(Mathf.Abs(yaw)<1&&machine.Speed<.15f)Enter(Phase.Lower);break;
                case Phase.Lower:frame.Boom=-1;if(machine.Lift<.1f&&elapsed>1)Enter(Phase.Push);break;
                case Phase.Push:
                    frame.Drive=.55f;frame.Brake=false;frame.Steer=Mathf.Clamp(Mathf.DeltaAngle(machine.transform.eulerAngles.y,0)/15,-1,1);
                    if(machine.transform.position.z>=mound.z+.4f)Enter(Phase.Lift);break;
                case Phase.Lift:frame.Boom=1;if(machine.Lift>19.9f&&machine.Speed<.1f)Enter(Phase.Reverse);break;
                case Phase.Reverse:
                    frame.Drive=-.65f;frame.Brake=false;frame.Boom=1;frame.Steer=Mathf.Clamp(Mathf.DeltaAngle(machine.transform.eulerAngles.y,0)/15,-1,1);
                    if(machine.transform.position.z<=mound.z-7){Passes++;Enter(Passes<3?Phase.Align:Phase.Settle);}break;
                case Phase.Settle:
                    if(elapsed>3){zone.Flush();zone.Statistics(out _,out var maximum,out _,out var variance);AfterMaximum=maximum;AfterVariance=variance;Enter(Phase.Complete);}break;
            }
            machine.Step(frame,dt);
        }
    }
}
