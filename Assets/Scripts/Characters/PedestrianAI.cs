using UnityEngine;
namespace CityLab.Traffic
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class PedestrianAI : MonoBehaviour
    {
        public Vector3[] waypoints=new Vector3[0];
        public float walkingSpeed=1.3f;
        public int initialTarget;
        public Animator animator;
        public bool ExternalSimulation {get;set;}
        public float Travelled {get;private set;}
        public int WaypointsReached {get;private set;}
        public bool IsWalking {get;private set;}
        CharacterController body;int target;float waiting,verticalSpeed;System.Random random;
        readonly RaycastHit[] hits=new RaycastHit[16];
        void Awake(){body=GetComponent<CharacterController>();target=initialTarget;random=new System.Random(initialTarget+GetInstanceID());}
        void Update(){if(!ExternalSimulation)Step(Time.deltaTime);}
        public void Step(float dt)
        {
            if(waypoints.Length<2)return;
            Vector3 before=transform.position,delta=waypoints[target]-before;delta.y=0;bool blocked=false;
            if(delta.magnitude<.15f){target=(target+1)%waypoints.Length;WaypointsReached++;waiting=2+(float)random.NextDouble()*3;}
            waiting=Mathf.Max(0,waiting-dt);Vector3 direction=delta.normalized;
            int count=Physics.CapsuleCastNonAlloc(before+Vector3.up*.4f,before+Vector3.up*1.45f,.27f,direction,hits,.7f,~0,QueryTriggerInteraction.Ignore);
            for(int i=0;i<count;i++)if(hits[i].collider&&!hits[i].collider.transform.IsChildOf(transform)){blocked=true;break;}
            IsWalking=waiting<=0&&!blocked&&delta.magnitude>.15f;
            verticalSpeed=body.isGrounded?-2:Mathf.Max(-20,verticalSpeed-20*dt);
            if(IsWalking)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(direction),180*dt);
            body.Move((IsWalking?direction*Mathf.Min(walkingSpeed,delta.magnitude/dt):Vector3.zero)*dt+Vector3.up*(verticalSpeed*dt));
            Travelled+=Vector3.Distance(new Vector3(before.x,0,before.z),new Vector3(transform.position.x,0,transform.position.z));
            if(animator){animator.SetBool("Moving",IsWalking);animator.speed=IsWalking?walkingSpeed/1.3f:1;}
        }
        void OnDrawGizmosSelected(){Gizmos.color=Color.magenta;for(int i=0;i<waypoints.Length;i++)Gizmos.DrawLine(waypoints[i],waypoints[(i+1)%waypoints.Length]);}
    }
}
