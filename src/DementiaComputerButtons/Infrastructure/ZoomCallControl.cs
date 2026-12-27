using System.Diagnostics;
using System.IO;
using System.Windows.Automation;
using DementiaComputerButtons.Core.Abstractions;
using DementiaComputerButtons.Core.Models;

namespace DementiaComputerButtons.Infrastructure;

public sealed class ZoomCallControl(ILoggingService logging) : IZoomCallControl
{
    private static readonly string[] AcceptNames =
        ["Accept", "Answer", "Accept Call", "Join", "Join Meeting", "Hold & Accept", "End & Accept", "End Meeting & Accept"];
    private static readonly string[] DeclineNames =
        ["Decline", "Reject", "Send to Voicemail", "Dismiss", "Not Now"];
    private static readonly string[] EndNames = ["Leave Meeting", "Leave", "End Call", "End"];

    public bool IsInstalled => FindZoomExecutable() is not null;

    public ZoomIncomingCall? FindIncomingCall()
    {
        try
        {
            foreach (var window in ZoomWindows())
            {
                if (FindButton(window, AcceptNames) is null || FindButton(window, DeclineNames) is null) continue;
                var title = SafeName(window);
                return new(ExtractDisplayName(title), title);
            }
        }
        catch (Exception exception) when (exception is ElementNotAvailableException or InvalidOperationException)
        {
            logging.Warning("zoom_incoming_detection_failed", exception.Message);
        }
        return null;
    }

    public Task<bool> AnswerIncomingAsync(CancellationToken cancellationToken = default) =>
        InvokeIncomingAsync(AcceptNames, "zoom_answer", cancellationToken);

    public Task<bool> RejectIncomingAsync(CancellationToken cancellationToken = default) =>
        InvokeIncomingAsync(DeclineNames, "zoom_reject", cancellationToken);

    public async Task<bool> EndActiveAsync(CancellationToken cancellationToken = default)
    {
        var invoked = await Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            foreach (var window in ZoomWindows())
            {
                var button = FindButton(window, EndNames);
                if (button is null || !Invoke(button)) continue;
                logging.Information("zoom_accessible_action", $"action=end; window={SafeName(window)}");
                return true;
            }
            return false;
        }, cancellationToken).ConfigureAwait(false);
        if (!invoked) return false;

        await Task.Delay(250, cancellationToken).ConfigureAwait(false);
        await Task.Run(() =>
        {
            foreach (var window in ZoomWindows())
            {
                var confirmation = FindButton(window, ["Leave Meeting", "Leave", "End Call"]);
                if (confirmation is not null) _ = Invoke(confirmation);
            }
        }, cancellationToken).ConfigureAwait(false);
        return true;
    }

    private Task<bool> InvokeIncomingAsync(string[] names, string eventName, CancellationToken cancellationToken) =>
        Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            foreach (var window in ZoomWindows())
            {
                if (FindButton(window, AcceptNames) is null || FindButton(window, DeclineNames) is null) continue;
                var action = FindButton(window, names);
                if (action is null || !Invoke(action)) continue;
                logging.Information("zoom_accessible_action", $"action={eventName}; window={SafeName(window)}");
                return true;
            }
            return false;
        }, cancellationToken);

    private static IReadOnlyList<AutomationElement> ZoomWindows()
    {
        var processIds = Process.GetProcessesByName("Zoom").Select(process =>
        {
            try { return process.Id; }
            finally { process.Dispose(); }
        }).ToHashSet();
        if (processIds.Count == 0) return [];

        var result = new List<AutomationElement>();
        var windows = AutomationElement.RootElement.FindAll(TreeScope.Children, Condition.TrueCondition);
        foreach (AutomationElement window in windows)
        {
            try
            {
                if (processIds.Contains(window.Current.ProcessId)) result.Add(window);
            }
            catch (ElementNotAvailableException) { }
        }
        return result;
    }

    private static AutomationElement? FindButton(AutomationElement root, IEnumerable<string> names)
    {
        foreach (var name in names)
        {
            var condition = new AndCondition(
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button),
                new PropertyCondition(AutomationElement.NameProperty, name, PropertyConditionFlags.IgnoreCase));
            var element = root.FindFirst(TreeScope.Descendants, condition);
            if (element is not null && element.Current.IsEnabled) return element;
        }
        return null;
    }

    private static bool Invoke(AutomationElement element)
    {
        if (!element.TryGetCurrentPattern(InvokePattern.Pattern, out var pattern)) return false;
        ((InvokePattern)pattern).Invoke();
        return true;
    }

    private static string SafeName(AutomationElement element)
    {
        try { return element.Current.Name ?? string.Empty; }
        catch (ElementNotAvailableException) { return string.Empty; }
    }

    private static string ExtractDisplayName(string title)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Equals("Zoom", StringComparison.OrdinalIgnoreCase) ||
            title.Equals("Zoom Workplace", StringComparison.OrdinalIgnoreCase)) return "Zoom caller";
        foreach (var prefix in new[] { "Incoming call from ", "Call from ", "Incoming meeting from " })
            if (title.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return title[prefix.Length..].Trim();
        return "Zoom caller";
    }

    private static string? FindZoomExecutable()
    {
        var paths = new[]
        {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Zoom", "bin", "Zoom.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Zoom", "bin", "Zoom.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Zoom", "bin", "Zoom.exe")
        };
        return paths.FirstOrDefault(File.Exists);
    }
}

public sealed class ZoomIncomingCallMonitor(
    IZoomCallControl zoom,
    ICallService calls,
    ILoggingService logging) : IAsyncDisposable
{
    private CancellationTokenSource? _cancellation;
    private Task? _loop;
    private bool _incomingPublished;

    public void Start()
    {
        if (_loop is not null || !zoom.IsInstalled) return;
        _cancellation = new CancellationTokenSource();
        _loop = MonitorAsync(_cancellation.Token);
    }

    private async Task MonitorAsync(CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var incoming = await Task.Run(zoom.FindIncomingCall, cancellationToken).ConfigureAwait(false);
                if (incoming is not null && !_incomingPublished)
                {
                    _incomingPublished = true;
                    calls.HandleExternalEvent("ZOOM_INCOMING", incoming.DisplayName);
                    logging.Information("zoom_incoming_detected", incoming.DisplayName);
                }
                else if (incoming is null && _incomingPublished)
                {
                    _incomingPublished = false;
                    if (calls.Current.Method.Equals("Zoom", StringComparison.OrdinalIgnoreCase) &&
                        calls.Current.Status == CallStatus.Incoming)
                        calls.HandleExternalEvent("ZOOM_ENDED", string.Empty);
                }
                await Task.Delay(700, cancellationToken).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
        catch (Exception exception)
        {
            logging.Error("zoom_incoming_monitor_failed", exception, exception.Message);
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_cancellation is null) return;
        _cancellation.Cancel();
        if (_loop is not null)
            try { await _loop.ConfigureAwait(false); }
            catch (OperationCanceledException) { }
        _cancellation.Dispose();
        _cancellation = null;
        _loop = null;
    }
}
