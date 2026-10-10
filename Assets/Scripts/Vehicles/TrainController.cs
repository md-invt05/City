using UnityEngine;
namespace CityLab.Traffic
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class TrainController : MonoBehaviour
    {
        public float westStop=-70,eastStop=70,maximumSpeed=6,acceleration=.6f,braking=.8f,dwellSeconds=10;
        public Transform[] wheels=new Transform[0];
        public Renderer[] eastLamps=new Renderer[0],westLamps=new Renderer[0];
        public Material whiteLight,redLight;
        public bool ExternalSimulation {get;set;}
        public float Speed {get;private set;}
        public int Arrivals {get;private set;}
        public float MaxStopError {get;private set;}
        public float Travelled {get;private set;}
        public bool Dwelling => dwell>0;
        Rigidbody body;float x,dwell,spin;int direction=1;Quaternion[] rest;
        void Awake(){body=GetComponent<Rigidbody>();x=transform.position.x;dwell=dwellSeconds;rest=new Quaternion[wheels.Length];for(int i=0;i<wheels.Length;i++)rest[i]=wheels[i].localRotation;SetLights();}
        void FixedUpdate(){if(!ExternalSimulation)Step(Time.fixedDeltaTime);}
        public void Step(float dt)
        {
            if(dwell>0){dwell=Mathf.Max(0,dwell-dt);return;}
            float target=direction>0?eastStop:westStop,remaining=Mathf.Abs(target-x);
            float desired=Mathf.Min(maximumSpeed,Mathf.Sqrt(2*braking*remaining));
            float next=Mathf.MoveTowards(Speed,desired,(desired<Speed?braking:acceleration)*dt);
            float move=Mathf.Min(remaining,(Speed+next)*.5f*dt);x+=direction*move;Travelled+=move;Speed=next;
            body.MovePosition(new Vector3(x,transform.position.y,transform.position.z));
            spin=(spin+direction*move/.43f*Mathf.Rad2Deg)%360;
            for(int i=0;i<wheels.Length;i++)if(wheels[i])wheels[i].localRotation=rest[i]*Quaternion.AngleAxis(spin,Vector3.right);
            if(remaining-move<.005f){MaxStopError=Mathf.Max(MaxStopError,Mathf.Abs(target-x));Speed=0;dwell=dwellSeconds;Arrivals++;direction=-direction;SetLights();}
        }
        void SetLights(){foreach(var r in eastLamps)if(r)r.sharedMaterial=direction>0?whiteLight:redLight;foreach(var r in westLamps)if(r)r.sharedMaterial=direction<0?whiteLight:redLight;}
    }
}
