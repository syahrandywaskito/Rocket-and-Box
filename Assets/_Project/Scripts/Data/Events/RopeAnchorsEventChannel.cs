using System;
using UnityEngine;

namespace ProjectRocket.Data
{
    /// <summary>
    /// Event channel untuk menyiarkan penautan kargo dengan payload RopeAnchors (PRD A-40, ARCHITECTURE 5.1).
    /// </summary>
    [CreateAssetMenu(fileName = "OnBoxGrabbed", menuName = "Rocket/Events/Rope Anchors Event Channel")]
    public class RopeAnchorsEventChannel : ScriptableObject
    {
        public event Action<RopeAnchors> OnEventRaised;

        /// <summary>
        /// Menyiarkan event penautan kargo ke seluruh pendengar aktif.
        /// </summary>
        public void RaiseEvent(RopeAnchors anchors)
        {
            OnEventRaised?.Invoke(anchors);
        }
    }
}
