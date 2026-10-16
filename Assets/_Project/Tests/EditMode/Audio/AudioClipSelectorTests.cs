using NUnit.Framework;
using ProjectRocket.Core;
using ProjectRocket.Data;

namespace ProjectRocket.Tests.EditMode
{
    /// <summary>
    /// Tes untuk <see cref="AudioClipSelector"/>: mode berurutan, acak tanpa pengulangan, dan kasus tepi.
    /// </summary>
    public class AudioClipSelectorTests
    {
        /// <summary>Jumlah pemilihan pada tes acak agar peluang lolos kebetulan sangat kecil.</summary>
        private const int RandomPickCount = 500;

        /// <summary>
        /// Membuat selector dengan seed tetap.
        /// </summary>
        /// <returns>Selector siap tes.</returns>
        private static AudioClipSelector CreateSelector()
        {
            return new AudioClipSelector(new AudioRandomizer(1234));
        }

        /// <summary>Tanpa klip, selector mengembalikan NoClipIndex.</summary>
        [Test]
        public void PickIndex_NoClips_ReturnsNoClipIndex()
        {
            Assert.AreEqual(AudioClipSelector.NoClipIndex, CreateSelector().PickIndex(0, AudioSelectionMode.Random, true));
        }

        /// <summary>Mode berurutan berputar sesuai urutan dan kembali ke awal.</summary>
        [Test]
        public void PickIndex_Sequential_CyclesInOrder()
        {
            AudioClipSelector selector = CreateSelector();
            int[] expected = { 0, 1, 2, 0, 1, 2, 0 };
            for (int index = 0; index < expected.Length; index++)
            {
                Assert.AreEqual(expected[index], selector.PickIndex(3, AudioSelectionMode.Sequential, false));
            }
        }

        /// <summary>Acak dengan larangan pengulangan tidak pernah memilih indeks sama dua kali berturut-turut.</summary>
        [Test]
        public void PickIndex_RandomNoRepeat_NeverRepeatsImmediately()
        {
            AudioClipSelector selector = CreateSelector();
            int previous = selector.PickIndex(4, AudioSelectionMode.Random, true);
            for (int count = 0; count < RandomPickCount; count++)
            {
                int current = selector.PickIndex(4, AudioSelectionMode.Random, true);
                Assert.AreNotEqual(previous, current);
                Assert.IsTrue(current >= 0 && current < 4);
                previous = current;
            }
        }

        /// <summary>Acak dengan satu klip selalu memilih indeks 0 walau larangan pengulangan aktif.</summary>
        [Test]
        public void PickIndex_RandomSingleClip_AlwaysZero()
        {
            AudioClipSelector selector = CreateSelector();
            for (int count = 0; count < 10; count++)
            {
                Assert.AreEqual(0, selector.PickIndex(1, AudioSelectionMode.Random, true));
            }
        }

        /// <summary>Acak tanpa larangan tetap menghasilkan indeks yang valid.</summary>
        [Test]
        public void PickIndex_RandomAllowRepeat_StaysInRange()
        {
            AudioClipSelector selector = CreateSelector();
            for (int count = 0; count < RandomPickCount; count++)
            {
                int index = selector.PickIndex(3, AudioSelectionMode.Random, false);
                Assert.IsTrue(index >= 0 && index < 3);
            }
        }
    }
}
