using NUnit.Framework;
using ProjectRocket.Core;
using ProjectRocket.Data;

namespace ProjectRocket.Tests.EditMode
{
    /// <summary>
    /// Tes untuk <see cref="AudioBusVolumes"/> dan <see cref="AudioDecibelConverter"/>.
    /// </summary>
    public class AudioBusVolumesTests
    {
        /// <summary>Semua bus mulai pada volume penuh.</summary>
        [Test]
        public void GetGain_Initially_IsFullForEveryBus()
        {
            AudioBusVolumes volumes = new AudioBusVolumes();
            Assert.AreEqual(1f, volumes.GetGain(AudioBus.Sfx));
            Assert.AreEqual(1f, volumes.GetGain(AudioBus.Music));
            Assert.AreEqual(1f, volumes.GetGain(AudioBus.Ui));
        }

        /// <summary>Volume dijepit ke rentang 0 sampai 1 dan hanya mengubah bus yang dipilih.</summary>
        [Test]
        public void SetGain_ClampsAndAffectsOnlyThatBus()
        {
            AudioBusVolumes volumes = new AudioBusVolumes();
            volumes.SetGain(AudioBus.Music, 2f);
            volumes.SetGain(AudioBus.Sfx, -1f);

            Assert.AreEqual(1f, volumes.GetGain(AudioBus.Music));
            Assert.AreEqual(0f, volumes.GetGain(AudioBus.Sfx));
            Assert.AreEqual(1f, volumes.GetGain(AudioBus.Ui));
        }

        /// <summary>0 dB sama dengan volume penuh dan -80 dB sama dengan hening.</summary>
        [Test]
        public void ToLinear_ZeroAndSilence_AreOneAndZero()
        {
            Assert.AreEqual(1f, AudioDecibelConverter.ToLinear(0f), 0.0001f);
            Assert.AreEqual(0f, AudioDecibelConverter.ToLinear(-80f));
        }

        /// <summary>-6 dB kira-kira setengah amplitudo.</summary>
        [Test]
        public void ToLinear_MinusSixDecibels_IsAboutHalf()
        {
            Assert.AreEqual(0.501f, AudioDecibelConverter.ToLinear(-6f), 0.01f);
        }
    }
}
