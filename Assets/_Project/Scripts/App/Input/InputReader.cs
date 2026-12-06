using System;
using System.Collections.Generic;
using ProjectRocket.Core;
using ProjectRocket.Data;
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

        /// <summary>Event channel opsional untuk menerima input kendali sentuh dari antarmuka TouchButtonsUI.</summary>
        [SerializeField] private RocketControlInputEventChannel touchInputChannel;

        /// <summary>Event yang dipicu saat terdeteksi aktivitas input aktual dari perangkat tertentu (Keyboard atau Touch).</summary>
        public event Action<ControlScheme> OnInputActivityDetected;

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

        private void OnEnable()
        {
            if (touchInputChannel != null)
            {
                touchInputChannel.OnEventRaised += HandleTouchInputRaised;
            }
        }

        private void OnDisable()
        {
            if (touchInputChannel != null)
            {
                touchInputChannel.OnEventRaised -= HandleTouchInputRaised;
            }

            if (touchInputSource != null)
            {
                touchInputSource.Reset();
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus && touchInputSource != null)
            {
                touchInputSource.Reset();
                BroadcastInputIfChanged(AggregateControlInput());
            }
        }

        private void HandleTouchInputRaised(RocketControlInput input)
        {
            if (touchInputSource != null)
            {
                touchInputSource.SetThrustPressed(input.Thrust);
                touchInputSource.SetTurnLeftPressed(input.TurnLeft);
                touchInputSource.SetTurnRightPressed(input.TurnRight);
            }
        }

        /// <summary>
        /// Membaca masukan dari seluruh sumber pada setiap frame dan menyiarkan sinyal jika terjadi perubahan status tombol.
        /// </summary>
        private void Update()
        {
            RocketControlInput kb = keyboardInputSource != null ? keyboardInputSource.GetControlInput() : default;
            if (kb.Thrust || kb.TurnLeft || kb.TurnRight)
            {
                OnInputActivityDetected?.Invoke(ControlScheme.Keyboard);
            }

            RocketControlInput touch = touchInputSource != null ? touchInputSource.GetControlInput() : default;
            if (touch.Thrust || touch.TurnLeft || touch.TurnRight)
            {
                OnInputActivityDetected?.Invoke(ControlScheme.Touch);
            }

            RocketControlInput currentInput = new RocketControlInput(
                kb.Thrust || touch.Thrust,
                kb.TurnLeft || touch.TurnLeft,
                kb.TurnRight || touch.TurnRight);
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
