using UnityEngine;

namespace CityLab
{
    public sealed class WalkthroughHUD : MonoBehaviour
    {
        [SerializeField] CityInputReader playerInput;
        GUIStyle title, hint;
        public void Configure(CityInputReader reader) => playerInput = reader;
        void OnGUI()
        {
            if (title == null)
            {
                title = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold };
                hint = new GUIStyle(GUI.skin.label) { fontSize = 13 };
                title.normal.textColor = hint.normal.textColor = Color.white;
            }
            GUI.color = new Color(0.05f, 0.09f, 0.12f, 0.88f);
            GUI.DrawTexture(new Rect(18, 18, 430, 69), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(32, 26, 410, 27), "СЕВЕРНЫЙ РАЙОН  /  ПРАКТИКА 4–5", title);
            GUI.Label(new Rect(32, 54, 410, 23), "WASD / стрелки — ходьба   Shift — быстрее   Esc — курсор", hint);
            if (playerInput && !playerInput.Captured)
                GUI.Label(new Rect(24, Screen.height - 40, 560, 28), "Щёлкните в Game View, чтобы продолжить прогулку", hint);
        }
    }
}
