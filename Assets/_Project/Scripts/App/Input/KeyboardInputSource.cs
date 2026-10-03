using ProjectRocket.Core;
using UnityEngine.InputSystem;

namespace ProjectRocket.App
{
    /// <summary>
    /// Membaca masukan tombol kendali roket dari perangkat keyboard PC dengan multi-binding (W/Up/Space, A/Left, D/Right).
    /// </summary>
    public class KeyboardInputSource : IRocketInputSource
    {
        /// <summary>
        /// Mengambil status masukan kemudi terkini dari keyboard.
        /// </summary>
        /// <returns>Struct RocketControlInput dengan status thrust dan belok.</returns>
        public RocketControlInput GetControlInput()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return new RocketControlInput(false, false, false);
            }

            bool isThrustPressed = keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed || keyboard.spaceKey.isPressed;
            bool isLeftPressed = keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed;
            bool isRightPressed = keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed;

            return new RocketControlInput(isThrustPressed, isLeftPressed, isRightPressed);
        }
    }
}
