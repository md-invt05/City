using UnityEngine;
namespace CityLab.Traffic
{
    public sealed class DynamicCityHUD : MonoBehaviour
    {
        GUIStyle title,hint;CityInputReader input;
        void Start(){input=FindFirstObjectByType<CityInputReader>();}
        void OnGUI()
        {
            if(title==null){title=new GUIStyle(GUI.skin.label){fontSize=18,fontStyle=FontStyle.Bold};hint=new GUIStyle(GUI.skin.label){fontSize=13};title.normal.textColor=hint.normal.textColor=Color.white;}
            GUI.color=new Color(.05f,.09f,.12f,.88f);GUI.DrawTexture(new Rect(18,18,540,96),Texture2D.whiteTexture);GUI.color=Color.white;
            GUI.Label(new Rect(32,25,515,27),"СЕВЕРНЫЙ РАЙОН / ПРАКТИКА 6–7",title);
            GUI.Label(new Rect(32,53,515,23),"WASD / стрелки — ходьба   Shift — быстрее   Esc — курсор",hint);
            GUI.Label(new Rect(32,77,515,23),"Автономный трафик • Пешеходы • Поезд на северной окраине",hint);
            if(input&&!input.Captured)GUI.Label(new Rect(24,Screen.height-40,650,28),"Щёлкните в Game View, чтобы продолжить прогулку",hint);
        }
    }
}
