using UnityEngine;
namespace CityLab.Traffic
{
    public sealed class Waypoint : MonoBehaviour
    {
        public TrafficRoute[] outgoing = new TrafficRoute[0];
        void OnDrawGizmosSelected() { Gizmos.color=Color.cyan; Gizmos.DrawSphere(transform.position,.2f); }
    }
}
