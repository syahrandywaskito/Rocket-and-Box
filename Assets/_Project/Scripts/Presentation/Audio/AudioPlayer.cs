using ProjectRocket.Core;
using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.Presentation.Audio
{
    /// <summary>
    /// Penerjemah event permainan menjadi permintaan putar suara (<see cref="AudioPlayRequest"/>).
    /// Tidak memutar suara sendiri: pemutaran dikerjakan <see cref="AudioEventPlayer"/> lewat
    /// <see cref="AudioPlayRequestEventChannel"/>. Volume diatur <see cref="AudioEventPlayer"/> per bus.
    /// </summary>
    public class AudioPlayer : MonoBehaviour
    {
        /// <summary>ID event musik latar level.</summary>
        private const string MusicEventId = "music_level";

        /// <summary>ID event ledakan saat roket hancur.</summary>
        private const string CrashEventId = "sfx_explosion";

        /// <summary>ID event SFX saat level selesai.</summary>
        private const string WinEventId = "sfx_win";

        /// <summary>ID event loop suara thruster.</summary>
        private const string ThrusterEventId = "sfx_thruster_loop";

        [Header("Event Channels")]

        /// <summary>Channel tujuan permintaan putar suara.</summary>
        [SerializeField] private AudioPlayRequestEventChannel playRequestedChannel;

        /// <summary>Event channel untuk mendengarkan masukan kontrol roket (suara mesin thruster).</summary>
        [SerializeField] private RocketControlInputEventChannel onControlInputChangedChannel;

        /// <summary>Event channel saat roket hancur (SFX crash / ledakan).</summary>
        [SerializeField] private VoidEventChannel onRocketDestroyedChannel;

        /// <summary>Event channel saat level selesai (SFX win).</summary>
        [SerializeField] private VoidEventChannel onLevelCompletedChannel;

        /// <summary>Handle loop thruster, dibuat sekali dan dipakai ulang agar tidak ada alokasi per frame.</summary>
        private readonly AudioHandle thrusterHandle = new AudioHandle();

        /// <summary>Handle musik latar.</summary>
        private readonly AudioHandle musicHandle = new AudioHandle();

        /// <summary>True jika musik latar sudah diminta diputar.</summary>
        private bool isMusicRequested;

        /// <summary>Status apakah masukan thrust roket sedang aktif dari kontroler.</summary>
        private bool isThrustActive;

        /// <summary>
        /// Meminta musik latar diputar saat objek mulai aktif.
        /// </summary>
        private void Start()
        {
            UnlockAudio();
        }

        /// <summary>
        /// Mulai mendengarkan event permainan.
        /// </summary>
        private void OnEnable()
        {
            if (onControlInputChangedChannel != null)
            {
                onControlInputChangedChannel.OnEventRaised += HandleControlInputChanged;
            }

            if (onRocketDestroyedChannel != null)
            {
                onRocketDestroyedChannel.OnEventRaised += HandleRocketDestroyed;
            }

            if (onLevelCompletedChannel != null)
            {
                onLevelCompletedChannel.OnEventRaised += HandleLevelCompleted;
            }
        }

        /// <summary>
        /// Berhenti mendengarkan event permainan.
        /// </summary>
        private void OnDisable()
        {
            isThrustActive = false;
            thrusterHandle.FadeOut();

            if (onControlInputChangedChannel != null)
            {
                onControlInputChangedChannel.OnEventRaised -= HandleControlInputChanged;
            }

            if (onRocketDestroyedChannel != null)
            {
                onRocketDestroyedChannel.OnEventRaised -= HandleRocketDestroyed;
            }

            if (onLevelCompletedChannel != null)
            {
                onLevelCompletedChannel.OnEventRaised -= HandleLevelCompleted;
            }
        }

        /// <summary>
        /// Meminta musik latar diputar satu kali (aman dipanggil berulang).
        /// </summary>
        public void UnlockAudio()
        {
            if (isMusicRequested)
            {
                return;
            }

            isMusicRequested = true;
            RequestPlay(MusicEventId, musicHandle);
        }

        /// <summary>
        /// Menyalakan loop thruster saat tombol Thrust ditekan dan memudarkannya saat dilepas.
        /// </summary>
        /// <param name="input">Masukan kontrol roket terbaru.</param>
        private void HandleControlInputChanged(RocketControlInput input)
        {
            if (input.Thrust)
            {
                if (!isThrustActive)
                {
                    isThrustActive = true;
                    if (!thrusterHandle.IsPlaying())
                    {
                        thrusterHandle.Reset();
                        RequestPlay(ThrusterEventId, thrusterHandle);
                    }
                }
            }
            else
            {
                if (isThrustActive)
                {
                    isThrustActive = false;
                    thrusterHandle.FadeOut();
                }
            }
        }

        /// <summary>
        /// Menghentikan thruster dan memutar ledakan saat roket hancur.
        /// </summary>
        private void HandleRocketDestroyed()
        {
            isThrustActive = false;
            thrusterHandle.FadeOut();
            RequestPlay(CrashEventId, null);
        }

        /// <summary>
        /// Menghentikan thruster dan memutar suara menang saat level selesai.
        /// </summary>
        private void HandleLevelCompleted()
        {
            isThrustActive = false;
            thrusterHandle.FadeOut();
            RequestPlay(WinEventId, null);
        }

        /// <summary>
        /// Mengirim permintaan putar ke channel jika channel terpasang.
        /// </summary>
        /// <param name="eventId">ID event suara di <see cref="AudioLibrary"/>.</param>
        /// <param name="handle">Handle untuk mengontrol suara berulang, atau null untuk sekali putar.</param>
        private void RequestPlay(string eventId, AudioHandle handle)
        {
            if (playRequestedChannel == null)
            {
                return;
            }

            playRequestedChannel.RaiseEvent(AudioPlayRequest.Create(eventId, handle));
        }
    }
}
