using UnityEngine;

namespace ProjectRocket.Data
{
    /// <summary>
    /// Struct payload event berisi titik jangkar roket dan titik kait Box untuk simulasi tali visual (PRD A-40, ARCHITECTURE 7.4).
    /// </summary>
    public readonly struct RopeAnchors
    {
        /// <summary>Transform titik jangkar roket (Grab Point).</summary>
        public Transform GrabPoint { get; }

        /// <summary>Transform titik kait kargo Box.</summary>
        public Transform BoxHookPoint { get; }

        public RopeAnchors(Transform grabPoint, Transform boxHookPoint)
        {
            GrabPoint = grabPoint;
            BoxHookPoint = boxHookPoint;
        }
    }
}
