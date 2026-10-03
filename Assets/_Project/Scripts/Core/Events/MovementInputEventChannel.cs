using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.Core
{
    /// <summary>
    /// Event channel ScriptableObject yang menyalurkan pembaruan status MovementInput ke pendengar terkait.
    /// </summary>
    [CreateAssetMenu(fileName = "MovementInputEventChannel", menuName = "Project Rocket/Events/Movement Input Event Channel")]
    public class MovementInputEventChannel : EventChannel<MovementInput>
    {
    }
}
