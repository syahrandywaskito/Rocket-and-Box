namespace ProjectRocket.Core
{
    /// <summary>
    /// Status siklus hidup permainan dalam satu sesi level.
    /// </summary>
    public enum GameState
    {
        /// <summary>Roket berada dalam keadaan diam di Start Pad menunggu input perdana.</summary>
        Ready,

        /// <summary>Permainan sedang aktif berjalan dan roket menerima gaya dorong.</summary>
        Playing,

        /// <summary>Pemain berhasil mendaratkan roket di Landing Zone secara sah.</summary>
        Won,

        /// <summary>Ujung roket (Tip) menabrak rintangan atau batas level dan hancur.</summary>
        Lost,

        /// <summary>Permainan dijeda sementara oleh pemain.</summary>
        Paused
    }
}
