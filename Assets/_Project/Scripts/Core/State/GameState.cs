namespace ProjectRocket.Core
{
    /// <summary>
    /// Status siklus hidup permainan dalam satu sesi level.
    /// </summary>
    public enum GameState
    {
        /// <summary>Roket sedang muncul dengan efek pop (skala kecil ke besar) di Start Pad; kontrol mati.</summary>
        Spawning,

        /// <summary>Permainan dijeda sementara untuk menampilkan dialog pop-up tutorial mekanik baru.</summary>
        ShowingTutorial,

        /// <summary>Permainan sedang aktif berjalan dan roket menerima gaya dorong serta simulasi fisika penuh.</summary>
        Playing,

        /// <summary>Pemain berhasil mendaratkan roket di Landing Zone secara sah.</summary>
        Won,

        /// <summary>Ujung roket (Tip) menabrak rintangan atau batas level dan hancur.</summary>
        Lost,

        /// <summary>Permainan dijeda sementara oleh pemain.</summary>
        Paused
    }
}
