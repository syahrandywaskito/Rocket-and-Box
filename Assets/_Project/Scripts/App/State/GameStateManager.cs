using System.Collections;
using ProjectRocket.Core;
using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.App
{
    /// <summary>
    /// Menghosting mesin status permainan dan mengevaluasi hasil menang/kalah di LateUpdate secara adil.
    /// </summary>
    public class GameStateManager : MonoBehaviour
    {
        [Header("Incoming Event Channels")]

        /// <summary>Event channel penerima pembaruan masukan input kendali roket.</summary>
        [SerializeField] private RocketControlInputEventChannel controlInputChannel;

        /// <summary>Event channel penerima laporan tabrakan ujung roket (Tip).</summary>
        [SerializeField] private VoidEventChannel onTipCrashedChannel;

        /// <summary>Event channel penerima laporan pendaratan roket di Landing Zone.</summary>
        [SerializeField] private VoidEventChannel onLandingZoneReachedChannel;

        /// <summary>Event channel penerima sinyal bahwa level baru telah selesai dimuat.</summary>
        [SerializeField] private LevelDataEventChannel onLevelLoadedChannel;

        [Header("Outgoing Event Channels")]

        /// <summary>Event channel penyiar perubahan status GameState ke seluruh sistem permainan.</summary>
        [SerializeField] private GameStateEventChannel gameStateChannel;

        /// <summary>Event channel penyiar hasil resmi kehancuran roket.</summary>
        [SerializeField] private VoidEventChannel onRocketDestroyedChannel;

        /// <summary>Event channel penyiar hasil resmi keberhasilan penyelesaian level.</summary>
        [SerializeField] private VoidEventChannel onLevelCompletedChannel;

        /// <summary>Event channel peminta muat ulang level ke level loader setelah kegagalan.</summary>
        [SerializeField] private VoidEventChannel onRestartRequestedChannel;

        [Header("Timing")]

        /// <summary>Durasi jeda waktu sebelum meminta restart setelah roket hancur dalam satuan detik.</summary>
        [SerializeField] private float restartDelaySeconds = 0.8f;

        /// <summary>Durasi jeda waktu setelah mendarat di Landing Zone sebelum memuat level berikutnya dalam satuan detik.</summary>
        [SerializeField] private float winDelaySeconds = 1.0f;

        /// <summary>Mesin logika status permainan (C# murni).</summary>
        private GameStateMachine stateMachine;

        /// <summary>Penilai dan pemutus hasil akhir ronde permainan (C# murni).</summary>
        private OutcomeResolver outcomeResolver;

        /// <summary>
        /// Menginisialisasi komponen logika murni Core saat objek dibuat.
        /// </summary>
        private void Awake()
        {
            InitializeCoreSystems();
        }

        /// <summary>
        /// Membuat instansiasi GameStateMachine dan OutcomeResolver serta menyambungkan event-nya.
        /// </summary>
        private void InitializeCoreSystems()
        {
            stateMachine = new GameStateMachine(GameState.Ready);
            outcomeResolver = new OutcomeResolver();

            stateMachine.OnStateChanged += HandleStateMachineStateChanged;
        }

        /// <summary>
        /// Mendaftarkan listener ke seluruh incoming event channel saat komponen aktif.
        /// </summary>
        private void OnEnable()
        {
            SubscribeToEvents();
        }

        /// <summary>
        /// Melepaskan listener dari seluruh incoming event channel saat komponen nonaktif.
        /// </summary>
        private void OnDisable()
        {
            UnsubscribeFromEvents();
        }

        /// <summary>
        /// Berlangganan pada event channel yang menjadi sumber informasi.
        /// </summary>
        private void SubscribeToEvents()
        {
            if (controlInputChannel != null)
            {
                controlInputChannel.OnEventRaised += HandleControlInputChanged;
            }

            if (onTipCrashedChannel != null)
            {
                onTipCrashedChannel.OnEventRaised += HandleTipCrashed;
            }

            if (onLandingZoneReachedChannel != null)
            {
                onLandingZoneReachedChannel.OnEventRaised += HandleLandingZoneReached;
            }

            if (onLevelLoadedChannel != null)
            {
                onLevelLoadedChannel.OnEventRaised += HandleLevelLoaded;
            }
        }

        /// <summary>
        /// Menghentikan langganan pada seluruh event channel.
        /// </summary>
        private void UnsubscribeFromEvents()
        {
            if (controlInputChannel != null)
            {
                controlInputChannel.OnEventRaised -= HandleControlInputChanged;
            }

            if (onTipCrashedChannel != null)
            {
                onTipCrashedChannel.OnEventRaised -= HandleTipCrashed;
            }

            if (onLandingZoneReachedChannel != null)
            {
                onLandingZoneReachedChannel.OnEventRaised -= HandleLandingZoneReached;
            }

            if (onLevelLoadedChannel != null)
            {
                onLevelLoadedChannel.OnEventRaised -= HandleLevelLoaded;
            }
        }

        /// <summary>
        /// Menangani input pertama untuk mengubah status permainan dari Ready ke Playing.
        /// </summary>
        /// <param name="input">Struct data input kendali roket terkini.</param>
        private void HandleControlInputChanged(RocketControlInput input)
        {
            if (stateMachine.CurrentState == GameState.Ready && input.HasAnyInput)
            {
                stateMachine.TryTransitionTo(GameState.Playing);
            }
        }

        /// <summary>
        /// Meneruskan laporan tabrakan Tip ke OutcomeResolver.
        /// </summary>
        private void HandleTipCrashed()
        {
            outcomeResolver.ReportTipCrash();
        }

        /// <summary>
        /// Meneruskan laporan pendaratan LandingZone ke OutcomeResolver.
        /// </summary>
        private void HandleLandingZoneReached()
        {
            outcomeResolver.ReportLandingZoneReached();
        }

        /// <summary>
        /// Mengatur ulang state machine dan resolver saat level baru dimuat.
        /// </summary>
        /// <param name="levelData">Data level yang berhasil dimuat.</param>
        private void HandleLevelLoaded(LevelData levelData)
        {
            outcomeResolver.Reset();
            stateMachine.Reset(GameState.Ready);
        }

        /// <summary>
        /// Meneruskan perubahan status dari Core GameStateMachine ke event channel publik.
        /// </summary>
        /// <param name="newState">Status GameState baru.</param>
        private void HandleStateMachineStateChanged(GameState newState)
        {
            if (gameStateChannel != null)
            {
                gameStateChannel.RaiseEvent(newState);
            }
        }

        /// <summary>
        /// Mengevaluasi hasil menang atau kalah pada akhir setiap frame saat status Playing aktif.
        /// </summary>
        private void LateUpdate()
        {
            if (stateMachine.CurrentState != GameState.Playing)
            {
                return;
            }

            EvaluateGameOutcome();
        }

        /// <summary>
        /// Memproses keputusan dari OutcomeResolver dan memicu transisi state serta event yang sesuai.
        /// </summary>
        private void EvaluateGameOutcome()
        {
            OutcomeResult outcome = outcomeResolver.ResolveOutcome();

            if (outcome == OutcomeResult.Lose)
            {
                ProcessLoseOutcome();
            }
            else if (outcome == OutcomeResult.Win)
            {
                ProcessWinOutcome();
            }
        }

        /// <summary>
        /// Menjalankan prosedur saat roket hancur atau mengalami kekalahan.
        /// </summary>
        private void ProcessLoseOutcome()
        {
            stateMachine.TryTransitionTo(GameState.Lost);

            if (onRocketDestroyedChannel != null)
            {
                onRocketDestroyedChannel.RaiseEvent();
            }

            StartCoroutine(DelayRestartRoutine());
        }

        /// <summary>
        /// Menjalankan prosedur saat level berhasil diselesaikan dengan jeda perayaan sebelum berpindah level.
        /// </summary>
        private void ProcessWinOutcome()
        {
            stateMachine.TryTransitionTo(GameState.Won);

            StartCoroutine(DelayWinRoutine());
        }

        /// <summary>
        /// Menunggu jeda sesaat setelah pendaratan sebelum memancarkan sinyal penyelesaian level.
        /// </summary>
        /// <returns>Enumerator coroutine.</returns>
        private IEnumerator DelayWinRoutine()
        {
            yield return new WaitForSeconds(winDelaySeconds);

            if (onLevelCompletedChannel != null)
            {
                onLevelCompletedChannel.RaiseEvent();
            }
        }

        /// <summary>
        /// Menunggu jeda sesaat setelah kekalahan sebelum memancarkan sinyal permintaan restart level.
        /// </summary>
        /// <returns>Enumerator coroutine.</returns>
        private IEnumerator DelayRestartRoutine()
        {
            yield return new WaitForSeconds(restartDelaySeconds);

            if (onRestartRequestedChannel != null)
            {
                onRestartRequestedChannel.RaiseEvent();
            }
        }
    }
}
