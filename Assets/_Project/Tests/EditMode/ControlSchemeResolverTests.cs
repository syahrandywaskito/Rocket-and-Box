using NUnit.Framework;
using ProjectRocket.Core;
using ProjectRocket.Data;

namespace ProjectRocket.Tests.EditMode
{
    /// <summary>
    /// Pengujian unit untuk memverifikasi logika penentuan skema kontrol (ControlSchemeResolver).
    /// </summary>
    [TestFixture]
    public class ControlSchemeResolverTests
    {
        [Test]
        public void ResolveInitial_DesktopSignals_ReturnsKeyboard()
        {
            PlatformSignalData signals = new PlatformSignalData(
                isMobilePlatform: false,
                isCoarsePointer: false,
                touchPointCount: 0,
                isMobileUserAgent: false
            );

            ControlScheme scheme = ControlSchemeResolver.ResolveInitial(signals);

            Assert.AreEqual(ControlScheme.Keyboard, scheme);
        }

        [Test]
        public void ResolveInitial_MobilePlatform_ReturnsTouch()
        {
            PlatformSignalData signals = new PlatformSignalData(
                isMobilePlatform: true,
                isCoarsePointer: true,
                touchPointCount: 5,
                isMobileUserAgent: true
            );

            ControlScheme scheme = ControlSchemeResolver.ResolveInitial(signals);

            Assert.AreEqual(ControlScheme.Touch, scheme);
        }

        [Test]
        public void ResolveInitial_MobileUserAgentOnly_ReturnsTouch()
        {
            PlatformSignalData signals = new PlatformSignalData(
                isMobilePlatform: false,
                isCoarsePointer: false,
                touchPointCount: 0,
                isMobileUserAgent: true
            );

            ControlScheme scheme = ControlSchemeResolver.ResolveInitial(signals);

            Assert.AreEqual(ControlScheme.Touch, scheme);
        }

        [Test]
        public void ResolveInitial_iPadWithCoarsePointerAndTouchPoints_ReturnsTouch()
        {
            // iPad sering melapor sebagai Mac (desktop UA = false, mobile platform = false), tapi punya pointer kasar & touch points
            PlatformSignalData signals = new PlatformSignalData(
                isMobilePlatform: false,
                isCoarsePointer: true,
                touchPointCount: 5,
                isMobileUserAgent: false
            );

            ControlScheme scheme = ControlSchemeResolver.ResolveInitial(signals);

            Assert.AreEqual(ControlScheme.Touch, scheme);
        }

        [Test]
        public void OnInputActivity_SwitchFromKeyboardToTouch_TriggersChange()
        {
            ControlSchemeResolver resolver = new ControlSchemeResolver(ControlScheme.Keyboard);

            ControlScheme newScheme = resolver.OnInputActivity(ControlScheme.Touch, out bool hasChanged);

            Assert.IsTrue(hasChanged);
            Assert.AreEqual(ControlScheme.Touch, newScheme);
            Assert.AreEqual(ControlScheme.Touch, resolver.CurrentScheme);
        }

        [Test]
        public void OnInputActivity_SwitchFromTouchToKeyboard_TriggersChange()
        {
            ControlSchemeResolver resolver = new ControlSchemeResolver(ControlScheme.Touch);

            ControlScheme newScheme = resolver.OnInputActivity(ControlScheme.Keyboard, out bool hasChanged);

            Assert.IsTrue(hasChanged);
            Assert.AreEqual(ControlScheme.Keyboard, newScheme);
            Assert.AreEqual(ControlScheme.Keyboard, resolver.CurrentScheme);
        }

        [Test]
        public void OnInputActivity_SameScheme_DoesNotTriggerChange()
        {
            ControlSchemeResolver resolver = new ControlSchemeResolver(ControlScheme.Keyboard);

            ControlScheme newScheme = resolver.OnInputActivity(ControlScheme.Keyboard, out bool hasChanged);

            Assert.IsFalse(hasChanged);
            Assert.AreEqual(ControlScheme.Keyboard, newScheme);
        }

        [Test]
        public void OnInputActivity_WhenTouchActive_OnlyKeyboardSwitchesScheme()
        {
            // Sesuai PRD 9.6 / ARCHITECTURE 9.7: saat skema Touch, hanya penekanan tombol Keyboard yang memindahkan ke Keyboard
            ControlSchemeResolver resolver = new ControlSchemeResolver(ControlScheme.Touch);

            // Aktivitas touch tidak mengubah skema
            ControlScheme schemeAfterTouch = resolver.OnInputActivity(ControlScheme.Touch, out bool touchChanged);
            Assert.IsFalse(touchChanged);
            Assert.AreEqual(ControlScheme.Touch, schemeAfterTouch);

            // Aktivitas tombol keyboard mengubah skema ke Keyboard
            ControlScheme schemeAfterKey = resolver.OnInputActivity(ControlScheme.Keyboard, out bool keyChanged);
            Assert.IsTrue(keyChanged);
            Assert.AreEqual(ControlScheme.Keyboard, schemeAfterKey);
            Assert.AreEqual(ControlScheme.Keyboard, resolver.CurrentScheme);
        }

        [Test]
        public void ForceScheme_OverridesCurrentScheme()
        {
            ControlSchemeResolver resolver = new ControlSchemeResolver(ControlScheme.Keyboard);

            resolver.ForceScheme(ControlScheme.Touch);

            Assert.AreEqual(ControlScheme.Touch, resolver.CurrentScheme);
        }
    }
}
