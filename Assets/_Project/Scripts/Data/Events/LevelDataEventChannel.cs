using UnityEngine;

namespace ProjectRocket.Data
{
    /// <summary>
    /// Event channel ScriptableObject yang membawa payload informasi LevelData saat level dimuat.
    /// </summary>
    [CreateAssetMenu(fileName = "LevelDataEventChannel", menuName = "Project Rocket/Events/Level Data Event Channel")]
    public class LevelDataEventChannel : EventChannel<LevelData>
    {
    }
}
