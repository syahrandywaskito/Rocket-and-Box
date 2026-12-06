using ProjectRocket.Core;

namespace ProjectRocket.App
{
    /// <summary>
    /// Menyimpan dan membaca masukan kemudi dari tombol sentuh layar (on-screen touch) dengan dukungan 3 kontrol (Thrust, Belok Kiri, Belok Kanan) dan multi-touch.
    /// </summary>
    public class TouchInputSource : IRocketInputSource
    {
        /// <summary>Status penekanan tombol dorong maju utama (Thrust).</summary>
        private bool isThrustPressed;

        /// <summary>Status penekanan tombol sentuh belok kiri.</summary>
        private bool isTurnLeftPressed;

        /// <summary>Status penekanan tombol sentuh belok kanan.</summary>
        private bool isTurnRightPressed;

        /// <summary>
        /// Mengatur status penekanan tombol sentuh dorong maju (Thrust).
        /// </summary>
        /// <param name="isPressed">True jika area tombol thrust sedang disentuh.</param>
        public void SetThrustPressed(bool isPressed)
        {
            isThrustPressed = isPressed;
        }

        /// <summary>
        /// Mengatur status penekanan tombol sentuh belok kiri.
        /// </summary>
        /// <param name="isPressed">True jika area tombol belok kiri sedang disentuh.</param>
        public void SetTurnLeftPressed(bool isPressed)
        {
            isTurnLeftPressed = isPressed;
        }

        /// <summary>
        /// Mengatur status penekanan tombol sentuh belok kanan.
        /// </summary>
        /// <param name="isPressed">True jika area tombol belok kanan sedang disentuh.</param>
        public void SetTurnRightPressed(bool isPressed)
        {
            isTurnRightPressed = isPressed;
        }

        /// <summary>
        /// Mereset seluruh status tombol sentuh ke false (misalnya saat fokus hilang atau nonaktif).
        /// </summary>
        public void Reset()
        {
            isThrustPressed = false;
            isTurnLeftPressed = false;
            isTurnRightPressed = false;
        }

        /// <summary>
        /// Mengambil status masukan kemudi terkini dari layar sentuh.
        /// </summary>
        /// <returns>Struct RocketControlInput berisi status penekanan tombol thrust dan belok.</returns>
        public RocketControlInput GetControlInput()
        {
            return new RocketControlInput(isThrustPressed, isTurnLeftPressed, isTurnRightPressed);
        }
    }
}
