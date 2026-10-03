namespace ProjectRocket.Core
{
    /// <summary>
    /// Hasil evaluasi akhir dari satu percobaan putaran ronde permainan.
    /// </summary>
    public enum OutcomeResult
    {
        /// <summary>Belum ada keputusan menang atau kalah yang diambil.</summary>
        None,

        /// <summary>Pemain dinyatakan berhasil memenangkan level.</summary>
        Win,

        /// <summary>Pemain dinyatakan gagal dan roket hancur.</summary>
        Lose
    }
}
