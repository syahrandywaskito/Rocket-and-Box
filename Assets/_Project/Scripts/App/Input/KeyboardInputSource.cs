using ProjectRocket.Core;
using UnityEngine.InputSystem;

namespace ProjectRocket.App
{
    /// <summary>
    /// Membaca masukan tombol kemudi dari perangkat keyboard menggunakan Unity Input System.
    /// </summary>
    public class KeyboardInputSource : IMovementInputSource
    {
        /// <summary>
        /// Mengambil status masukan kemudi dari keyboard dengan mendeteksi kombinasi tombol Panah dan A/D.
        /// </summary>
        /// <returns>Struct MovementInput dengan status tombol kiri dan kanan.</returns>
        public MovementInput GetMovementInput()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return new MovementInput(false, false);
            }

            bool isLeftPressed = keyboard.leftArrowKey.isPressed || keyboard.aKey.isPressed;
            bool isRightPressed = keyboard.rightArrowKey.isPressed || keyboard.dKey.isPressed;

            return new MovementInput(isLeftPressed, isRightPressed);
        }
    }
}
