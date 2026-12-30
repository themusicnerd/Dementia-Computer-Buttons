using System.IO;
using System.Text.Json;
using System.Windows.Threading;
using DementiaComputerButtons.Core.Abstractions;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace DementiaComputerButtons.Infrastructure;

public sealed record CallCamera(string Id, string Name);

public sealed class WebRtcRoomService(IConfigurationService configuration, ILoggingService logging)
{
    private const string Page = "https://family-call.example/index.html";
    private CoreWebView2? _core;
    private DispatcherTimer? _timeout;
    private DispatcherTimer? _retry;
    private bool _configuring;
    private FamilyRoomAccess? _pairedAccess;
    private bool _ready;
    private (string Url, string Token, bool Recording, bool AutoRecord, bool FamilyMode, string Person)? _connection;
    public string IncomingCallerName { get; private set; } = "Family";
    private string? _recordingId;
    private string? _recordingPath;
    private long _recordedBytes;

    public WebView2 View { get; } = new();
    public event EventHandler<string>? StateChanged;
    public event EventHandler<IReadOnlyList<CallCamera>>? CamerasChanged;
    public event EventHandler<string>? CameraStatusChanged;
    public string ConnectedIdentity { get; private set; } = string.Empty;
    public string? LastCallError { get; private set; }

    public Task RefreshCamerasAsync() => View.Dispatcher.InvokeAsync(() =>
    {
        if (_core is null)
        {
            CameraStatusChanged?.Invoke(this, "Enable and connect family calling, then refresh cameras.");
            return;
        }
        Post(new { action = "cameras" });
    }).Task;

    public async Task ConfigureAsync()
    {
        if (!View.Dispatcher.CheckAccess())
        {
            await View.Dispatcher.InvokeAsync(ConfigureAsync).Task.Unwrap();
            return;
        }

        if (_configuring) return;
        _configuring = true;
        var stage = "configuration";
        try
        {
            var settings = configuration.Current.ResidentPlatform;
            if (!settings.WebRtcCallingEnabled)
            {
                _ready = false;
                _retry?.Stop();
                _connection = null;
                _timeout?.Stop();
                _core?.Navigate("about:blank");
                StateChanged?.Invoke(this, "offline");
                return;
            }
            var paired = FamilyCallPairing.IsPaired;
            if (!paired && (!Uri.TryCreate(settings.WebRtcServerUrl, UriKind.Absolute, out var uri) ||
                uri.Scheme != "wss" || string.IsNullOrWhiteSpace(settings.WebRtcRoomToken)))
                throw new InvalidOperationException("Family calling requires a WSS server and room token.");
            var requested = (settings.WebRtcServerUrl, paired ? "" : settings.WebRtcRoomToken, settings.WebRtcRecordingEnabled,
                settings.WebRtcAutoRecord, settings.WebRtcFamilyMode, settings.LocalPersonName);
            if (_ready && _connection == requested) return;
            _ready = false;
            _retry?.Stop();
            _timeout?.Stop();
            _connection = requested;
            stage = "token request";
            _pairedAccess = paired ? await FamilyCallPairing.RenewAsync() : null;

            stage = "call view initialization";
            if (_core is null)
            {
                var hostWindow = System.Windows.Window.GetWindow(View);
                var content = View.Parent as System.Windows.Controls.ContentControl;
                var visibility = content?.Visibility;
                var restoreHost = hostWindow is { IsVisible: false };
                var opacity = hostWindow?.Opacity ?? 1;
                var activate = hostWindow?.ShowActivated ?? true;
                var windowState = hostWindow?.WindowState ?? System.Windows.WindowState.Normal;
                var profile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "DementiaComputerButtons", "family-call-browser");
                var options = new CoreWebView2EnvironmentOptions("--autoplay-policy=no-user-gesture-required");
                try
                {
                    if (content is not null) content.Visibility = System.Windows.Visibility.Visible;
                    if (restoreHost && hostWindow is not null)
                    {
                        hostWindow.Opacity = 0;
                        hostWindow.WindowState = System.Windows.WindowState.Normal;
                        hostWindow.ShowActivated = false;
                        hostWindow.Show();
                    }
                    await View.EnsureCoreWebView2Async(await CoreWebView2Environment.CreateAsync(userDataFolder: profile, options: options));
                }
                finally
                {
                    if (content is not null && visibility.HasValue) content.Visibility = visibility.Value;
                    if (restoreHost && hostWindow is not null)
                    {
                        hostWindow.Hide();
                        hostWindow.Opacity = opacity;
                        hostWindow.ShowActivated = activate;
                        hostWindow.WindowState = windowState;
                    }
                }
                _core = View.CoreWebView2;
                _core.SetVirtualHostNameToFolderMapping("family-call.example",
                    Path.Combine(AppContext.BaseDirectory, "WebRtc"), CoreWebView2HostResourceAccessKind.Deny);
                _core.NavigationStarting += (_, args) => args.Cancel = args.Uri is not (Page or "about:blank");
                _core.NewWindowRequested += (_, args) => args.Handled = true;
                _core.Settings.AreDefaultContextMenusEnabled = false;
                _core.Settings.AreDevToolsEnabled = false;
                _core.PermissionRequested += (_, args) => args.State =
                    Uri.TryCreate(args.Uri, UriKind.Absolute, out var origin) &&
                    origin.Scheme == "https" && origin.Host == "family-call.example" &&
                    args.PermissionKind is CoreWebView2PermissionKind.Microphone or CoreWebView2PermissionKind.Camera
                        ? CoreWebView2PermissionState.Allow : CoreWebView2PermissionState.Deny;
                _core.WebMessageReceived += (_, args) =>
                {
                    if (args.Source == Page) ReceiveMessage(args.WebMessageAsJson);
                };
                _core.ProcessFailed += (_, _) => Receive("failed");
            }
            _core.Navigate(Page);
        }
        catch (Exception exception)
        {
            logging.Warning("family_call_setup_failed", $"{stage}: {exception.GetType().Name} ({exception.HResult:X8})");
            if (stage == "call view initialization")
                logging.Warning("family_call_view_error", exception.Message);
            Receive("failed");
        }
        finally { _configuring = false; }
    }

    private void Receive(string state)
    {
        if (state == "loaded")
        {
            var settings = configuration.Current.ResidentPlatform;
            if (settings.WebRtcCallingEnabled)
                Post(new { action = "connect", url = _pairedAccess?.ServerUrl ?? settings.WebRtcServerUrl,
                    token = _pairedAccess?.ParticipantToken ?? settings.WebRtcRoomToken,
                    recordingEnabled = settings.WebRtcRecordingEnabled, autoRecord = settings.WebRtcAutoRecord,
                    familyMode = settings.WebRtcFamilyMode, personName = settings.LocalPersonName,
                    cameraId = settings.WebRtcCameraId, speechProcessing = settings.WebRtcSpeechProcessing,
                    hdVideo = settings.WebRtcHdVideo });
            return;
        }

        if (state == "ready")
        {
            _ready = true;
            _retry?.Stop();
            logging.Information("family_room_ready", FamilyCallPairing.IsPaired ? "paired" : "manual token");
            Post(new { action = "cameras" });
        }
        if (state is "offline" or "failed") _ready = false;
        if (state is "offline" or "failed") _recordingId = _recordingPath = null;
        if (state is "connected" or "offline" or "failed" or "ended") _timeout?.Stop();
        StateChanged?.Invoke(this, state);
        if (state is "offline" or "failed" && configuration.Current.ResidentPlatform.WebRtcCallingEnabled &&
            FamilyCallPairing.IsPaired)
        {
            _retry ??= new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
            _retry.Tick -= RetryConnection;
            _retry.Tick += RetryConnection;
            _retry.Start();
        }
    }

    private async void RetryConnection(object? sender, EventArgs args)
    {
        _retry?.Stop();
        await ConfigureAsync();
    }

    public async Task<(string Url, string? Name, bool FamilyMode)> PairAsync(string link)
    {
        var access = await FamilyCallPairing.PairAsync(link.Trim());
        _connection = null;
        return (access.ServerUrl, access.Name, access.Identity is not ("les" or "resident"));
    }

    public Task StartAsync(bool invite, string? identity = null) => View.Dispatcher.InvokeAsync(() =>
    {
        if (!_ready) throw new InvalidOperationException("The family call room is offline.");
        Post(new { action = invite ? "invite" : "start", identity,
            cameraId = configuration.Current.ResidentPlatform.WebRtcCameraId,
            speechProcessing = configuration.Current.ResidentPlatform.WebRtcSpeechProcessing,
            hdVideo = configuration.Current.ResidentPlatform.WebRtcHdVideo });
        _timeout ??= CreateTimeout();
        _timeout.Stop();
        _timeout.Start();
    }).Task;

    public Task StopAsync() => View.Dispatcher.InvokeAsync(() =>
    {
        _timeout?.Stop();
        if (_ready) Post(new { action = "stop" });
    }).Task;

    private DispatcherTimer CreateTimeout()
    {
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(45) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            Post(new { action = "stop" });
            StateChanged?.Invoke(this, "ended");
        };
        return timer;
    }

    private void Post(object command) => _core?.PostWebMessageAsJson(JsonSerializer.Serialize(command));

    public static string HistoryFolder => Path.Combine(Environment.GetFolderPath(
        Environment.SpecialFolder.LocalApplicationData), "DementiaComputerButtons", "Call history");

    private void ReceiveMessage(string json)
    {
        using var document = JsonDocument.Parse(json);
        var message = document.RootElement;
        if (message.ValueKind == JsonValueKind.Object && message.TryGetProperty("kind", out var cameraKind))
        {
            if (cameraKind.GetString() == "identity")
            {
                ConnectedIdentity = message.GetProperty("identity").GetString() ?? string.Empty;
                StateChanged?.Invoke(this, "identity");
                return;
            }
            if (cameraKind.GetString() == "call-error")
            {
                LastCallError = message.GetProperty("message").GetString();
                StateChanged?.Invoke(this, "call-error");
                return;
            }
            if (cameraKind.GetString() == "cameras")
            {
                var cameras = message.GetProperty("devices").EnumerateArray()
                    .Select(device => new CallCamera(device.GetProperty("id").GetString() ?? "",
                        device.GetProperty("name").GetString() ?? "Camera")).ToArray();
                CamerasChanged?.Invoke(this, cameras);
                CameraStatusChanged?.Invoke(this, cameras.Length == 0 ? "No cameras detected." : "Choose a camera and save settings.");
                return;
            }
            if (cameraKind.GetString() == "camera-error")
            {
                CameraStatusChanged?.Invoke(this, "Camera unavailable. Reconnect it or choose another camera.");
                return;
            }
        }
        if (message.ValueKind == JsonValueKind.String)
        {
            Receive(message.GetString()!);
            return;
        }
        if (message.ValueKind == JsonValueKind.Object && message.TryGetProperty("kind", out var type) &&
            type.GetString() == "incoming")
        {
            var name = SingleLine(message.GetProperty("name").GetString() ?? "", 80).Trim();
            IncomingCallerName = name.Length == 0 ? "Family" : name;
            Receive("incoming");
            return;
        }
        if (message.ValueKind != JsonValueKind.Object ||
            !configuration.Current.ResidentPlatform.WebRtcRecordingEnabled) return;

        try
        {
            var kind = message.GetProperty("kind").GetString();
            if (kind == "transcript" && _recordingPath is not null)
            {
                var speaker = SingleLine(message.GetProperty("speaker").GetString() ?? "", 150);
                var text = SingleLine(message.GetProperty("text").GetString() ?? "", 5000);
                File.AppendAllText(_recordingPath + ".txt", $"[{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss zzz}] {speaker}: {text}{Environment.NewLine}");
                return;
            }
            var id = message.GetProperty("id").GetString();
            if (kind == "recording-start" && _recordingId is null && Guid.TryParse(id, out var recording))
            {
                Directory.CreateDirectory(HistoryFolder);
                _recordingPath = Path.Combine(HistoryFolder, $"{DateTime.Now:yyyy-MM-dd HH-mm-ss} {recording:N}");
                _recordingId = id;
                _recordedBytes = 0;
            }
            else if (_recordingId is not null && id == _recordingId && _recordingPath is not null)
            {
                if (kind == "recording-end") _recordingId = _recordingPath = null;
                else if (kind == "audio")
                {
                    var data = message.GetProperty("data").GetString() ?? "";
                    if (data.Length > 1_000_000 || _recordedBytes > 250_000_000)
                        throw new InvalidDataException("Call recording size limit reached.");
                    var bytes = Convert.FromBase64String(data);
                    using var file = File.Open(_recordingPath + ".webm", FileMode.Append, FileAccess.Write, FileShare.Read);
                    file.Write(bytes);
                    _recordedBytes += bytes.Length;
                }
            }
        }
        catch (Exception exception)
        {
            _recordingId = _recordingPath = null;
            Post(new { action = "recording-error" });
            logging.Error("family_call_recording_failed", exception, "The local call recording could not be saved");
        }
    }

    private static string SingleLine(string value, int limit) =>
        value[..Math.Min(value.Length, limit)].Replace('\r', ' ').Replace('\n', ' ');
}
