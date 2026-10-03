namespace ProjectRocket.Core
{
    /// <summary>
    /// Struct data yang merepresentasikan status input 3 kendali roket: dorongan maju (thrust) dan putaran (belok kiri/kanan).
    /// </summary>
    public readonly struct RocketControlInput
    {
        /// <summary>Status penekanan tombol dorong maju utama (Thrust).</summary>
        private readonly bool isThrusting;

        /// <summary>Status penekanan tombol putar ke kiri.</summary>
        private readonly bool isTurningLeft;

        /// <summary>Status penekanan tombol putar ke kanan.</summary>
        private readonly bool isTurningRight;

        /// <summary>
        /// Menginisialisasi data input kendali roket baru.
        /// </summary>
        /// <param name="isThrusting">True jika tombol dorong maju ditekan.</param>
        /// <param name="isTurningLeft">True jika tombol belok kiri ditekan.</param>
        /// <param name="isTurningRight">True jika tombol belok kanan ditekan.</param>
        public RocketControlInput(bool isThrusting, bool isTurningLeft, bool isTurningRight)
        {
            this.isThrusting = isThrusting;
            this.isTurningLeft = isTurningLeft;
            this.isTurningRight = isTurningRight;
        }

        /// <summary>
        /// Mendapatkan status apakah gaya dorong maju sedang aktif.
        /// </summary>
        public bool Thrust => isThrusting;

        /// <summary>
        /// Alias untuk status gaya dorong maju aktif.
        /// </summary>
        public bool IsThrusting => isThrusting;

        /// <summary>
        /// Mendapatkan status apakah kendali putar ke kiri sedang aktif.
        /// </summary>
        public bool TurnLeft => isTurningLeft;

        /// <summary>
        /// Alias untuk status kendali putar ke kiri aktif.
        /// </summary>
        public bool IsTurningLeft => isTurningLeft;

        /// <summary>
        /// Mendapatkan status apakah kendali putar ke kanan sedang aktif.
        /// </summary>
        public bool TurnRight => isTurningRight;

        /// <summary>
        /// Alias untuk status kendali putar ke kanan aktif.
        /// </summary>
        public bool IsTurningRight => isTurningRight;

        /// <summary>
        /// Mendapatkan arah putaran dalam nilai skalar float (-1.0 untuk kanan, +1.0 untuk kiri, 0.0 jika netral).
        /// </summary>
        public float TurnDirection
        {
            get
            {
                float direction = 0f;
                if (isTurningLeft)
                {
                    direction += 1f;
                }
                if (isTurningRight)
                {
                    direction -= 1f;
                }
                return direction;
            }
        }

        /// <summary>
        /// Mendapatkan nilai true jika salah satu dari ketiga tombol kemudi sedang ditekan.
        /// </summary>
        public bool HasAnyInput => isThrusting || isTurningLeft || isTurningRight;
    }
}
