using System.Collections.Generic;
using UnityEngine;
namespace CityLab.Traffic
{
    [RequireComponent(typeof(Rigidbody),typeof(VehicleSensor))]
    public sealed class CarAI : MonoBehaviour
    {
        public static readonly List<CarAI> Active=new List<CarAI>();
        public float Length=3.3f;
        public TrafficRoute initialRoute;
        public float initialDistance;
        public int seed=1;
        public bool ExternalSimulation {get;set;}
        public TrafficRoute Route {get;private set;}
        public TrafficRoute Next {get;private set;}
        public float Distance {get;private set;}
        public float Speed {get;private set;}
        public float Travelled {get;private set;}
        public string StopReason {get;private set;}
        public int TurnsCompleted {get;private set;}
        public int SignalStops {get;private set;}
        public int RedEntries {get;private set;}
        public float LeaderGap {get;private set;}
        public float LineDistance {get;private set;}
        public TrafficRoute forcedNext;
        Rigidbody body;VehicleSensor sensor;System.Random random;
        TrafficIntersection held;float releaseAt;float acceleration;bool countedStop;
        TrafficRoute yellowDecisionRoute;bool stopForYellow;
        void Awake() { body=GetComponent<Rigidbody>();sensor=GetComponent<VehicleSensor>();random=new System.Random(seed); }
        void OnEnable() { if(!Active.Contains(this))Active.Add(this); }
        void OnDisable() { Active.Remove(this);if(held)held.Release(this); }
        void Start() { if(!Route&&initialRoute)Initialize(initialRoute,initialDistance,seed); }
        public void Initialize(TrafficRoute route,float distance,int randomSeed)
        {
            if(held)held.Release(this);held=null;yellowDecisionRoute=null;random=new System.Random(randomSeed);Route=route;Distance=distance;Speed=0;acceleration=0;Travelled=0;TurnsCompleted=0;SignalStops=0;RedEntries=0;countedStop=false;ChooseNext();
            Vector3 p=Route.Position(Distance,out var f);body.position=p;body.rotation=Quaternion.LookRotation(f);transform.SetPositionAndRotation(p,body.rotation);
        }
        void ChooseNext()
        {
            if(forcedNext&&System.Array.IndexOf(Route.end.outgoing,forcedNext)>=0){Next=forcedNext;forcedNext=null;return;}
            var options=Route.end.outgoing;if(options.Length==0){Next=null;return;}
            float sum=0;foreach(var r in options)sum+=r.selectionWeight;
            float pick=(float)random.NextDouble()*sum;Next=options[options.Length-1];foreach(var r in options){pick-=r.selectionWeight;if(pick<=0){Next=r;break;}}
        }
        public Vector3 LookAhead(float amount)
        {
            float d=Distance+amount;var r=Route;
            if(d>r.Length&&Next){d-=r.Length;r=Next;if(d>r.Length&&r.end.outgoing.Length==1){d-=r.Length;r=r.end.outgoing[0];}}
            return r.Position(d,out _);
        }
        public bool ExitClear(TrafficRoute turn)
        {
            if(turn.end.outgoing.Length==0)return false;var exit=turn.end.outgoing[0];
            foreach(var other in Active)if(other!=this&&other.Route==exit&&other.Distance-other.Length*.5f<Length+2.7f)return false;
            return true;
        }
        void FixedUpdate() { if(!ExternalSimulation)Step(Time.fixedDeltaTime); }
        public void Step(float dt)
        {
            if(!Route||dt<=0)return;
            if(held&&Route.intersection!=held&&Travelled>=releaseAt){held.Release(this);held=null;}
            float target=Route.speedLimit,hardLimit=float.PositiveInfinity;StopReason="Cruise";LineDistance=float.PositiveInfinity;
            float remaining=Route.Length-Distance;
            if(Next)target=Mathf.Min(target,Mathf.Sqrt(Next.speedLimit*Next.speedLimit+6*Mathf.Max(0,remaining-Length*.5f)));
            else{hardLimit=Mathf.Max(0,remaining-Length*.5f);StopReason="Route end";}
            if(Next&&Next.intersection && !Route.intersection)
            {
                var junction=Next.intersection;LineDistance=remaining-Length*.5f;
                bool yellowStop=false;
                if(junction.lights)
                {
                    if(junction.lights.State(Next.approach)==SignalState.Yellow)
                    {
                        // Decide once when yellow is first observed. Never turn a planned stop into a late dash.
                        if(yellowDecisionRoute!=Next){yellowDecisionRoute=Next;stopForYellow=LineDistance>.7f+Speed*Speed/6f+Speed*.3f;}
                        yellowStop=stopForYellow;
                    }
                    else yellowDecisionRoute=null;
                }
                // A grant is not a permanent green light. Re-evaluate before the front bumper enters.
                if(held==junction&&junction.lights&&LineDistance>0)
                {
                    var signal=junction.lights.State(Next.approach);
                    if(signal==SignalState.Red||yellowStop){held.Release(this);held=null;}
                }
                bool allowed=held==junction;
                if(!allowed&&!yellowStop&&LineDistance<Mathf.Max(2,Speed*Speed/6f+Speed*.35f+1.2f))
                {
                    allowed=junction.Request(this,Next,LineDistance,ExitClear(Next));
                    if(allowed){held=junction;releaseAt=float.PositiveInfinity;}
                }
                if(!allowed){hardLimit=Mathf.Max(0,LineDistance-.7f);StopReason=junction.lights?"Signal / junction":"Stop / junction";}
            }
            LeaderGap=sensor.ObstacleDistance(this,Mathf.Max(12,Speed*Speed/6+Speed*1.5f+5));
            float leaderTarget=Mathf.Min(Mathf.Sqrt(6*Mathf.Max(0,LeaderGap-2)),Mathf.Max(0,(LeaderGap-2)/1.5f));
            if(leaderTarget<target){target=leaderTarget;StopReason="Obstacle / leader";}
            hardLimit=Mathf.Min(hardLimit,Mathf.Max(0,LeaderGap-1.9f));
            target=Mathf.Min(target,Mathf.Sqrt(6*Mathf.Max(0,hardLimit)));
            float requested=Mathf.Clamp((target-Speed)/dt,-3,1.8f);
            acceleration=Mathf.MoveTowards(acceleration,requested,8*dt);
            float nextSpeed=Mathf.Max(0,Speed+acceleration*dt);
            if(nextSpeed*dt>hardLimit || Speed*Speed/12f>hardLimit){nextSpeed=Mathf.Max(0,Speed-6*dt);acceleration=-6;}
            float move=Mathf.Min((Speed+nextSpeed)*.5f*dt,hardLimit);
            if(Next&&Next.intersection&&Next.intersection.lights&&!Route.intersection&&LineDistance>0&&move>=LineDistance&&Next.intersection.lights.State(Next.approach)==SignalState.Red)RedEntries++;
            if(move<.0001f&&target<.05f){nextSpeed=0;acceleration=0;}
            Speed=nextSpeed;Distance+=move;Travelled+=move;
            if(Speed<.05f&&StopReason=="Signal / junction"&&!countedStop){SignalStops++;countedStop=true;}
            if(Speed>.5f)countedStop=false;
            while(Distance>=Route.Length&&Next)
            {
                Distance-=Route.Length;bool leaving=Route.intersection;
                Route=Next;ChooseNext();if(leaving){TurnsCompleted++;releaseAt=Travelled+Length*.5f+.4f;}
            }
            Vector3 p=Route.Position(Distance,out var forward);body.MovePosition(p);body.MoveRotation(Quaternion.LookRotation(forward));
        }
    }
}
