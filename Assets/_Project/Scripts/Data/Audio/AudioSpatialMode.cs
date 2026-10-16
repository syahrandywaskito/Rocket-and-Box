namespace ProjectRocket.Data
{
    /// <summary>
    /// Mode posisi suara. Spatial 3D sengaja tidak ada (game ini 2D side-view).
    /// </summary>
    public enum AudioSpatialMode
    {
        /// <summary>Suara datar, tidak terpengaruh posisi.</summary>
        NonSpatial = 0,

        /// <summary>Suara berposisi di dunia 2D (panning dan redaman mengikuti jarak ke listener).</summary>
        Spatial2D = 1
    }
}
