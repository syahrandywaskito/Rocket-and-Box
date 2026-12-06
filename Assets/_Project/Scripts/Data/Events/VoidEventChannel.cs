using System;
using UnityEngine;

namespace ProjectRocket.Data
{
    /// <summary>
    /// Event channel ScriptableObject tanpa payload data untuk memicu sinyal antar sistem.
    /// </summary>
    [CreateAssetMenu(fileName = "VoidEventChannel", menuName = "Project Rocket/Events/Void Event Channel")]
    public class VoidEventChannel : ScriptableObject
    {
        /// <summary>Event aksi yang dipicu saat sinyal dikirimkan.</summary>
        public event Action OnEventRaised;

        private void OnDisable()
        {
            OnEventRaised = null;
        }

        /// <summary>
        /// Memicu event agar didengar oleh seluruh listener yang terdaftar.
        /// </summary>
        public void RaiseEvent()
        {
            OnEventRaised?.Invoke();
        }
    }
}
