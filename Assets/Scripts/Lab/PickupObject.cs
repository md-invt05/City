using UnityEngine;
namespace CityLab.Lab
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class PickupObject : MonoBehaviour, IInteractable
    {
        public string displayName = "Учебный предмет";
        public bool IsHeld { get; internal set; }
        public bool CanPickup => CityLab.Interior.CabinetController.AllowsPickup(this);
        public string Prompt => CanPickup ? "E — взять: " + displayName : "Сначала откройте шкаф";
        public Rigidbody Body => GetComponent<Rigidbody>();
        public void Interact(PlayerInteraction player) { if (CanPickup) player.GetComponent<PlayerPickup>().Take(this); }
    }
}
