using UnityEngine;

namespace CityLab
{
    public sealed class FirstPersonLook : MonoBehaviour
    {
        [SerializeField] Transform view;
        [SerializeField] float mouseSensitivity = 0.09f;
        [SerializeField] float stickDegreesPerSecond = 110f;
        CityInputReader input;
        float pitch;
        public void Configure(Transform cameraTransform) => view = cameraTransform;
        public void SynchronizePitchFromView()
        {
            if(view)pitch=Mathf.Clamp(Mathf.DeltaAngle(0,view.localEulerAngles.x),-85,85);
        }
        public void ResetPitch()
        {
            pitch = 0;
            if (view) view.localRotation = Quaternion.identity;
        }
        void Awake() => input = GetComponent<CityInputReader>();
        void LateUpdate()
        {
            if (!view || !input) return;
            var frame = input.Read();
            float factor = frame.LookIsRate ? stickDegreesPerSecond * Time.deltaTime : mouseSensitivity;
            transform.Rotate(0, frame.Look.x * factor, 0);
            pitch = Mathf.Clamp(pitch - frame.Look.y * factor, -85, 85);
            view.localRotation = Quaternion.Euler(pitch, 0, 0);
        }
    }
}
