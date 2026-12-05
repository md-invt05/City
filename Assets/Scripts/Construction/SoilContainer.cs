using UnityEngine;
namespace CityLab.Construction
{
    public sealed class SoilContainer : MonoBehaviour
    {
        public float capacity=1;
        public Transform visual;
        public Vector3 fullSize=Vector3.one, basePosition;
        public float Volume {get;private set;}
        public float Free=>Mathf.Max(0,capacity-Volume);
        public float Add(float volume){float accepted=Mathf.Min(Free,Mathf.Max(0,volume));Volume+=accepted;Refresh();return accepted;}
        public float Remove(float volume){float taken=Mathf.Min(Volume,Mathf.Max(0,volume));Volume-=taken;Refresh();return taken;}
        public void ResetSoil(){Volume=0;Refresh();}
        void Start()=>Refresh();
        void Refresh()
        {
            if(!visual)return;visual.gameObject.SetActive(Volume>.00001f);
            float height=fullSize.y*Mathf.Clamp01(Volume/capacity);
            visual.localScale=new Vector3(fullSize.x,Mathf.Max(.001f,height),fullSize.z);
            visual.localPosition=basePosition+Vector3.up*height*.5f;
        }
    }
}
