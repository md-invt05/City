using UnityEngine;
namespace CityLab.Construction
{
    public sealed class HydraulicLink : MonoBehaviour
    {
        public Transform start, end;
        public float restLength;
        public void Refresh()
        {
            var direction = end.position - start.position;
            if (direction.sqrMagnitude < .0001f) return;
            transform.SetPositionAndRotation(start.position, Quaternion.FromToRotation(Vector3.up, direction.normalized));
            transform.localScale = new Vector3(1, direction.magnitude / restLength, 1);
        }
    }
}
