using UnityEngine;
namespace CityLab.Construction
{
    public sealed class CraneDemoController:MonoBehaviour
    {
        public CraneController machine;
        public LiftPoint cargo;
        public enum Stage{Idle,Preparing,Attaching,Lifting,Rotating,Trolley,Lowering,Releasing,ClearHook,Returning,Completed,Failed}
        public Stage State{get;private set;}
        public string Failure{get;private set;}
        public bool Running=>State!=Stage.Idle&&State!=Stage.Completed&&State!=Stage.Failed;
        public float Lifted {get;private set;}
        float elapsed,startY;
        public void ResetDemo(){State=Stage.Idle;Failure="";Lifted=0;}
        void Enter(Stage state){State=state;elapsed=0;}
        void Fail(string text){Failure=text;Enter(Stage.Failed);}
        public bool Begin(){if(Running)return false;startY=cargo.material.Body.position.y;Lifted=0;Enter(Stage.Preparing);return true;}
        bool Pose(float yaw,float radius,float height,float dt)
        {
            float dy=Mathf.DeltaAngle(machine.Yaw,yaw),dr=radius-machine.Radius,dh=height-machine.Height;
            machine.Step(new ConstructionInputFrame{Steer=Mathf.Clamp(dy/2,-1,1),Drive=Mathf.Clamp(dr*2,-1,1),Boom=Mathf.Clamp(dh*2,-1,1)},dt);
            return Mathf.Abs(dy)<.1f&&Mathf.Abs(dr)<.05f&&Mathf.Abs(dh)<.05f&&machine.MechanismSpeed<.08f;
        }
        public void Tick(float dt)
        {
            if(!Running||machine.scope.Paused)return;elapsed+=dt;
            if(elapsed>65){Fail("Crane Demo: тайм-аут "+State+" / "+machine.BlockedReason);return;}
            Lifted=Mathf.Max(Lifted,cargo.material.Body.position.y-startY);
            switch(State)
            {
                case Stage.Preparing:if(Pose(180,15,1.3f,dt)&&elapsed>1)Enter(Stage.Attaching);break;
                case Stage.Attaching:machine.Step(ConstructionInputFrame.Stopped,dt);if(elapsed>.5f){if(machine.hook.TryAttach(machine.MechanismSpeed)&&machine.hook.Load==cargo)Enter(Stage.Lifting);else Fail(machine.hook.Reason);}break;
                case Stage.Lifting:if(Pose(180,15,7,dt))Enter(Stage.Rotating);break;
                case Stage.Rotating:if(Pose(45,15,7,dt))Enter(Stage.Trolley);break;
                case Stage.Trolley:if(Pose(45,Mathf.Sqrt(288),7,dt))Enter(Stage.Lowering);break;
                case Stage.Lowering:if(Pose(45,Mathf.Sqrt(288),1.75f,dt))Enter(Stage.Releasing);break;
                case Stage.Releasing:machine.Step(ConstructionInputFrame.Stopped,dt);if(elapsed>.5f){machine.hook.Release();Enter(Stage.ClearHook);}break;
                case Stage.ClearHook:if(Pose(45,Mathf.Sqrt(288),7,dt)&&elapsed>2)Enter(Stage.Returning);break;
                case Stage.Returning:if(Pose(180,15,7,dt))Enter(Stage.Completed);break;
            }
        }
    }
}
