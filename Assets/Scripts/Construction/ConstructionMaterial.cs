using UnityEngine;
namespace CityLab.Construction
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class ConstructionMaterial : MonoBehaviour
    {
        public enum Kind { Soil, Stone, Brick, LiftLoad }
        public Kind kind;
        public Rigidbody Body { get; private set; }
        public bool Captured { get; internal set; }
        void Awake() { Body = GetComponent<Rigidbody>(); Body.maxAngularVelocity = 8; }
    }
}
