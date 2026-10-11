using UnityEngine;

namespace CityLab
{
    [RequireComponent(typeof(CharacterController), typeof(CityInputReader))]
    public sealed class FirstPersonMotor : MonoBehaviour
    {
        [SerializeField] float walkSpeed = 4.5f;
        [SerializeField] float sprintSpeed = 7f;
        [SerializeField] float gravity = -20f;
        CharacterController body;
        CityInputReader input;
        Vector3 spawn;
        Quaternion spawnRotation;
        float verticalSpeed;
        public bool ExternalSimulation { get; set; }
        public CharacterController Body => body ? body : GetComponent<CharacterController>();

        void Awake()
        {
            body = GetComponent<CharacterController>(); input = GetComponent<CityInputReader>();
            spawn = transform.position; spawnRotation = transform.rotation;
        }
        void Update() { if (!ExternalSimulation) Step(input.Read(), Time.deltaTime); }

        // Shared by live input and the editor's reproducible movement checks.
        public void Step(CityInputFrame frame, float deltaTime)
        {
            float dt = Mathf.Clamp(deltaTime, 0, 0.05f);
            Vector2 stick = Vector2.ClampMagnitude(frame.Move, 1);
            Vector3 motion = (transform.right * stick.x + transform.forward * stick.y) * (frame.Sprint ? sprintSpeed : walkSpeed);
            if (body.isGrounded && verticalSpeed < 0) verticalSpeed = -2f;
            verticalSpeed = Mathf.Max(verticalSpeed + gravity * dt, -35f);
            body.Move((motion + Vector3.up * verticalSpeed) * dt);
            if (transform.position.y < -10) Teleport(spawn, spawnRotation);
        }

        public void Teleport(Vector3 position, Quaternion rotation)
        {
            body.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            verticalSpeed = 0;
            body.enabled = true;
        }
        public void SetRespawn(Vector3 position, Quaternion rotation)
        {
            spawn = position;
            spawnRotation = rotation;
        }
    }
}
