using System.Collections.Generic;
using UnityEngine;
namespace CityLab.Construction
{
    public sealed class CargoZone : MonoBehaviour
    {
        public Vector3 size = new Vector3(1.9f, .9f, 2.3f);
        public int Count { get; private set; }
        public float Mass { get; private set; }
        readonly HashSet<ConstructionMaterial> contents = new HashSet<ConstructionMaterial>();
        readonly Collider[] hits = new Collider[128];
        public void Refresh()
        {
            contents.Clear(); Mass = 0;
            int count = Physics.OverlapBoxNonAlloc(transform.position, size * .5f, hits, transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var item = hits[i].GetComponentInParent<ConstructionMaterial>();
                if (!item || !item.Body || item.Captured) continue;
                var local = transform.InverseTransformPoint(item.Body.worldCenterOfMass);
                if (Mathf.Abs(local.x) > size.x / 2 || Mathf.Abs(local.y) > size.y / 2 || Mathf.Abs(local.z) > size.z / 2) continue;
                if (contents.Add(item)) Mass += item.Body.mass;
            }
            Count = contents.Count;
        }
    }
}
