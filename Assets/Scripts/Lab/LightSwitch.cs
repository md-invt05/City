using UnityEngine;
namespace CityLab.Lab
{
    public sealed class LightSwitch : MonoBehaviour, IInteractable
    {
        public Light[] lights;
        public Renderer[] panels;
        public Material onMaterial, offMaterial;
        public bool IsOn = true;
        public string Prompt => IsOn ? "E — выключить свет" : "E — включить свет";
        public void Interact(PlayerInteraction player) => SetState(!IsOn);
        public void SetState(bool value)
        {
            IsOn = value;
            foreach (var light in lights) if (light) light.enabled = value;
            foreach (var panel in panels) if (panel) panel.sharedMaterial = value ? onMaterial : offMaterial;
        }
    }
}
