using CityLab.Lab;
using UnityEngine;
namespace CityLab.EngineInspection
{
    public sealed class EngineInspectionAccess : MonoBehaviour,IInteractable
    {
        public TruckEngineService service;
        public string Prompt=>"E — открыть моторный отсек / учебный двигатель";
        public void Interact(PlayerInteraction player)=>service.session.TryOpen(player);
    }
}
