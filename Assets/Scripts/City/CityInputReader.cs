using UnityEngine;
using UnityEngine.InputSystem;

namespace CityLab
{
    public struct CityInputFrame
    {
        public Vector2 Move;
        public Vector2 Look;
        public bool Sprint;
        public bool LookIsRate;
    }

    // Each player owns its action instance; UI and future controllers can use their own maps.
    public sealed class CityInputReader : MonoBehaviour
    {
        [SerializeField] InputActionAsset actions;
        InputActionAsset instance;
        InputAction move, look, sprint, interact;
        public bool Suspended { get; set; }
        public bool InteractPressed => !Suspended && Captured && Application.isFocused && interact != null && interact.WasPressedThisFrame();
        public bool Captured { get; private set; }
        public void Configure(InputActionAsset source) => actions = source;

        void OnEnable()
        {
            if (!actions) { Debug.LogError("City player requires an InputActionAsset.", this); enabled = false; return; }
            instance = Instantiate(actions);
            var map = instance.FindActionMap("Player", true);
            move = map.FindAction("Move", true);
            look = map.FindAction("Look", true);
            sprint = map.FindAction("Sprint", true);
            interact = map.FindAction("Interact", false);
            map.Enable();
        }

        void Start() => SetCapture(true);
        void Update()
        {
            if (Suspended) return;
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) SetCapture(false);
            else if (!Captured && Mouse.current?.leftButton.wasPressedThisFrame == true) SetCapture(true);
        }

        public CityInputFrame Read()
        {
            if (Suspended || !Captured || !Application.isFocused || !instance) return default;
            return new CityInputFrame {
                Move = Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1),
                Look = look.ReadValue<Vector2>(), Sprint = sprint.IsPressed(),
                LookIsRate = look.activeControl?.device is Gamepad || look.activeControl?.device is Joystick
            };
        }

        public void SetCapture(bool value)
        {
            Captured = value;
            Cursor.lockState = value ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !value;
        }
        void OnApplicationFocus(bool focused) { if (!focused) SetCapture(false); }
        void OnDisable()
        {
            SetCapture(false);
            if (instance) { instance.Disable(); Destroy(instance); }
        }
    }
}
