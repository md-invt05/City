namespace CityLab.Construction
{
    // Shared by live input and deterministic test scenarios. Axes are normalized to [-1,1].
    public struct ConstructionInputFrame
    {
        public float Drive, Steer, Platform, Boom, Arm, Bucket;
        public bool Brake, Grab;
        public static ConstructionInputFrame Stopped => new ConstructionInputFrame { Brake = true };
    }
}
