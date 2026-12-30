using DementiaComputerButtons.Core.Services;

namespace DementiaComputerButtons.Tests;

public sealed class ButtonPressTimingTests
{
    [Fact]
    public void ShortPressDoesNotProduceLongGesture()
    {
        var press = new ButtonPressTiming(100, 1500);
        Assert.Null(press.NextGesture(1599, false));
    }

    [Fact]
    public void ReleaseAtThresholdRecognisesLongPressEvenBetweenTimerTicks()
    {
        var press = new ButtonPressTiming(100, 1500);
        Assert.Null(press.NextGesture(1500, false));
        Assert.Equal("LONG", press.NextGesture(1600, false));
        Assert.Null(press.NextGesture(5000, false));
    }

    [Fact]
    public void VolumeRepeatsOnlyAfterLongPress()
    {
        var press = new ButtonPressTiming(0, 2000);
        Assert.Null(press.NextGesture(1999, true));
        Assert.Equal("LONG", press.NextGesture(2000, true));
        Assert.Equal("REPEAT", press.NextGesture(2150, true));
        Assert.Equal("REPEAT", press.NextGesture(2300, true));
        Assert.Null(press.NextGesture(2301, false));
    }

    [Theory]
    [InlineData(1, 500)]
    [InlineData(20000, 10000)]
    public void ThresholdRespectsControllerLimits(double configured, long expected)
    {
        var press = new ButtonPressTiming(0, configured);
        Assert.Null(press.NextGesture(expected - 1, false));
        Assert.Equal("LONG", press.NextGesture(expected, false));
    }
}
