using UnityEngine;

namespace ProjectRocket.Core
{
    /// <summary>
    /// Logika matematika murni untuk perhitungan framing, pembatasan ruang pandang (clamping), dan dead-zone kamera level.
    /// Memastikan fitur zoom dan follow hanya berhak aktif pada versi mobile, sementara versi PC tetap normal satu layar (one screen).
    /// </summary>
    public static class LevelCameraMath
    {
        /// <summary>
        /// Menentukan apakah fitur kamera hybrid mobile (zoom dan camera follow) berhak aktif.
        /// Di PC (desktop / kendali keyboard) selalu mengembalikan false agar tetap normal satu layar penuh.
        /// </summary>
        /// <param name="isMobilePlatform">Status apakah berjalan di platform mobile (Application.isMobilePlatform).</param>
        /// <param name="isTouchScheme">Status apakah skema kontrol sentuh aktif (ControlScheme.Touch).</param>
        /// <param name="enableMobileFraming">Konfigurasi toggle pengaktifan framing mobile.</param>
        /// <returns>True jika perangkat teridentifikasi sebagai mobile/touch dan fitur diaktifkan.</returns>
        public static bool IsMobileFramingEligible(bool isMobilePlatform, bool isTouchScheme, bool enableMobileFraming = true)
        {
            if (!enableMobileFraming)
            {
                return false;
            }

            return isMobilePlatform || isTouchScheme;
        }

        /// <summary>
        /// Menentukan ukuran ortografik kamera yang harus digunakan:
        /// Di PC selalu mengembalikan fitOrthoSize (normal satu layar penuh),
        /// di Mobile mengembalikan mobileZoomSize jika dalam keadaan zoom-in, atau fitOrthoSize jika overview.
        /// </summary>
        /// <param name="isMobile">Status apakah mode mobile sedang aktif.</param>
        /// <param name="isZoomedIn">Status apakah sedang dalam kondisi zoom-in.</param>
        /// <param name="mobileZoomSize">Ukuran ortografik zoom-in khusus mobile.</param>
        /// <param name="fitOrthoSize">Ukuran ortografik normal satu layar penuh.</param>
        /// <returns>Nilai ukuran ortografik kamera yang sesuai.</returns>
        public static float ResolveTargetOrthoSize(bool isMobile, bool isZoomedIn, float mobileZoomSize, float fitOrthoSize)
        {
            if (!isMobile || !isZoomedIn)
            {
                return fitOrthoSize;
            }

            return mobileZoomSize;
        }

        /// <summary>
        /// Menentukan posisi kamera acuan:
        /// Di PC selalu mengembalikan basePosition (0, 0, cameraZ) statis normal satu layar,
        /// di Mobile mengembalikan posisi clamped target roket jika follow aktif.
        /// </summary>
        /// <param name="isMobile">Status apakah mode mobile sedang aktif.</param>
        /// <param name="isFollowing">Status apakah mode follow roket sedang aktif.</param>
        /// <param name="targetPosition">Posisi dunia target roket.</param>
        /// <param name="orthoSize">Ukuran ortografik kamera saat ini.</param>
        /// <param name="screenAspect">Rasio aspek layar saat ini.</param>
        /// <param name="frameWidth">Lebar total frame level dalam satuan world unit.</param>
        /// <param name="frameHeight">Tinggi total frame level dalam satuan world unit.</param>
        /// <param name="basePosition">Posisi dasar default kamera di pusat level (0, 0, cameraZ).</param>
        /// <returns>Posisi kamera yang sesuai.</returns>
        public static Vector3 ResolveCameraPosition(bool isMobile, bool isFollowing, Vector2 targetPosition, float orthoSize, float screenAspect, float frameWidth, float frameHeight, Vector3 basePosition)
        {
            if (!isMobile || !isFollowing)
            {
                return basePosition;
            }

            return ClampCameraPosition(targetPosition, orthoSize, screenAspect, frameWidth, frameHeight, basePosition.z);
        }

        /// <summary>
        /// Menghitung ukuran ortografik minimal agar seluruh Level Frame (lebar x tinggi) muat penuh di layar tanpa terpotong.
        /// </summary>
        /// <param name="frameWidth">Lebar total frame level dalam satuan world unit.</param>
        /// <param name="frameHeight">Tinggi total frame level dalam satuan world unit.</param>
        /// <param name="screenAspect">Rasio aspek layar (lebar dibagi tinggi).</param>
        /// <returns>Ukuran orthographicSize yang diperlukan.</returns>
        public static float CalculateFitOrthoSize(float frameWidth, float frameHeight, float screenAspect)
        {
            if (screenAspect <= 0f)
            {
                return frameHeight * 0.5f;
            }

            float requiredByHeight = frameHeight * 0.5f;
            float requiredByWidth = (frameWidth * 0.5f) / screenAspect;
            return Mathf.Max(requiredByHeight, requiredByWidth);
        }

        /// <summary>
        /// Menghitung posisi kamera yang dibatasi (clamped) agar viewport kamera tidak pernah keluar dari batas level frame.
        /// </summary>
        /// <param name="targetPosition">Posisi acuan (misal jangkar roket) di koordinat dunia.</param>
        /// <param name="orthoSize">Ukuran ortografik kamera saat ini.</param>
        /// <param name="screenAspect">Rasio aspek layar saat ini.</param>
        /// <param name="frameWidth">Lebar total frame level dalam satuan world unit.</param>
        /// <param name="frameHeight">Tinggi total frame level dalam satuan world unit.</param>
        /// <param name="cameraZ">Posisi kedalaman Z kamera (default -10).</param>
        /// <returns>Posisi kamera 3D yang sudah dibatasi di dalam frame.</returns>
        public static Vector3 ClampCameraPosition(Vector2 targetPosition, float orthoSize, float screenAspect, float frameWidth, float frameHeight, float cameraZ = -10f)
        {
            float halfCamHeight = orthoSize;
            float halfCamWidth = orthoSize * Mathf.Max(0.01f, screenAspect);
            float halfFrameWidth = frameWidth * 0.5f;
            float halfFrameHeight = frameHeight * 0.5f;

            float clampedX;
            if (halfCamWidth >= halfFrameWidth)
            {
                clampedX = 0f;
            }
            else
            {
                float minX = -halfFrameWidth + halfCamWidth;
                float maxX = halfFrameWidth - halfCamWidth;
                clampedX = Mathf.Clamp(targetPosition.x, minX, maxX);
            }

            float clampedY;
            if (halfCamHeight >= halfFrameHeight)
            {
                clampedY = 0f;
            }
            else
            {
                float minY = -halfFrameHeight + halfCamHeight;
                float maxY = halfFrameHeight - halfCamHeight;
                clampedY = Mathf.Clamp(targetPosition.y, minY, maxY);
            }

            return new Vector3(clampedX, clampedY, cameraZ);
        }

        /// <summary>
        /// Menerapkan kotak dead zone toleransi: jangkar hanya bergeser jika posisi target pemain keluar dari batas toleransi.
        /// </summary>
        /// <param name="currentAnchor">Titik pusat dead zone saat ini.</param>
        /// <param name="playerPosition">Posisi pemain saat ini.</param>
        /// <param name="deadZoneSize">Dimensi kotak toleransi (lebar x tinggi unit).</param>
        /// <returns>Posisi jangkar dead zone yang baru.</returns>
        public static Vector2 ApplyDeadZone(Vector2 currentAnchor, Vector2 playerPosition, Vector2 deadZoneSize)
        {
            float halfX = Mathf.Max(0f, deadZoneSize.x * 0.5f);
            float halfY = Mathf.Max(0f, deadZoneSize.y * 0.5f);

            Vector2 delta = playerPosition - currentAnchor;
            float newX = currentAnchor.x;
            float newY = currentAnchor.y;

            if (delta.x > halfX)
            {
                newX = playerPosition.x - halfX;
            }
            else if (delta.x < -halfX)
            {
                newX = playerPosition.x + halfX;
            }

            if (delta.y > halfY)
            {
                newY = playerPosition.y - halfY;
            }
            else if (delta.y < -halfY)
            {
                newY = playerPosition.y + halfY;
            }

            return new Vector2(newX, newY);
        }
    }
}
