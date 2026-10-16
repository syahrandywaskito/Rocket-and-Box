using UnityEngine;

namespace ProjectRocket.Data
{
    /// <summary>
    /// Event channel untuk permintaan memutar suara (<c>OnAudioPlayRequested</c>).
    /// Pengirim (trigger, efek visual) tidak mengenal pemutar audio; pemutar mendengarkan channel ini.
    /// </summary>
    [CreateAssetMenu(fileName = "OnAudioPlayRequested", menuName = "Project Rocket/Events/Audio Play Request Event Channel")]
    public sealed class AudioPlayRequestEventChannel : EventChannel<AudioPlayRequest>
    {
    }
}
