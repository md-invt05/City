using System.Collections.Generic;
using UnityEngine;
using CityLab.Lab;

namespace CityLab.Interior
{
    public sealed class CabinetController : MonoBehaviour, IInteractable
    {
        public DoorController[] doors;
        public Vector3 interiorCenter = new Vector3(0, 1.1f, 0);
        public Vector3 interiorSize = new Vector3(1.6f, 2.05f, .58f);
        public bool TargetOpen { get; private set; }
        public bool ClosingRefused { get; private set; }
        static readonly HashSet<CabinetController> cabinets = new HashSet<CabinetController>();
        public bool IsOpen
        {
            get
            {
                if (!TargetOpen || doors == null || doors.Length == 0) return false;
                foreach (var door in doors) if (!door || !door.IsOpen || Mathf.Abs(door.CurrentAngle) < 95) return false;
                return true;
            }
        }
        public string Prompt
        {
            get
            {
                if (ClosingRefused) return "Сначала вынесите удерживаемый предмет из шкафа";
                foreach (var door in doors) if (door.Blocked) return "Створке мешает препятствие. E — изменить направление";
                return TargetOpen ? "E — закрыть шкаф" : "E — открыть шкаф";
            }
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetRegistry() => cabinets.Clear();
        void OnEnable() => cabinets.Add(this);
        void OnDisable() => cabinets.Remove(this);
        public bool Contains(Vector3 point)
        {
            Vector3 p = transform.InverseTransformPoint(point) - interiorCenter;
            return Mathf.Abs(p.x) <= interiorSize.x * .5f && Mathf.Abs(p.y) <= interiorSize.y * .5f && Mathf.Abs(p.z) <= interiorSize.z * .5f;
        }
        public static bool AllowsPickup(PickupObject item)
        {
            foreach (var cabinet in cabinets)
                if (cabinet && cabinet.gameObject.scene == item.gameObject.scene && cabinet.Contains(item.Body.worldCenterOfMass) && !cabinet.IsOpen) return false;
            return true;
        }
        public void Interact(PlayerInteraction player) => SetOpen(!TargetOpen);
        public bool SetOpen(bool open)
        {
            ClosingRefused = false;
            if (!open)
                foreach (var item in FindObjectsByType<PickupObject>(FindObjectsSortMode.None))
                    if (item.IsHeld && item.gameObject.scene == gameObject.scene && Contains(item.Body.worldCenterOfMass))
                    { ClosingRefused = true; return false; }
            TargetOpen = open;
            foreach (var door in doors) door.SetOpen(open);
            return true;
        }
        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan; Gizmos.matrix = transform.localToWorldMatrix; Gizmos.DrawWireCube(interiorCenter, interiorSize);
        }
    }
}
