namespace ProjectRocket.Data
{
    /// <summary>
    /// Cara memilih satu klip dari daftar klip sebuah event suara.
    /// </summary>
    public enum AudioSelectionMode
    {
        /// <summary>Acak. Dapat dikombinasikan dengan opsi tanpa pengulangan langsung.</summary>
        Random = 0,

        /// <summary>Berurutan sesuai urutan daftar klip, lalu kembali ke awal.</summary>
        Sequential = 1
    }
}
