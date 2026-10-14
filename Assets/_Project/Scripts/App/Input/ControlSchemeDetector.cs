using ProjectRocket.Core;
using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.App
{
    /// <summary>
    /// Opsi pemaksaan skema kontrol untuk keperluan pengujian dan debugging di Unity Editor.
    /// </summary>
    public enum ForcedControlSchemeMode
    {
        /// <summary>Menentukan skema secara otomatis dari sinyal platform dan interaksi input.</summary>
        Auto,

        /// <summary>Memaksa skema kendali selalu Keyboard.</summary>
        ForceKeyboard,

        /// <summary>Memaksa skema kendali selalu Touch.</summary>
        ForceTouch
    }

    /// <summary>
    /// Mengumpulkan sinyal platform dan interaksi input aktual, menentukan skema kontrol lewat ControlSchemeResolver,
    /// dan menyiarkan perubahan ke ControlSchemeEventChannel.
    /// </summary>
    public class ControlSchemeDetector : MonoBehaviour
    {
        [Header("Event Channels")]

        /// <summary>Event channel untuk menyiarkan perubahan skema kendali (Keyboard / Touch).</summary>
        [SerializeField] private ControlSchemeEventChannel controlSchemeChangedChannel;

        [Header("Editor Testing")]

        /// <summary>Opsi pengujian skema kendali di Editor tanpa bergantung pada lingkungan build.</summary>
        [SerializeField] private ForcedControlSchemeMode forcedControlScheme = ForcedControlSchemeMode.Auto;

        [Header("References")]

        /// <summary>Referensi opsional ke InputReader untuk mendengarkan perubahan jenis input aktual secara otomatis.</summary>
        [SerializeField] private InputReader inputReader;

        /// <summary>Penyelesai logika murni skema kontrol.</summary>
        private ControlSchemeResolver schemeResolver;

        /// <summary>Skema kendali yang aktif saat ini.</summary>
        private ControlScheme currentScheme;

        /// <summary>Mendapatkan skema kendali yang sedang aktif saat ini.</summary>
        public ControlScheme CurrentScheme => currentScheme;

        /// <summary>
        /// Menginisialisasi resolver dan mendeteksi sinyal platform awal.
        /// </summary>
        private void Awake()
        {
            InitializeScheme();
        }

        /// <summary>
        /// Menyiarkan ulang skema awal setelah semua listener (misal TouchButtonsUI) terdaftar di OnEnable.
        /// </summary>
        private void Start()
        {
            BroadcastSchemeChanged();
        }

        /// <summary>
        /// Menghubungkan listener input aktual saat komponen aktif.
        /// </summary>
        private void OnEnable()
        {
            if (inputReader != null)
            {
                inputReader.OnInputActivityDetected += HandleInputActivity;
            }
        }

        /// <summary>
        /// Melepaskan listener input saat komponen dinonaktifkan.
        /// </summary>
        private void OnDisable()
        {
            if (inputReader != null)
            {
                inputReader.OnInputActivityDetected -= HandleInputActivity;
            }
        }

        /// <summary>
        /// Melakukan inisialisasi awal skema kendali dari sinyal platform atau opsi paksa Editor.
        /// </summary>
        private void InitializeScheme()
        {
            schemeResolver = new ControlSchemeResolver();

            if (forcedControlScheme == ForcedControlSchemeMode.ForceKeyboard)
            {
                currentScheme = ControlScheme.Keyboard;
                schemeResolver.ForceScheme(ControlScheme.Keyboard);
            }
            else if (forcedControlScheme == ForcedControlSchemeMode.ForceTouch)
            {
                currentScheme = ControlScheme.Touch;
                schemeResolver.ForceScheme(ControlScheme.Touch);
            }
            else
            {
                PlatformSignalData signals = PlatformSignalReader.ReadSignals();
                currentScheme = schemeResolver.InitializeFromSignals(signals);
            }

            BroadcastSchemeChanged();
        }

        /// <summary>
        /// Menangani aktivitas input aktual (keyboard ditekan atau touch disentuh).
        /// </summary>
        /// <param name="activeScheme">Skema perangkat input yang sedang berinteraksi.</param>
        public void HandleInputActivity(ControlScheme activeScheme)
        {
            if (forcedControlScheme != ForcedControlSchemeMode.Auto)
            {
                return;
            }

            if (schemeResolver == null)
            {
                schemeResolver = new ControlSchemeResolver(currentScheme);
            }

            ControlScheme evaluatedScheme = schemeResolver.OnInputActivity(activeScheme, out bool hasChanged);
            if (hasChanged)
            {
                currentScheme = evaluatedScheme;
                BroadcastSchemeChanged();
            }
        }

        /// <summary>
        /// Menyiarkan perubahan skema kendali ke event channel.
        /// </summary>
        private void BroadcastSchemeChanged()
        {
            if (controlSchemeChangedChannel != null)
            {
                controlSchemeChangedChannel.RaiseEvent(currentScheme);
            }
        }

        /// <summary>
        /// Mengatur mode paksa skema kendali secara runtime (misal via menu debug / editor).
        /// </summary>
        /// <param name="mode">Mode pemaksaan skema.</param>
        public void SetForcedMode(ForcedControlSchemeMode mode)
        {
            forcedControlScheme = mode;
            InitializeScheme();
        }
    }
}
