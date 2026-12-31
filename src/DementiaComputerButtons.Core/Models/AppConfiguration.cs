namespace DementiaComputerButtons.Core.Models;

public sealed class AppConfiguration
{
    public int VolumeStepPercent { get; set; } = 5;
    public ControllerConfiguration Controller { get; set; } = new();
    public Dictionary<string, string> ButtonMappings { get; set; } = new(StringComparer.OrdinalIgnoreCase)
    {
        ["LEFT"] = "VOLUME_DOWN",
        ["RIGHT"] = "VOLUME_UP",
        ["PANEL_1"] = "VOLUME_DOWN",
        ["PANEL_2"] = "VOLUME_UP",
        ["PANEL_3"] = "CALL_ADRIAN",
        ["PANEL_4"] = "CALL_YVONNE",
        ["PANEL_5"] = "WATCH_TV",
        ["PANEL_6"] = "PLAY_VIDEO",
        ["PANEL_7"] = "STOP",
        ["PANEL_8"] = "SPEAKERS_TOGGLE"
    };
    public Dictionary<string, string> LongPressButtonMappings { get; set; } = new(StringComparer.OrdinalIgnoreCase)
    {
        ["PANEL_3"] = "CALL_ADRIAN_ZOOM",
        ["PANEL_4"] = "CALL_YVONNE_ZOOM",
        ["PANEL_5"] = "OPEN_SPOTIFY",
        ["PANEL_7"] = "BLACKOUT"
    };
    public ContentConfiguration Content { get; set; } = new();
    public CallsConfiguration Calls { get; set; } = new();
    public FloatingCallPanelConfiguration FloatingCallPanel { get; set; } = new();
    public AudioRoutingConfiguration AudioRouting { get; set; } = new();
    public LightingConfiguration Lighting { get; set; } = new();
    public DisplayScheduleConfiguration DisplaySchedule { get; set; } = new();
    public WallpaperConfiguration Wallpaper { get; set; } = new();
    public CalendarConfiguration Calendar { get; set; } = new();
    public WebPanelConfiguration WebPanel { get; set; } = new();
    public StartupConfiguration Startup { get; set; } = new();
    public ApplianceModeConfiguration ApplianceMode { get; set; } = new();
    public UpdateConfiguration Updates { get; set; } = new();
    public ResidentPlatformConfiguration ResidentPlatform { get; set; } = new();
    public Dictionary<string, string> IrCommands { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class FloatingCallPanelConfiguration
{
    public bool Enabled { get; set; }
    public bool ShowPhoneCalls { get; set; } = true;
    public bool ShowVideoCalls { get; set; } = true;
    public string VideoMethod { get; set; } = "WebRTC";
    public double? Left { get; set; }
    public double? Top { get; set; }
}

public sealed class CalendarConfiguration
{
    public bool Enabled { get; set; }
    public bool ShowOnWallpaper { get; set; } = true;
    public bool ShowOnBlackoutScreen { get; set; } = true;
    public string IcsUrl { get; set; } = string.Empty;
    public int RefreshMinutes { get; set; } = 15;
}

public sealed class WebPanelConfiguration
{
    public bool Enabled { get; set; }
    public int Port { get; set; } = 8765;
    public string AccessToken { get; set; } = string.Empty;
    public string SwitchToHeadphonesLabel { get; set; } = "Headphones";
    public string SwitchToSpeakersLabel { get; set; } = "Speakers";
    public Dictionary<string, string> ButtonLabels { get; set; } = new(StringComparer.OrdinalIgnoreCase)
    {
        ["PANEL_1"] = "Volume Down",
        ["PANEL_2"] = "Volume Up",
        ["PANEL_3"] = "Adrian",
        ["PANEL_4"] = "Yvonne",
        ["PANEL_5"] = "YouTube",
        ["PANEL_6"] = "Video",
        ["PANEL_7"] = "Stop",
        ["PANEL_8"] = "Headphones"
    };
}

public sealed class ResidentPlatformConfiguration
{
    public bool Enabled { get; set; }
    public string ServiceUrl { get; set; } = string.Empty;
    public string ResidentId { get; set; } = string.Empty;
    public string DeviceId { get; set; } = string.Empty;
    public bool RemoteAssistanceEnabled { get; set; }
    public bool RequireResidentConfirmation { get; set; } = true;
    public bool WebRtcCallingEnabled { get; set; }
    public string WebRtcServerUrl { get; set; } = string.Empty;
    public string WebRtcRoomToken { get; set; } = string.Empty;
    public bool WebRtcRecordingEnabled { get; set; }
    public string WebRtcCameraId { get; set; } = string.Empty;
    public bool WebRtcSpeechProcessing { get; set; } = true;
    public bool WebRtcHdVideo { get; set; } = true;
    public bool WebRtcAutoRecord { get; set; }
    public bool WebRtcFamilyMode { get; set; }
    public string LocalPersonName { get; set; } = string.Empty;
    public string LocalComputerLabel { get; set; } = string.Empty;
    public string WebRtcJoinPage { get; set; } = "https://meet.livekit.io/";
    public bool AutoAnswerTrustedCaregivers { get; set; }
    public int UsageRetentionDays { get; set; } = 365;
    public Dictionary<string, bool> AllowedCapabilities { get; set; } = new(StringComparer.OrdinalIgnoreCase)
    {
        [ResidentCapabilities.ConsoleButtons] = false,
        [ResidentCapabilities.Calling] = false,
        [ResidentCapabilities.TvRemote] = false,
        [ResidentCapabilities.Newsletter] = false,
        [ResidentCapabilities.UsageReports] = false
    };
}

public sealed class WallpaperConfiguration
{
    public bool Enabled { get; set; }
    public string SourceType { get; set; } = "LocalFolder";
    public string SourceFolder { get; set; } = string.Empty;
    public string GooglePhotosAlbumUrl { get; set; } = string.Empty;
    public int RotationMinutes { get; set; } = 15;
    public bool IncludeSubfolders { get; set; } = true;
    public bool ShowCaptureDate { get; set; } = true;
    public bool ShowLocation { get; set; } = true;
    public bool ShowDescription { get; set; } = true;
    public string DateFormat { get; set; } = "dd MMMM yyyy";
    public string TimeFormat { get; set; } = "h:mm tt";
    public int TopOffsetPixels { get; set; }
    public int RightOffsetPixels { get; set; } = 12;
    public int BottomOffsetPixels { get; set; } = 60;
    public int CaptionLeftOffsetPixels { get; set; } = 20;
}

public sealed class UpdateConfiguration
{
    public bool CheckAutomatically { get; set; } = true;
    public string GitHubOwner { get; set; } = "themusicnerd";
    public string GitHubRepository { get; set; } = "Dementia-Computer-Buttons";
}

public sealed class StartupConfiguration
{
    public bool StartWithWindows { get; set; }
}

public sealed class ApplianceModeConfiguration
{
    public bool ProtectSession { get; set; }
}

public sealed class DisplayScheduleConfiguration
{
    public bool Enabled { get; set; }
    public bool ShowClock { get; set; } = true;
    public string ClockStyle { get; set; } = "Digital";
    public bool Use24HourClock { get; set; }
    public string DateFormat { get; set; } = "dddd, dd/MM/yyyy";
    public string ClockColor { get; set; } = "#B8B8B8";
    public byte ClockBrightnessPercent { get; set; } = 65;
    public string WakePromptText { get; set; } = "PRESS A BUTTON TO BEGIN";
    public string BlackoutFrom { get; set; } = "22:00";
    public string ResumeAt { get; set; } = "07:00";
}

public sealed class AudioRoutingConfiguration
{
    public string SpeakerDeviceId { get; set; } = string.Empty;
    public string SpeakerDeviceName { get; set; } = string.Empty;
    public string HeadphoneDeviceId { get; set; } = string.Empty;
    public string HeadphoneDeviceName { get; set; } = string.Empty;
    public string SpeakerMicrophoneId { get; set; } = string.Empty;
    public string SpeakerMicrophoneName { get; set; } = string.Empty;
    public string HeadphoneMicrophoneId { get; set; } = string.Empty;
    public string HeadphoneMicrophoneName { get; set; } = string.Empty;
}

public sealed class CallsConfiguration
{
    public string MicroSipPath { get; set; } = string.Empty;
    public CallQuietHoursConfiguration QuietHours { get; set; } = new();
    public ContactCallConfiguration Adrian { get; set; } = new() { DisplayName = "Contact 1" };
    public ContactCallConfiguration Yvonne { get; set; } = new() { DisplayName = "Contact 2" };
}

public sealed class CallQuietHoursConfiguration
{
    public bool Enabled { get; set; }
    public string From { get; set; } = "22:00";
    public string Until { get; set; } = "07:00";
}

public sealed class ContactCallConfiguration
{
    public string DisplayName { get; set; } = string.Empty;
    public string Method { get; set; } = "None";
    public string Target { get; set; } = string.Empty;
    public string ZoomTarget { get; set; } = string.Empty;
    public string HoldMethod { get; set; } = "Zoom";
    public string HoldSipTarget { get; set; } = string.Empty;
    public string LiveKitIdentity { get; set; } = string.Empty;
    public string PhotoPath { get; set; } = string.Empty;
}

public sealed class ControllerConfiguration
{
    public int BaudRate { get; set; } = 115200;
    public string Protocol { get; set; } = "DCB/1";
    public string ExpectedBoard { get; set; } = "KS0501";
    public int ReconnectDelayMs { get; set; } = 1000;
    public int HeartbeatIntervalMs { get; set; } = 1000;
    public int HeartbeatTimeoutMs { get; set; } = 4000;
    public int LongPressMilliseconds { get; set; } = 1500;
}

public sealed class ContentConfiguration
{
    public string YouTubeUrl { get; set; } = string.Empty;
    public string VideoPath { get; set; } = string.Empty;
    public string PreferredBrowserPath { get; set; } = string.Empty;
    public string PreferredBrowser { get; set; } = "Edge";
    public string VlcPath { get; set; } = string.Empty;
    public bool StopVideoOnHome { get; set; } = true;
    public string SpotifyUrl { get; set; } = "https://open.spotify.com/";
    public string VideoDisplayName { get; set; } = "Orientation Video";
}

public sealed class LightingConfiguration
{
    public byte NormalBrightness { get; set; } = 64;
    public byte NightBrightness { get; set; } = 16;
    public byte PanelBrightnessPercent { get; set; } = 100;
}
