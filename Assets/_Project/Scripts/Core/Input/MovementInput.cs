namespace ProjectRocket.Core
{
    /// <summary>
    /// Struct data yang merepresentasikan status input dari dua tombol kemudi roket.
    /// </summary>
    public readonly struct MovementInput
    {
        /// <summary>Status tombol kemudi kiri (true jika sedang ditekan).</summary>
        private readonly bool left;

        /// <summary>Status tombol kemudi kanan (true jika sedang ditekan).</summary>
        private readonly bool right;

        /// <summary>
        /// Menginisialisasi data input gerakan baru.
        /// </summary>
        /// <param name="left">Status tombol kiri.</param>
        /// <param name="right">Status tombol kanan.</param>
        public MovementInput(bool left, bool right)
        {
            this.left = left;
            this.right = right;
        }

        /// <summary>
        /// Mendapatkan status tombol kemudi kiri.
        /// </summary>
        public bool Left => left;

        /// <summary>
        /// Mendapatkan status tombol kemudi kanan.
        /// </summary>
        public bool Right => right;

        /// <summary>
        /// Mendapatkan nilai true jika salah satu atau kedua tombol sedang ditekan.
        /// </summary>
        public bool HasAnyInput => left || right;

        /// <summary>
        /// Mendapatkan nilai true jika kedua tombol kiri dan kanan ditekan bersamaan.
        /// </summary>
        public bool IsBothPressed => left && right;
    }
}
