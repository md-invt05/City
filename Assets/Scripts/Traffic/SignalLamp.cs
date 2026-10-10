using UnityEngine;
namespace CityLab.Traffic
{
    public sealed class SignalLamp : MonoBehaviour
    {
        public int approach;
        public Renderer red,yellow,green;
        public Material offMaterial,redMaterial,yellowMaterial,greenMaterial;
        public void Show(SignalState state)
        {
            if(red)red.sharedMaterial=state==SignalState.Red?redMaterial:offMaterial;
            if(yellow)yellow.sharedMaterial=state==SignalState.Yellow?yellowMaterial:offMaterial;
            if(green)green.sharedMaterial=state==SignalState.Green?greenMaterial:offMaterial;
        }
    }
}
