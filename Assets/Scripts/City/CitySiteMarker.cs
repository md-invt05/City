using UnityEngine;

namespace CityLab
{
    // Authoring metadata only: no traffic, portal or construction behaviour.
    public sealed class CitySiteMarker : MonoBehaviour
    {
        public Vector3 size = new Vector3(6, 1, 6);
        public Color color = Color.cyan;
        void OnDrawGizmosSelected()
        {
            Gizmos.color = color;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(new Vector3(0, size.y / 2, 0), size);
            Gizmos.DrawRay(Vector3.zero, Vector3.forward * 3);
        }
    }
}
