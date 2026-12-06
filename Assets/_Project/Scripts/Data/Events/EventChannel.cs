using System;
using UnityEngine;

namespace ProjectRocket.Data
{
    /// <summary>
    /// Kelas dasar abstrak ScriptableObject untuk event channel yang membawa satu payload data generik.
    /// </summary>
    /// <typeparam name="T">Tipe data payload yang dikirimkan bersama event.</typeparam>
    public abstract class EventChannel<T> : ScriptableObject
    {
        /// <summary>Event aksi yang dipicu saat sinyal dengan payload data dikirimkan.</summary>
        public event Action<T> OnEventRaised;

        [NonSerialized] private T lastValue;
        [NonSerialized] private bool hasLastValue;

        private void OnEnable()
        {
            lastValue = default;
            hasLastValue = false;
        }

        private void OnDisable()
        {
            OnEventRaised = null;
            lastValue = default;
            hasLastValue = false;
        }

        /// <summary>
        /// Mengambil payload terakhir yang pernah dikirimkan melalui channel ini pada sesi runtime berjalan.
        /// </summary>
        public bool TryGetLastValue(out T value)
        {
            value = lastValue;
            return hasLastValue;
        }

        /// <summary>
        /// Memicu event dengan menyertakan payload data ke seluruh listener yang terdaftar.
        /// </summary>
        /// <param name="value">Data payload yang dikirimkan.</param>
        public void RaiseEvent(T value)
        {
            lastValue = value;
            hasLastValue = true;
            OnEventRaised?.Invoke(value);
        }
    }
}
