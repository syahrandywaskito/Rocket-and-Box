using ProjectRocket.Core;

namespace ProjectRocket.App
{
    /// <summary>
    /// Antarmuka abstraksi untuk membaca masukan input kemudi roket dari berbagai jenis perangkat.
    /// </summary>
    public interface IMovementInputSource
    {
        /// <summary>
        /// Mengambil data status masukan input kemudi terkini pada frame saat ini.
        /// </summary>
        /// <returns>Struct MovementInput berisi status tombol kiri dan kanan.</returns>
        MovementInput GetMovementInput();
    }
}
