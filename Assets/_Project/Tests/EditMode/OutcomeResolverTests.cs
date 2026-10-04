using NUnit.Framework;
using ProjectRocket.Core;

namespace ProjectRocket.Tests.EditMode
{
    /// <summary>
    /// Kumpulan pengujian unit untuk mengevaluasi keputusan menang atau kalah pada OutcomeResolver.
    /// </summary>
    [TestFixture]
    public class OutcomeResolverTests
    {
        /// <summary>
        /// Memastikan jika belum ada laporan kontak, hasil evaluasi bernilai None.
        /// </summary>
        [Test]
        public void ResolveOutcome_WithoutReports_ReturnsNone()
        {
            OutcomeResolver resolver = new OutcomeResolver();

            OutcomeResult result = resolver.ResolveOutcome();

            Assert.AreEqual(OutcomeResult.None, result);
            Assert.IsFalse(resolver.IsResolved);
        }

        /// <summary>
        /// Memastikan hanya kontak Landing Zone yang dilaporkan menghasilkan status Win.
        /// </summary>
        [Test]
        public void ResolveOutcome_LandingZoneOnly_ReturnsWin()
        {
            OutcomeResolver resolver = new OutcomeResolver();

            resolver.ReportLandingZoneReached();
            OutcomeResult result = resolver.ResolveOutcome();

            Assert.AreEqual(OutcomeResult.Win, result);
            Assert.IsTrue(resolver.IsResolved);
        }

        /// <summary>
        /// Memastikan tabrakan Tip menghasilkan status Lose.
        /// </summary>
        [Test]
        public void ResolveOutcome_TipCrashOnly_ReturnsLose()
        {
            OutcomeResolver resolver = new OutcomeResolver();

            resolver.ReportTipCrash();
            OutcomeResult result = resolver.ResolveOutcome();

            Assert.AreEqual(OutcomeResult.Lose, result);
            Assert.IsTrue(resolver.IsResolved);
        }

        /// <summary>
        /// Memastikan aturan bahwa jika Tip dan Landing Zone tersentuh bersamaan, Win selalu menang (Safe Zone).
        /// </summary>
        [Test]
        public void ResolveOutcome_SimultaneousTipCrashAndLandingZone_ReturnsWin()
        {
            OutcomeResolver resolver = new OutcomeResolver();

            resolver.ReportLandingZoneReached();
            resolver.ReportTipCrash();
            OutcomeResult result = resolver.ResolveOutcome();

            Assert.AreEqual(OutcomeResult.Win, result);
            Assert.IsTrue(resolver.IsResolved);
        }

        /// <summary>
        /// Memastikan setelah hasil dikunci, laporan susulan tidak mengubah keputusan.
        /// </summary>
        [Test]
        public void ResolveOutcome_AfterResolved_IgnoresNewReports()
        {
            OutcomeResolver resolver = new OutcomeResolver();

            resolver.ReportLandingZoneReached();
            resolver.ResolveOutcome();

            resolver.ReportTipCrash();
            OutcomeResult secondResult = resolver.ResolveOutcome();

            Assert.AreEqual(OutcomeResult.Win, secondResult);
        }

        /// <summary>
        /// Memastikan fungsi Reset membersihkan semua status untuk ronde baru.
        /// </summary>
        [Test]
        public void Reset_ClearsStateCompletely()
        {
            OutcomeResolver resolver = new OutcomeResolver();

            resolver.ReportTipCrash();
            resolver.ResolveOutcome();
            resolver.Reset();

            Assert.IsFalse(resolver.IsResolved);
            Assert.AreEqual(OutcomeResult.None, resolver.ResolvedOutcome);
        }
    }
}
