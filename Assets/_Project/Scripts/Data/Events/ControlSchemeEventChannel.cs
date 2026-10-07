using UnityEngine;

namespace ProjectRocket.Data
{
    /// <summary>
    /// Event channel ScriptableObject untuk menyiarkan perubahan skema kendali aktif (Keyboard atau Touch).
    /// </summary>
    [CreateAssetMenu(fileName = "EC_ControlSchemeChanged", menuName = "Project Rocket/Events/Control Scheme Event Channel")]
    public class ControlSchemeEventChannel : EventChannel<ControlScheme>
    {
    }
}
