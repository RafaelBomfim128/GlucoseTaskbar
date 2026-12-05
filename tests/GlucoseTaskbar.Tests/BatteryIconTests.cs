using GlucoseTaskbar.UI;
using Xunit;

namespace GlucoseTaskbar.Tests
{
    public class BatteryIconTests
    {
        [Theory]
        [InlineData(0, 0)]
        [InlineData(1, 0)]
        [InlineData(2, 1)]
        [InlineData(19, 1)]
        [InlineData(20, 2)]
        [InlineData(59, 3)]
        [InlineData(60, 4)]
        [InlineData(80, 5)]
        [InlineData(100, 5)]
        [InlineData(-1, -1)]
        [InlineData(101, -1)]
        public void Segments_follow_the_previous_image_thresholds(int percent, int expected) =>
            Assert.Equal(expected, BatteryIcon.Segments(percent));
    }
}
