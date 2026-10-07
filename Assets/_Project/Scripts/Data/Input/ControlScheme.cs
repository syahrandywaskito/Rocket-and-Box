namespace ProjectRocket.Data
{
    /// <summary>
    /// Skema kendali yang aktif untuk pemain (Keyboard desktop atau Touch layar sentuh).
    /// </summary>
    public enum ControlScheme
    {
        /// <summary>Kendali keyboard PC desktop (W/A/D, Panah, Spasi).</summary>
        Keyboard,

        /// <summary>Kendali layar sentuh perangkat mobile (virtual buttons di layar).</summary>
        Touch
    }
}
