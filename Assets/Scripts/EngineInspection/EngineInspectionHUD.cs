using UnityEngine;
namespace CityLab.EngineInspection
{
    public sealed class EngineInspectionHUD : MonoBehaviour
    {
        public EngineInspectionSession session;
        GUIStyle title,label,small,button,accent,toggle;
        float Scale=>Mathf.Min(Screen.width/1440f,Screen.height/900f);
        public bool OwnsPointer(Vector2 position)
        {
            float s=Scale;float x=position.x/s,y=(Screen.height-position.y)/s,w=Screen.width/s,h=Screen.height/s;
            return y<106||y>h-130||x<318||x>w-318||(x>=325&&x<=660&&y>=106&&y<=144)||(session.Guidance&&x>=325&&x<=w-325&&y>=144&&y<=224);
        }
        void Styles()
        {
            if(title!=null)return;
            title=new GUIStyle(GUI.skin.label){fontSize=25,fontStyle=FontStyle.Bold};title.normal.textColor=Color.white;
            label=new GUIStyle(GUI.skin.label){fontSize=17,wordWrap=true};label.normal.textColor=new Color(.86f,.91f,.96f);
            small=new GUIStyle(label){fontSize=14};accent=new GUIStyle(label){fontStyle=FontStyle.Bold};accent.normal.textColor=new Color(.3f,.85f,.91f);
            button=new GUIStyle(GUI.skin.button){fontSize=16,wordWrap=true};
            toggle=new GUIStyle(GUI.skin.toggle){fontSize=16,wordWrap=true};toggle.normal.textColor=new Color(.86f,.91f,.96f);
        }
        void Panel(Rect rect){var old=GUI.color;GUI.color=new Color(.035f,.06f,.085f,.96f);GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=old;}
        bool Button(float x,float y,float width,string text,bool enabled=true)
        {bool old=GUI.enabled;GUI.enabled=enabled;bool pressed=GUI.Button(new Rect(x,y,width,38),text,button);GUI.enabled=old;return pressed;}
        void OnGUI()
        {
            if(!session||!session.IsOpen)return;Styles();
            var old=GUI.matrix;GUI.matrix=Matrix4x4.Scale(Vector3.one*Scale);
            float w=Screen.width/Scale,h=Screen.height/Scale,right=w-302;
            Panel(new Rect(0,0,w,94));Panel(new Rect(16,110,286,h-254));Panel(new Rect(right,110,286,h-254));Panel(new Rect(16,h-128,w-32,112));
            GUI.Label(new Rect(28,15,w-220,36),"МОТОРНЫЙ ОТСЕК  /  УЧЕБНЫЙ ГРУЗОВИК №2",title);
            GUI.Label(new Rect(30,55,w-260,30),"3D-разрез • четырёхтактный двигатель • порядок работы 1–3–4–2",small);
            if(Button(w-175,26,150,"Esc — выйти"))session.Close();
            var state=session.service.state;var engine=state.mechanism;
            GUI.Label(new Rect(32,125,260,28),"УПРАВЛЕНИЕ",accent);
            GUI.Label(new Rect(32,160,255,48),engine.Stopped?"Двигатель остановлен":$"{engine.Rpm:F0} об/мин • учебная скорость",label);
            if(Button(30,214,125,"Пуск",engine.Stopped&&!state.Busy))state.TryStart();
            if(Button(165,214,120,"Стоп",!engine.Stopped))state.Stop();
            engine.Slow=GUI.Toggle(new Rect(32,265,250,28),engine.Slow,"  Замедление ×0,25",toggle);
            if(Button(30,302,255,"Повернуть коленвал на 15°",engine.Stopped&&!state.Busy))engine.Advance(15);
            if(Button(30,355,255,"Общий вид"))session.SetView(0);
            if(Button(30,402,255,"Клапанный механизм"))session.SetView(1);
            if(Button(30,449,255,"Проверка масляного щупа"))session.SetView(2);
            GUI.Label(new Rect(32,510,248,105),"ЛКМ — выбрать деталь\nПКМ + движение — обзор\nКолёсико — приблизить\nEsc — вернуться к грузовику",small);
            GUI.Label(new Rect(right+16,125,260,28),"ОБСЛУЖИВАНИЕ",accent);
            for(int i=0;i<4;i++)
                if(Button(right+14,167+i*43,258,"Болт "+(i+1)+(state.BoltLoose(i)?" — затянуть":" — открутить"),!state.Busy))session.Act((ServiceAction)i);
            if(Button(right+14,350,258,state.CoverRemoved?"Установить крышку":"Снять крышку клапанов",!state.Busy))session.Act(ServiceAction.Cover);
            if(Button(right+14,397,258,state.DipstickRemoved?"Вернуть щуп":"Извлечь масляный щуп",!state.Busy))session.Act(ServiceAction.Dipstick);
            var selected=session.Selected;
            GUI.Label(new Rect(right+16,460,254,32),selected?selected.title:"Выберите деталь мышью",accent);
            GUI.Label(new Rect(right+16,500,250,115),selected?selected.description:"В разрезе видны коленвал, шатуны, поршни и клапаны. Болты и щуп доступны также кнопками выше.",small);
            if(selected&&selected.serviceable&&Button(right+14,625,258,"Взаимодействовать",!state.Busy))session.Act(selected.action);
            for(int i=0;i<4;i++)
            {
                float x=32+i*(w-64)/4;
                var color=GUI.color;GUI.color=EngineMechanism.StrokeColors[engine.Stroke(i)];GUI.DrawTexture(new Rect(x,h-112,5,31),Texture2D.whiteTexture);GUI.color=color;
                GUI.Label(new Rect(x+12,h-110,(w-80)/4,30),"Цилиндр "+(i+1)+" · "+engine.StrokeName(i),small);
            }
            GUI.Label(new Rect(32,h-68,w-64,40),state.Message,small);
            Panel(new Rect(325,106,335,38));session.Guidance=GUI.Toggle(new Rect(330,110,320,30),session.Guidance," Показать порядок проверки",toggle);
            if(session.Guidance){Panel(new Rect(330,148,w-660,76));GUI.Label(new Rect(345,159,w-690,60),session.GuideText,small);}
            GUI.Label(new Rect(330,h-169,w-660,38),"Учебная модель: упрощённые фазы, без симуляции горения и жидкостей.",small);
            GUI.matrix=old;
        }
    }
}
