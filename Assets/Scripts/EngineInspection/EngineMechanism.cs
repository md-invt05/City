using UnityEngine;

namespace CityLab.EngineInspection
{
    // Ideal four-stroke teaching model. All moving parts share one 720-degree clock.
    public sealed class EngineMechanism : MonoBehaviour
    {
        public Transform crankshaft, camshaft;
        public Transform[] pistons, rods, valves, springs;
        public Renderer[] chambers;
        public float crankRadius=.21f, rodLength=.6f, crankHeight=.6f;
        public float[] cylinderZ={-.78f,-.26f,.26f,.78f};
        static readonly float[] Offsets={0,540,180,360};
        static readonly string[] Names={"ВПУСК","СЖАТИЕ","РАБОЧИЙ ХОД","ВЫПУСК"};
        public static readonly Color[] StrokeColors={new Color(.15f,.65f,.95f),new Color(.95f,.7f,.12f),new Color(1,.3f,.1f),new Color(.6f,.45f,.85f)};
        public float Angle {get;private set;}
        public float Rpm {get;private set;}
        public bool RequestedRunning {get;private set;}
        public bool Slow {get;set;}
        public bool Stopped=>!RequestedRunning&&Rpm<.001f;
        MaterialPropertyBlock properties;
        void Awake(){properties=new MaterialPropertyBlock();Refresh();}
        public void StartEngine()=>RequestedRunning=true;
        public void Stop()=>RequestedRunning=false;
        public void Halt(){RequestedRunning=false;Rpm=0;Refresh();}
        public float Cycle(int cylinder)=>Mathf.Repeat(Angle-Offsets[cylinder],720);
        public int Stroke(int cylinder)=>Mathf.Min(3,(int)(Cycle(cylinder)/180));
        public string StrokeName(int cylinder)=>Names[Stroke(cylinder)];
        public float ValveLift(int cylinder,bool exhaust)
        {
            float phase=Cycle(cylinder)-(exhaust?540:0);
            return phase>0&&phase<180?Mathf.Sin(phase*Mathf.Deg2Rad)*.105f:0;
        }
        public bool Advance(float degrees)
        {
            if(!Stopped)return false;Angle=Mathf.Repeat(Angle+degrees,720);Refresh();return true;
        }
        public void Step(float dt)
        {
            dt=Mathf.Clamp(dt,0,.05f);
            Rpm=Mathf.MoveTowards(Rpm,RequestedRunning?(Slow?30:120):0,dt*100);
            Angle=Mathf.Repeat(Angle+Rpm*6*dt,720);Refresh();
        }
        void Refresh()
        {
            if(!crankshaft)return;
            crankshaft.localRotation=Quaternion.Euler(0,0,-Angle);
            camshaft.localRotation=Quaternion.Euler(0,0,-Angle*.5f);
            for(int i=0;i<4;i++)
            {
                float a=Cycle(i)*Mathf.Deg2Rad;
                Vector3 pin=new Vector3(crankRadius*Mathf.Sin(a),crankHeight+crankRadius*Mathf.Cos(a),cylinderZ[i]);
                float height=pin.y+Mathf.Sqrt(rodLength*rodLength-pin.x*pin.x);
                var piston=new Vector3(0,height,cylinderZ[i]);pistons[i].localPosition=piston;
                rods[i].localPosition=(pin+piston)*.5f;
                rods[i].localRotation=Quaternion.FromToRotation(Vector3.up,piston-pin);
                rods[i].localScale=new Vector3(.065f,rodLength,.065f);
                for(int v=0;v<2;v++)
                {
                    int index=i*2+v;float lift=ValveLift(i,v==1);
                    valves[index].localPosition=new Vector3(v==0?-.19f:.19f,1.85f-lift,cylinderZ[i]);
                    springs[index].localPosition=new Vector3(v==0?-.19f:.19f,1.79f-lift*.5f,cylinderZ[i]);
                    springs[index].localScale=new Vector3(1,1-lift/.27f,1);
                }
                if(properties!=null && chambers[i])
                {properties.SetColor("_BaseColor",StrokeColors[Stroke(i)]);chambers[i].SetPropertyBlock(properties);}
            }
        }
    }
}
