using DementiaComputerButtons.Core.Services;

namespace DementiaComputerButtons.Tests;

public sealed class ConfigurationServiceTests
{
    [Fact]
    public async Task FloatingPanelSettingsSurviveExportAndImport()
    {
        var path = Path.Combine(Path.GetTempPath(), $"dcb-floating-{Guid.NewGuid():N}.json");
        var exported = path + ".export.json";
        try
        {
            var service = new ConfigurationService(path, new TestLog());
            Assert.False(service.Current.FloatingCallPanel.Enabled);
            service.Current.FloatingCallPanel = new()
            {
                Enabled = true, ShowPhoneCalls = false, ShowVideoCalls = true,
                VideoMethod = "Zoom", Left = -100, Top = 60
            };
            await service.ExportAsync(exported);
            var imported = new ConfigurationService(path, new TestLog());
            await imported.ImportAsync(exported);
            Assert.True(imported.Current.FloatingCallPanel.Enabled);
            Assert.False(imported.Current.FloatingCallPanel.ShowPhoneCalls);
            Assert.True(imported.Current.FloatingCallPanel.ShowVideoCalls);
            Assert.Equal("Zoom", imported.Current.FloatingCallPanel.VideoMethod);
            Assert.Equal(-100, imported.Current.FloatingCallPanel.Left);
            Assert.Equal(60, imported.Current.FloatingCallPanel.Top);
        }
        finally { File.Delete(path); File.Delete(exported); }
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"floatingCallPanel\":null}")]
    [InlineData("{\"floatingCallPanel\":{\"videoMethod\":\"invalid\"}}")]
    public async Task MissingOrInvalidFloatingPanelSettingsUseSafeDefaults(string json)
    {
        var path = Path.Combine(Path.GetTempPath(), $"dcb-floating-{Guid.NewGuid():N}.json");
        try
        {
            await File.WriteAllTextAsync(path, json);
            var service = new ConfigurationService(path, new TestLog());
            await service.LoadAsync();
            Assert.False(service.Current.FloatingCallPanel.Enabled);
            Assert.Equal("WebRTC", service.Current.FloatingCallPanel.VideoMethod);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public async Task LoadsAndValidatesConfiguration()
    {
        var path = Path.Combine(Path.GetTempPath(), $"dcb-{Guid.NewGuid():N}.json");
        try
        {
            await File.WriteAllTextAsync(path, """{"volumeStepPercent":9,"controller":{"baudRate":9600,"protocol":"OLD"}}""");
            var service = new ConfigurationService(path, new TestLog());
            await service.LoadAsync();
            Assert.Equal(9, service.Current.VolumeStepPercent);
            Assert.Equal(115200, service.Current.Controller.BaudRate);
            Assert.Equal("DCB/1", service.Current.Controller.Protocol);
            Assert.Equal(0, service.Current.Wallpaper.TopOffsetPixels);
            Assert.Equal(12, service.Current.Wallpaper.RightOffsetPixels);
            Assert.Equal(60, service.Current.Wallpaper.BottomOffsetPixels);
            Assert.Equal(20, service.Current.Wallpaper.CaptionLeftOffsetPixels);
            Assert.Equal(2, service.Warnings.Count);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public async Task InvalidJsonFallsBackWithoutThrowing()
    {
        var path = Path.Combine(Path.GetTempPath(), $"dcb-{Guid.NewGuid():N}.json");
        try
        {
            await File.WriteAllTextAsync(path, "not-json");
            var service = new ConfigurationService(path, new TestLog());
            await service.LoadAsync();
            Assert.Equal(5, service.Current.VolumeStepPercent);
            Assert.NotEmpty(service.Warnings);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public async Task SavesContentChoicesForNextStartup()
    {
        var path = Path.Combine(Path.GetTempPath(), $"dcb-{Guid.NewGuid():N}.json");
        try
        {
            var service = new ConfigurationService(path, new TestLog());
            service.Current.Content.YouTubeUrl = "https://www.youtube.com/watch?v=example";
            service.Current.Content.VideoPath = @"C:\Videos\family.mp4";
            service.Current.Content.StopVideoOnHome = false;
            service.Current.Calls.QuietHours.Enabled = true;
            service.Current.Calls.QuietHours.From = "21:30";
            service.Current.Calls.QuietHours.Until = "07:15";
            service.Current.Startup.StartWithWindows = true;
            service.Current.Updates.CheckAutomatically = false;
            service.Current.ApplianceMode.ProtectSession = true;
            await service.SaveAsync();

            var reloaded = new ConfigurationService(path, new TestLog());
            await reloaded.LoadAsync();
            Assert.Equal(service.Current.Content.YouTubeUrl, reloaded.Current.Content.YouTubeUrl);
            Assert.Equal(service.Current.Content.VideoPath, reloaded.Current.Content.VideoPath);
            Assert.False(reloaded.Current.Content.StopVideoOnHome);
            Assert.True(reloaded.Current.Calls.QuietHours.Enabled);
            Assert.Equal("21:30", reloaded.Current.Calls.QuietHours.From);
            Assert.Equal("07:15", reloaded.Current.Calls.QuietHours.Until);
            Assert.True(reloaded.Current.Startup.StartWithWindows);
            Assert.False(reloaded.Current.Updates.CheckAutomatically);
            Assert.True(reloaded.Current.ApplianceMode.ProtectSession);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public async Task ExportsAndImportsPortableJsonSettings()
    {
        var activePath = Path.Combine(Path.GetTempPath(), $"dcb-active-{Guid.NewGuid():N}.json");
        var exportPath = Path.Combine(Path.GetTempPath(), $"dcb-export-{Guid.NewGuid():N}.json");
        try
        {
            var service = new ConfigurationService(activePath, new TestLog());
            service.Current.Content.YouTubeUrl = "https://example.test/tv";
            service.Current.Calls.Adrian.DisplayName = "Alex";
            await service.ExportAsync(exportPath);

            service.Current.Content.YouTubeUrl = "changed";
            await service.ImportAsync(exportPath);

            Assert.Equal("https://example.test/tv", service.Current.Content.YouTubeUrl);
            Assert.Equal("Alex", service.Current.Calls.Adrian.DisplayName);
            Assert.Equal("BLACKOUT", service.Current.LongPressButtonMappings["PANEL_7"]);
            Assert.True(File.Exists(activePath));
        }
        finally
        {
            File.Delete(activePath);
            File.Delete(exportPath);
        }
    }

    [Fact]
    public async Task InvalidImportDoesNotReplaceCurrentSettings()
    {
        var activePath = Path.Combine(Path.GetTempPath(), $"dcb-active-{Guid.NewGuid():N}.json");
        var importPath = Path.Combine(Path.GetTempPath(), $"dcb-invalid-{Guid.NewGuid():N}.json");
        try
        {
            var service = new ConfigurationService(activePath, new TestLog());
            service.Current.Content.YouTubeUrl = "keep-this";
            await File.WriteAllTextAsync(importPath, "not-json");

            await Assert.ThrowsAsync<InvalidDataException>(() => service.ImportAsync(importPath));

            Assert.Equal("keep-this", service.Current.Content.YouTubeUrl);
        }
        finally
        {
            File.Delete(activePath);
            File.Delete(importPath);
        }
    }

    [Fact]
    public async Task LegacySettingsGainStopLongPressBlackoutMapping()
    {
        var path = Path.Combine(Path.GetTempPath(), $"dcb-legacy-{Guid.NewGuid():N}.json");
        try
        {
            await File.WriteAllTextAsync(path, """{"longPressButtonMappings":{"PANEL_5":"OPEN_SPOTIFY"}}""");
            var service = new ConfigurationService(path, new TestLog());

            await service.LoadAsync();

            Assert.Equal("BLACKOUT", service.Current.LongPressButtonMappings["PANEL_7"]);
            Assert.Equal("CALL_ADRIAN_ZOOM", service.Current.LongPressButtonMappings["PANEL_3"]);
            Assert.Equal("CALL_YVONNE_ZOOM", service.Current.LongPressButtonMappings["PANEL_4"]);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public async Task SavesSeparateZoomTargetsForBothContacts()
    {
        var path = Path.Combine(Path.GetTempPath(), $"dcb-zoom-{Guid.NewGuid():N}.json");
        try
        {
            var service = new ConfigurationService(path, new TestLog());
            service.Current.Calls.Adrian.ZoomTarget = "https://zoom.us/j/111";
            service.Current.Calls.Yvonne.ZoomTarget = "https://zoom.us/j/222";
            await service.SaveAsync();

            var reloaded = new ConfigurationService(path, new TestLog());
            await reloaded.LoadAsync();

            Assert.Equal("https://zoom.us/j/111", reloaded.Current.Calls.Adrian.ZoomTarget);
            Assert.Equal("https://zoom.us/j/222", reloaded.Current.Calls.Yvonne.ZoomTarget);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public async Task SavesBlackoutClockPreferences()
    {
        var path = Path.Combine(Path.GetTempPath(), $"dcb-clock-{Guid.NewGuid():N}.json");
        try
        {
            var service = new ConfigurationService(path, new TestLog());
            service.Current.DisplaySchedule.ShowClock = true;
            service.Current.DisplaySchedule.ClockStyle = "Analogue";
            service.Current.DisplaySchedule.Use24HourClock = true;
            service.Current.DisplaySchedule.DateFormat = "dddd, dd/MM/yyyy";
            service.Current.DisplaySchedule.ClockColor = "#44AAFF";
            service.Current.DisplaySchedule.ClockBrightnessPercent = 40;
            service.Current.DisplaySchedule.WakePromptText = "PRESS A BUTTON TO BEGIN";
            await service.SaveAsync();

            var reloaded = new ConfigurationService(path, new TestLog());
            await reloaded.LoadAsync();

            Assert.Equal("Analogue", reloaded.Current.DisplaySchedule.ClockStyle);
            Assert.True(reloaded.Current.DisplaySchedule.Use24HourClock);
            Assert.Equal("dddd, dd/MM/yyyy", reloaded.Current.DisplaySchedule.DateFormat);
            Assert.Equal("#44AAFF", reloaded.Current.DisplaySchedule.ClockColor);
            Assert.Equal(40, reloaded.Current.DisplaySchedule.ClockBrightnessPercent);
            Assert.Equal("PRESS A BUTTON TO BEGIN", reloaded.Current.DisplaySchedule.WakePromptText);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public async Task SavesGoogleDriveWallpaperPreferences()
    {
        var path = Path.Combine(Path.GetTempPath(), $"dcb-wallpaper-{Guid.NewGuid():N}.json");
        try
        {
            var service = new ConfigurationService(path, new TestLog());
            service.Current.Wallpaper.Enabled = true;
            service.Current.Wallpaper.SourceType = "LocalFolder";
            service.Current.Wallpaper.SourceFolder = @"G:\My Drive\Dad Wallpaper Photos";
            service.Current.Wallpaper.RotationMinutes = 7;
            service.Current.Wallpaper.IncludeSubfolders = false;
            service.Current.Wallpaper.ShowLocation = false;
            service.Current.Wallpaper.DateFormat = "dd/MM/yyyy";
            service.Current.Wallpaper.TimeFormat = "HH:mm";
            service.Current.Wallpaper.TopOffsetPixels = 12;
            service.Current.Wallpaper.RightOffsetPixels = 18;
            service.Current.Wallpaper.BottomOffsetPixels = 30;
            service.Current.Wallpaper.CaptionLeftOffsetPixels = 9;
            await service.SaveAsync();

            var reloaded = new ConfigurationService(path, new TestLog());
            await reloaded.LoadAsync();

            Assert.True(reloaded.Current.Wallpaper.Enabled);
            Assert.Equal("LocalFolder", reloaded.Current.Wallpaper.SourceType);
            Assert.Equal(@"G:\My Drive\Dad Wallpaper Photos", reloaded.Current.Wallpaper.SourceFolder);
            Assert.Equal(7, reloaded.Current.Wallpaper.RotationMinutes);
            Assert.False(reloaded.Current.Wallpaper.IncludeSubfolders);
            Assert.False(reloaded.Current.Wallpaper.ShowLocation);
            Assert.Equal("dd/MM/yyyy", reloaded.Current.Wallpaper.DateFormat);
            Assert.Equal("HH:mm", reloaded.Current.Wallpaper.TimeFormat);
            Assert.Equal(12, reloaded.Current.Wallpaper.TopOffsetPixels);
            Assert.Equal(18, reloaded.Current.Wallpaper.RightOffsetPixels);
            Assert.Equal(30, reloaded.Current.Wallpaper.BottomOffsetPixels);
            Assert.Equal(9, reloaded.Current.Wallpaper.CaptionLeftOffsetPixels);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public async Task SavesGooglePhotosWallpaperPreferences()
    {
        var path = Path.Combine(Path.GetTempPath(), $"dcb-google-photos-{Guid.NewGuid():N}.json");
        try
        {
            var service = new ConfigurationService(path, new TestLog());
            service.Current.Wallpaper.Enabled = true;
            service.Current.Wallpaper.SourceType = "GooglePhotos";
            service.Current.Wallpaper.GooglePhotosAlbumUrl = "https://photos.app.goo.gl/example";
            service.Current.Wallpaper.RotationMinutes = 10;
            await service.SaveAsync();

            var reloaded = new ConfigurationService(path, new TestLog());
            await reloaded.LoadAsync();

            Assert.True(reloaded.Current.Wallpaper.Enabled);
            Assert.Equal("GooglePhotos", reloaded.Current.Wallpaper.SourceType);
            Assert.Equal("https://photos.app.goo.gl/example", reloaded.Current.Wallpaper.GooglePhotosAlbumUrl);
            Assert.Equal(15, reloaded.Current.Wallpaper.RotationMinutes);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public async Task SavesCalendarAndAuthenticatedTouchPanelSettings()
    {
        var path = Path.Combine(Path.GetTempPath(), $"dcb-calendar-{Guid.NewGuid():N}.json");
        try
        {
            var service = new ConfigurationService(path, new TestLog());
            service.Current.Calendar.Enabled = true;
            service.Current.Calendar.ShowOnWallpaper = false;
            service.Current.Calendar.IcsUrl = "https://calendar.google.com/calendar/ical/private/basic.ics";
            service.Current.Calendar.RefreshMinutes = 10;
            service.Current.WebPanel.Enabled = true;
            service.Current.WebPanel.Port = 9876;
            service.Current.WebPanel.ButtonLabels["PANEL_5"] = "Family YouTube";
            service.Current.WebPanel.SwitchToHeadphonesLabel = "Use headphones";
            service.Current.WebPanel.SwitchToSpeakersLabel = "Use speakers";
            await service.SaveAsync();

            var reloaded = new ConfigurationService(path, new TestLog());
            await reloaded.LoadAsync();

            Assert.True(reloaded.Current.Calendar.Enabled);
            Assert.False(reloaded.Current.Calendar.ShowOnWallpaper);
            Assert.Equal(10, reloaded.Current.Calendar.RefreshMinutes);
            Assert.True(reloaded.Current.WebPanel.Enabled);
            Assert.Equal(9876, reloaded.Current.WebPanel.Port);
            Assert.Equal("Family YouTube", reloaded.Current.WebPanel.ButtonLabels["PANEL_5"]);
            Assert.Equal("Use headphones", reloaded.Current.WebPanel.SwitchToHeadphonesLabel);
            Assert.Equal("Use speakers", reloaded.Current.WebPanel.SwitchToSpeakersLabel);
            Assert.True(reloaded.Current.WebPanel.AccessToken.Length >= 32);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public async Task UnsafeCalendarAddressIsDisabled()
    {
        var path = Path.Combine(Path.GetTempPath(), $"dcb-calendar-http-{Guid.NewGuid():N}.json");
        try
        {
            await File.WriteAllTextAsync(path, """{"calendar":{"enabled":true,"icsUrl":"http://example.test/private.ics"}}""");
            var service = new ConfigurationService(path, new TestLog());
            await service.LoadAsync();

            Assert.False(service.Current.Calendar.Enabled);
            Assert.Contains(service.Warnings, warning => warning.Contains("HTTPS iCal", StringComparison.Ordinal));
        }
        finally { File.Delete(path); }
    }
}
