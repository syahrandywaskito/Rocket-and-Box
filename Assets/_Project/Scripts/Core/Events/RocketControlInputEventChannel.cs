using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.Core
{
    /// <summary>
    /// Event channel ScriptableObject yang menyalurkan pembaruan status RocketControlInput (Thrust dan Belok) ke sistem penerima.
    /// </summary>
    [CreateAssetMenu(fileName = "RocketControlInputEventChannel", menuName = "Project Rocket/Events/Rocket Control Input Event Channel")]
    public class RocketControlInputEventChannel : EventChannel<RocketControlInput>
    {
    }
}
