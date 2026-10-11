using UnityEngine;
namespace CityLab.Lab
{
    public sealed class InteractionHUD : MonoBehaviour
    {
        PlayerInteraction interaction; PlayerPickup pickup;
        void Awake() { interaction = GetComponent<PlayerInteraction>(); pickup = GetComponent<PlayerPickup>(); }
        void OnGUI()
        {
            var session = SceneTransitionService.Instance;
            if (!session || session.Busy) return;
            if (session.Current.isLaboratory) GUI.Box(new Rect(18,18,540,60), "ЛАБОРАТОРИЯ / ПРАКТИКА 8–9\nWASD — ходьба  •  E — взаимодействие  •  Esc — курсор");
            string prompt = pickup.Held ? "E — отпустить: " + pickup.Held.displayName : interaction.Target?.Prompt;
            GUI.Label(new Rect(Screen.width/2-5, Screen.height/2-12,20,24), "+");
            if (!string.IsNullOrEmpty(prompt)) GUI.Box(new Rect(Screen.width/2-220,Screen.height/2+35,440,30), prompt);
            if (pickup.Held && pickup.ReleaseBlocked) GUI.Box(new Rect(Screen.width/2-250,Screen.height/2+70,500,30), "Отойдите от стены и повторите E: предмет слишком близко к игроку");
        }
    }
}
