using UnityEngine;
namespace CityLab.Traffic
{
    public enum SignalState { Green, Yellow, Red }
    public sealed class TrafficLightController : MonoBehaviour
    {
        public float greenSeconds=10,yellowSeconds=3,clearanceSeconds=1.5f;
        public int initialApproach;
        public TrafficIntersection junction;
        public SignalLamp[] lamps=new SignalLamp[0];
        public int ActiveApproach {get;private set;}
        public int Phase {get;private set;}
        public float Elapsed {get;private set;}
        public bool ExternalSimulation {get;set;}
        void Awake() { ResetCycle(); }
        public void ResetCycle() { ActiveApproach=initialApproach;Phase=0;Elapsed=0;Refresh(); }
        void FixedUpdate() { if(!ExternalSimulation)Step(Time.fixedDeltaTime); }
        public SignalState State(int approach) => approach!=ActiveApproach||Phase==2?SignalState.Red:Phase==0?SignalState.Green:SignalState.Yellow;
        public void Step(float dt)
        {
            Elapsed+=dt;float duration=Phase==0?greenSeconds:Phase==1?yellowSeconds:clearanceSeconds;
            if(Elapsed>=duration && (Phase!=2||!junction||!junction.Occupied)) { Elapsed=0;Phase++;if(Phase==3){Phase=0;ActiveApproach=(ActiveApproach+1)%4;}Refresh(); }
        }
        void Refresh() { foreach(var lamp in lamps)if(lamp)lamp.Show(State(lamp.approach)); }
    }
}
