using UnityEngine;
namespace CityLab.Traffic
{
    public sealed class TrafficSpawner : MonoBehaviour
    {
        public CarAI[] pool=new CarAI[0];
        [Range(1,12)]public int activeLimit=12;
        void Start(){SetLimit(activeLimit);}
        // Existing scene instances form a bounded pool; no visible despawn/recycling during normal driving.
        public void SetLimit(int count)
        {
            activeLimit=Mathf.Clamp(count,0,pool.Length);
            for(int i=0;i<pool.Length;i++)if(pool[i])pool[i].gameObject.SetActive(i<activeLimit);
        }
    }
}
