using UnityEngine;

namespace CityLab.EngineInspection
{
    public enum ServiceAction { Bolt1, Bolt2, Bolt3, Bolt4, Cover, Dipstick }
    public sealed class EngineServiceState : MonoBehaviour
    {
        public EngineMechanism mechanism;
        public Transform cover, dipstick;
        public Transform[] bolts;
        public string Message {get;private set;}="Выберите деталь или запустите двигатель.";
        public bool Busy {get;private set;}
        public bool CoverRemoved=>coverAmount>.999f;
        public bool DipstickRemoved=>dipstickAmount>.999f;
        public bool ValveTrainInspected {get;private set;}
        public bool OilChecked {get;private set;}
        public bool Assembled=>!Busy&&coverAmount<.001f&&dipstickAmount<.001f&&boltAmounts[0]<.001f&&boltAmounts[1]<.001f&&boltAmounts[2]<.001f&&boltAmounts[3]<.001f;
        readonly float[] boltAmounts=new float[4];
        Vector3 coverStart,dipstickStart;Vector3[] boltStarts;
        float coverAmount,dipstickAmount,target;
        ServiceAction active;
        void Awake()
        {
            coverStart=cover.localPosition;dipstickStart=dipstick.localPosition;
            boltStarts=new Vector3[4];for(int i=0;i<4;i++)boltStarts[i]=bolts[i].localPosition;
        }
        public bool BoltLoose(int index)=>boltAmounts[index]>.999f;
        public bool TryStart()
        {
            if(!Assembled){Message="Запуск запрещён: установите крышку и щуп, затяните все четыре болта.";return false;}
            mechanism.StartEngine();Message="Двигатель работает. Порядок цилиндров: 1–3–4–2.";return true;
        }
        public void Stop(){mechanism.Stop();Message="Остановка: дождитесь полной остановки валов перед обслуживанием.";}
        public bool TryServiceAction(ServiceAction action)
        {
            if(!mechanism.Stopped){Message="Сначала остановите двигатель и дождитесь остановки механизма.";return false;}
            if(Busy){Message="Дождитесь окончания текущего действия.";return false;}
            if((int)action<4)
            {
                if(coverAmount>.001f){Message="Сначала установите крышку на место.";return false;}
                target=BoltLoose((int)action)?0:1;
            }
            else if(action==ServiceAction.Cover)
            {
                if(!BoltLoose(0)||!BoltLoose(1)||!BoltLoose(2)||!BoltLoose(3))
                {Message="Крышку удерживают болты. Освободите все четыре.";return false;}
                target=CoverRemoved?0:1;
            }
            else target=DipstickRemoved?0:1;
            active=action;Busy=true;return true;
        }
        public void Step(float dt)
        {
            if(!Busy)return;
            float speed=Mathf.Clamp(dt,0,.05f)/.85f;
            if((int)active<4)
            {
                int i=(int)active;boltAmounts[i]=Mathf.MoveTowards(boltAmounts[i],target,speed);
                bolts[i].localPosition=boltStarts[i]+Vector3.up*boltAmounts[i]*.14f;
                bolts[i].localRotation=Quaternion.Euler(0,boltAmounts[i]*1080,0);
                Busy=boltAmounts[i]!=target;
                if(!Busy)Message="Болт "+(i+1)+(target>0?" откручен и удерживается в крышке.":" затянут.");
            }
            else if(active==ServiceAction.Cover)
            {
                coverAmount=Mathf.MoveTowards(coverAmount,target,speed);
                float t=Mathf.SmoothStep(0,1,coverAmount);
                cover.localPosition=coverStart+new Vector3(.9f,1.05f,0)*t;
                cover.localRotation=Quaternion.Euler(0,0,-18*t);Busy=coverAmount!=target;
                if(!Busy){if(CoverRemoved)ValveTrainInspected=true;Message=CoverRemoved?"Крышка снята. Осмотрите распредвал, клапаны и пружины.":"Крышка установлена. Затяните четыре болта.";}
            }
            else
            {
                dipstickAmount=Mathf.MoveTowards(dipstickAmount,target,speed);
                dipstick.localPosition=dipstickStart+new Vector3(-.3f,.9f,0)*Mathf.SmoothStep(0,1,dipstickAmount);
                Busy=dipstickAmount!=target;
                if(!Busy){if(DipstickRemoved)OilChecked=true;Message=DipstickRemoved?"Масло между MIN и MAX: нормальный учебный уровень. Верните щуп.":"Масляный щуп установлен.";}
            }
        }
    }
}
