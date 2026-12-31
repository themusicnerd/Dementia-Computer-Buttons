using System.Text.Json;
using DementiaComputerButtons.Core.Abstractions;
using DementiaComputerButtons.Core.Models;

namespace DementiaComputerButtons.Core.Services;

public sealed class ConfigurationService(string path, ILoggingService logging) : IConfigurationService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true, WriteIndented = true };
    private readonly List<string> _warnings = [];
    public AppConfiguration Current { get; private set; } = new();
    public IReadOnlyList<string> Warnings => _warnings;

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        _warnings.Clear();
        if (!File.Exists(path))
        {
            _warnings.Add($"Configuration file not found: {path}; safe defaults are active.");
            logging.Warning("configuration_missing", _warnings[0]);
            return;
        }

        try
        {
            await using var stream = File.OpenRead(path);
            var loaded = await JsonSerializer.DeserializeAsync<AppConfiguration>(stream, JsonOptions, cancellationToken);
            Current = loaded ?? new AppConfiguration();
            Validate(Current);
            logging.Information("configuration_loaded", path);
        }
        catch (Exception exception) when (exception is IOException or JsonException or UnauthorizedAccessException)
        {
            Current = new AppConfiguration();
            _warnings.Add($"Invalid configuration; safe defaults are active: {exception.Message}");
            logging.Error("configuration_invalid", exception, _warnings[0]);
        }
    }

    public async Task SaveAsync(CancellationToken cancellationToken = default)
    {
        Validate(Current);
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
        var temporary = path + ".tmp";
        await WriteConfigurationAsync(temporary, Current, cancellationToken);
        File.Move(temporary, path, true);
        logging.Information("configuration_saved", path);
    }

    public async Task ExportAsync(string destinationPath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationPath);
        Validate(Current);
        var fullDestination = Path.GetFullPath(destinationPath);
        var directory = Path.GetDirectoryName(fullDestination);
        if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
        var temporary = fullDestination + ".tmp";
        await WriteConfigurationAsync(temporary, Current, cancellationToken);
        File.Move(temporary, fullDestination, true);
        logging.Information("configuration_exported", fullDestination);
    }

    public async Task ImportAsync(string sourcePath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourcePath);
        var fullSource = Path.GetFullPath(sourcePath);
        AppConfiguration imported;
        try
        {
            await using var stream = File.OpenRead(fullSource);
            imported = await JsonSerializer.DeserializeAsync<AppConfiguration>(stream, JsonOptions, cancellationToken)
                ?? throw new JsonException("The settings file did not contain a configuration object.");
        }
        catch (Exception exception) when (exception is IOException or JsonException or UnauthorizedAccessException)
        {
            logging.Error("configuration_import_failed", exception, fullSource);
            throw new InvalidDataException($"The selected settings file is not valid: {exception.Message}", exception);
        }

        _warnings.Clear();
        Validate(imported);
        Current = imported;
        await SaveAsync(cancellationToken);
        logging.Information("configuration_imported", fullSource);
    }

    private static async Task WriteConfigurationAsync(string destination, AppConfiguration configuration, CancellationToken cancellationToken)
    {
        await using var stream = new FileStream(destination, FileMode.Create, FileAccess.Write, FileShare.None);
        await JsonSerializer.SerializeAsync(stream, configuration, JsonOptions, cancellationToken);
    }

    private void Validate(AppConfiguration configuration)
    {
        configuration.Controller ??= new ControllerConfiguration();
        configuration.ButtonMappings = configuration.ButtonMappings is null
            ? new(StringComparer.OrdinalIgnoreCase)
            : new(configuration.ButtonMappings, StringComparer.OrdinalIgnoreCase);
        configuration.LongPressButtonMappings = configuration.LongPressButtonMappings is null
            ? new(StringComparer.OrdinalIgnoreCase)
            : new(configuration.LongPressButtonMappings, StringComparer.OrdinalIgnoreCase);
        configuration.LongPressButtonMappings.TryAdd("PANEL_7", "BLACKOUT");
        configuration.LongPressButtonMappings.TryAdd("PANEL_3", "CALL_ADRIAN_ZOOM");
        configuration.LongPressButtonMappings.TryAdd("PANEL_4", "CALL_YVONNE_ZOOM");
        configuration.Content ??= new ContentConfiguration();
        configuration.Calls ??= new CallsConfiguration();
        configuration.FloatingCallPanel ??= new FloatingCallPanelConfiguration();
        if (configuration.FloatingCallPanel.VideoMethod is not ("WebRTC" or "Zoom"))
            configuration.FloatingCallPanel.VideoMethod = "WebRTC";
        if (configuration.FloatingCallPanel.Left is { } left && !double.IsFinite(left)) configuration.FloatingCallPanel.Left = null;
        if (configuration.FloatingCallPanel.Top is { } top && !double.IsFinite(top)) configuration.FloatingCallPanel.Top = null;
        configuration.Calls.QuietHours ??= new CallQuietHoursConfiguration();
        configuration.Calls.Adrian ??= new ContactCallConfiguration { DisplayName = "Contact 1" };
        configuration.Calls.Yvonne ??= new ContactCallConfiguration { DisplayName = "Contact 2" };
        configuration.AudioRouting ??= new AudioRoutingConfiguration();
        configuration.Lighting ??= new LightingConfiguration();
        configuration.DisplaySchedule ??= new DisplayScheduleConfiguration();
        configuration.Wallpaper ??= new WallpaperConfiguration();
        configuration.Calendar ??= new CalendarConfiguration();
        configuration.WebPanel ??= new WebPanelConfiguration();
        configuration.Startup ??= new StartupConfiguration();
        configuration.ApplianceMode ??= new ApplianceModeConfiguration();
        configuration.Updates ??= new UpdateConfiguration();
        configuration.ResidentPlatform ??= new ResidentPlatformConfiguration();
        configuration.ResidentPlatform.AllowedCapabilities = configuration.ResidentPlatform.AllowedCapabilities is null
            ? new(StringComparer.OrdinalIgnoreCase)
            : new(configuration.ResidentPlatform.AllowedCapabilities, StringComparer.OrdinalIgnoreCase);
        foreach (var capability in new[] { ResidentCapabilities.ConsoleButtons, ResidentCapabilities.Calling,
                     ResidentCapabilities.TvRemote, ResidentCapabilities.Newsletter, ResidentCapabilities.UsageReports })
            configuration.ResidentPlatform.AllowedCapabilities.TryAdd(capability, false);
        configuration.IrCommands ??= new(StringComparer.OrdinalIgnoreCase);
        if (configuration.VolumeStepPercent is < 1 or > 25)
        {
            _warnings.Add("VolumeStepPercent must be 1..25; using 5.");
            configuration.VolumeStepPercent = 5;
        }
        if (configuration.Controller.BaudRate != 115200)
        {
            _warnings.Add("Only 115200 baud is supported; using 115200.");
            configuration.Controller.BaudRate = 115200;
        }
        if (!string.Equals(configuration.Controller.Protocol, "DCB/1", StringComparison.Ordinal))
        {
            _warnings.Add("Unsupported controller protocol; using DCB/1.");
            configuration.Controller.Protocol = "DCB/1";
        }
        if (configuration.Controller.LongPressMilliseconds is < 500 or > 10000)
        {
            _warnings.Add("Long-press time must be 500..10000 ms; using 1500.");
            configuration.Controller.LongPressMilliseconds = 1500;
        }
        if (string.IsNullOrWhiteSpace(configuration.Calls.Adrian.DisplayName)) configuration.Calls.Adrian.DisplayName = "Contact 1";
        if (string.IsNullOrWhiteSpace(configuration.Calls.Yvonne.DisplayName)) configuration.Calls.Yvonne.DisplayName = "Contact 2";
        configuration.Calls.Adrian.ZoomTarget ??= string.Empty;
        configuration.Calls.Yvonne.ZoomTarget ??= string.Empty;
        foreach (var contact in new[] { configuration.Calls.Adrian, configuration.Calls.Yvonne })
        {
            if (contact.HoldMethod is not ("Zoom" or "SIP" or "WebRTC")) contact.HoldMethod = "Zoom";
            contact.HoldSipTarget ??= string.Empty;
        }
        if (!TimeOnly.TryParseExact(configuration.Calls.QuietHours.From, "HH:mm", out _))
        {
            _warnings.Add("Call quiet-hours start is invalid; using 22:00.");
            configuration.Calls.QuietHours.From = "22:00";
        }
        if (!TimeOnly.TryParseExact(configuration.Calls.QuietHours.Until, "HH:mm", out _))
        {
            _warnings.Add("Call quiet-hours end is invalid; using 07:00.");
            configuration.Calls.QuietHours.Until = "07:00";
        }
        if (!TimeOnly.TryParseExact(configuration.DisplaySchedule.BlackoutFrom, "HH:mm", out _))
        {
            _warnings.Add("Display blackout time is invalid; using 22:00.");
            configuration.DisplaySchedule.BlackoutFrom = "22:00";
        }
        if (!TimeOnly.TryParseExact(configuration.DisplaySchedule.ResumeAt, "HH:mm", out _))
        {
            _warnings.Add("Display resume time is invalid; using 07:00.");
            configuration.DisplaySchedule.ResumeAt = "07:00";
        }
        if (configuration.DisplaySchedule.ClockStyle is not ("Digital" or "Analogue"))
        {
            _warnings.Add("Blackout clock style is invalid; using Digital.");
            configuration.DisplaySchedule.ClockStyle = "Digital";
        }
        try { _ = DateTime.Now.ToString(configuration.DisplaySchedule.DateFormat); }
        catch (FormatException)
        {
            _warnings.Add("Blackout date format is invalid; using Australian day/date format.");
            configuration.DisplaySchedule.DateFormat = "dddd, dd/MM/yyyy";
        }
        var colour = configuration.DisplaySchedule.ClockColor;
        if (colour is null || colour.Length != 7 || colour[0] != '#' ||
            !int.TryParse(colour.AsSpan(1), System.Globalization.NumberStyles.HexNumber, null, out _))
        {
            _warnings.Add("Blackout clock colour is invalid; using soft white.");
            configuration.DisplaySchedule.ClockColor = "#B8B8B8";
        }
        if (configuration.DisplaySchedule.ClockBrightnessPercent is < 1 or > 100)
        {
            _warnings.Add("Blackout clock brightness must be 1..100; using 65.");
            configuration.DisplaySchedule.ClockBrightnessPercent = 65;
        }
        if (configuration.Wallpaper.RotationMinutes is < 1 or > 1440)
        {
            _warnings.Add("Wallpaper rotation must be 1..1440 minutes; using 15.");
            configuration.Wallpaper.RotationMinutes = 15;
        }
        configuration.Calendar.IcsUrl ??= string.Empty;
        if (configuration.Calendar.RefreshMinutes is < 5 or > 1440)
        {
            _warnings.Add("Calendar refresh must be 5..1440 minutes; using 15.");
            configuration.Calendar.RefreshMinutes = 15;
        }
        if (configuration.Calendar.Enabled &&
            (!Uri.TryCreate(configuration.Calendar.IcsUrl, UriKind.Absolute, out var calendarUri) ||
             calendarUri.Scheme != Uri.UriSchemeHttps))
        {
            _warnings.Add("Google Calendar requires an HTTPS iCal address; calendar display was disabled.");
            configuration.Calendar.Enabled = false;
        }
        if (configuration.WebPanel.Port is < 1024 or > 65535)
        {
            _warnings.Add("Touch panel port must be 1024..65535; using 8765.");
            configuration.WebPanel.Port = 8765;
        }
        configuration.WebPanel.AccessToken ??= string.Empty;
        if (configuration.WebPanel.AccessToken.Length < 32)
            configuration.WebPanel.AccessToken = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(24));
        configuration.WebPanel.SwitchToHeadphonesLabel = NormalizePanelLabel(
            configuration.WebPanel.SwitchToHeadphonesLabel, "Headphones");
        configuration.WebPanel.SwitchToSpeakersLabel = NormalizePanelLabel(
            configuration.WebPanel.SwitchToSpeakersLabel, "Speakers");
        configuration.WebPanel.ButtonLabels = configuration.WebPanel.ButtonLabels is null
            ? new(StringComparer.OrdinalIgnoreCase)
            : new(configuration.WebPanel.ButtonLabels, StringComparer.OrdinalIgnoreCase);
        var defaultPanelLabels = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["PANEL_1"] = "Volume Down", ["PANEL_2"] = "Volume Up",
            ["PANEL_3"] = configuration.Calls.Adrian.DisplayName,
            ["PANEL_4"] = configuration.Calls.Yvonne.DisplayName,
            ["PANEL_5"] = "YouTube", ["PANEL_6"] = "Video",
            ["PANEL_7"] = "Stop", ["PANEL_8"] = "Headphones"
        };
        foreach (var pair in defaultPanelLabels)
        {
            if (!configuration.WebPanel.ButtonLabels.TryGetValue(pair.Key, out var label) || string.IsNullOrWhiteSpace(label))
                configuration.WebPanel.ButtonLabels[pair.Key] = pair.Value;
            else configuration.WebPanel.ButtonLabels[pair.Key] = label.Trim()[..Math.Min(label.Trim().Length, 40)];
        }
        configuration.ResidentPlatform.ServiceUrl ??= string.Empty;
        configuration.ResidentPlatform.WebRtcServerUrl ??= string.Empty;
        configuration.ResidentPlatform.WebRtcRoomToken ??= string.Empty;
        configuration.ResidentPlatform.WebRtcJoinPage ??= "https://meet.livekit.io/";
        configuration.ResidentPlatform.ResidentId ??= string.Empty;
        configuration.ResidentPlatform.DeviceId ??= string.Empty;
        if (configuration.ResidentPlatform.UsageRetentionDays is < 30 or > 3650)
        {
            _warnings.Add("Usage retention must be 30..3650 days; using 365.");
            configuration.ResidentPlatform.UsageRetentionDays = 365;
        }
        if (configuration.ResidentPlatform.Enabled &&
            (!Uri.TryCreate(configuration.ResidentPlatform.ServiceUrl, UriKind.Absolute, out var platformUri) ||
             platformUri.Scheme != Uri.UriSchemeHttps))
        {
            _warnings.Add("The resident platform requires an HTTPS service URL; integration was disabled.");
            configuration.ResidentPlatform.Enabled = false;
        }
        configuration.Wallpaper.SourceFolder ??= string.Empty;
        configuration.Wallpaper.GooglePhotosAlbumUrl ??= string.Empty;
        if (configuration.Wallpaper.SourceType is not ("LocalFolder" or "GooglePhotos"))
        {
            _warnings.Add("Wallpaper source type is invalid; using LocalFolder.");
            configuration.Wallpaper.SourceType = "LocalFolder";
        }
        if (configuration.Wallpaper.Enabled && configuration.Wallpaper.SourceType == "GooglePhotos")
        {
            try { GooglePhotosAlbumParser.ValidateAlbumUrl(configuration.Wallpaper.GooglePhotosAlbumUrl); }
            catch (ArgumentException)
            {
                _warnings.Add("Google Photos shared-album link is invalid; wallpaper rotation was disabled.");
                configuration.Wallpaper.Enabled = false;
            }
            if (configuration.Wallpaper.RotationMinutes < 15)
            {
                _warnings.Add("Google Photos check interval must be at least 15 minutes; using 15.");
                configuration.Wallpaper.RotationMinutes = 15;
            }
        }
        configuration.Wallpaper.DateFormat ??= "dd MMMM yyyy";
        configuration.Wallpaper.TimeFormat ??= "h:mm tt";
        if (configuration.Wallpaper.DateFormat == "dddd, dd MMMM yyyy  h:mm tt")
            configuration.Wallpaper.DateFormat = "dd MMMM yyyy";
        try { _ = DateTime.Now.ToString(configuration.Wallpaper.DateFormat); }
        catch (FormatException)
        {
            _warnings.Add("Wallpaper date format is invalid; using Australian date order.");
            configuration.Wallpaper.DateFormat = "dd MMMM yyyy";
        }
        try { _ = DateTime.Now.ToString(configuration.Wallpaper.TimeFormat); }
        catch (FormatException)
        {
            _warnings.Add("Wallpaper time format is invalid; using 12-hour time.");
            configuration.Wallpaper.TimeFormat = "h:mm tt";
        }
        configuration.Wallpaper.TopOffsetPixels = Math.Clamp(configuration.Wallpaper.TopOffsetPixels, 0, 300);
        configuration.Wallpaper.RightOffsetPixels = Math.Clamp(configuration.Wallpaper.RightOffsetPixels, 0, 300);
        configuration.Wallpaper.BottomOffsetPixels = Math.Clamp(configuration.Wallpaper.BottomOffsetPixels, 0, 300);
        configuration.Wallpaper.CaptionLeftOffsetPixels = Math.Clamp(configuration.Wallpaper.CaptionLeftOffsetPixels, 0, 300);
        configuration.DisplaySchedule.WakePromptText ??= string.Empty;
        if (configuration.DisplaySchedule.WakePromptText.Length > 80)
        {
            _warnings.Add("Blackout instruction text was shortened to 80 characters.");
            configuration.DisplaySchedule.WakePromptText = configuration.DisplaySchedule.WakePromptText[..80];
        }
    }

    private static string NormalizePanelLabel(string? value, string fallback)
    {
        var label = string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
        return label[..Math.Min(label.Length, 40)];
    }
}
