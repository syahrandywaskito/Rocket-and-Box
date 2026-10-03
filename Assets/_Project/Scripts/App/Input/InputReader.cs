using System.Collections.Generic;
using ProjectRocket.Core;
using UnityEngine;

namespace ProjectRocket.App
{
    /// <summary>
    /// Mengumpulkan masukan dari berbagai sumber input (keyboard dan touch) lalu menyiarkan perubahannya ke event channel kendali roket.
    /// </summary>
    public class InputReader : MonoBehaviour
    {
        [Header("Event Channels")]

        /// <summary>Event channel untuk menyiarkan perubahan data input 3 kendali roket ke roket dan sistem lainnya.</summary>
        [SerializeField] private RocketControlInputEventChannel controlInputChannel;

        /// <summary>Daftar seluruh sumber input yang aktif.</summary>
        private readonly List<IRocketInputSource> inputSources = new List<IRocketInputSource>(2);

        /// <summary>Sumber masukan dari keyboard PC.</summary>
        private KeyboardInputSource keyboardInputSource;

        /// <summary>Sumber masukan dari tombol layar sentuh mobile.</summary>
        private TouchInputSource touchInputSource;

        /// <summary>Data masukan input yang disiarkan pada pembacaan sebelumnya.</summary>
        private RocketControlInput lastControlInput;

        /// <summary>Status apakah input pertama telah disiarkan ke channel.</summary>
        private bool hasBroadcastInitialInput;

        /// <summary>
        /// Mendapatkan referensi sumber input sentuh agar dapat dihubungkan oleh antarmuka tombol touch UI.
        /// </summary>
        public TouchInputSource TouchInputSource => touchInputSource;

        /// <summary>
        /// Menginisialisasi komponen dan mendaftarkan sumber input pada saat objek dibangkitkan.
        /// </summary>
        private void Awake()
        {
            InitializeInputSources();
        }

        /// <summary>
        /// Membuat instansiasi sumber input keyboard dan touch lalu mendaftarkannya ke dalam daftar sumber.
        /// </summary>
        private void InitializeInputSources()
        {
            keyboardInputSource = new KeyboardInputSource();
            touchInputSource = new TouchInputSource();

            inputSources.Clear();
            inputSources.Add(keyboardInputSource);
            inputSources.Add(touchInputSource);
        }

        /// <summary>
        /// Membaca masukan dari seluruh sumber pada setiap frame dan menyiarkan sinyal jika terjadi perubahan status tombol.
        /// </summary>
        private void Update()
        {
            RocketControlInput currentInput = AggregateControlInput();
            BroadcastInputIfChanged(currentInput);
        }

        /// <summary>
        /// Menggabungkan status tombol dari semua sumber input yang terdaftar menggunakan operasi logika OR.
        /// </summary>
        /// <returns>Struct RocketControlInput gabungan dari seluruh perangkat masukan.</returns>
        private RocketControlInput AggregateControlInput()
        {
            bool isThrustCombined = false;
            bool isLeftCombined = false;
            bool isRightCombined = false;

            int sourceCount = inputSources.Count;
            for (int i = 0; i < sourceCount; i++)
            {
                RocketControlInput sourceInput = inputSources[i].GetControlInput();
                isThrustCombined |= sourceInput.Thrust;
                isLeftCombined |= sourceInput.TurnLeft;
                isRightCombined |= sourceInput.TurnRight;
            }

            return new RocketControlInput(isThrustCombined, isLeftCombined, isRightCombined);
        }

        /// <summary>
        /// Memeriksa perbedaan status input dan menyiarkan sinyal ke event channel jika terjadi perubahan.
        /// </summary>
        /// <param name="currentInput">Status input gabungan terkini.</param>
        private void BroadcastInputIfChanged(RocketControlInput currentInput)
        {
            bool hasChanged = currentInput.Thrust != lastControlInput.Thrust ||
                              currentInput.TurnLeft != lastControlInput.TurnLeft ||
                              currentInput.TurnRight != lastControlInput.TurnRight;

            if (hasChanged || !hasBroadcastInitialInput)
            {
                lastControlInput = currentInput;
                hasBroadcastInitialInput = true;

                if (controlInputChannel != null)
                {
                    controlInputChannel.RaiseEvent(currentInput);
                }
            }
        }
    }
}
