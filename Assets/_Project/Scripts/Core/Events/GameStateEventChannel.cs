using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.Core
{
    /// <summary>
    /// Event channel ScriptableObject yang menyiarkan perubahan GameState ke seluruh sistem permainan.
    /// </summary>
    [CreateAssetMenu(fileName = "GameStateEventChannel", menuName = "Project Rocket/Events/Game State Event Channel")]
    public class GameStateEventChannel : EventChannel<GameState>
    {
    }
}
