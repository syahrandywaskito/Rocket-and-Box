using System;

namespace ProjectRocket.Core
{
    /// <summary>
    /// Kontrak abstraksi status buka/tutup pintu untuk konsumsi komponen visual tanpa dependensi langsung ke layer Gameplay.
    /// </summary>
    public interface IDoorStateProvider
    {
        bool IsOpen { get; }
        event Action<bool> OnDoorStateChanged;
    }

    /// <summary>
    /// Kontrak abstraksi status aktif sakelar switch pad untuk konsumsi komponen visual.
    /// </summary>
    public interface ISwitchStateProvider
    {
        bool IsActive { get; }
        event Action<bool> OnSwitchStateChanged;
    }

    /// <summary>
    /// Kontrak abstraksi status angkut kargo (Box) untuk konsumsi komponen visual.
    /// </summary>
    public interface IBoxStateProvider
    {
        bool IsCarried { get; }
        event Action<bool> OnCarriedStateChanged;
    }
}
