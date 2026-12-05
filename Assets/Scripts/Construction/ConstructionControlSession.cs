using CityLab.Lab;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CityLab.Construction
{
    public sealed class ConstructionControlSession : MonoBehaviour
    {
        public ConstructionMachine Active { get; private set; }
        public string Message { get; private set; }
        CityInputReader input;
        FirstPersonMotor motor;
        FirstPersonLook look;
        CharacterController capsule;
        Camera view;
        Transform oldParent;
        Vector3 oldPosition;
        Quaternion oldRotation;
        bool oldMotor, oldLook, oldInput, oldCapsule;
        float yaw, pitch = 20;
        int enteredFrame;
        void Awake()
        {
            input = GetComponent<CityInputReader>(); motor = GetComponent<FirstPersonMotor>();
            look = GetComponent<FirstPersonLook>(); capsule = GetComponent<CharacterController>();
            view = GetComponentInChildren<Camera>();
        }
        public bool TryEnter(ConstructionMachine machine)
        {
            if(CityLab.EngineInspection.EngineInspectionSession.Current)return false;
            if (Active || !machine || machine.DemoOwned || machine.Controlled || !machine.scope || machine.scope.Paused) return false;
            var service=machine.GetComponent<CityLab.EngineInspection.TruckEngineService>();
            if(service&&!service.RoadReady){Message=service.DrivingBlockReason;return false;}
            var pickup = GetComponent<PlayerPickup>();
            if (pickup && !pickup.TryRelease()) { Message = "Нельзя безопасно отпустить предмет"; return false; }
            oldInput = input.Suspended; oldMotor = motor.ExternalSimulation; oldLook = look.enabled; oldCapsule = capsule.enabled;
            oldParent = view.transform.parent; oldPosition = view.transform.localPosition; oldRotation = view.transform.localRotation;
            input.Suspended = true; motor.ExternalSimulation = true; look.enabled = false; capsule.enabled = false;
            Active = machine; machine.Controlled = true; machine.Input = ConstructionInputFrame.Stopped;
            view.transform.SetParent(machine.cameraAnchor, true);
            yaw = 0; pitch = 20; enteredFrame = Time.frameCount; Message = "";
            return true;
        }
        public bool TryExit()
        {
            if (!Active) return false;
            Active.Input = ConstructionInputFrame.Stopped;
            if (!Active.CanExit) { Message = "Остановите шасси и рабочие механизмы"; return false; }
            foreach (var offset in Active.exitOffsets)
            {
                Vector3 point = Active.transform.TransformPoint(offset);
                if (!Physics.Raycast(point + Vector3.up * 3, Vector3.down, out var floor, 5, ~0, QueryTriggerInteraction.Ignore)) continue;
                if (floor.normal.y < .8f || floor.collider.transform.IsChildOf(Active.transform)) continue;
                point.y = floor.point.y + .06f;
                Vector3 bottom = point + Vector3.up * capsule.radius, top = point + Vector3.up * (capsule.height - capsule.radius);
                if (Physics.CheckCapsule(bottom, top, capsule.radius, ~0, QueryTriggerInteraction.Ignore)) continue;
                Active.Controlled = false;
                view.transform.SetParent(oldParent, false); view.transform.localPosition = oldPosition; view.transform.localRotation = oldRotation;
                motor.Teleport(point, Quaternion.Euler(0, Active.transform.eulerAngles.y, 0)); look.ResetPitch();
                capsule.enabled = oldCapsule; motor.ExternalSimulation = oldMotor; look.enabled = oldLook; input.Suspended = oldInput;
                Active = null; Message = ""; return true;
            }
            Message = "Нет свободного места для безопасного выхода";
            return false;
        }
        void Update()
        {
            if (!Active) return;
            var keyboard = Keyboard.current;
            if (keyboard?.escapeKey.wasPressedThisFrame == true) input.SetCapture(false);
            else if (!input.Captured && Mouse.current?.leftButton.wasPressedThisFrame == true) input.SetCapture(true);
            bool ready = Application.isFocused && input.Captured && !Active.scope.Paused;
            if (!ready || keyboard == null) { Active.Input = ConstructionInputFrame.Stopped; return; }
            float Axis(Key positive, Key negative) => (keyboard[positive].isPressed ? 1 : 0) - (keyboard[negative].isPressed ? 1 : 0);
            Active.Input = new ConstructionInputFrame {
                Drive = Axis(Key.W, Key.S), Steer = Axis(Key.D, Key.A), Platform = Axis(Key.R, Key.Q),
                Boom = Axis(Key.T, Key.G), Arm = Axis(Key.Y, Key.H), Bucket = Axis(Key.U, Key.J),
                Brake = keyboard.spaceKey.isPressed, Grab = keyboard.fKey.wasPressedThisFrame
            };
            if (Time.frameCount > enteredFrame + 1 && keyboard.eKey.wasPressedThisFrame) TryExit();
        }
        void LateUpdate()
        {
            if (!Active || Active.scope.Paused) return;
            if (input.Captured && Application.isFocused && Mouse.current != null)
            {
                var delta = Mouse.current.delta.ReadValue();
                yaw = Mathf.Clamp(yaw + delta.x * .12f, -165, 165); pitch = Mathf.Clamp(pitch - delta.y * .12f, -10, 65);
            }
            Vector3 target = Active.cameraAnchor.position;
            Quaternion rotation = Quaternion.Euler(pitch, Active.transform.eulerAngles.y + yaw, 0);
            Vector3 direction = rotation * Vector3.back;
            float distance = 7;
            foreach (var hit in Physics.SphereCastAll(target, .2f, direction, distance, ~0, QueryTriggerInteraction.Ignore))
                if (!hit.collider.transform.IsChildOf(Active.transform) && !hit.collider.transform.IsChildOf(transform)) distance = Mathf.Min(distance, Mathf.Max(.4f, hit.distance - .1f));
            view.transform.SetPositionAndRotation(target + direction * distance, rotation);
        }
        void OnApplicationFocus(bool focused) { if (!focused && Active) { Active.Input = ConstructionInputFrame.Stopped; input.SetCapture(false); } }
        void OnGUI()
        {
            if (Active && !Active.scope.Paused) GUI.Box(new Rect(18, 125, 740, 115), Active.displayName + " | " + Active.Speed.ToString("F1") + " м/с\n" + Active.Controls + "\nE — выход • Мышь — обзор • Esc — курсор\n" + Active.Status + "\n" + (string.IsNullOrEmpty(Message) ? Active.BlockedReason : Message));
        }
    }
}
