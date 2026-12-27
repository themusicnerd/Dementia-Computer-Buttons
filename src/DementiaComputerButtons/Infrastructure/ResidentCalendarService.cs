using DementiaComputerButtons.Core.Abstractions;
using DementiaComputerButtons.Core.Models;
using DementiaComputerButtons.Core.Services;
using System.IO;
using System.Net.Http;

namespace DementiaComputerButtons.Infrastructure;

public sealed class ResidentCalendarService : IResidentCalendarService
{
    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(20) };
    private readonly IConfigurationService _configuration;
    private readonly ILoggingService _logging;
    private readonly string _cachePath;
    private CancellationTokenSource? _cancellation;
    private Task? _loop;

    public ResidentCalendarService(IConfigurationService configuration, ILoggingService logging)
    {
        _configuration = configuration;
        _logging = logging;
        _cachePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "DementiaComputerButtons", "calendar.ics");
    }

    public ResidentCalendarSnapshot Current { get; private set; } = ResidentCalendarSnapshot.Empty;
    public event EventHandler<ResidentCalendarSnapshot>? Changed;

    public void Start()
    {
        if (_loop is not null) return;
        _cancellation = new CancellationTokenSource();
        _loop = RunAsync(_cancellation.Token);
    }

    public async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        var settings = _configuration.Current.Calendar;
        if (!settings.Enabled || string.IsNullOrWhiteSpace(settings.IcsUrl))
        {
            Publish(ResidentCalendarSnapshot.Empty);
            return;
        }

        string content;
        try
        {
            using var response = await Client.GetAsync(settings.IcsUrl, cancellationToken).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            content = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            if (content.Length > 5_000_000) throw new InvalidDataException("Calendar response is too large.");
            Directory.CreateDirectory(Path.GetDirectoryName(_cachePath)!);
            await File.WriteAllTextAsync(_cachePath, content, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException or TaskCanceledException)
        {
            _logging.Warning("calendar_download_failed", exception.Message);
            if (!File.Exists(_cachePath))
            {
                Publish(Current with { Error = "Calendar is temporarily unavailable." });
                return;
            }
            content = await File.ReadAllTextAsync(_cachePath, cancellationToken).ConfigureAwait(false);
        }

        try
        {
            var snapshot = GoogleCalendarIcsParser.Parse(content, DateTime.Today);
            Publish(snapshot);
            _logging.Information("calendar_refreshed", $"events={snapshot.Events.Count}");
        }
        catch (Exception exception)
        {
            _logging.Error("calendar_parse_failed", exception, exception.Message);
            Publish(Current with { Error = "Calendar data could not be read." });
        }
    }

    private async Task RunAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            await RefreshAsync(cancellationToken).ConfigureAwait(false);
            var minutes = Math.Clamp(_configuration.Current.Calendar.RefreshMinutes, 5, 1440);
            try { await Task.Delay(TimeSpan.FromMinutes(minutes), cancellationToken).ConfigureAwait(false); }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { break; }
        }
    }

    private void Publish(ResidentCalendarSnapshot snapshot)
    {
        Current = snapshot;
        Changed?.Invoke(this, snapshot);
    }

    public async ValueTask DisposeAsync()
    {
        if (_cancellation is null) return;
        _cancellation.Cancel();
        if (_loop is not null)
            try { await _loop.ConfigureAwait(false); }
            catch (OperationCanceledException) { }
        _cancellation.Dispose();
    }
}
