using UnityEngine;
namespace CityLab.Construction
{
    public sealed class LiftPoint:MonoBehaviour
    {
        public ConstructionMaterial material;
        public Transform attachment;
        public bool Attached {get;internal set;}
    }
}
