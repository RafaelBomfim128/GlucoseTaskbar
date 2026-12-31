using System.Drawing;
using System.Windows.Forms;
using Xunit;

namespace GlucoseTaskbar.Tests
{
    // The windows are created but never shown
    public class FullScreenAppTests
    {
        private static readonly Rectangle Monitor = Screen.PrimaryScreen!.Bounds;
        private static readonly Rectangle Widget = new(Monitor.Right - 200, Monitor.Bottom - 40, 150, 40);

        private static bool IsUnder(FormBorderStyle border, Rectangle bounds, Rectangle widget)
        {
            using var form = new Form { FormBorderStyle = border, StartPosition = FormStartPosition.Manual, Bounds = bounds };
            return FullScreenApp.IsUnder(form.Handle, widget);
        }

        [Fact]
        public void BorderlessWindowCoveringTheMonitor_IsFullScreen() =>
            Assert.True(IsUnder(FormBorderStyle.None, Monitor, Widget));

        [Fact]
        public void WidgetOnAnotherMonitor_IsNotAffected() =>
            Assert.False(IsUnder(FormBorderStyle.None, Monitor, Widget with { X = Monitor.Right + 100 }));

        [Fact]
        public void BorderlessWindowAboveTheTaskbar_IsNotFullScreen() =>
            Assert.False(IsUnder(FormBorderStyle.None, Monitor with { Height = Monitor.Height - 48 }, Widget));

        [Fact]
        public void WindowWithTitleBar_IsNotFullScreen() =>
            Assert.False(IsUnder(FormBorderStyle.Sizable, Monitor, Widget));
    }
}
