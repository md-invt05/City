using CityLab.Lab;
using UnityEngine;

namespace CityLab.Construction
{
    public abstract class ConstructionMachine : MonoBehaviour, IInteractable
    {
        public string displayName;
        public SceneActivityScope scope;
        public Rigidbody chassis;
        public Transform cameraAnchor;
        public Vector3[] exitOffsets = { new Vector3(-2.5f, 0, 0), new Vector3(2.5f, 0, 0), new Vector3(0, 0, -4) };
        public bool ExternalSimulation { get; set; }
        public bool DemoOwned { get; internal set; }
        public bool Controlled { get; internal set; }
        public ConstructionInputFrame Input { get; set; }
        public string BlockedReason { get; protected set; }
        public virtual string Status => "";
        public abstract string Controls { get; }
        public float Speed => chassis ? chassis.linearVelocity.magnitude : 0;
        public virtual bool CanExit => Speed < .15f && (!chassis || chassis.angularVelocity.magnitude < .05f);
        public string Prompt
        {
            get
            {
                var service=GetComponent<CityLab.EngineInspection.TruckEngineService>();
                return service&&!service.RoadReady?service.DrivingBlockReason:"E — управлять: "+displayName;
            }
        }
        protected virtual void Awake()
        {
            // City scope is a separate scene root, NOT a parent of the site.
            if (!scope) foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                var candidate = root.GetComponentInChildren<SceneActivityScope>(true);
                if (candidate && !candidate.isLaboratory) { scope = candidate; break; }
            }
            if (!scope) { Debug.LogError("Construction machine has no city activity scope.", this); enabled = false; }
        }
        public void Interact(PlayerInteraction player)
        {
            var session = player.GetComponent<ConstructionControlSession>();
            if (!session) session = player.gameObject.AddComponent<ConstructionControlSession>();
            session.TryEnter(this);
        }
        void FixedUpdate()
        {
            if (!ExternalSimulation && (!scope || !scope.Paused)) Step(Controlled ? Input : ConstructionInputFrame.Stopped, Time.fixedDeltaTime);
        }
        public abstract void Step(ConstructionInputFrame frame, float deltaTime);
    }
}
