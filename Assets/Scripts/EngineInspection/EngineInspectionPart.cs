using UnityEngine;
namespace CityLab.EngineInspection
{
    public sealed class EngineInspectionPart : MonoBehaviour
    {
        public string title;
        [TextArea] public string description;
        public bool serviceable;
        public ServiceAction action;
    }
}
