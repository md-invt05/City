using CityLab.Construction;
using UnityEngine;
namespace CityLab.EngineInspection
{
    public sealed class TruckEngineService : MonoBehaviour
    {
        public TruckController truck;
        public EngineInspectionSession session;
        public EngineServiceState state;
        public bool RoadReady=>state.Assembled&&!session.IsOpen;
        public string DrivingBlockReason=>session.IsOpen?"Открыт осмотр двигателя":"Завершите сборку двигателя: крышка, четыре болта и щуп";
    }
}
