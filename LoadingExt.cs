using ICities;
using UnityEngine;

namespace NetworkExpansion3
{
    public class NE3Loading : LoadingExtensionBase
    {
        public override void OnCreated(ILoading loading)
        {
            Branding.TryApply("created");
            Branding.Diagnose("created");
        }

        public override void OnLevelLoaded(LoadMode mode)
        {
            Branding.TryApply("level");
            Branding.Diagnose("level");
        }

        public override void OnReleased()
        {
            Debug.Log("[NE3] released");
        }
    }
}
