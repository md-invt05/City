using UnityEngine;
namespace CityLab.Construction
{
    public sealed class CraneController:ConstructionMachine
    {
        public Transform rotatingTop,trolley;
        public CraneHook hook;
        public LineRenderer[] ropes;
        public float Yaw {get;private set;}=180;
        public float Radius {get;private set;}=15;
        public float Height {get;private set;}=1.3f;
        float yawSpeed,radialSpeed,liftSpeed;bool grabHeld;
        public float MechanismSpeed=>Mathf.Max(Mathf.Abs(yawSpeed)*Mathf.Deg2Rad*Radius,Mathf.Abs(radialSpeed),Mathf.Abs(liftSpeed));
        public override bool CanExit=>MechanismSpeed<.05f;
        public override string Controls=>"A/D — поворот • W/S — тележка • T/G — крюк • F — захват/освобождение";
        public override string Status=>"Вылет "+Radius.ToString("F1")+" м • Высота "+Height.ToString("F1")+" м • "+(hook.Load?hook.Load.name:"Крюк свободен");
        public void ResetDemo(){hook.Release();Yaw=180;Radius=15;Height=1.3f;yawSpeed=radialSpeed=liftSpeed=0;grabHeld=false;VisualPose();}
        void VisualPose()
        {
            rotatingTop.localRotation=Quaternion.Euler(0,Yaw,0);trolley.localPosition=new Vector3(0,.33f,Radius);
        }
        public override void Step(ConstructionInputFrame frame,float dt)
        {
            if(scope&&scope.Paused)return;dt=Mathf.Clamp(dt,0,.05f);
            yawSpeed=Mathf.MoveTowards(yawSpeed,frame.Steer*8,8*dt);
            radialSpeed=Mathf.MoveTowards(radialSpeed,frame.Drive,1*dt);
            liftSpeed=Mathf.MoveTowards(liftSpeed,frame.Boom,1*dt);
            float yaw=Yaw+yawSpeed*dt,radius=Mathf.Clamp(Radius+radialSpeed*dt,4,29),height=Mathf.Clamp(Height+liftSpeed*dt,.8f,22);
            Vector3 position=transform.TransformPoint(Quaternion.Euler(0,yaw,0)*new Vector3(0,height,radius));
            if(hook.ClearMovement(position)) {Yaw=yaw;Radius=radius;Height=height;hook.body.MovePosition(position);hook.body.MoveRotation(transform.rotation*Quaternion.Euler(0,yaw,0));BlockedReason="";}
            else {yawSpeed=radialSpeed=liftSpeed=0;BlockedReason=hook.Reason;}
            VisualPose();
            if(frame.Grab&&!grabHeld){if(hook.Load)hook.Release();else if(!hook.TryAttach(MechanismSpeed))BlockedReason=hook.Reason;}
            grabHeld=frame.Grab;
        }
        void LateUpdate()
        {
            if(scope&&scope.Paused)return;
            for(int i=0;i<ropes.Length;i++)
            {
                float side=i==0?-.14f:.14f;
                ropes[i].SetPosition(0,trolley.TransformPoint(new Vector3(side,-.07f,0)));
                ropes[i].SetPosition(1,hook.body.transform.TransformPoint(new Vector3(side,.65f,0)));
            }
        }
    }
}
