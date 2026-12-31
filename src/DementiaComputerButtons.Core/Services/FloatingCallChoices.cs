using DementiaComputerButtons.Core.Models;

namespace DementiaComputerButtons.Core.Services;

public sealed record FloatingCallChoice(string? MethodOverride, string Provider);

/// <summary>Uses existing contact targets without accidentally dialling a video URL as a phone number.</summary>
public static class FloatingCallChoices
{
    public static bool ShouldShowPanel(FloatingCallPanelConfiguration settings, CallSnapshot call, bool dismissed, bool blackout) =>
        settings.Enabled && (settings.ShowPhoneCalls || settings.ShowVideoCalls) && !dismissed && !blackout &&
        !(call.Method == "WebRTC" && call.Status == CallStatus.Connected);

    public static FloatingCallChoice? Phone(ContactCallConfiguration contact)
    {
        if (string.Equals(contact.Method, "SIP", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(contact.Target))
            return new(null, "Phone");
        return !string.IsNullOrWhiteSpace(contact.HoldSipTarget) ? new("SIP", "Phone") : null;
    }

    public static FloatingCallChoice? Video(ContactCallConfiguration contact, AppConfiguration configuration)
    {
        if (configuration.FloatingCallPanel.VideoMethod == "WebRTC")
            return configuration.ResidentPlatform.WebRtcCallingEnabled && !string.IsNullOrWhiteSpace(contact.LiveKitIdentity)
                ? new("WebRTC", "LiveKit") : null;
        return !string.IsNullOrWhiteSpace(contact.ZoomTarget) ||
            (string.Equals(contact.Method, "Zoom", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(contact.Target))
            ? new("Zoom", "Zoom") : null;
    }
}
