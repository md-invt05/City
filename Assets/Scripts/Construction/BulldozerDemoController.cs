using System.Linq;
using UnityEngine;
namespace CityLab.Construction
{
    public sealed class BulldozerDemoController:MonoBehaviour
    {
        public BulldozerController machine;
        public ConstructionMaterial[] materials;
        public EarthworkLevelingDemo earthworkDemo;
        public enum Stage{Idle,Raising,Approaching,Lowering,Pushing,Braking,Lifting,Reversing,Stopping,Completed,Failed}
        public Stage State{get;private set;}
        public int Pushed{get;private set;}
        public string Failure{get;private set;}
        public bool Running=>State!=Stage.Idle&&State!=Stage.Completed&&State!=Stage.Failed;
        float elapsed;Vector3 start,pushStart;Vector3[] positions;
        void Awake()=>start=machine.transform.position;
        void Enter(Stage state){State=state;elapsed=0;}
        public void ResetDemo(){State=Stage.Idle;Pushed=0;Failure="";if(earthworkDemo)earthworkDemo.ResetDemo();}
        public bool Begin()
        {
            if(earthworkDemo){bool started=earthworkDemo.Begin();State=started?Stage.Approaching:Stage.Failed;Failure=earthworkDemo.Failure;return started;}
            if(Vector3.Distance(machine.transform.position,start)>.5f){Failure="Сначала Reset Demo";State=Stage.Failed;return false;}
            positions=materials.Select(m=>m.Body.position).ToArray();Pushed=0;Enter(Stage.Raising);return true;
        }
        public void Tick(float dt)
        {
            if(earthworkDemo)
            {
                earthworkDemo.Tick(dt);Pushed=earthworkDemo.Passes;
                if(!earthworkDemo.Running){State=earthworkDemo.State==EarthworkLevelingDemo.Phase.Complete?Stage.Completed:Stage.Failed;Failure=earthworkDemo.Failure;}
                return;
            }
            if(!Running||machine.scope.Paused)return;elapsed+=dt;var frame=ConstructionInputFrame.Stopped;
            if(elapsed>20){Failure="Тайм-аут бульдозера: "+State;Enter(Stage.Failed);return;}
            switch(State)
            {
                case Stage.Raising:frame.Boom=1;if(machine.Lift>=19.9f)Enter(Stage.Approaching);break;
                case Stage.Approaching:frame.Brake=false;frame.Drive=.4f;if(Vector3.Distance(machine.transform.position,start)>.35f)Enter(Stage.Lowering);break;
                case Stage.Lowering:frame.Boom=-1;if(machine.Lift<.1f){pushStart=machine.transform.position;Enter(Stage.Pushing);}break;
                case Stage.Pushing:frame.Brake=false;frame.Drive=1;if(Vector3.Distance(machine.transform.position,pushStart)>=9)Enter(Stage.Braking);break;
                case Stage.Braking:if(elapsed>2){for(int i=0;i<materials.Length;i++)if(materials[i].Body.position.z-positions[i].z>=5)Pushed++;if(Pushed<5){Failure="Менее пяти материалов сдвинуты на 5 м";Enter(Stage.Failed);}else Enter(Stage.Lifting);}break;
                case Stage.Lifting:frame.Boom=1;if(machine.Lift>=19.9f)Enter(Stage.Reversing);break;
                case Stage.Reversing:frame.Brake=false;frame.Drive=-.5f;if(elapsed>=2)Enter(Stage.Stopping);break;
                case Stage.Stopping:if(elapsed>2&&machine.Speed<.15f)Enter(Stage.Completed);break;
            }
            machine.Step(frame,dt);
        }
    }
}
