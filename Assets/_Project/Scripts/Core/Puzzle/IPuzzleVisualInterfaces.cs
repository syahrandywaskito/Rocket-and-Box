using System;
using UnityEngine;

namespace ProjectRocket.Core
{
    /// <summary>
    /// Kontrak abstraksi status buka/tutup pintu untuk konsumsi komponen visual tanpa dependensi langsung ke layer Gameplay.
    /// </summary>
    public interface IDoorStateProvider
    {
        bool IsOpen { get; }
        Color LockColor { get; }
        event Action<bool> OnDoorStateChanged;
    }

    /// <summary>
    /// Kontrak abstraksi status aktif sakelar switch pad untuk konsumsi komponen visual.
    /// </summary>
    public interface ISwitchStateProvider
    {
        bool IsActive { get; }
        int CurrentCount { get; }
        int RequiredCount { get; }
        event Action<bool> OnSwitchStateChanged;
        event Action<int, int> OnCountChanged;
        event Action<Vector3, Color> OnBoxAbsorbed;
    }

    /// <summary>
    /// Kontrak abstraksi status angkut kargo (Box) untuk konsumsi komponen visual.
    /// </summary>
    public interface IBoxStateProvider
    {
        bool IsCarried { get; }
        event Action<bool> OnCarriedStateChanged;
        event Action OnBoxSpawned;
    }

    /// <summary>
    /// Kontrak abstraksi identitas warna puzzle untuk konsumsi komponen visual.
    /// </summary>
    public interface IBoxColorProvider
    {
        event Action OnColorDefinitionChanged;
    }

    /// <summary>
    /// Kontrak penyedia warna puzzle (Box atau Pad) untuk komponen visual.
    /// </summary>
    public interface IPuzzleColorEntity
    {
        event Action OnColorChanged;
        ProjectRocket.Data.BoxColorType ColorType { get; }
        Color GetCurrentModulateColor();
        Sprite GetCurrentSymbolSprite();
    }
}
