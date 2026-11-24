using System.Collections;
using ProjectRocket.Core;
using ProjectRocket.Data;
using UnityEngine;

namespace ProjectRocket.App
{
    /// <summary>
    /// Menghosting mesin status permainan dan mengevaluasi hasil menang/kalah di LateUpdate secara adil.
    /// </summary>
    [DefaultExecutionOrder(-100)]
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

        /// <summary>Event channel penerima permintaan menampilkan tutorial mekanik baru.</summary>
        [SerializeField] private TutorialDataEventChannel onTutorialRequestedChannel;

        /// <summary>Event channel penerima sinyal bahwa pop-up tutorial telah ditutup.</summary>
        [SerializeField] private TutorialDataEventChannel onTutorialClosedChannel;

        /// <summary>Event channel penerima sinyal bahwa animasi kemunculan roket telah selesai.</summary>
        [SerializeField] private VoidEventChannel onRocketSpawnFinishedChannel;

        /// <summary>Event channel penerima permintaan jeda permainan (Pause).</summary>
        [SerializeField] private VoidEventChannel onPauseRequestedChannel;

        /// <summary>Event channel penerima permintaan melanjutkan permainan (Resume).</summary>
        [SerializeField] private VoidEventChannel onResumeRequestedChannel;

        [Header("Outgoing Event Channels")]

        /// <summary>Event channel penyiar perubahan status GameState ke seluruh sistem permainan.</summary>
        [SerializeField] private GameStateEventChannel gameStateChannel;

        /// <summary>Event channel penyiar hasil resmi kehancuran roket.</summary>
        [SerializeField] private VoidEventChannel onRocketDestroyedChannel;

        /// <summary>Event channel penyiar hasil resmi keberhasilan penyelesaian level.</summary>
        [SerializeField] private VoidEventChannel onLevelCompletedChannel;

        /// <summary>Event channel penyiar dimulainya penutupan transisi level setelah jeda kemenangan.</summary>
        [SerializeField] private VoidEventChannel onLevelTransitionStartedChannel;

        /// <summary>Event channel peminta kembali ke pemilihan level jika seluruh level telah selesai (OQ-39).</summary>
        [SerializeField] private VoidEventChannel onLevelSelectRequestedChannel;

        /// <summary>Event channel peminta muat ulang level ke level loader setelah kegagalan.</summary>
        [SerializeField] private VoidEventChannel onRestartRequestedChannel;

        [Header("Configuration")]

        /// <summary>Konfigurasi parameter roket (opsional, untuk menyelaraskan durasi timing transisi).</summary>
        [SerializeField] private RocketConfig rocketConfig;

        /// <summary>Wadah data sesi aktif untuk memeriksa apakah masih ada level berikutnya di katalog (OQ-39).</summary>
        [SerializeField] private GameSession gameSession;

        [Header("Timing")]

        /// <summary>Durasi jeda waktu sebelum meminta restart setelah roket hancur dalam satuan detik.</summary>
        [SerializeField] private float restartDelaySeconds = 0.8f;

        /// <summary>Durasi jeda waktu setelah mendarat di Landing Zone sebelum memuat level berikutnya dalam satuan detik.</summary>
        [SerializeField] private float winDelaySeconds = 0.8f;

        /// <summary>Mesin logika status permainan (C# murni).</summary>
        private GameStateMachine stateMachine;

        /// <summary>Penilai dan pemutus hasil akhir ronde permainan (C# murni).</summary>
        private OutcomeResolver outcomeResolver;

        /// <summary>Status permainan sebelum jeda untuk memulihkan status yang tepat saat resume.</summary>
        private GameState stateBeforePause = GameState.Playing;

        /// <summary>Menandai animasi spawn roket sudah selesai saat pop-up tutorial masih terbuka, agar tidak hilang dan game tidak macet di Spawning.</summary>
        private bool spawnFinishedDuringTutorial;

        /// <summary>
        /// Menginisialisasi komponen logika murni Core saat objek dibuat.
        /// </summary>
        private void Awake()
        {
            EnsureCoreSystems();
        }

        /// <summary>
        /// Memastikan GameStateMachine dan OutcomeResolver siap digunakan (termasuk memulihkan setelah domain reload).
        /// </summary>
        private void EnsureCoreSystems()
        {
            if (stateMachine == null)
            {
                stateMachine = new GameStateMachine(GameState.Spawning);
                stateMachine.OnStateChanged += HandleStateMachineStateChanged;
            }

            if (outcomeResolver == null)
            {
                outcomeResolver = new OutcomeResolver();
            }
        }

        private Coroutine activeDelayCoroutine;
        private WaitForSeconds cachedRestartWait;
        private float cachedRestartWaitSeconds = -1f;
        private WaitForSeconds cachedWinWait;
        private float cachedWinWaitSeconds = -1f;

        /// <summary>
        /// Mendaftarkan listener ke seluruh incoming event channel saat komponen aktif.
        /// </summary>
        private void OnEnable()
        {
            EnsureCoreSystems();
            SubscribeToEvents();
        }

        /// <summary>
        /// Melepaskan listener dari seluruh incoming event channel saat komponen nonaktif.
        /// </summary>
        private void OnDisable()
        {
            StopActiveDelayCoroutine();
            Time.timeScale = 1f;
            AudioListener.pause = false;
            UnsubscribeFromEvents();
        }

        private void StopActiveDelayCoroutine()
        {
            if (activeDelayCoroutine != null)
            {
                StopCoroutine(activeDelayCoroutine);
                activeDelayCoroutine = null;
            }
        }

        /// <summary>
        /// Berlangganan pada event channel yang menjadi sumber informasi.
        /// </summary>
        private void SubscribeToEvents()
        {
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

            if (onTutorialRequestedChannel != null)
            {
                onTutorialRequestedChannel.OnEventRaised += HandleTutorialRequested;
            }

            if (onTutorialClosedChannel != null)
            {
                onTutorialClosedChannel.OnEventRaised += HandleTutorialClosed;
            }

            if (onRocketSpawnFinishedChannel != null)
            {
                onRocketSpawnFinishedChannel.OnEventRaised += HandleRocketSpawnFinished;
            }

            if (onPauseRequestedChannel != null)
            {
                onPauseRequestedChannel.OnEventRaised += HandlePauseRequested;
            }

            if (onResumeRequestedChannel != null)
            {
                onResumeRequestedChannel.OnEventRaised += HandleResumeRequested;
            }
        }

        /// <summary>
        /// Menghentikan langganan pada seluruh event channel.
        /// </summary>
        private void UnsubscribeFromEvents()
        {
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

            if (onTutorialRequestedChannel != null)
            {
                onTutorialRequestedChannel.OnEventRaised -= HandleTutorialRequested;
            }

            if (onTutorialClosedChannel != null)
            {
                onTutorialClosedChannel.OnEventRaised -= HandleTutorialClosed;
            }

            if (onRocketSpawnFinishedChannel != null)
            {
                onRocketSpawnFinishedChannel.OnEventRaised -= HandleRocketSpawnFinished;
            }

            if (onPauseRequestedChannel != null)
            {
                onPauseRequestedChannel.OnEventRaised -= HandlePauseRequested;
            }

            if (onResumeRequestedChannel != null)
            {
                onResumeRequestedChannel.OnEventRaised -= HandleResumeRequested;
            }
        }

        /// <summary>
        /// Menangani permintaan jeda permainan (PRD 9.8, A-44 s/d A-46).
        /// Hanya diizinkan saat Spawning atau Playing. Menghentikan waktu dan audio.
        /// </summary>
        private void HandlePauseRequested()
        {
            EnsureCoreSystems();
            if (stateMachine.CurrentState == GameState.Spawning || stateMachine.CurrentState == GameState.Playing)
            {
                stateBeforePause = stateMachine.CurrentState;
                if (stateMachine.TryTransitionTo(GameState.Paused))
                {
                    Time.timeScale = 0f;
                    AudioListener.pause = true;
                }
            }
        }

        /// <summary>
        /// Menangani permintaan pelanjutan permainan (PRD 9.8, A-47).
        /// Mengembalikan status ke state sebelum jeda dan memulihkan waktu serta audio langsung.
        /// </summary>
        private void HandleResumeRequested()
        {
            EnsureCoreSystems();
            if (stateMachine.CurrentState == GameState.Paused)
            {
                Time.timeScale = 1f;
                AudioListener.pause = false;
                stateMachine.TryTransitionTo(stateBeforePause);
            }
        }

        /// <summary>
        /// Menangani permintaan menampilkan pop-up tutorial dan beralih ke GameState.ShowingTutorial (PRD 9.7, A-33).
        /// </summary>
        private void HandleTutorialRequested(TutorialData data)
        {
            EnsureCoreSystems();
            stateMachine.TryTransitionTo(GameState.ShowingTutorial);
        }

        /// <summary>
        /// Menangani penutupan pop-up tutorial dan beralih kembali ke GameState.Spawning.
        /// </summary>
        private void HandleTutorialClosed(TutorialData data)
        {
            EnsureCoreSystems();
            if (stateMachine.CurrentState == GameState.ShowingTutorial)
            {
                // Jika spawn sudah selesai saat tutorial terbuka, langsung ke Playing agar tidak macet di Spawning.
                GameState nextState = spawnFinishedDuringTutorial ? GameState.Playing : GameState.Spawning;
                spawnFinishedDuringTutorial = false;
                stateMachine.TryTransitionTo(nextState);
            }
        }

        /// <summary>
        /// Menangani selesainya animasi spawn roket dan beralih ke GameState.Playing.
        /// </summary>
        private void HandleRocketSpawnFinished()
        {
            EnsureCoreSystems();
            if (stateMachine.CurrentState == GameState.Spawning)
            {
                stateMachine.TryTransitionTo(GameState.Playing);
            }
            else if (stateMachine.CurrentState == GameState.ShowingTutorial)
            {
                spawnFinishedDuringTutorial = true;
            }
        }

        /// <summary>
        /// Meneruskan laporan tabrakan Tip ke OutcomeResolver.
        /// </summary>
        private void HandleTipCrashed()
        {
            EnsureCoreSystems();
            outcomeResolver.ReportTipCrash();
        }

        /// <summary>
        /// Meneruskan laporan pendaratan LandingZone ke OutcomeResolver.
        /// </summary>
        private void HandleLandingZoneReached()
        {
            EnsureCoreSystems();
            outcomeResolver.ReportLandingZoneReached();
        }

        /// <summary>
        /// Mengatur ulang state machine dan resolver saat level baru dimuat.
        /// </summary>
        /// <param name="levelData">Data level yang berhasil dimuat.</param>
        private void HandleLevelLoaded(LevelData levelData)
        {
            StopActiveDelayCoroutine();
            EnsureCoreSystems();
            Time.timeScale = 1f;
            AudioListener.pause = false;
            stateBeforePause = GameState.Spawning;
            spawnFinishedDuringTutorial = false;
            outcomeResolver.Reset();
            stateMachine.Reset(GameState.Spawning);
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
            EnsureCoreSystems();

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
            EnsureCoreSystems();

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

            StopActiveDelayCoroutine();
            activeDelayCoroutine = StartCoroutine(DelayRestartRoutine());
        }

        /// <summary>
        /// Menjalankan prosedur saat level berhasil diselesaikan dengan jeda perayaan sebelum berpindah level.
        /// </summary>
        private void ProcessWinOutcome()
        {
            stateMachine.TryTransitionTo(GameState.Won);

            if (onLevelCompletedChannel != null)
            {
                onLevelCompletedChannel.RaiseEvent();
            }

            StopActiveDelayCoroutine();
            activeDelayCoroutine = StartCoroutine(DelayWinRoutine());
        }

        /// <summary>
        /// Menunggu jeda mengendap sesaat setelah pendaratan sebelum memulai transisi ke level berikutnya,
        /// atau langsung memicu transisi scene kembali ke Level Select jika level terakhir telah tamat (OQ-39).
        /// </summary>
        /// <returns>Enumerator coroutine.</returns>
        private IEnumerator DelayWinRoutine()
        {
            float delay = rocketConfig != null ? rocketConfig.WinTransitionDelaySeconds : winDelaySeconds;
            if (cachedWinWait == null || !Mathf.Approximately(cachedWinWaitSeconds, delay))
            {
                cachedWinWaitSeconds = delay;
                cachedWinWait = new WaitForSeconds(delay);
            }
            yield return cachedWinWait;
            activeDelayCoroutine = null;

            if (gameSession != null && !gameSession.HasNextLevelInCatalog && onLevelSelectRequestedChannel != null)
            {
                onLevelSelectRequestedChannel.RaiseEvent();
                yield break;
            }

            if (onLevelTransitionStartedChannel != null)
            {
                onLevelTransitionStartedChannel.RaiseEvent();
            }
        }

        /// <summary>
        /// Menunggu jeda sesaat setelah kekalahan sebelum memancarkan sinyal permintaan restart level.
        /// </summary>
        /// <returns>Enumerator coroutine.</returns>
        private IEnumerator DelayRestartRoutine()
        {
            if (cachedRestartWait == null || !Mathf.Approximately(cachedRestartWaitSeconds, restartDelaySeconds))
            {
                cachedRestartWaitSeconds = restartDelaySeconds;
                cachedRestartWait = new WaitForSeconds(restartDelaySeconds);
            }
            yield return cachedRestartWait;
            activeDelayCoroutine = null;

            Time.timeScale = 1f;
            AudioListener.pause = false;

            if (onRestartRequestedChannel != null)
            {
                onRestartRequestedChannel.RaiseEvent();
            }
        }
    }
}
