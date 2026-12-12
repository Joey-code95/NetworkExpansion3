using ICities;

namespace NetworkExpansion3
{
    /// <summary>
    /// Cheap retry loop: keeps asking the branding pass to run until the road prefabs exist
    /// (they are registered after OnCreated, sometimes well after OnLevelLoaded).
    /// </summary>
    public class NE3Threading : ThreadingExtensionBase
    {
        public override void OnUpdate(float realTimeDelta, float simulationTimeDelta)
        {
            if (Branding.Done) return;
            Branding.TryApply("update");
        }
    }
}
