using ProjectRocket.Core;

namespace ProjectRocket.App
{
    /// <summary>
    /// Antarmuka abstraksi untuk membaca status 3 kendali roket (Thrust, Belok Kiri, Belok Kanan) dari berbagai perangkat input.
    /// </summary>
    public interface IRocketInputSource
    {
        /// <summary>
        /// Mengambil data status masukan input kendali roket terkini pada frame saat ini.
        /// </summary>
        /// <returns>Struct RocketControlInput berisi status tombol thrust dan belok.</returns>
        RocketControlInput GetControlInput();
    }
}
