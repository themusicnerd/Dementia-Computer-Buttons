using DementiaComputerButtons.Core.Models;
using DementiaComputerButtons.Core.Services;

namespace DementiaComputerButtons.Tests;

public sealed class FloatingCallChoicesTests
{
    [Theory]
    [InlineData(false, true, true, false, false, "", CallStatus.Idle, false)]
    [InlineData(true, false, false, false, false, "", CallStatus.Idle, false)]
    [InlineData(true, true, false, true, false, "", CallStatus.Idle, false)]
    [InlineData(true, true, true, false, true, "", CallStatus.Idle, false)]
    [InlineData(true, false, true, false, false, "WebRTC", CallStatus.Connected, false)]
    [InlineData(true, false, true, false, false, "WebRTC", CallStatus.Ended, true)]
    [InlineData(true, false, true, false, false, "WebRTC", CallStatus.Incoming, true)]
    [InlineData(true, true, false, false, false, "SIP", CallStatus.Connected, true)]
    public void VisibilityRespectsSettingsDismissalBlackoutAndFullscreenVideo(bool enabled, bool phone, bool video,
        bool dismissed, bool blackout, string method, CallStatus status, bool expected)
    {
        var settings = new FloatingCallPanelConfiguration { Enabled = enabled, ShowPhoneCalls = phone, ShowVideoCalls = video };
        Assert.Equal(expected, FloatingCallChoices.ShouldShowPanel(settings, new(status, Method: method), dismissed, blackout));
    }

    [Fact]
    public void PhoneUsesShortPressSipTargetRatherThanOverridingWithLongPressTarget()
    {
        var contact = new ContactCallConfiguration { Method = "SIP", Target = "1001", HoldSipTarget = "1002" };
        Assert.NotNull(FloatingCallChoices.Phone(contact));
        Assert.Null(FloatingCallChoices.Phone(contact)!.MethodOverride);
    }

    [Fact]
    public void PhoneCanUseSeparateSipTargetWhenDefaultActionIsVideo()
    {
        var contact = new ContactCallConfiguration { Method = "Zoom", Target = "https://zoom.us/j/123", HoldSipTarget = "1002" };
        Assert.Equal("SIP", FloatingCallChoices.Phone(contact)?.MethodOverride);
    }

    [Theory]
    [InlineData("Zoom", "https://zoom.us/j/123")]
    [InlineData("WebRTC", "some-person")]
    public void PhoneNeverUsesVideoTarget(string method, string target)
    {
        Assert.Null(FloatingCallChoices.Phone(new() { Method = method, Target = target }));
    }

    [Fact]
    public void LiveKitVideoRequiresEnabledCallingAndIdentity()
    {
        var config = new AppConfiguration();
        var contact = new ContactCallConfiguration { LiveKitIdentity = "les" };
        Assert.Null(FloatingCallChoices.Video(contact, config));
        config.ResidentPlatform.WebRtcCallingEnabled = true;
        Assert.Equal("WebRTC", FloatingCallChoices.Video(contact, config)?.MethodOverride);
        contact.LiveKitIdentity = " ";
        Assert.Null(FloatingCallChoices.Video(contact, config));
    }

    [Fact]
    public void ZoomVideoRequiresZoomLinkInsteadOfSipTarget()
    {
        var config = new AppConfiguration();
        config.FloatingCallPanel.VideoMethod = "Zoom";
        var contact = new ContactCallConfiguration { Method = "SIP", Target = "1001" };
        Assert.Null(FloatingCallChoices.Video(contact, config));
        contact.ZoomTarget = "https://zoom.us/j/123";
        Assert.Equal("Zoom", FloatingCallChoices.Video(contact, config)?.MethodOverride);
    }
}
