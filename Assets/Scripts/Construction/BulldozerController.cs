using UnityEngine;
namespace CityLab.Construction
{
    public sealed class BulldozerController:ConstructionMachine
    {
        public TrackedDrive drive;
        public Transform bladeTarget;
        public KinematicWorkGroup blade;
        public BladeSoil earthwork;
        public float Lift {get;private set;}
        public bool MovingBlade {get;private set;}
        public override string Controls=>"WASD — гусеницы • T/G — поднять/опустить отвал";
        public override string Status=>"Отвал: "+Lift.ToString("F1")+"° • Материал перемещается только физическим контактом";
        public override bool CanExit=>base.CanExit&&!MovingBlade;
        public void ResetDemo(){Lift=0;MovingBlade=false;bladeTarget.localRotation=Quaternion.identity;}
        protected override void Awake()
        {
            base.Awake();drive.turnGain=20;drive.maxTurnAcceleration=8;var cs=GetComponentsInChildren<Collider>();
            for(int i=0;i<cs.Length;i++)for(int j=i+1;j<cs.Length;j++)Physics.IgnoreCollision(cs[i],cs[j]);
        }
        public override void Step(ConstructionInputFrame frame,float dt)
        {
            if(scope&&scope.Paused)return;dt=Mathf.Clamp(dt,0,.05f);
            drive.Step(frame.Drive,frame.Steer,frame.Brake,dt);
            float next=Mathf.Clamp(Lift+frame.Boom*12*dt,0,20);
            bladeTarget.localRotation=Quaternion.Euler(-next,0,0);
            bool clear=blade.ClearAtTarget();MovingBlade=clear&&Mathf.Abs(next-Lift)>.001f;
            if(clear){Lift=next;BlockedReason="";}else{bladeTarget.localRotation=Quaternion.Euler(-Lift,0,0);BlockedReason="Отвал упирается в препятствие";}
            blade.Move();
            if(earthwork)earthwork.Step(dt);
        }
    }
}
