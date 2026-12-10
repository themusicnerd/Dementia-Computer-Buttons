using System.Text;
using System.Text.Json;
using DementiaComputerButtons.Core.Models;
using DementiaComputerButtons.Core.Services;

namespace DementiaComputerButtons.Tests;

public sealed class UsageReportServiceTests
{
    [Fact]
    public async Task ReadsRangeAndIgnoresMalformedLines()
    {
        var directory = NewDirectory();
        try
        {
            using var store = new JsonLineUsageEventStore(directory);
            var inside = UsageEvent.Create("resident", "device", "media", "media.youtube.open", "console", "requested",
                occurredAtUtc: new DateTimeOffset(2026, 12, 10, 2, 0, 0, TimeSpan.Zero));
            var outside = UsageEvent.Create("resident", "device", "media", "media.spotify.open", "console", "requested",
                occurredAtUtc: new DateTimeOffset(2026, 12, 8, 2, 0, 0, TimeSpan.Zero));
            await store.AppendAsync(inside);
            await store.AppendAsync(outside);
            await File.AppendAllTextAsync(Path.Combine(directory, "usage-2026-12-10.jsonl"), "not-json\n");

            var result = await store.ReadAsync(new UsageReportRequest(
                new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero),
                new DateTimeOffset(2026, 12, 11, 0, 0, 0, TimeSpan.Zero)));

            Assert.Single(result);
            Assert.Equal(inside.EventId, result[0].EventId);
        }
        finally { Directory.Delete(directory, true); }
    }

    [Fact]
    public async Task SummaryCountsCategoriesAndActions()
    {
        var directory = NewDirectory();
        try
        {
            using var store = new JsonLineUsageEventStore(directory);
            var time = new DateTimeOffset(2026, 12, 10, 2, 0, 0, TimeSpan.Zero);
            await store.AppendAsync(UsageEvent.Create("resident", "device", "media", "media.youtube.open", "console", "requested", occurredAtUtc: time));
            await store.AppendAsync(UsageEvent.Create("resident", "device", "media", "media.youtube.open", "console", "requested", occurredAtUtc: time.AddMinutes(1)));
            await store.AppendAsync(UsageEvent.Create("resident", "device", "call", "call.start", "console", "requested", occurredAtUtc: time.AddMinutes(2)));
            var service = new UsageReportService(store);

            var summary = await service.SummarizeAsync(new UsageReportRequest(time.AddHours(-1), time.AddHours(1)));

            Assert.Equal(3, summary.TotalEvents);
            Assert.Equal(new UsageCount("media", 2), summary.Categories[0]);
            Assert.Equal(new UsageCount("media.youtube.open", 2), summary.Actions[0]);
        }
        finally { Directory.Delete(directory, true); }
    }

    [Fact]
    public async Task CsvExportEscapesFieldsAndPreventsSpreadsheetFormulaInjection()
    {
        var directory = NewDirectory();
        try
        {
            using var store = new JsonLineUsageEventStore(directory);
            var time = new DateTimeOffset(2026, 12, 10, 2, 0, 0, TimeSpan.Zero);
            await store.AppendAsync(UsageEvent.Create("=resident", "device", "media", "media.youtube.open", "console", "requested",
                new Dictionary<string, string> { ["note"] = "one,two" }, time));
            var destination = Path.Combine(directory, "report.csv");

            await new UsageReportService(store).ExportAsync(new UsageReportRequest(time.AddMinutes(-1), time.AddMinutes(1)),
                destination, UsageReportFormat.Csv);

            var csv = await File.ReadAllTextAsync(destination, Encoding.UTF8);
            Assert.Contains("\t=resident", csv);
            Assert.Contains("one,two", csv);
        }
        finally { Directory.Delete(directory, true); }
    }

    [Fact]
    public async Task JsonExportContainsOnlyRequestedResident()
    {
        var directory = NewDirectory();
        try
        {
            using var store = new JsonLineUsageEventStore(directory);
            var time = new DateTimeOffset(2026, 12, 10, 2, 0, 0, TimeSpan.Zero);
            await store.AppendAsync(UsageEvent.Create("resident-1", "device", "button", "button.press", "console", "observed", occurredAtUtc: time));
            await store.AppendAsync(UsageEvent.Create("resident-2", "device", "button", "button.press", "console", "observed", occurredAtUtc: time));
            var destination = Path.Combine(directory, "report.json");

            await new UsageReportService(store).ExportAsync(
                new UsageReportRequest(time.AddMinutes(-1), time.AddMinutes(1), "resident-1"), destination, UsageReportFormat.Json);

            using var document = JsonDocument.Parse(await File.ReadAllTextAsync(destination));
            Assert.Single(document.RootElement.EnumerateArray());
            Assert.Equal("resident-1", document.RootElement[0].GetProperty("residentId").GetString());
        }
        finally { Directory.Delete(directory, true); }
    }

    private static string NewDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), $"dcb-usage-{Guid.NewGuid():N}");
        Directory.CreateDirectory(path);
        return path;
    }
}

