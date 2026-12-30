using DementiaComputerButtons.Core.Models;

namespace DementiaComputerButtons.Core.Abstractions;

public interface IArduinoService : IAsyncDisposable
{
    ArduinoConnectionSnapshot Connection { get; }
    event EventHandler<ArduinoConnectionSnapshot>? ConnectionChanged;
    event EventHandler<ButtonEvent>? ButtonChanged;
    event EventHandler<SensorSnapshot>? SensorsChanged;
    event EventHandler<string>? MessageReceived;
    Task StartAsync(CancellationToken cancellationToken = default);
    Task StopAsync(CancellationToken cancellationToken = default);
    Task SendCommandAsync(string command, CancellationToken cancellationToken = default);
}

public interface IVolumeService
{
    event EventHandler<float>? VolumeChanged;
    float CurrentVolumePercent { get; }
    bool IsMuted { get; }
    void Refresh();
    void ChangeBy(float deltaPercent);
    void SetVolume(float percent);
    void ToggleMute();
}

public interface ISystemStateService
{
    DadConsoleState Current { get; }
    event EventHandler<DadConsoleState>? StateChanged;
    void TransitionTo(DadConsoleState target, string reason);
    void ReturnHome(string reason);
}

public interface IButtonActionService
{
    Task HandleAsync(ButtonEvent buttonEvent, CancellationToken cancellationToken = default);
}

public interface IOnScreenDisplayService
{
    void ShowMessage(string headline, string? detail = null, TimeSpan? duration = null);
    void ShowAudioRoute(bool headphones, TimeSpan? duration = null);
}

public interface IConfigurationService
{
    AppConfiguration Current { get; }
    IReadOnlyList<string> Warnings { get; }
    Task LoadAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(CancellationToken cancellationToken = default);
    Task ExportAsync(string destinationPath, CancellationToken cancellationToken = default);
    Task ImportAsync(string sourcePath, CancellationToken cancellationToken = default);
}

public interface IAudioRoutingService
{
    bool IsAvailable { get; }
    bool SpeakersMuted { get; }
    IReadOnlyList<AudioOutputDevice> GetOutputDevices();
    IReadOnlyList<AudioOutputDevice> GetInputDevices();
    AudioLevelSnapshot GetLevels();
    event EventHandler<bool>? SpeakersMutedChanged;
    Task RestoreHomeRoutingAsync(CancellationToken cancellationToken = default);
    Task<bool> ToggleSpeakersAsync(CancellationToken cancellationToken = default);
}
public interface IVlcService
{
    bool IsPlaying { get; }
    event EventHandler? PlaybackEnded;
    Task PlayAsync(string path, CancellationToken cancellationToken = default);
    Task StopAsync(CancellationToken cancellationToken = default);
}
public interface IBrowserService { Task OpenAsync(string url, CancellationToken cancellationToken = default); Task CloseManagedContentAsync(CancellationToken cancellationToken = default); }
public interface ICallService
{
    CallSnapshot Current { get; }
    bool IsActive { get; }
    bool IsCallingBlocked { get; }
    event EventHandler<CallSnapshot>? StatusChanged;
    Task StartCallAsync(string contactKey, CancellationToken cancellationToken = default);
    Task StartCallAsync(string contactKey, string? methodOverride, CancellationToken cancellationToken = default);
    Task<bool> TryAnswerIncomingZoomAsync(CancellationToken cancellationToken = default);
    Task JoinFamilyCallAsync() => Task.FromException(new NotSupportedException("Family calling is unavailable."));
    Task AnswerIncomingAsync(CancellationToken cancellationToken = default);
    Task RejectIncomingAsync(CancellationToken cancellationToken = default);
    Task EndCallAsync(CancellationToken cancellationToken = default);
    string ConfigureMicroSipIntegration(string applicationPath);
    void HandleExternalEvent(string eventName, string callerId);
}

public interface IZoomCallControl
{
    bool IsInstalled { get; }
    ZoomIncomingCall? FindIncomingCall();
    Task<bool> AnswerIncomingAsync(CancellationToken cancellationToken = default);
    Task<bool> RejectIncomingAsync(CancellationToken cancellationToken = default);
    Task<bool> EndActiveAsync(CancellationToken cancellationToken = default);
}

public interface IResidentCalendarService : IAsyncDisposable
{
    ResidentCalendarSnapshot Current { get; }
    event EventHandler<ResidentCalendarSnapshot>? Changed;
    void Start();
    Task RefreshAsync(CancellationToken cancellationToken = default);
}

public interface ITouchPanelWebService : IAsyncDisposable
{
    bool IsRunning { get; }
    string PanelUrl { get; }
    Task StartAsync(CancellationToken cancellationToken = default);
    Task RestartAsync(CancellationToken cancellationToken = default);
}
public interface IWindowsShellService
{
    bool CloseStartMenuIfOpen();
}
public interface IApplianceModeService
{
    bool IsSessionProtectionEnabled { get; }
    void SetSessionProtection(bool enabled);
    Task<string> ConfigureAutoLogonAsync(CancellationToken cancellationToken = default);
}
public interface IStartupService
{
    bool IsEnabled { get; }
    void SetEnabled(bool enabled);
}
public interface IUpdateService
{
    Version CurrentVersion { get; }
    Task<UpdateRelease?> CheckAsync(CancellationToken cancellationToken = default);
    Task DownloadAndInstallAsync(UpdateRelease release, CancellationToken cancellationToken = default);
}
public interface IDisplayScheduleService
{
    bool IsBlackoutActive { get; }
    event EventHandler<bool>? BlackoutStateChanged;
    void BlackoutNow();
    void WakeFromInput(string source);
    void RearmBlackout();
}
public interface IApplicationManagerService
{
    IReadOnlyList<ManagedApplication> Scan();
    Task<bool> InstallAsync(string key, CancellationToken cancellationToken = default);
}
public interface IFirmwareUpdateService
{
    string BundledVersion { get; }
    bool IsToolAvailable { get; }
    Task UpdateControllerAsync(CancellationToken cancellationToken = default);
}
public interface IIRService { bool IsHardwareAvailable { get; } }

public interface IWallpaperService : IAsyncDisposable
{
    WallpaperSnapshot Current { get; }
    event EventHandler<WallpaperSnapshot>? StatusChanged;
    void Start();
    void ApplyConfiguration();
    Task RefreshAsync(CancellationToken cancellationToken = default);
    Task ShowNextAsync(CancellationToken cancellationToken = default);
}

public interface ILoggingService
{
    void Information(string eventName, string message);
    void Warning(string eventName, string message);
    void Error(string eventName, Exception exception, string message);
}

public interface IUsageEventStore
{
    Task AppendAsync(UsageEvent usageEvent, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UsageEvent>> ReadAsync(UsageReportRequest request, CancellationToken cancellationToken = default);
}

public interface IUsageReportService
{
    Task<UsageReportSummary> SummarizeAsync(UsageReportRequest request, CancellationToken cancellationToken = default);
    Task ExportAsync(UsageReportRequest request, string destinationPath, UsageReportFormat format,
        CancellationToken cancellationToken = default);
}

public interface IResidentPlatformClient : IAsyncDisposable
{
    bool IsPaired { get; }
    bool IsConnected { get; }
    event EventHandler<RemoteCommandEnvelope>? CommandReceived;
    event EventHandler<SharedPhotoAsset>? SharedPhotoChanged;
    Task StartAsync(CancellationToken cancellationToken = default);
    Task StopAsync(CancellationToken cancellationToken = default);
    Task PublishUsageAsync(UsageEvent usageEvent, CancellationToken cancellationToken = default);
}

public interface IRealtimeCallService
{
    RealtimeCallSnapshot Current { get; }
    event EventHandler<RealtimeCallSnapshot>? StatusChanged;
    Task StartAsync(string contactId, CancellationToken cancellationToken = default);
    Task AnswerAsync(CancellationToken cancellationToken = default);
    Task RejectAsync(CancellationToken cancellationToken = default);
    Task EndAsync(CancellationToken cancellationToken = default);
}

public interface ITvRemoteConnector
{
    Task<IReadOnlyList<TvRemoteOperation>> GetOperationsAsync(CancellationToken cancellationToken = default);
    Task SendAsync(string operationKey, CancellationToken cancellationToken = default);
}

public interface INewsletterConnector
{
    Task<NewsletterSnapshot> GetCurrentAsync(CancellationToken cancellationToken = default);
    Task RequestRefreshAsync(CancellationToken cancellationToken = default);
    Task RequestPrintAsync(CancellationToken cancellationToken = default);
}
