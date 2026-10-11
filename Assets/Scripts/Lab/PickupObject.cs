using UnityEngine;
namespace CityLab.Lab
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class PickupObject : MonoBehaviour, IInteractable
    {
        public string displayName = "Учебный предмет";
        public string Prompt => "E — взять: " + displayName;
        public Rigidbody Body => GetComponent<Rigidbody>();
        public void Interact(PlayerInteraction player) => player.GetComponent<PlayerPickup>().Take(this);
    }
}
