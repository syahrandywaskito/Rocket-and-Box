using UnityEngine;

namespace ProjectRocket.Data
{
    /// <summary>
    /// Event channel ScriptableObject yang membawa payload TutorialData (ARCHITECTURE 6.1, 9.4).
    /// </summary>
    [CreateAssetMenu(fileName = "TutorialDataEventChannel", menuName = "Project Rocket/Events/Tutorial Data Event Channel")]
    public class TutorialDataEventChannel : EventChannel<TutorialData>
    {
    }
}
