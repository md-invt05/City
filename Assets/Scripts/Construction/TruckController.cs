using UnityEngine;
namespace CityLab.Construction
{
    public sealed class TruckController : ConstructionMachine
    {
        public WheelCollider[] wheels;
        public Transform[] wheelVisuals;
        public DumpBedController dumpBed;
        public float wheelRadius = .5f;
        public float WheelDegrees { get; private set; }
        public float SteerAngle { get; private set; }
        public override string Controls => "WASD — движение/руль • Space — тормоз • T/G — кузов";
        public override string Status => "Только стройка и въездной карман • Груз: " + dumpBed.cargo.Count + " / " + dumpBed.cargo.Mass.ToString("F1") + " кг";
        public override bool CanExit => base.CanExit && !dumpBed.Moving;
        Vector3 previous;
        Quaternion[] wheelRotation;
        float throttle;
        CityLab.EngineInspection.TruckEngineService engineService;
        public void ResetDemo()
        {
            previous = chassis.position; throttle = WheelDegrees = SteerAngle = 0; dumpBed.ResetDemo();
            foreach (var wheel in wheels) { wheel.motorTorque = 0; wheel.brakeTorque = 9000; wheel.steerAngle = 0; }
        }
        protected override void Awake()
        {
            engineService=GetComponent<CityLab.EngineInspection.TruckEngineService>();
            base.Awake(); previous = chassis.position;
            var colliders = GetComponentsInChildren<Collider>();
            for (int i = 0; i < colliders.Length; i++) for (int j = i + 1; j < colliders.Length; j++)
                if (!(colliders[i] is WheelCollider) && !(colliders[j] is WheelCollider)) Physics.IgnoreCollision(colliders[i], colliders[j]);
            wheelRotation = new Quaternion[wheelVisuals.Length];
            for (int i = 0; i < wheelVisuals.Length; i++) wheelRotation[i] = wheelVisuals[i].localRotation;
        }
        public static bool InsideTrainingArea(Vector3 point)
        {
            bool yard = point.x >= 153 && point.x <= 267 && point.z >= -52 && point.z <= 52;
            bool pocket = point.x >= 143 && point.x <= 155 && point.z >= -38 && point.z <= -34;
            return yard || pocket;
        }
        public override void Step(ConstructionInputFrame frame, float dt)
        {
            if (scope && scope.Paused) return;
            if(engineService&&!engineService.RoadReady)frame=ConstructionInputFrame.Stopped;
            dt = Mathf.Clamp(dt, 0, .05f);
            float signedSpeed = Vector3.Dot(chassis.linearVelocity, transform.forward);
            float direction = Mathf.Abs(signedSpeed) > .2f ? Mathf.Sign(signedSpeed) : Mathf.Sign(frame.Drive);
            float distance = signedSpeed * signedSpeed / 5 + 1;
            Vector3 predicted = chassis.position + transform.forward * direction * distance;
            bool boundary = direction != 0 && !InsideTrainingArea(predicted);
            bool brake = frame.Brake || boundary || Mathf.Abs(frame.Drive) < .01f || dumpBed.Angle > 1 || frame.Drive * signedSpeed < -.1f;
            BlockedReason = boundary ? "Граница учебной зоны: торможение" : "";
            if(engineService&&!engineService.RoadReady)BlockedReason=engineService.DrivingBlockReason;
            throttle = Mathf.MoveTowards(throttle, brake ? 0 : Mathf.Clamp(frame.Drive, -1, 1), dt * 1.5f);
            SteerAngle = Mathf.MoveTowards(SteerAngle, Mathf.Clamp(frame.Steer, -1, 1) * 30, 60 * dt);
            float limit = frame.Drive >= 0 ? 5 : 2;
            for (int i = 0; i < wheels.Length; i++)
            {
                wheels[i].steerAngle = i >= 2 ? SteerAngle : 0;
                wheels[i].motorTorque = Mathf.Abs(signedSpeed) < limit ? throttle * 1500 : 0;
                wheels[i].brakeTorque = brake ? 9000 : Mathf.Abs(signedSpeed) > limit ? 1500 : 0;
            }
            float traveled = Vector3.Dot(chassis.position - previous, transform.forward);
            previous = chassis.position;
            WheelDegrees += traveled / wheelRadius * Mathf.Rad2Deg;
            for (int i = 0; i < wheelVisuals.Length; i++)
            {
                wheels[i].GetWorldPose(out Vector3 position, out _);
                wheelVisuals[i].position = position;
                wheelVisuals[i].localRotation = Quaternion.Euler(0, i >= 2 ? SteerAngle : 0, 0) * Quaternion.Euler(WheelDegrees, 0, 0) * wheelRotation[i];
            }
            bool canTip = frame.Brake && Mathf.Abs(signedSpeed) < .1f && chassis.angularVelocity.magnitude < .1f;
            if (Mathf.Abs(frame.Boom) > .01f && !canTip) BlockedReason = "Для кузова: остановитесь и удерживайте Space";
            dumpBed.Step(frame.Boom, canTip, dt);
        }
    }
}
