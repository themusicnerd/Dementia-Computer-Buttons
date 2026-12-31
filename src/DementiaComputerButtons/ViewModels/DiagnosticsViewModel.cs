using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using DementiaComputerButtons.Core.Abstractions;
using DementiaComputerButtons.Core.Models;
using DementiaComputerButtons.Core.Services;
using DementiaComputerButtons.Infrastructure;
using Microsoft.Win32;

namespace DementiaComputerButtons.ViewModels;

public sealed record SelfTestResult(string Item, string Status, string Detail);

public sealed class PanelButtonStatus(string name) : INotifyPropertyChanged
{
    private string _state = "UP";
    public string Name { get; } = name;
    public string State { get => _state; set { if (_state == value) return; _state = value; PropertyChanged?.Invoke(this, new(nameof(State))); } }
    public event PropertyChangedEventHandler? PropertyChanged;
}

public sealed class PanelLedControl
{
    public required int Index { get; init; }
    public required string Name { get; init; }
    public required ICommand OnCommand { get; init; }
    public required ICommand OffCommand { get; init; }
}

public sealed class DiagnosticsViewModel : INotifyPropertyChanged
{
    private readonly IArduinoService _arduino;
    private readonly IVolumeService _volume;
    private readonly ISystemStateService _state;
    private readonly IButtonActionService _actions;
    private readonly IConfigurationService _configuration;
    private readonly IAudioRoutingService _audioRouting;
    private readonly IApplicationManagerService _applicationManager;
    private readonly ICallService _calls;
    private readonly IStartupService _startup;
    private readonly IApplianceModeService _applianceMode;
    private readonly IUpdateService _updates;
    private readonly IFirmwareUpdateService _firmwareUpdate;
    private readonly IWallpaperService _wallpaper;
    private readonly DisplayScheduleService _displaySchedule;
    private readonly PanelLightingService _panelLighting;
    private readonly IUserPromptService _prompts;
    private readonly ILoggingService _logging;
    private readonly IUsageReportService _usageReports;
    private readonly IResidentCalendarService _calendar;
    private readonly ITouchPanelWebService _webPanel;
    private readonly WebRtcRoomService _webRtc;
    private readonly FloatingCallPanelWindow _floatingCallPanel;
    private bool _floatingCallPanelEnabled;
    private bool _floatingPhoneCalls = true;
    private bool _floatingVideoCalls = true;
    private string _floatingVideoMethod = "WebRTC";
    private TaskCompletionSource<string>? _buttonWaiter;
    private string? _expectedButton;
    private SensorSnapshot? _sensors;
    private string _connectionStatus = "Starting";
    private string _port = "Not available";
    private string _firmware = "Not available";
    private string _protocol = "DCB/1";
    private string _uptime = "Not available";
    private string _heartbeat = "Not available";
    private string _lastMessage = "Not available";
    private int _communicationErrors;
    private int _ambientLight;
    private int _microphone;
    private float _volumePercent;
    private bool _muted;
    private string _systemState = "Home";
    private string _operationStatus = "Ready";
    private string _panelHardware = "Not detected";
    private string _matrixText = "OK";
    private string _youTubeUrl = string.Empty;
    private string _videoPath = string.Empty;
    private string _spotifyUrl = "https://open.spotify.com/";
    private bool _stopVideoOnHome = true;
    private string _adrianCallMethod = "None";
    private string _adrianDisplayName = "Contact 1";
    private string _adrianCallTarget = string.Empty;
    private string _adrianZoomTarget = string.Empty;
    private string _adrianLiveKitIdentity = string.Empty;
    private string _adrianHoldMethod = "Zoom";
    private string _adrianHoldSipTarget = string.Empty;
    private string _yvonneCallMethod = "None";
    private string _yvonneDisplayName = "Contact 2";
    private string _yvonneCallTarget = string.Empty;
    private string _yvonneZoomTarget = string.Empty;
    private string _yvonneLiveKitIdentity = string.Empty;
    private string _yvonneHoldMethod = "Zoom";
    private string _yvonneHoldSipTarget = string.Empty;
    private bool _callQuietHoursEnabled;
    private string _callQuietFrom = "22:00";
    private string _callQuietUntil = "07:00";
    private string? _selectedSpeakerDeviceId;
    private string? _selectedHeadphoneDeviceId;
    private string? _selectedSpeakerMicrophoneId;
    private string? _selectedHeadphoneMicrophoneId;
    private string _preferredBrowser = "Edge";
    private string _adrianPhotoPath = string.Empty;
    private string _yvonnePhotoPath = string.Empty;
    private bool _displayScheduleEnabled;
    private bool _showBlackoutClock = true;
    private string _blackoutClockStyle = "Digital";
    private bool _use24HourBlackoutClock;
    private string _blackoutDateFormat = "dddd, dd/MM/yyyy";
    private string _blackoutClockColor = "#B8B8B8";
    private double _blackoutClockBrightness = 65;
    private string _blackoutWakePrompt = "PRESS A BUTTON TO BEGIN";
    private string _blackoutFrom = "22:00";
    private string _resumeAt = "07:00";
    private bool _startWithWindows;
    private bool _protectSession;
    private string _updateStatus = "Not checked";
    private bool _canInstallUpdate;
    private UpdateRelease? _availableUpdate;
    private string _firmwareUpdateStatus = "Not checked";
    private double _panelBrightness = 100;
    private double _longPressMilliseconds = 1500;
    private bool _wallpaperEnabled;
    private string _wallpaperSourceType = "LocalFolder";
    private string _wallpaperSourceFolder = string.Empty;
    private string _googlePhotosAlbumUrl = string.Empty;
    private double _wallpaperRotationMinutes = 15;
    private bool _wallpaperIncludeSubfolders = true;
    private bool _wallpaperShowCaptureDate = true;
    private bool _wallpaperShowLocation = true;
    private bool _wallpaperShowDescription = true;
    private string _wallpaperDateFormat = "dd MMMM yyyy";
    private string _wallpaperTimeFormat = "h:mm tt";
    private double _wallpaperTopOffset;
    private double _wallpaperRightOffset = 12;
    private double _wallpaperBottomOffset = 60;
    private double _wallpaperCaptionLeftOffset = 20;
    private string _wallpaperStatus = "Wallpaper rotation is disabled";
    private bool _calendarEnabled;
    private bool _calendarShowOnWallpaper = true;
    private bool _calendarShowOnBlackout = true;
    private string _calendarIcsUrl = string.Empty;
    private double _calendarRefreshMinutes = 15;
    private string _calendarStatus = "Calendar is disabled";
    private bool _webPanelEnabled;
    private double _webPanelPort = 8765;
    private string _webPanelAccessToken = string.Empty;
    private string _webPanelVolumeDownLabel = "Volume Down";
    private string _webPanelVolumeUpLabel = "Volume Up";
    private string _webPanelContact1Label = "Adrian";
    private string _webPanelContact2Label = "Yvonne";
    private string _webPanelYouTubeLabel = "YouTube";
    private string _webPanelVideoLabel = "Video";
    private string _webPanelStopLabel = "Stop";
    private string _webPanelToHeadphonesLabel = "Headphones";
    private string _webPanelToSpeakersLabel = "Speakers";

    public DiagnosticsViewModel(IArduinoService arduino, IVolumeService volume, ISystemStateService state, IButtonActionService actions,
        IConfigurationService configuration,
        IAudioRoutingService audioRouting,
        IApplicationManagerService applicationManager,
        ICallService calls,
        IStartupService startup,
        IApplianceModeService applianceMode,
        IUpdateService updates,
        IFirmwareUpdateService firmwareUpdate,
        IWallpaperService wallpaper,
        DisplayScheduleService displaySchedule,
        PanelLightingService panelLighting,
        IUserPromptService prompts, ILoggingService logging, IUsageReportService usageReports,
        IResidentCalendarService calendar, ITouchPanelWebService webPanel, WebRtcRoomService webRtc,
        FloatingCallPanelWindow floatingCallPanel)
    {
        _arduino = arduino;
        _volume = volume;
        _state = state;
        _actions = actions;
        _configuration = configuration;
        _audioRouting = audioRouting;
        _applicationManager = applicationManager;
        _calls = calls;
        _startup = startup;
        _applianceMode = applianceMode;
        _updates = updates;
        _firmwareUpdate = firmwareUpdate;
        _wallpaper = wallpaper;
        _displaySchedule = displaySchedule;
        _panelLighting = panelLighting;
        _prompts = prompts;
        _logging = logging;
        _usageReports = usageReports;
        _calendar = calendar;
        _webPanel = webPanel;
        _webRtc = webRtc;
        _floatingCallPanel = floatingCallPanel;
        ShowFloatingCallPanelCommand = new RelayCommand(_ => _floatingCallPanel.ShowPanel());
        LoadFloatingCallSettings();
        RefreshCallCamerasCommand = new AsyncRelayCommand(() => _webRtc.RefreshCamerasAsync());
        _webRtc.CamerasChanged += (_, cameras) => OnUi(() =>
        {
            var selected = SelectedCallCameraId;
            CallCameras.Clear();
            CallCameras.Add(new("", "Windows default camera"));
            foreach (var camera in cameras) CallCameras.Add(camera);
            if (!CallCameras.Any(camera => camera.Id == selected))
                CallCameras.Add(new(selected, "Saved camera (currently unavailable)"));
            SelectedCallCameraId = selected;
        });
        _webRtc.CameraStatusChanged += (_, status) => OnUi(() => CallCameraStatus = status);
        _webRtc.StateChanged += (_, state) =>
        {
            var status = state switch
            {
                "ready" or "identity" => $"Family room connected as {_webRtc.ConnectedIdentity}",
                "call-error" => _webRtc.LastCallError,
                "offline" => "Family room is offline",
                "failed" => "Family room connection failed. Check the server URL, token and WebView2 runtime.",
                _ => null
            };
            if (status is null) return;
            WebRtcConnectionStatus = status;
            PropertyChanged?.Invoke(this, new(nameof(WebRtcConnectionStatus)));
        };
        SetRgb1Command = new AsyncRelayCommand(() => SendAsync($"RGB 0 {(byte)Rgb1Red} {(byte)Rgb1Green} {(byte)Rgb1Blue}"));
        SetRgb2Command = new AsyncRelayCommand(() => SendAsync($"RGB 1 {(byte)Rgb2Red} {(byte)Rgb2Green} {(byte)Rgb2Blue}"));
        MatrixClearCommand = new AsyncRelayCommand(() => SendAsync("MATRIX CLEAR"));
        MatrixPatternCommand = new AsyncRelayCommand(() => SendAsync("MATRIX PATTERN"));
        MatrixTextCommand = new AsyncRelayCommand(() => SendAsync($"MATRIX TEXT {SanitizeMatrixText(MatrixText)}"));
        MatrixOkCommand = new AsyncRelayCommand(() => SendAsync("MATRIX ICON OK"));
        MatrixXCommand = new AsyncRelayCommand(() => SendAsync("MATRIX ICON X"));
        BuzzerCommand = new AsyncRelayCommand(() => SendAsync("BUZZ 1000 50"));
        VolumeDownCommand = new RelayCommand(_ => _volume.SetVolume(VolumeStepCalculator.Next(_volume.CurrentVolumePercent, -1, _configuration.Current.VolumeStepPercent)));
        VolumeUpCommand = new RelayCommand(_ => _volume.SetVolume(VolumeStepCalculator.Next(_volume.CurrentVolumePercent, 1, _configuration.Current.VolumeStepPercent)));
        MuteCommand = new RelayCommand(_ => _volume.ToggleMute());
        RunSelfTestCommand = new AsyncRelayCommand(RunSelfTestAsync);
        PanelAllOffCommand = new AsyncRelayCommand(() => SendAsync("PANEL ALL OFF"));
        SetPanelBrightnessCommand = new AsyncRelayCommand(SetPanelBrightnessAsync);
        BrowseVideoCommand = new RelayCommand(_ => BrowseForVideo());
        BrowseAdrianPhotoCommand = new RelayCommand(_ => AdrianPhotoPath = BrowseForPhoto(AdrianPhotoPath) ?? AdrianPhotoPath);
        BrowseYvonnePhotoCommand = new RelayCommand(_ => YvonnePhotoPath = BrowseForPhoto(YvonnePhotoPath) ?? YvonnePhotoPath);
        SaveContentCommand = new AsyncRelayCommand(SaveContentAsync);
        ExportSettingsCommand = new AsyncRelayCommand(ExportSettingsAsync);
        ImportSettingsCommand = new AsyncRelayCommand(ImportSettingsAsync);
        ChooseBlackoutClockColorCommand = new RelayCommand(_ => ChooseBlackoutClockColor());
        RefreshAudioDevicesCommand = new RelayCommand(_ => RefreshAudioDevices());
        RefreshApplicationsCommand = new RelayCommand(_ => RefreshApplications());
        InstallApplicationCommand = new AsyncParameterCommand(InstallApplicationAsync);
        ConfigureMicroSipCommand = new RelayCommand(_ => ConfigureMicroSip());
        ConfigureAutoLogonCommand = new AsyncRelayCommand(ConfigureAutoLogonAsync);
        OpenActivityLogCommand = new RelayCommand(_ => OpenActivityLogFolder());
        ExportUsageCsvCommand = new AsyncRelayCommand(() => ExportUsageReportAsync(UsageReportFormat.Csv));
        ExportUsageJsonCommand = new AsyncRelayCommand(() => ExportUsageReportAsync(UsageReportFormat.Json));
        CheckForUpdatesCommand = new AsyncRelayCommand(() => CheckForUpdatesAsync(false));
        InstallUpdateCommand = new AsyncRelayCommand(InstallUpdateAsync);
        UpdateControllerFirmwareCommand = new AsyncRelayCommand(UpdateControllerFirmwareAsync);
        BrowseWallpaperFolderCommand = new RelayCommand(_ => BrowseForWallpaperFolder());
        RefreshWallpaperCommand = new AsyncRelayCommand(RefreshWallpaperAsync);
        NextWallpaperCommand = new AsyncRelayCommand(NextWallpaperAsync);
        RefreshCalendarCommand = new AsyncRelayCommand(() => _calendar.RefreshAsync());
        PreviewBlackoutCommand = new RelayCommand(_ => _displaySchedule.BlackoutNow());
        OpenSetupGuideCommand = new RelayCommand(_ => OpenSetupGuide());
        RegenerateWebPanelTokenCommand = new RelayCommand(_ =>
        {
            WebPanelAccessToken = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(24));
        });
        CopyWebPanelUrlCommand = new RelayCommand(_ => System.Windows.Clipboard.SetText(WebPanelUrl));

        var buttonNames = new[] { "Volume Down", "Volume Up", NormalizeName(configuration.Current.Calls.Adrian.DisplayName, "Contact 1"),
            NormalizeName(configuration.Current.Calls.Yvonne.DisplayName, "Contact 2"), "TV", "Video", "Stop/Home", "Speakers" };
        foreach (var name in buttonNames) PanelButtons.Add(new(name));
        var ledNames = new[] { "Volume Down", "Volume Up", "TV", "Video", "Stop/Home", "Speakers" };
        for (var index = 0; index < ledNames.Length; ++index)
        {
            var captured = index;
            PanelLeds.Add(new PanelLedControl
            {
                Index = index,
                Name = ledNames[index],
                OnCommand = new AsyncRelayCommand(() => SendAsync($"PANEL LED {captured} ON")),
                OffCommand = new AsyncRelayCommand(() => SendAsync($"PANEL LED {captured} OFF"))
            });
        }
        YouTubeUrl = configuration.Current.Content.YouTubeUrl;
        VideoPath = configuration.Current.Content.VideoPath;
        SpotifyUrl = configuration.Current.Content.SpotifyUrl;
        PreferredBrowser = configuration.Current.Content.PreferredBrowser;
        StopVideoOnHome = configuration.Current.Content.StopVideoOnHome;
        AdrianDisplayName = NormalizeName(configuration.Current.Calls.Adrian.DisplayName, "Contact 1");
        AdrianCallMethod = configuration.Current.Calls.Adrian.Method;
        AdrianCallTarget = configuration.Current.Calls.Adrian.Target;
        AdrianZoomTarget = configuration.Current.Calls.Adrian.ZoomTarget;
        AdrianLiveKitIdentity = configuration.Current.Calls.Adrian.LiveKitIdentity ?? string.Empty;
        AdrianHoldMethod = configuration.Current.Calls.Adrian.HoldMethod;
        AdrianHoldSipTarget = configuration.Current.Calls.Adrian.HoldSipTarget;
        AdrianPhotoPath = configuration.Current.Calls.Adrian.PhotoPath;
        YvonneDisplayName = NormalizeName(configuration.Current.Calls.Yvonne.DisplayName, "Contact 2");
        YvonneCallMethod = configuration.Current.Calls.Yvonne.Method;
        YvonneCallTarget = configuration.Current.Calls.Yvonne.Target;
        YvonneZoomTarget = configuration.Current.Calls.Yvonne.ZoomTarget;
        YvonneLiveKitIdentity = configuration.Current.Calls.Yvonne.LiveKitIdentity ?? string.Empty;
        YvonneHoldMethod = configuration.Current.Calls.Yvonne.HoldMethod;
        YvonneHoldSipTarget = configuration.Current.Calls.Yvonne.HoldSipTarget;
        YvonnePhotoPath = configuration.Current.Calls.Yvonne.PhotoPath;
        CallQuietHoursEnabled = configuration.Current.Calls.QuietHours.Enabled;
        CallQuietFrom = configuration.Current.Calls.QuietHours.From;
        CallQuietUntil = configuration.Current.Calls.QuietHours.Until;
        DisplayScheduleEnabled = configuration.Current.DisplaySchedule.Enabled;
        ShowBlackoutClock = configuration.Current.DisplaySchedule.ShowClock;
        BlackoutClockStyle = configuration.Current.DisplaySchedule.ClockStyle;
        Use24HourBlackoutClock = configuration.Current.DisplaySchedule.Use24HourClock;
        BlackoutDateFormat = configuration.Current.DisplaySchedule.DateFormat;
        BlackoutClockColor = configuration.Current.DisplaySchedule.ClockColor;
        BlackoutClockBrightness = configuration.Current.DisplaySchedule.ClockBrightnessPercent;
        BlackoutWakePrompt = configuration.Current.DisplaySchedule.WakePromptText;
        BlackoutFrom = configuration.Current.DisplaySchedule.BlackoutFrom;
        ResumeAt = configuration.Current.DisplaySchedule.ResumeAt;
        LoadWallpaperEditor(configuration.Current.Wallpaper);
        LoadCalendarAndPanelEditor(configuration.Current);
        StartWithWindows = configuration.Current.Startup.StartWithWindows || startup.IsEnabled;
        ProtectSession = configuration.Current.ApplianceMode.ProtectSession || applianceMode.IsSessionProtectionEnabled;
        RefreshAudioDevices();
        SelectedSpeakerDeviceId = ResolveSavedDeviceId(configuration.Current.AudioRouting.SpeakerDeviceId,
            configuration.Current.AudioRouting.SpeakerDeviceName);
        SelectedHeadphoneDeviceId = ResolveSavedDeviceId(configuration.Current.AudioRouting.HeadphoneDeviceId,
            configuration.Current.AudioRouting.HeadphoneDeviceName);
        SelectedSpeakerMicrophoneId = ResolveSavedInputDeviceId(configuration.Current.AudioRouting.SpeakerMicrophoneId,
            configuration.Current.AudioRouting.SpeakerMicrophoneName);
        SelectedHeadphoneMicrophoneId = ResolveSavedInputDeviceId(configuration.Current.AudioRouting.HeadphoneMicrophoneId,
            configuration.Current.AudioRouting.HeadphoneMicrophoneName);
        PanelBrightness = configuration.Current.Lighting.PanelBrightnessPercent;
        LongPressMilliseconds = configuration.Current.Controller.LongPressMilliseconds;
        RefreshApplications();
        UpdateStatus = $"Version {_updates.CurrentVersion.ToString(3)}";
        RefreshFirmwareUpdateStatus();
        if (configuration.Current.Updates.CheckAutomatically) _ = CheckForUpdatesAsync(true);

        _arduino.ConnectionChanged += (_, snapshot) => OnUi(() => { ApplyConnection(snapshot); RefreshFirmwareUpdateStatus(); });
        _arduino.SensorsChanged += (_, snapshot) => OnUi(() => ApplySensors(snapshot));
        _arduino.ButtonChanged += (_, button) => OnUi(() => ApplyButton(button));
        _arduino.MessageReceived += (_, message) => OnUi(() => LastMessage = message);
        _volume.VolumeChanged += (_, percent) => OnUi(() => { VolumePercent = percent; Muted = _volume.IsMuted; });
        _state.StateChanged += (_, value) => OnUi(() => SystemState = DescribeState(value));
        _panelLighting.LightStatesChanged += (_, _) => OnUi(RaisePreviewLightProperties);
        _wallpaper.StatusChanged += (_, snapshot) => OnUi(() => ApplyWallpaperStatus(snapshot));
        _calendar.Changed += (_, snapshot) => OnUi(() => ApplyCalendarStatus(snapshot));
        ApplyConnection(_arduino.Connection);
        VolumePercent = _volume.CurrentVolumePercent;
        ApplyWallpaperStatus(_wallpaper.Current);
        ApplyCalendarStatus(_calendar.Current);
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    public ObservableCollection<SelfTestResult> SelfTestResults { get; } = [];
    public ObservableCollection<PanelButtonStatus> PanelButtons { get; } = [];
    public ObservableCollection<PanelLedControl> PanelLeds { get; } = [];
    public ObservableCollection<AudioOutputDevice> AudioOutputDevices { get; } = [];
    public ObservableCollection<AudioOutputDevice> AudioInputDevices { get; } = [];
    public ObservableCollection<ManagedApplication> Applications { get; } = [];
    public ObservableCollection<CallCamera> CallCameras { get; } = [new("", "Windows default camera")];
    private string _selectedCallCameraId = string.Empty;
    private string _callCameraStatus = "Connect family calling to list cameras.";
    public string SelectedCallCameraId { get => _selectedCallCameraId; set => Set(ref _selectedCallCameraId, value); }
    public string CallCameraStatus { get => _callCameraStatus; private set => Set(ref _callCameraStatus, value); }
    public ICommand RefreshCallCamerasCommand { get; }
    public ICommand SetRgb1Command { get; }
    public ICommand SetRgb2Command { get; }
    public ICommand MatrixClearCommand { get; }
    public ICommand MatrixPatternCommand { get; }
    public ICommand MatrixTextCommand { get; }
    public ICommand MatrixOkCommand { get; }
    public ICommand MatrixXCommand { get; }
    public ICommand BuzzerCommand { get; }
    public ICommand VolumeDownCommand { get; }
    public ICommand VolumeUpCommand { get; }
    public ICommand MuteCommand { get; }
    public ICommand RunSelfTestCommand { get; }
    public ICommand PanelAllOffCommand { get; }
    public ICommand SetPanelBrightnessCommand { get; }
    public ICommand BrowseVideoCommand { get; }
    public ICommand BrowseAdrianPhotoCommand { get; }
    public ICommand BrowseYvonnePhotoCommand { get; }
    public ICommand SaveContentCommand { get; }
    public ICommand ExportSettingsCommand { get; }
    public ICommand ImportSettingsCommand { get; }
    public ICommand ChooseBlackoutClockColorCommand { get; }
    public ICommand RefreshAudioDevicesCommand { get; }
    public ICommand RefreshApplicationsCommand { get; }
    public ICommand InstallApplicationCommand { get; }
    public ICommand ConfigureMicroSipCommand { get; }
    public ICommand ConfigureAutoLogonCommand { get; }
    public ICommand OpenActivityLogCommand { get; }
    public ICommand ExportUsageCsvCommand { get; }
    public ICommand ExportUsageJsonCommand { get; }
    public ICommand CheckForUpdatesCommand { get; }
    public ICommand InstallUpdateCommand { get; }
    public ICommand UpdateControllerFirmwareCommand { get; }
    public ICommand BrowseWallpaperFolderCommand { get; }
    public ICommand RefreshWallpaperCommand { get; }
    public ICommand NextWallpaperCommand { get; }
    public ICommand RefreshCalendarCommand { get; }
    public ICommand PreviewBlackoutCommand { get; }
    public ICommand OpenSetupGuideCommand { get; }
    public ICommand RegenerateWebPanelTokenCommand { get; }
    public ICommand CopyWebPanelUrlCommand { get; }

    public string ConnectionStatus { get => _connectionStatus; private set => Set(ref _connectionStatus, value); }
    public string Port { get => _port; private set => Set(ref _port, value); }
    public string Firmware { get => _firmware; private set => Set(ref _firmware, value); }
    public string Protocol { get => _protocol; private set => Set(ref _protocol, value); }
    public string Uptime { get => _uptime; private set => Set(ref _uptime, value); }
    public string Heartbeat { get => _heartbeat; private set => Set(ref _heartbeat, value); }
    public string LastMessage { get => _lastMessage; private set => Set(ref _lastMessage, value); }
    public int CommunicationErrors { get => _communicationErrors; private set => Set(ref _communicationErrors, value); }
    public int AmbientLight { get => _ambientLight; private set => Set(ref _ambientLight, value); }
    public int Microphone { get => _microphone; private set => Set(ref _microphone, value); }
    public float VolumePercent { get => _volumePercent; private set => Set(ref _volumePercent, value); }
    public bool Muted { get => _muted; private set => Set(ref _muted, value); }
    public string SystemState { get => _systemState; private set => Set(ref _systemState, value); }
    public string OperationStatus { get => _operationStatus; private set => Set(ref _operationStatus, value); }
    public string PanelHardware { get => _panelHardware; private set => Set(ref _panelHardware, value); }
    public string MatrixText { get => _matrixText; set => Set(ref _matrixText, value); }
    public string YouTubeUrl { get => _youTubeUrl; set => Set(ref _youTubeUrl, value); }
    public string VideoPath { get => _videoPath; set => Set(ref _videoPath, value); }
    public string SpotifyUrl { get => _spotifyUrl; set => Set(ref _spotifyUrl, value); }
    public string PreferredBrowser { get => _preferredBrowser; set => Set(ref _preferredBrowser, value); }
    public bool StopVideoOnHome { get => _stopVideoOnHome; set => Set(ref _stopVideoOnHome, value); }
    public string AdrianCallMethod { get => _adrianCallMethod; set => Set(ref _adrianCallMethod, value); }
    public string AdrianDisplayName { get => _adrianDisplayName; set => Set(ref _adrianDisplayName, value); }
    public string AdrianCallTarget { get => _adrianCallTarget; set => Set(ref _adrianCallTarget, value); }
    public string AdrianZoomTarget { get => _adrianZoomTarget; set => Set(ref _adrianZoomTarget, value); }
    public string AdrianLiveKitIdentity { get => _adrianLiveKitIdentity; set => Set(ref _adrianLiveKitIdentity, value); }
    public string AdrianHoldMethod { get => _adrianHoldMethod; set => Set(ref _adrianHoldMethod, value); }
    public string AdrianHoldSipTarget { get => _adrianHoldSipTarget; set => Set(ref _adrianHoldSipTarget, value); }
    public string AdrianPhotoPath { get => _adrianPhotoPath; set => Set(ref _adrianPhotoPath, value); }
    public string YvonneCallMethod { get => _yvonneCallMethod; set => Set(ref _yvonneCallMethod, value); }
    public string YvonneDisplayName { get => _yvonneDisplayName; set => Set(ref _yvonneDisplayName, value); }
    public string YvonneCallTarget { get => _yvonneCallTarget; set => Set(ref _yvonneCallTarget, value); }
    public string YvonneZoomTarget { get => _yvonneZoomTarget; set => Set(ref _yvonneZoomTarget, value); }
    public string YvonneLiveKitIdentity { get => _yvonneLiveKitIdentity; set => Set(ref _yvonneLiveKitIdentity, value); }
    public string YvonneHoldMethod { get => _yvonneHoldMethod; set => Set(ref _yvonneHoldMethod, value); }
    public string YvonneHoldSipTarget { get => _yvonneHoldSipTarget; set => Set(ref _yvonneHoldSipTarget, value); }
    public string YvonnePhotoPath { get => _yvonnePhotoPath; set => Set(ref _yvonnePhotoPath, value); }
    public bool CallQuietHoursEnabled { get => _callQuietHoursEnabled; set => Set(ref _callQuietHoursEnabled, value); }
    public string CallQuietFrom { get => _callQuietFrom; set => Set(ref _callQuietFrom, value); }
    public string CallQuietUntil { get => _callQuietUntil; set => Set(ref _callQuietUntil, value); }
    public bool DisplayScheduleEnabled { get => _displayScheduleEnabled; set => Set(ref _displayScheduleEnabled, value); }
    public bool ShowBlackoutClock { get => _showBlackoutClock; set => Set(ref _showBlackoutClock, value); }
    public string BlackoutClockStyle { get => _blackoutClockStyle; set => Set(ref _blackoutClockStyle, value); }
    public bool Use24HourBlackoutClock { get => _use24HourBlackoutClock; set => Set(ref _use24HourBlackoutClock, value); }
    public string BlackoutDateFormat { get => _blackoutDateFormat; set => Set(ref _blackoutDateFormat, value); }
    public string BlackoutClockColor { get => _blackoutClockColor; set => Set(ref _blackoutClockColor, value); }
    public double BlackoutClockBrightness { get => _blackoutClockBrightness; set => Set(ref _blackoutClockBrightness, value); }
    public string BlackoutWakePrompt { get => _blackoutWakePrompt; set => Set(ref _blackoutWakePrompt, value); }
    public string BlackoutFrom { get => _blackoutFrom; set => Set(ref _blackoutFrom, value); }
    public string ResumeAt { get => _resumeAt; set => Set(ref _resumeAt, value); }
    public bool StartWithWindows { get => _startWithWindows; set => Set(ref _startWithWindows, value); }
    public bool ProtectSession { get => _protectSession; set => Set(ref _protectSession, value); }
    public string UpdateStatus { get => _updateStatus; private set => Set(ref _updateStatus, value); }
    public bool CanInstallUpdate { get => _canInstallUpdate; private set => Set(ref _canInstallUpdate, value); }
    public string FirmwareUpdateStatus { get => _firmwareUpdateStatus; private set => Set(ref _firmwareUpdateStatus, value); }
    public string? SelectedSpeakerDeviceId { get => _selectedSpeakerDeviceId; set => Set(ref _selectedSpeakerDeviceId, value); }
    public string? SelectedHeadphoneDeviceId { get => _selectedHeadphoneDeviceId; set => Set(ref _selectedHeadphoneDeviceId, value); }
    public string? SelectedSpeakerMicrophoneId { get => _selectedSpeakerMicrophoneId; set => Set(ref _selectedSpeakerMicrophoneId, value); }
    public string? SelectedHeadphoneMicrophoneId { get => _selectedHeadphoneMicrophoneId; set => Set(ref _selectedHeadphoneMicrophoneId, value); }
    public double Rgb1Red { get; set; }
    public double Rgb1Green { get; set; } = 180;
    public double Rgb1Blue { get; set; }
    public double Rgb2Red { get; set; }
    public double Rgb2Green { get; set; } = 180;
    public double Rgb2Blue { get; set; }
    public double PanelBrightness { get => _panelBrightness; set => Set(ref _panelBrightness, value); }
    public double LongPressMilliseconds { get => _longPressMilliseconds; set => Set(ref _longPressMilliseconds, value); }
    public bool FloatingCallPanelEnabled { get => _floatingCallPanelEnabled; set => Set(ref _floatingCallPanelEnabled, value); }
    public bool FloatingPhoneCalls { get => _floatingPhoneCalls; set => Set(ref _floatingPhoneCalls, value); }
    public bool FloatingVideoCalls { get => _floatingVideoCalls; set => Set(ref _floatingVideoCalls, value); }
    public string FloatingVideoMethod { get => _floatingVideoMethod; set => Set(ref _floatingVideoMethod, value); }
    public ICommand ShowFloatingCallPanelCommand { get; }

    private void LoadFloatingCallSettings()
    {
        var settings = _configuration.Current.FloatingCallPanel;
        FloatingCallPanelEnabled = settings.Enabled;
        FloatingPhoneCalls = settings.ShowPhoneCalls;
        FloatingVideoCalls = settings.ShowVideoCalls;
        FloatingVideoMethod = settings.VideoMethod;
    }
    public bool WallpaperEnabled { get => _wallpaperEnabled; set => Set(ref _wallpaperEnabled, value); }
    public string WallpaperSourceType { get => _wallpaperSourceType; set => Set(ref _wallpaperSourceType, value); }
    public string WallpaperSourceFolder { get => _wallpaperSourceFolder; set => Set(ref _wallpaperSourceFolder, value); }
    public string GooglePhotosAlbumUrl { get => _googlePhotosAlbumUrl; set => Set(ref _googlePhotosAlbumUrl, value); }
    public double WallpaperRotationMinutes { get => _wallpaperRotationMinutes; set => Set(ref _wallpaperRotationMinutes, value); }
    public bool WallpaperIncludeSubfolders { get => _wallpaperIncludeSubfolders; set => Set(ref _wallpaperIncludeSubfolders, value); }
    public bool WallpaperShowCaptureDate { get => _wallpaperShowCaptureDate; set => Set(ref _wallpaperShowCaptureDate, value); }
    public bool WallpaperShowLocation { get => _wallpaperShowLocation; set => Set(ref _wallpaperShowLocation, value); }
    public bool WallpaperShowDescription { get => _wallpaperShowDescription; set => Set(ref _wallpaperShowDescription, value); }
    public string WallpaperDateFormat { get => _wallpaperDateFormat; set => Set(ref _wallpaperDateFormat, value); }
    public string WallpaperTimeFormat { get => _wallpaperTimeFormat; set => Set(ref _wallpaperTimeFormat, value); }
    public double WallpaperTopOffset { get => _wallpaperTopOffset; set => Set(ref _wallpaperTopOffset, value); }
    public double WallpaperRightOffset { get => _wallpaperRightOffset; set => Set(ref _wallpaperRightOffset, value); }
    public double WallpaperBottomOffset { get => _wallpaperBottomOffset; set => Set(ref _wallpaperBottomOffset, value); }
    public double WallpaperCaptionLeftOffset { get => _wallpaperCaptionLeftOffset; set => Set(ref _wallpaperCaptionLeftOffset, value); }
    public string WallpaperStatus { get => _wallpaperStatus; private set => Set(ref _wallpaperStatus, value); }
    public bool CalendarEnabled { get => _calendarEnabled; set => Set(ref _calendarEnabled, value); }
    public bool CalendarShowOnWallpaper { get => _calendarShowOnWallpaper; set => Set(ref _calendarShowOnWallpaper, value); }
    public bool CalendarShowOnBlackout { get => _calendarShowOnBlackout; set => Set(ref _calendarShowOnBlackout, value); }
    public string CalendarIcsUrl { get => _calendarIcsUrl; set => Set(ref _calendarIcsUrl, value); }
    public double CalendarRefreshMinutes { get => _calendarRefreshMinutes; set => Set(ref _calendarRefreshMinutes, value); }
    public string CalendarStatus { get => _calendarStatus; private set => Set(ref _calendarStatus, value); }
    public bool WebPanelEnabled { get => _webPanelEnabled; set => Set(ref _webPanelEnabled, value); }
    public bool WebRtcEnabled { get; set; }
    public string WebRtcConnectionStatus { get; private set; } = "Family room is offline";
    public bool WebRtcAutoAnswer { get; set; }
    public bool WebRtcSpeechProcessing { get; set; } = true;
    public bool WebRtcHdVideo { get; set; } = true;
    public Task JoinFamilyCallAsync() => _calls.Current.Status == CallStatus.Incoming
        ? _calls.AnswerIncomingAsync()
        : _calls.JoinFamilyCallAsync();
    public bool WebRtcAutoRecord { get; set; }
    public bool WebRtcFamilyMode { get; set; }
    public string LocalPersonName { get; set; } = string.Empty;
    public string LocalComputerLabel { get; set; } = string.Empty;
    public string WebRtcJoinPage { get; set; } = "https://meet.livekit.io/";
    public bool WebRtcRecordingEnabled { get; set; }
    public string WebRtcServerUrl { get; set; } = string.Empty;
    public string WebRtcNewToken { get; set; } = string.Empty;
    public async Task PairFamilyAsync(string link)
    {
        var pairing = await _webRtc.PairAsync(link);
        var family = _configuration.Current.ResidentPlatform;
        family.WebRtcCallingEnabled = WebRtcEnabled = true;
        family.WebRtcFamilyMode = WebRtcFamilyMode = pairing.FamilyMode;
        family.WebRtcServerUrl = WebRtcServerUrl = pairing.Url;
        family.WebRtcRoomToken = WebRtcNewToken = string.Empty;
        if (!string.IsNullOrWhiteSpace(pairing.Name))
            family.LocalPersonName = LocalPersonName = pairing.Name;
        foreach (var property in new[] { nameof(WebRtcEnabled), nameof(WebRtcFamilyMode),
                     nameof(WebRtcServerUrl), nameof(LocalPersonName) })
            PropertyChanged?.Invoke(this, new(property));
        await _configuration.SaveAsync();
        await _webRtc.ConfigureAsync();
    }
    public double WebPanelPort { get => _webPanelPort; set { Set(ref _webPanelPort, value); PropertyChanged?.Invoke(this, new(nameof(WebPanelUrl))); } }
    public string WebPanelAccessToken { get => _webPanelAccessToken; set { Set(ref _webPanelAccessToken, value); PropertyChanged?.Invoke(this, new(nameof(WebPanelUrl))); } }
    public string WebPanelVolumeDownLabel { get => _webPanelVolumeDownLabel; set => Set(ref _webPanelVolumeDownLabel, value); }
    public string WebPanelVolumeUpLabel { get => _webPanelVolumeUpLabel; set => Set(ref _webPanelVolumeUpLabel, value); }
    public string WebPanelContact1Label { get => _webPanelContact1Label; set => Set(ref _webPanelContact1Label, value); }
    public string WebPanelContact2Label { get => _webPanelContact2Label; set => Set(ref _webPanelContact2Label, value); }
    public string WebPanelYouTubeLabel { get => _webPanelYouTubeLabel; set => Set(ref _webPanelYouTubeLabel, value); }
    public string WebPanelVideoLabel { get => _webPanelVideoLabel; set => Set(ref _webPanelVideoLabel, value); }
    public string WebPanelStopLabel { get => _webPanelStopLabel; set => Set(ref _webPanelStopLabel, value); }
    public string WebPanelToHeadphonesLabel { get => _webPanelToHeadphonesLabel; set => Set(ref _webPanelToHeadphonesLabel, value); }
    public string WebPanelToSpeakersLabel { get => _webPanelToSpeakersLabel; set => Set(ref _webPanelToSpeakersLabel, value); }
    public string WebPanelUrl => $"http://{Environment.MachineName}:{(int)Math.Round(WebPanelPort)}/#token={WebPanelAccessToken}";
    public bool VolumeDownLightOn => PreviewLight(0);
    public bool VolumeUpLightOn => PreviewLight(1);
    public bool TvLightOn => PreviewLight(2);
    public bool VideoLightOn => PreviewLight(3);
    public bool StopLightOn => PreviewLight(4);
    public bool HeadphonesLightOn => PreviewLight(5);

    private void OpenActivityLogFolder()
    {
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "DementiaComputerButtons", "logs");
        Directory.CreateDirectory(folder);
        Process.Start(new ProcessStartInfo(folder) { UseShellExecute = true });
    }

    private void OpenSetupGuide()
    {
        var guide = Path.Combine(AppContext.BaseDirectory, "Help", "SETUP-GUIDE.txt");
        if (!File.Exists(guide))
        {
            OperationStatus = "Setup guide is missing from this installation";
            return;
        }
        var start = new ProcessStartInfo("notepad.exe") { UseShellExecute = false };
        start.ArgumentList.Add(guide);
        _ = Process.Start(start);
    }

    private async Task ExportUsageReportAsync(UsageReportFormat format)
    {
        var extension = format == UsageReportFormat.Csv ? "csv" : "json";
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Title = "Export resident technology usage report",
            Filter = format == UsageReportFormat.Csv ? "CSV report|*.csv" : "JSON report|*.json",
            DefaultExt = "." + extension,
            AddExtension = true,
            OverwritePrompt = true,
            FileName = $"DementiaComputerButtons-usage-{DateTime.Now:yyyyMMdd}.{extension}"
        };
        if (dialog.ShowDialog() != true) return;

        try
        {
            var until = DateTimeOffset.UtcNow.AddTicks(1);
            var platform = _configuration.Current.ResidentPlatform;
            var request = new UsageReportRequest(until.AddDays(-30), until,
                EmptyToNull(platform.ResidentId), EmptyToNull(platform.DeviceId));
            await _usageReports.ExportAsync(request, dialog.FileName, format);
            var summary = await _usageReports.SummarizeAsync(request);
            OperationStatus = $"Usage report exported: {summary.TotalEvents} events from the last 30 days";
            _logging.Information("usage_report_exported", $"format={format}; events={summary.TotalEvents}");
        }
        catch (Exception exception)
        {
            OperationStatus = $"REPORT EXPORT FAILED: {exception.Message}";
            _logging.Error("usage_report_export_failed", exception, format.ToString());
        }
    }

    private static string? EmptyToNull(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private async Task CheckForUpdatesAsync(bool silent)
    {
        try
        {
            if (!silent) UpdateStatus = "Checking GitHub for updates...";
            _availableUpdate = await _updates.CheckAsync();
            CanInstallUpdate = _availableUpdate is not null;
            UpdateStatus = _availableUpdate is null
                ? $"Version {_updates.CurrentVersion.ToString(3)} is up to date"
                : $"Version {_availableUpdate.Version.ToString(3)} is available";
        }
        catch (Exception exception)
        {
            CanInstallUpdate = false;
            UpdateStatus = "Update check unavailable";
            _logging.Warning("update_check_failed", exception.Message);
        }
    }

    private async Task InstallUpdateAsync()
    {
        if (_availableUpdate is null) return;
        try
        {
            UpdateStatus = $"Downloading version {_availableUpdate.Version.ToString(3)}...";
            await _updates.DownloadAndInstallAsync(_availableUpdate);
            UpdateStatus = "Update verified; follow Windows Installer";
        }
        catch (Exception exception)
        {
            UpdateStatus = $"UPDATE FAILED: {exception.Message}";
            _logging.Error("update_install_failed", exception, exception.Message);
        }
    }

    private void RefreshFirmwareUpdateStatus()
    {
        var current = _arduino.Connection;
        FirmwareUpdateStatus = !_firmwareUpdate.IsToolAvailable
            ? "Arduino CLI is not installed"
            : !current.IsConnected
                ? $"Connect the controller to install bundled firmware {_firmwareUpdate.BundledVersion}"
                : $"Controller {current.FirmwareVersion ?? "unknown"}; bundled {_firmwareUpdate.BundledVersion}";
    }

    private async Task UpdateControllerFirmwareAsync()
    {
        if (!_prompts.Confirm(
                $"Flash firmware {_firmwareUpdate.BundledVersion} to the connected KS0501 controller? Do not unplug it until verification finishes.",
                "Update controller firmware")) return;
        try
        {
            OperationStatus = $"Updating controller firmware to {_firmwareUpdate.BundledVersion}...";
            await _firmwareUpdate.UpdateControllerAsync();
            RefreshFirmwareUpdateStatus();
            OperationStatus = $"Controller firmware {_firmwareUpdate.BundledVersion} installed and verified";
        }
        catch (Exception exception)
        {
            RefreshFirmwareUpdateStatus();
            OperationStatus = $"FIRMWARE UPDATE FAILED: {exception.Message}";
            _logging.Error("firmware_update_failed", exception, exception.Message);
        }
    }

    public async Task SendPreviewGestureAsync(string button, string gesture)
    {
        try { await _actions.HandleAsync(new ButtonEvent(button, gesture, Environment.TickCount64)); }
        catch (Exception exception)
        {
            OperationStatus = $"Preview action failed: {exception.Message}";
            _logging.Error("preview_action_failed", exception, button);
        }
    }

    private void BrowseForVideo()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Choose the video for the Video button",
            Filter = "Video files|*.mp4;*.mkv;*.avi;*.mov;*.wmv;*.m4v;*.webm|All files|*.*",
            CheckFileExists = true
        };
        if (dialog.ShowDialog() == true) VideoPath = dialog.FileName;
    }

    private static string? BrowseForPhoto(string current)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Choose a contact photo",
            Filter = "Image files|*.jpg;*.jpeg;*.png;*.bmp;*.gif|All files|*.*",
            CheckFileExists = true,
            FileName = current
        };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    private void BrowseForWallpaperFolder()
    {
        using var dialog = new System.Windows.Forms.FolderBrowserDialog
        {
            Description = "Choose the Google Drive folder containing wallpaper photos",
            UseDescriptionForTitle = true,
            SelectedPath = Directory.Exists(WallpaperSourceFolder) ? WallpaperSourceFolder : string.Empty,
            ShowNewFolderButton = false
        };
        if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            WallpaperSourceFolder = dialog.SelectedPath;
    }

    private async Task RefreshWallpaperAsync()
    {
        try
        {
            OperationStatus = "Refreshing wallpaper photos...";
            await _wallpaper.RefreshAsync();
            ApplyWallpaperStatus(_wallpaper.Current);
            OperationStatus = _wallpaper.Current.Status;
        }
        catch (Exception exception)
        {
            OperationStatus = $"WALLPAPER REFRESH FAILED: {exception.Message}";
            _logging.Error("wallpaper_manual_refresh_failed", exception, exception.Message);
        }
    }

    private async Task NextWallpaperAsync()
    {
        try
        {
            await _wallpaper.ShowNextAsync();
            ApplyWallpaperStatus(_wallpaper.Current);
            OperationStatus = _wallpaper.Current.Status;
        }
        catch (Exception exception)
        {
            OperationStatus = $"WALLPAPER CHANGE FAILED: {exception.Message}";
            _logging.Error("wallpaper_manual_next_failed", exception, exception.Message);
        }
    }

    private void ChooseBlackoutClockColor()
    {
        using var dialog = new System.Windows.Forms.ColorDialog { FullOpen = true };
        try { dialog.Color = System.Drawing.ColorTranslator.FromHtml(BlackoutClockColor); }
        catch { dialog.Color = System.Drawing.Color.FromArgb(184, 184, 184); }
        if (dialog.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;
        BlackoutClockColor = $"#{dialog.Color.R:X2}{dialog.Color.G:X2}{dialog.Color.B:X2}";
    }

    private async Task SaveContentAsync()
    {
        try
        {
            _configuration.Current.Content.YouTubeUrl = YouTubeUrl.Trim();
            _configuration.Current.Content.VideoPath = VideoPath.Trim();
            _configuration.Current.Content.SpotifyUrl = SpotifyUrl.Trim();
            _configuration.Current.Content.PreferredBrowser = PreferredBrowser;
            _configuration.Current.Content.StopVideoOnHome = StopVideoOnHome;
            _configuration.Current.Calls.Adrian.DisplayName = NormalizeName(AdrianDisplayName, "Contact 1");
            _configuration.Current.Calls.Adrian.Method = AdrianCallMethod;
            _configuration.Current.Calls.Adrian.Target = AdrianCallTarget.Trim();
            _configuration.Current.Calls.Adrian.ZoomTarget = AdrianZoomTarget.Trim();
            _configuration.Current.Calls.Adrian.LiveKitIdentity = AdrianLiveKitIdentity.Trim();
            _configuration.Current.Calls.Adrian.HoldMethod = AdrianHoldMethod;
            _configuration.Current.Calls.Adrian.HoldSipTarget = AdrianHoldSipTarget.Trim();
            _configuration.Current.Calls.Adrian.PhotoPath = AdrianPhotoPath.Trim();
            _configuration.Current.Calls.Yvonne.DisplayName = NormalizeName(YvonneDisplayName, "Contact 2");
            _configuration.Current.Calls.Yvonne.Method = YvonneCallMethod;
            _configuration.Current.Calls.Yvonne.Target = YvonneCallTarget.Trim();
            _configuration.Current.Calls.Yvonne.ZoomTarget = YvonneZoomTarget.Trim();
            _configuration.Current.Calls.Yvonne.LiveKitIdentity = YvonneLiveKitIdentity.Trim();
            _configuration.Current.Calls.Yvonne.HoldMethod = YvonneHoldMethod;
            _configuration.Current.Calls.Yvonne.HoldSipTarget = YvonneHoldSipTarget.Trim();
            _configuration.Current.Calls.Yvonne.PhotoPath = YvonnePhotoPath.Trim();
            if (!TimeOnly.TryParseExact(CallQuietFrom, "HH:mm", out _) || !TimeOnly.TryParseExact(CallQuietUntil, "HH:mm", out _))
                throw new InvalidOperationException("Call quiet hours must use 24-hour HH:mm format, for example 22:00 and 07:00.");
            _configuration.Current.Calls.QuietHours.Enabled = CallQuietHoursEnabled;
            _configuration.Current.Calls.QuietHours.From = CallQuietFrom;
            _configuration.Current.Calls.QuietHours.Until = CallQuietUntil;
            if (!TimeOnly.TryParseExact(BlackoutFrom, "HH:mm", out _) || !TimeOnly.TryParseExact(ResumeAt, "HH:mm", out _))
                throw new InvalidOperationException("Display times must use 24-hour HH:mm format, for example 22:00 and 07:00.");
            _configuration.Current.DisplaySchedule.Enabled = DisplayScheduleEnabled;
            _configuration.Current.DisplaySchedule.ShowClock = ShowBlackoutClock;
            _configuration.Current.DisplaySchedule.ClockStyle = BlackoutClockStyle;
            _configuration.Current.DisplaySchedule.Use24HourClock = Use24HourBlackoutClock;
            _configuration.Current.DisplaySchedule.DateFormat = BlackoutDateFormat.Trim();
            _configuration.Current.DisplaySchedule.ClockColor = BlackoutClockColor;
            _configuration.Current.DisplaySchedule.ClockBrightnessPercent = (byte)Math.Clamp(Math.Round(BlackoutClockBrightness), 1, 100);
            _configuration.Current.DisplaySchedule.WakePromptText = BlackoutWakePrompt.Trim();
            _configuration.Current.DisplaySchedule.BlackoutFrom = BlackoutFrom;
            _configuration.Current.DisplaySchedule.ResumeAt = ResumeAt;
            if (WallpaperEnabled && WallpaperSourceType == "LocalFolder" &&
                (string.IsNullOrWhiteSpace(WallpaperSourceFolder) || !Directory.Exists(WallpaperSourceFolder)))
                throw new InvalidOperationException("Choose an available photo folder before enabling wallpaper rotation.");
            if (WallpaperEnabled && WallpaperSourceType == "GooglePhotos")
                GooglePhotosAlbumParser.ValidateAlbumUrl(GooglePhotosAlbumUrl);
            _configuration.Current.Wallpaper.Enabled = WallpaperEnabled;
            _configuration.Current.Wallpaper.SourceType = WallpaperSourceType;
            _configuration.Current.Wallpaper.SourceFolder = WallpaperSourceFolder.Trim();
            _configuration.Current.Wallpaper.GooglePhotosAlbumUrl = GooglePhotosAlbumUrl.Trim();
            _configuration.Current.Wallpaper.RotationMinutes = WallpaperSourceType == "GooglePhotos"
                ? (int)Math.Clamp(Math.Round(WallpaperRotationMinutes), 15, 1440)
                : (int)Math.Clamp(Math.Round(WallpaperRotationMinutes), 1, 1440);
            _configuration.Current.Wallpaper.IncludeSubfolders = WallpaperIncludeSubfolders;
            _configuration.Current.Wallpaper.ShowCaptureDate = WallpaperShowCaptureDate;
            _configuration.Current.Wallpaper.ShowLocation = WallpaperShowLocation;
            _configuration.Current.Wallpaper.ShowDescription = WallpaperShowDescription;
            _configuration.Current.Wallpaper.DateFormat = string.IsNullOrWhiteSpace(WallpaperDateFormat)
                ? "dd MMMM yyyy" : WallpaperDateFormat.Trim();
            _configuration.Current.Wallpaper.TimeFormat = string.IsNullOrWhiteSpace(WallpaperTimeFormat)
                ? "h:mm tt" : WallpaperTimeFormat.Trim();
            _configuration.Current.Wallpaper.TopOffsetPixels = (int)Math.Clamp(Math.Round(WallpaperTopOffset), 0, 300);
            _configuration.Current.Wallpaper.RightOffsetPixels = (int)Math.Clamp(Math.Round(WallpaperRightOffset), 0, 300);
            _configuration.Current.Wallpaper.BottomOffsetPixels = (int)Math.Clamp(Math.Round(WallpaperBottomOffset), 0, 300);
            _configuration.Current.Wallpaper.CaptionLeftOffsetPixels = (int)Math.Clamp(Math.Round(WallpaperCaptionLeftOffset), 0, 300);
            if (CalendarEnabled && (!Uri.TryCreate(CalendarIcsUrl.Trim(), UriKind.Absolute, out var calendarUri) ||
                calendarUri.Scheme != Uri.UriSchemeHttps))
                throw new InvalidOperationException("Google Calendar needs its HTTPS secret iCal address.");
            _configuration.Current.Calendar.Enabled = CalendarEnabled;
            _configuration.Current.Calendar.ShowOnWallpaper = CalendarShowOnWallpaper;
            _configuration.Current.Calendar.ShowOnBlackoutScreen = CalendarShowOnBlackout;
            _configuration.Current.Calendar.IcsUrl = CalendarIcsUrl.Trim();
            _configuration.Current.Calendar.RefreshMinutes = (int)Math.Clamp(Math.Round(CalendarRefreshMinutes), 5, 1440);
            _configuration.Current.WebPanel.Enabled = WebPanelEnabled;
            _configuration.Current.WebPanel.Port = (int)Math.Clamp(Math.Round(WebPanelPort), 1024, 65535);
            _configuration.Current.WebPanel.AccessToken = WebPanelAccessToken.Trim();
            var family = _configuration.Current.ResidentPlatform;
            family.WebRtcCallingEnabled = WebRtcEnabled;
            family.AutoAnswerTrustedCaregivers = WebRtcAutoAnswer;
            family.WebRtcRecordingEnabled = WebRtcRecordingEnabled;
            family.WebRtcCameraId = SelectedCallCameraId ?? string.Empty;
            family.WebRtcSpeechProcessing = WebRtcSpeechProcessing;
            family.WebRtcHdVideo = WebRtcHdVideo;
            family.WebRtcAutoRecord = WebRtcAutoRecord;
            family.WebRtcFamilyMode = WebRtcFamilyMode;
            family.LocalPersonName = LocalPersonName.Trim();
            family.LocalComputerLabel = LocalComputerLabel.Trim();
            family.WebRtcJoinPage = WebRtcJoinPage.Trim();
            family.WebRtcServerUrl = WebRtcServerUrl.Trim();
            if (!string.IsNullOrWhiteSpace(WebRtcNewToken)) family.WebRtcRoomToken = WebRtcNewToken.Trim();
            SaveWebPanelLabel("PANEL_1", WebPanelVolumeDownLabel, "Volume Down");
            SaveWebPanelLabel("PANEL_2", WebPanelVolumeUpLabel, "Volume Up");
            SaveWebPanelLabel("PANEL_3", WebPanelContact1Label, "Contact 1");
            SaveWebPanelLabel("PANEL_4", WebPanelContact2Label, "Contact 2");
            SaveWebPanelLabel("PANEL_5", WebPanelYouTubeLabel, "YouTube");
            SaveWebPanelLabel("PANEL_6", WebPanelVideoLabel, "Video");
            SaveWebPanelLabel("PANEL_7", WebPanelStopLabel, "Stop");
            _configuration.Current.WebPanel.SwitchToHeadphonesLabel = CleanPanelLabel(WebPanelToHeadphonesLabel, "Headphones");
            _configuration.Current.WebPanel.SwitchToSpeakersLabel = CleanPanelLabel(WebPanelToSpeakersLabel, "Speakers");
            _configuration.Current.Startup.StartWithWindows = StartWithWindows;
            _configuration.Current.ApplianceMode.ProtectSession = ProtectSession;
            _configuration.Current.Controller.LongPressMilliseconds = (int)Math.Clamp(Math.Round(LongPressMilliseconds), 500, 10000);
            SaveAudioDeviceSelection();
            _configuration.Current.FloatingCallPanel.Enabled = FloatingCallPanelEnabled;
            _configuration.Current.FloatingCallPanel.ShowPhoneCalls = FloatingPhoneCalls;
            _configuration.Current.FloatingCallPanel.ShowVideoCalls = FloatingVideoCalls;
            _configuration.Current.FloatingCallPanel.VideoMethod = FloatingVideoMethod;
            await _configuration.SaveAsync();
            _floatingCallPanel.ApplyConfiguration();
            var systemWarnings = ApplyOptionalSystemSettings();
            _displaySchedule.Evaluate();
            _wallpaper.ApplyConfiguration();
            await _calendar.RefreshAsync();
            await _webPanel.RestartAsync();
            await _webRtc.ConfigureAsync();
            string savedStatus;
            if (_arduino.Connection.IsConnected && Version.TryParse(_arduino.Connection.FirmwareVersion, out var firmwareVersion) &&
                firmwareVersion >= new Version(0, 2, 2))
            {
                await _arduino.SendCommandAsync($"PANEL LONGPRESS {_configuration.Current.Controller.LongPressMilliseconds}");
                savedStatus = "Console settings and controller long-press time saved";
            }
            else savedStatus = _arduino.Connection.IsConnected
                ? "Settings saved; update controller firmware to apply the long-press time"
                : "Content and call settings saved";
            OperationStatus = systemWarnings.Count == 0
                ? savedStatus
                : $"{savedStatus}; {string.Join("; ", systemWarnings)}";
        }
        catch (Exception exception)
        {
            OperationStatus = $"SAVE FAILED: {exception.Message}";
            _logging.Error("content_settings_save_failed", exception, exception.Message);
        }
    }

    private async Task ExportSettingsAsync()
    {
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Title = "Export Dementia Computer Buttons settings",
            Filter = "JSON settings|*.json",
            DefaultExt = ".json",
            AddExtension = true,
            OverwritePrompt = true,
            FileName = $"DementiaComputerButtons-settings-{DateTime.Now:yyyyMMdd}.json"
        };
        if (dialog.ShowDialog() != true) return;

        await SaveContentAsync();
        if (OperationStatus.StartsWith("SAVE FAILED", StringComparison.OrdinalIgnoreCase)) return;
        try
        {
            await _configuration.ExportAsync(dialog.FileName);
            OperationStatus = $"Settings exported to {dialog.FileName}";
            _logging.Information("settings_exported", dialog.FileName);
        }
        catch (Exception exception)
        {
            OperationStatus = $"EXPORT FAILED: {exception.Message}";
            _logging.Error("settings_export_failed", exception, dialog.FileName);
        }
    }

    private async Task ImportSettingsAsync()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Import Dementia Computer Buttons settings",
            Filter = "JSON settings|*.json|All files|*.*",
            DefaultExt = ".json",
            CheckFileExists = true
        };
        if (dialog.ShowDialog() != true) return;
        if (!_prompts.Confirm(
                "Replace this computer's Dementia Computer Buttons settings with the selected file? Media and photo files are not copied.",
                "Import settings")) return;

        try
        {
            await _configuration.ImportAsync(dialog.FileName);
            LoadEditorFromConfiguration();
            LoadFloatingCallSettings();
            _floatingCallPanel.ApplyConfiguration();
            var systemWarnings = ApplyOptionalSystemSettings();
            _displaySchedule.Evaluate();
            _wallpaper.ApplyConfiguration();
            await _webRtc.ConfigureAsync();
            OperationStatus = systemWarnings.Count == 0
                ? $"Settings imported from {dialog.FileName}"
                : $"Settings imported; {string.Join("; ", systemWarnings)}";
            _logging.Information("settings_imported", dialog.FileName);
        }
        catch (Exception exception)
        {
            OperationStatus = $"IMPORT FAILED: {exception.Message}";
            _logging.Error("settings_import_failed", exception, dialog.FileName);
        }
    }

    private List<string> ApplyOptionalSystemSettings()
    {
        var warnings = new List<string>();
        try
        {
            if (_startup.IsEnabled != StartWithWindows) _startup.SetEnabled(StartWithWindows);
        }
        catch (Exception exception)
        {
            warnings.Add("Windows startup could not be changed");
            _logging.Error("startup_setting_apply_failed", exception, exception.Message);
        }
        try
        {
            if (_applianceMode.IsSessionProtectionEnabled != ProtectSession)
                _applianceMode.SetSessionProtection(ProtectSession);
        }
        catch (Exception exception)
        {
            warnings.Add("session protection could not be changed");
            _logging.Error("appliance_setting_apply_failed", exception, exception.Message);
        }
        return warnings;
    }

    private void LoadEditorFromConfiguration()
    {
        var current = _configuration.Current;
        YouTubeUrl = current.Content.YouTubeUrl;
        VideoPath = current.Content.VideoPath;
        SpotifyUrl = current.Content.SpotifyUrl;
        PreferredBrowser = current.Content.PreferredBrowser;
        StopVideoOnHome = current.Content.StopVideoOnHome;
        AdrianDisplayName = NormalizeName(current.Calls.Adrian.DisplayName, "Contact 1");
        AdrianCallMethod = current.Calls.Adrian.Method;
        AdrianCallTarget = current.Calls.Adrian.Target;
        AdrianZoomTarget = current.Calls.Adrian.ZoomTarget;
        AdrianLiveKitIdentity = current.Calls.Adrian.LiveKitIdentity ?? string.Empty;
        AdrianHoldMethod = current.Calls.Adrian.HoldMethod;
        AdrianHoldSipTarget = current.Calls.Adrian.HoldSipTarget;
        AdrianPhotoPath = current.Calls.Adrian.PhotoPath;
        YvonneDisplayName = NormalizeName(current.Calls.Yvonne.DisplayName, "Contact 2");
        YvonneCallMethod = current.Calls.Yvonne.Method;
        YvonneCallTarget = current.Calls.Yvonne.Target;
        YvonneZoomTarget = current.Calls.Yvonne.ZoomTarget;
        YvonneLiveKitIdentity = current.Calls.Yvonne.LiveKitIdentity ?? string.Empty;
        YvonneHoldMethod = current.Calls.Yvonne.HoldMethod;
        YvonneHoldSipTarget = current.Calls.Yvonne.HoldSipTarget;
        YvonnePhotoPath = current.Calls.Yvonne.PhotoPath;
        CallQuietHoursEnabled = current.Calls.QuietHours.Enabled;
        CallQuietFrom = current.Calls.QuietHours.From;
        CallQuietUntil = current.Calls.QuietHours.Until;
        DisplayScheduleEnabled = current.DisplaySchedule.Enabled;
        ShowBlackoutClock = current.DisplaySchedule.ShowClock;
        BlackoutClockStyle = current.DisplaySchedule.ClockStyle;
        Use24HourBlackoutClock = current.DisplaySchedule.Use24HourClock;
        BlackoutDateFormat = current.DisplaySchedule.DateFormat;
        BlackoutClockColor = current.DisplaySchedule.ClockColor;
        BlackoutClockBrightness = current.DisplaySchedule.ClockBrightnessPercent;
        BlackoutWakePrompt = current.DisplaySchedule.WakePromptText;
        BlackoutFrom = current.DisplaySchedule.BlackoutFrom;
        ResumeAt = current.DisplaySchedule.ResumeAt;
        LoadWallpaperEditor(current.Wallpaper);
        LoadCalendarAndPanelEditor(current);
        StartWithWindows = current.Startup.StartWithWindows;
        ProtectSession = current.ApplianceMode.ProtectSession;
        PanelBrightness = current.Lighting.PanelBrightnessPercent;
        LongPressMilliseconds = current.Controller.LongPressMilliseconds;
        RefreshAudioDevices();
        SelectedSpeakerDeviceId = ResolveSavedDeviceId(current.AudioRouting.SpeakerDeviceId, current.AudioRouting.SpeakerDeviceName);
        SelectedHeadphoneDeviceId = ResolveSavedDeviceId(current.AudioRouting.HeadphoneDeviceId, current.AudioRouting.HeadphoneDeviceName);
        SelectedSpeakerMicrophoneId = ResolveSavedInputDeviceId(current.AudioRouting.SpeakerMicrophoneId, current.AudioRouting.SpeakerMicrophoneName);
        SelectedHeadphoneMicrophoneId = ResolveSavedInputDeviceId(current.AudioRouting.HeadphoneMicrophoneId, current.AudioRouting.HeadphoneMicrophoneName);
    }

    private void LoadWallpaperEditor(WallpaperConfiguration settings)
    {
        WallpaperEnabled = settings.Enabled;
        WallpaperSourceType = settings.SourceType;
        WallpaperSourceFolder = settings.SourceFolder;
        GooglePhotosAlbumUrl = settings.GooglePhotosAlbumUrl;
        WallpaperRotationMinutes = settings.RotationMinutes;
        WallpaperIncludeSubfolders = settings.IncludeSubfolders;
        WallpaperShowCaptureDate = settings.ShowCaptureDate;
        WallpaperShowLocation = settings.ShowLocation;
        WallpaperShowDescription = settings.ShowDescription;
        WallpaperDateFormat = settings.DateFormat;
        WallpaperTimeFormat = settings.TimeFormat;
        WallpaperTopOffset = settings.TopOffsetPixels;
        WallpaperRightOffset = settings.RightOffsetPixels;
        WallpaperBottomOffset = settings.BottomOffsetPixels;
        WallpaperCaptionLeftOffset = settings.CaptionLeftOffsetPixels;
    }

    private void LoadCalendarAndPanelEditor(AppConfiguration settings)
    {
        WebRtcEnabled = settings.ResidentPlatform.WebRtcCallingEnabled;
        WebRtcAutoAnswer = settings.ResidentPlatform.AutoAnswerTrustedCaregivers;
        WebRtcRecordingEnabled = settings.ResidentPlatform.WebRtcRecordingEnabled;
        SelectedCallCameraId = settings.ResidentPlatform.WebRtcCameraId ?? string.Empty;
        WebRtcSpeechProcessing = settings.ResidentPlatform.WebRtcSpeechProcessing;
        WebRtcHdVideo = settings.ResidentPlatform.WebRtcHdVideo;
        PropertyChanged?.Invoke(this, new(nameof(WebRtcSpeechProcessing)));
        PropertyChanged?.Invoke(this, new(nameof(WebRtcHdVideo)));
        if (!CallCameras.Any(camera => camera.Id == SelectedCallCameraId))
            CallCameras.Add(new(SelectedCallCameraId, "Saved camera"));
        WebRtcAutoRecord = settings.ResidentPlatform.WebRtcAutoRecord;
        WebRtcFamilyMode = settings.ResidentPlatform.WebRtcFamilyMode;
        LocalPersonName = settings.ResidentPlatform.LocalPersonName ?? string.Empty;
        LocalComputerLabel = string.IsNullOrWhiteSpace(settings.ResidentPlatform.LocalComputerLabel)
            ? Environment.MachineName : settings.ResidentPlatform.LocalComputerLabel;
        WebRtcJoinPage = settings.ResidentPlatform.WebRtcJoinPage;
        foreach (var property in new[] { nameof(WebRtcAutoRecord), nameof(WebRtcFamilyMode), nameof(WebRtcJoinPage),
                     nameof(LocalPersonName), nameof(LocalComputerLabel) })
            PropertyChanged?.Invoke(this, new(property));
        WebRtcServerUrl = settings.ResidentPlatform.WebRtcServerUrl;
        foreach (var property in new[] { nameof(WebRtcEnabled), nameof(WebRtcAutoAnswer),
                     nameof(WebRtcRecordingEnabled), nameof(WebRtcServerUrl) })
            PropertyChanged?.Invoke(this, new(property));
        CalendarEnabled = settings.Calendar.Enabled;
        CalendarShowOnWallpaper = settings.Calendar.ShowOnWallpaper;
        CalendarShowOnBlackout = settings.Calendar.ShowOnBlackoutScreen;
        CalendarIcsUrl = settings.Calendar.IcsUrl;
        CalendarRefreshMinutes = settings.Calendar.RefreshMinutes;
        WebPanelEnabled = settings.WebPanel.Enabled;
        WebPanelPort = settings.WebPanel.Port;
        WebPanelAccessToken = settings.WebPanel.AccessToken;
        WebPanelVolumeDownLabel = PanelLabel(settings, "PANEL_1", "Volume Down");
        WebPanelVolumeUpLabel = PanelLabel(settings, "PANEL_2", "Volume Up");
        WebPanelContact1Label = PanelLabel(settings, "PANEL_3", settings.Calls.Adrian.DisplayName);
        WebPanelContact2Label = PanelLabel(settings, "PANEL_4", settings.Calls.Yvonne.DisplayName);
        WebPanelYouTubeLabel = PanelLabel(settings, "PANEL_5", "YouTube");
        WebPanelVideoLabel = PanelLabel(settings, "PANEL_6", "Video");
        WebPanelStopLabel = PanelLabel(settings, "PANEL_7", "Stop");
        WebPanelToHeadphonesLabel = settings.WebPanel.SwitchToHeadphonesLabel;
        WebPanelToSpeakersLabel = settings.WebPanel.SwitchToSpeakersLabel;
    }

    private static string PanelLabel(AppConfiguration settings, string button, string fallback) =>
        settings.WebPanel.ButtonLabels.TryGetValue(button, out var label) && !string.IsNullOrWhiteSpace(label)
            ? label : fallback;

    private void SaveWebPanelLabel(string button, string value, string fallback)
    {
        _configuration.Current.WebPanel.ButtonLabels[button] = CleanPanelLabel(value, fallback);
    }

    private static string CleanPanelLabel(string value, string fallback)
    {
        var label = string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
        return label[..Math.Min(label.Length, 40)];
    }

    private void ApplyWallpaperStatus(WallpaperSnapshot snapshot)
    {
        var detail = snapshot.LatestDay is null ? string.Empty :
            $" | latest day {snapshot.LatestDay:dd/MM/yyyy} | {snapshot.PhotosOnLatestDay} photo(s)";
        WallpaperStatus = snapshot.Status + detail;
    }

    private void ApplyCalendarStatus(ResidentCalendarSnapshot snapshot)
    {
        if (!CalendarEnabled && !_configuration.Current.Calendar.Enabled)
        {
            CalendarStatus = "Calendar is disabled";
            return;
        }
        CalendarStatus = snapshot.Error is not null ? snapshot.Error : snapshot.UpdatedAt is null
            ? "Waiting for the first calendar refresh"
            : $"Loaded {snapshot.Events.Count} event(s), last checked {snapshot.UpdatedAt.Value.LocalDateTime:h:mm tt}";
    }

    private void RefreshAudioDevices()
    {
        AudioOutputDevices.Clear();
        foreach (var device in _audioRouting.GetOutputDevices()) AudioOutputDevices.Add(device);
        AudioInputDevices.Clear();
        foreach (var device in _audioRouting.GetInputDevices()) AudioInputDevices.Add(device);
    }

    private void RefreshApplications()
    {
        Applications.Clear();
        foreach (var application in _applicationManager.Scan()) Applications.Add(application);
    }

    private async Task InstallApplicationAsync(object? parameter)
    {
        if (parameter is not string key) return;
        var application = Applications.FirstOrDefault(item => item.Key == key);
        if (application is null || application.IsInstalled) return;
        try
        {
            OperationStatus = $"Installing {application.Name}…";
            var success = await _applicationManager.InstallAsync(key);
            RefreshApplications();
            OperationStatus = success ? $"{application.Name} installed" : $"INSTALL FAILED: {application.Name}";
        }
        catch (Exception exception)
        {
            OperationStatus = $"INSTALL FAILED: {exception.Message}";
            _logging.Error("application_install_failed", exception, application.Name);
        }
    }

    private void ConfigureMicroSip()
    {
        try
        {
            var applicationPath = Environment.ProcessPath ?? throw new InvalidOperationException("Dad Console executable path was not available.");
            OperationStatus = _calls.ConfigureMicroSipIntegration(applicationPath);
        }
        catch (Exception exception)
        {
            OperationStatus = $"MICROSIP SETUP FAILED: {exception.Message}";
            _logging.Error("microsip_integration_failed", exception, exception.Message);
        }
    }

    private string? ResolveSavedDeviceId(string id, string name) =>
        AudioOutputDevices.FirstOrDefault(device => device.Id.Equals(id, StringComparison.OrdinalIgnoreCase))?.Id ??
        AudioOutputDevices.FirstOrDefault(device => device.Name.Equals(name, StringComparison.CurrentCultureIgnoreCase))?.Id;

    private string? ResolveSavedInputDeviceId(string id, string name) =>
        AudioInputDevices.FirstOrDefault(device => device.Id.Equals(id, StringComparison.OrdinalIgnoreCase))?.Id ??
        AudioInputDevices.FirstOrDefault(device => device.Name.Equals(name, StringComparison.CurrentCultureIgnoreCase))?.Id;

    private void SaveAudioDeviceSelection()
    {
        var speakers = AudioOutputDevices.FirstOrDefault(device => device.Id == SelectedSpeakerDeviceId);
        var headphones = AudioOutputDevices.FirstOrDefault(device => device.Id == SelectedHeadphoneDeviceId);
        var speakerMicrophone = AudioInputDevices.FirstOrDefault(device => device.Id == SelectedSpeakerMicrophoneId);
        var headphoneMicrophone = AudioInputDevices.FirstOrDefault(device => device.Id == SelectedHeadphoneMicrophoneId);
        _configuration.Current.AudioRouting.SpeakerDeviceId = speakers?.Id ?? string.Empty;
        _configuration.Current.AudioRouting.SpeakerDeviceName = speakers?.Name ?? string.Empty;
        _configuration.Current.AudioRouting.HeadphoneDeviceId = headphones?.Id ?? string.Empty;
        _configuration.Current.AudioRouting.HeadphoneDeviceName = headphones?.Name ?? string.Empty;
        _configuration.Current.AudioRouting.SpeakerMicrophoneId = speakerMicrophone?.Id ?? string.Empty;
        _configuration.Current.AudioRouting.SpeakerMicrophoneName = speakerMicrophone?.Name ?? string.Empty;
        _configuration.Current.AudioRouting.HeadphoneMicrophoneId = headphoneMicrophone?.Id ?? string.Empty;
        _configuration.Current.AudioRouting.HeadphoneMicrophoneName = headphoneMicrophone?.Name ?? string.Empty;
    }

    private async Task SetPanelBrightnessAsync()
    {
        var percent = (byte)Math.Clamp(Math.Round(PanelBrightness), 0, 100);
        _configuration.Current.Lighting.PanelBrightnessPercent = percent;
        await _configuration.SaveAsync();
        await SendAsync($"PANEL BRIGHTNESS {percent}");
    }
    private async Task SendAsync(string command)
    {
        try { await _arduino.SendCommandAsync(command); OperationStatus = $"ACK: {command}"; }
        catch (Exception exception) { OperationStatus = $"FAILED: {exception.Message}"; _logging.Error("diagnostic_command_failed", exception, command); }
    }

    private async Task RunSelfTestAsync()
    {
        SelfTestResults.Clear();
        if (!_arduino.Connection.IsConnected)
        { SelfTestResults.Add(new("Controller", "FAIL", "Controller is not connected.")); return; }

        await VerifyVisibleAsync("Red LED / Video output", "PANEL LED 3 ON", "PANEL LED 3 OFF", "Did the red onboard LED illuminate?");
        await VerifyVisibleAsync("Yellow LED / Stop output", "PANEL LED 4 ON", "PANEL LED 4 ON", "Is the yellow onboard LED illuminated?");
        await VerifyVisibleAsync("Green LED / Speakers output", "PANEL LED 5 ON", "PANEL LED 5 OFF", "Did the green onboard LED illuminate?");
        await VerifyVisibleAsync("RGB LED 1", "RGB 0 255 0 255", "RGB 0 0 180 0", "Did RGB LED 1 turn magenta?");
        await VerifyVisibleAsync("RGB LED 2", "RGB 1 0 255 255", "RGB 1 0 180 0", "Did RGB LED 2 turn cyan?");
        await VerifyVisibleAsync("Matrix", "MATRIX PATTERN", "MATRIX ICON OK", "Did the matrix show a checkerboard pattern?");
        await VerifyAudibleAsync();
        await VerifyButtonAsync("PANEL_1", "left/volume-down");
        await VerifyButtonAsync("PANEL_2", "right/volume-up");
        AddSensorResult("Ambient light", _sensors?.AmbientLight);
        AddSensorResult("Microphone", _sensors?.Microphone);
        OperationStatus = "Hardware self-test finished";
    }

    private async Task VerifyVisibleAsync(string item, string on, string restore, string question)
    {
        try
        {
            await _arduino.SendCommandAsync(on);
            var observed = _prompts.Confirm(question, $"Self-test: {item}");
            await _arduino.SendCommandAsync(restore);
            SelfTestResults.Add(new(item, observed ? "PASS" : "FAIL", observed ? "Observed by operator" : "Not observed by operator"));
        }
        catch (Exception exception) { SelfTestResults.Add(new(item, "FAIL", exception.Message)); }
    }

    private async Task VerifyAudibleAsync()
    {
        try
        {
            await _arduino.SendCommandAsync("BUZZ 1000 50");
            var heard = _prompts.Confirm("Did you hear a short beep?", "Self-test: buzzer");
            SelfTestResults.Add(new("Buzzer", heard ? "PASS" : "FAIL", heard ? "Observed by operator" : "Not heard"));
        }
        catch (Exception exception) { SelfTestResults.Add(new("Buzzer", "FAIL", exception.Message)); }
    }

    private async Task VerifyButtonAsync(string button, string label)
    {
        try
        {
            _expectedButton = button;
            _buttonWaiter = new(TaskCreationOptions.RunContinuationsAsynchronously);
            _prompts.Inform($"Press the onboard {label} button now.", $"Self-test: {label} button");
            await _buttonWaiter.Task.WaitAsync(TimeSpan.FromSeconds(15));
            SelfTestResults.Add(new($"{label} button", "PASS", "DOWN event received"));
        }
        catch (TimeoutException) { SelfTestResults.Add(new($"{label} button", "FAIL", "No event within 15 seconds; check D2/D3 DIP switches")); }
        finally { _expectedButton = null; _buttonWaiter = null; }
    }

    private void AddSensorResult(string name, int? value) => SelfTestResults.Add(value.HasValue
        ? new(name, "PASS", $"Raw value {value.Value} received")
        : new(name, "FAIL", "No telemetry received"));

    private void ApplyConnection(ArduinoConnectionSnapshot value)
    {
        ConnectionStatus = value.IsConnected ? value.StatusDetail ?? "Connected" : value.StatusDetail ?? "Disconnected";
        Port = value.PortName ?? "Not available";
        Firmware = value.FirmwareVersion ?? "Not available";
        Protocol = value.ProtocolVersion;
        Uptime = value.UptimeMilliseconds > 0 ? TimeSpan.FromMilliseconds(value.UptimeMilliseconds).ToString(@"d\.hh\:mm\:ss") : "Not available";
        Heartbeat = value.LastHeartbeatUtc?.ToLocalTime().ToString("HH:mm:ss") ?? "Not available";
        CommunicationErrors = value.CommunicationErrors;
        PanelHardware = $"Direct buttons: {(value.PanelButtonsAvailable ? "configured" : "unavailable")}; direct LEDs: {(value.PanelLedsAvailable ? "configured" : "unavailable")}";
        if (value.LastMessage is not null) LastMessage = value.LastMessage;
    }

    private void ApplySensors(SensorSnapshot value)
    { _sensors = value; AmbientLight = value.AmbientLight; Microphone = value.Microphone; }

    private void ApplyButton(ButtonEvent value)
    {
        if (value.Button.StartsWith("PANEL_", StringComparison.OrdinalIgnoreCase) &&
            int.TryParse(value.Button.AsSpan(6), out var number) && number >= 1 && number <= PanelButtons.Count)
            PanelButtons[number - 1].State = value.Action;
        if (value.Action == "DOWN" && value.Button.Equals(_expectedButton, StringComparison.OrdinalIgnoreCase))
            _buttonWaiter?.TrySetResult(value.Button);
    }

    private static string SanitizeMatrixText(string text)
    {
        var clean = new string(text.Where(char.IsLetterOrDigit).Take(2).ToArray()).ToUpperInvariant();
        return string.IsNullOrEmpty(clean) ? "OK" : clean;
    }

    private string DescribeState(DadConsoleState value) => value switch
    {
        DadConsoleState.CallingAdrian => $"Calling {NormalizeName(AdrianDisplayName, "Contact 1")}",
        DadConsoleState.CallingMum => $"Calling {NormalizeName(YvonneDisplayName, "Contact 2")}",
        DadConsoleState.ListeningSpotify => "Spotify",
        DadConsoleState.IncomingCall => "Incoming call",
        DadConsoleState.InCall => "In call",
        _ => value.ToString()
    };

    private static string NormalizeName(string value, string fallback)
    {
        var trimmed = value.Trim();
        return string.IsNullOrWhiteSpace(trimmed) ? fallback : trimmed;
    }

    private static void OnUi(Action action)
    {
        var dispatcher = System.Windows.Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess()) action(); else dispatcher.BeginInvoke(action);
    }

    private async Task ConfigureAutoLogonAsync()
    {
        try
        {
            OperationStatus = "Opening Microsoft automatic sign-in setup...";
            OperationStatus = await _applianceMode.ConfigureAutoLogonAsync();
        }
        catch (Exception exception)
        {
            OperationStatus = $"AUTO SIGN-IN SETUP FAILED: {exception.Message}";
            _logging.Error("autologon_setup_failed", exception, exception.Message);
        }
    }

    private bool PreviewLight(int index) => index < _panelLighting.CurrentLightStates.Count &&
        _panelLighting.CurrentLightStates[index];

    private void RaisePreviewLightProperties()
    {
        foreach (var name in new[] { nameof(VolumeDownLightOn), nameof(VolumeUpLightOn), nameof(TvLightOn),
                     nameof(VideoLightOn), nameof(StopLightOn), nameof(HeadphonesLightOn) })
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    private void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}

public sealed class AsyncParameterCommand(Func<object?, Task> execute) : ICommand
{
    private bool _running;
    public event EventHandler? CanExecuteChanged;
    public bool CanExecute(object? parameter) => !_running;
    public async void Execute(object? parameter)
    {
        if (_running) return;
        _running = true; CanExecuteChanged?.Invoke(this, EventArgs.Empty);
        try { await execute(parameter); }
        finally { _running = false; CanExecuteChanged?.Invoke(this, EventArgs.Empty); }
    }
}
