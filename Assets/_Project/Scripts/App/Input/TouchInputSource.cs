using ProjectRocket.Core;

namespace ProjectRocket.App
{
    /// <summary>
    /// Menyimpan dan membaca masukan kemudi dari tombol sentuh layar (on-screen touch) dengan dukungan multi-touch.
    /// </summary>
    public class TouchInputSource : IMovementInputSource
    {
        /// <summary>Status penekanan tombol sentuh kiri.</summary>
        private bool isLeftPressed;

        /// <summary>Status penekanan tombol sentuh kanan.</summary>
        private bool isRightPressed;

        /// <summary>
        /// Mengatur status penekanan tombol sentuh kiri.
        /// </summary>
        /// <param name="isPressed">True jika area tombol kiri sedang disentuh.</param>
        public void SetLeftPressed(bool isPressed)
        {
            isLeftPressed = isPressed;
        }

        /// <summary>
        /// Mengatur status penekanan tombol sentuh kanan.
        /// </summary>
        /// <param name="isPressed">True jika area tombol kanan sedang disentuh.</param>
        public void SetRightPressed(bool isPressed)
        {
            isRightPressed = isPressed;
        }

        /// <summary>
        /// Mengambil status masukan kemudi terkini dari layar sentuh.
        /// </summary>
        /// <returns>Struct MovementInput berisi status penekanan sentuhan kiri dan kanan.</returns>
        public MovementInput GetMovementInput()
        {
            return new MovementInput(isLeftPressed, isRightPressed);
        }
    }
}
