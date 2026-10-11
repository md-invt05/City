namespace CityLab.Lab
{
    public interface IInteractable
    {
        string Prompt { get; }
        void Interact(PlayerInteraction player);
    }
}
