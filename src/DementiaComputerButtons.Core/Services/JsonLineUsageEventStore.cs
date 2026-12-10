using System.Text;
using System.Text.Json;
using DementiaComputerButtons.Core.Abstractions;
using DementiaComputerButtons.Core.Models;

namespace DementiaComputerButtons.Core.Services;

public sealed class JsonLineUsageEventStore : IUsageEventStore, IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly string _directory;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public JsonLineUsageEventStore(string directory)
    {
        _directory = directory;
        Directory.CreateDirectory(_directory);
    }

    public async Task AppendAsync(UsageEvent usageEvent, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(usageEvent);
        var path = Path.Combine(_directory, $"usage-{usageEvent.OccurredAtUtc:yyyy-MM-dd}.jsonl");
        var line = JsonSerializer.Serialize(usageEvent, JsonOptions) + Environment.NewLine;
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await File.AppendAllTextAsync(path, line, new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);
        }
        finally { _gate.Release(); }
    }

    public async Task<IReadOnlyList<UsageEvent>> ReadAsync(UsageReportRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateRequest(request);
        var result = new List<UsageEvent>();
        var files = Directory.EnumerateFiles(_directory, "usage-*.jsonl").OrderBy(path => path, StringComparer.Ordinal);
        foreach (var path in files)
        {
            cancellationToken.ThrowIfCancellationRequested();
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream, Encoding.UTF8, true);
            while (await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false) is { } line)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                UsageEvent? item;
                try { item = JsonSerializer.Deserialize<UsageEvent>(line, JsonOptions); }
                catch (JsonException) { continue; }
                if (item is null || item.OccurredAtUtc < request.FromInclusiveUtc ||
                    item.OccurredAtUtc >= request.UntilExclusiveUtc) continue;
                if (!string.IsNullOrWhiteSpace(request.ResidentId) &&
                    !string.Equals(item.ResidentId, request.ResidentId, StringComparison.Ordinal)) continue;
                if (!string.IsNullOrWhiteSpace(request.DeviceId) &&
                    !string.Equals(item.DeviceId, request.DeviceId, StringComparison.Ordinal)) continue;
                result.Add(item);
            }
        }
        return result.OrderBy(item => item.OccurredAtUtc).ThenBy(item => item.EventId).ToArray();
    }

    public void Dispose() => _gate.Dispose();

    private static void ValidateRequest(UsageReportRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.UntilExclusiveUtc <= request.FromInclusiveUtc)
            throw new ArgumentException("The report end must be after its start.", nameof(request));
    }
}

public sealed class UsageReportService(IUsageEventStore eventStore) : IUsageReportService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    public async Task<UsageReportSummary> SummarizeAsync(UsageReportRequest request,
        CancellationToken cancellationToken = default)
    {
        var events = await eventStore.ReadAsync(request, cancellationToken).ConfigureAwait(false);
        return new UsageReportSummary(events.Count, events.FirstOrDefault()?.OccurredAtUtc,
            events.LastOrDefault()?.OccurredAtUtc, Count(events, item => item.Category), Count(events, item => item.Action));
    }

    public async Task ExportAsync(UsageReportRequest request, string destinationPath, UsageReportFormat format,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(destinationPath)) throw new ArgumentException("A destination is required.", nameof(destinationPath));
        var events = await eventStore.ReadAsync(request, cancellationToken).ConfigureAwait(false);
        var directory = Path.GetDirectoryName(Path.GetFullPath(destinationPath));
        if (directory is not null) Directory.CreateDirectory(directory);
        var temporary = destinationPath + $".{Guid.NewGuid():N}.tmp";
        try
        {
            if (format == UsageReportFormat.Json)
            {
                await File.WriteAllTextAsync(temporary, JsonSerializer.Serialize(events, JsonOptions),
                    new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);
            }
            else
            {
                var csv = new StringBuilder("occurredAtUtc,residentId,deviceId,category,action,source,outcome,properties\r\n");
                foreach (var item in events)
                {
                    var properties = item.Properties is null ? "" : JsonSerializer.Serialize(item.Properties, JsonOptions);
                    csv.AppendJoin(',', Csv(item.OccurredAtUtc.ToString("O")), Csv(item.ResidentId), Csv(item.DeviceId),
                        Csv(item.Category), Csv(item.Action), Csv(item.Source), Csv(item.Outcome), Csv(properties));
                    csv.Append("\r\n");
                }
                await File.WriteAllTextAsync(temporary, csv.ToString(), new UTF8Encoding(true), cancellationToken)
                    .ConfigureAwait(false);
            }
            File.Move(temporary, destinationPath, true);
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }

    private static IReadOnlyList<UsageCount> Count(IEnumerable<UsageEvent> events, Func<UsageEvent, string> selector) =>
        events.GroupBy(selector, StringComparer.OrdinalIgnoreCase)
            .Select(group => new UsageCount(group.Key, group.Count()))
            .OrderByDescending(item => item.Count).ThenBy(item => item.Name, StringComparer.OrdinalIgnoreCase).ToArray();

    private static string Csv(string value)
    {
        var safe = value.Length > 0 && value[0] is '=' or '+' or '-' or '@' ? "\t" + value : value;
        return safe.IndexOfAny([',', '"', '\r', '\n']) >= 0 ? $"\"{safe.Replace("\"", "\"\"")}\"" : safe;
    }
}

