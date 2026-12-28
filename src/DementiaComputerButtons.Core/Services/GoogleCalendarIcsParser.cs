using DementiaComputerButtons.Core.Models;
using Ical.Net;
using Ical.Net.CalendarComponents;
using Ical.Net.DataTypes;

namespace DementiaComputerButtons.Core.Services;

public static class GoogleCalendarIcsParser
{
    public static ResidentCalendarSnapshot Parse(string content, DateTime localToday)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(content);
        var calendar = Calendar.Load(content) ?? throw new InvalidDataException("Calendar file is empty.");
        var monthStart = new DateTime(localToday.Year, localToday.Month, 1);
        var rangeStart = monthStart.AddDays(-7);
        var rangeEnd = monthStart.AddMonths(2).AddDays(7);
        var events = calendar.GetOccurrences(new CalDateTime(rangeStart))
            .TakeWhileBefore(new CalDateTime(rangeEnd))
            .Select(occurrence => ToResidentEvent(occurrence.Source as CalendarEvent, occurrence.Period))
            .Where(item => item is not null)
            .Select(item => item!)
            .OrderBy(item => item.StartsAt)
            .ThenBy(item => item.Title, StringComparer.CurrentCultureIgnoreCase)
            .Take(250)
            .ToArray();
        return new(DateOnly.FromDateTime(monthStart), events, DateTimeOffset.Now);
    }

    private static ResidentCalendarEvent? ToResidentEvent(CalendarEvent? source, Period period)
    {
        if (source is null || period.StartTime is null) return null;
        if (source.IsAllDay)
        {
            var startDate = DateTime.SpecifyKind(period.StartTime.Value.Date, DateTimeKind.Local);
            var days = source.DtStart is not null && source.DtEnd is not null
                ? Math.Max(1, (source.DtEnd.Value.Date - source.DtStart.Value.Date).Days)
                : 1;
            var endDate = startDate.AddDays(days);
            return new(string.IsNullOrWhiteSpace(source.Summary) ? "Calendar event" : source.Summary.Trim(),
                new DateTimeOffset(startDate), new DateTimeOffset(endDate), true,
                source.Location?.Trim() ?? string.Empty);
        }
        var startTime = ToLocal(period.StartTime);
        var duration = TimeSpan.Zero;
        var sourceStart = source.DtStart?.Value;
        var sourceEnd = source.DtEnd?.Value;
        if (sourceStart is DateTime originalStart && sourceEnd is DateTime originalEnd)
            duration = originalEnd - originalStart;
        var endTime = duration > TimeSpan.Zero ? startTime.Add(duration) : startTime;
        return new(string.IsNullOrWhiteSpace(source.Summary) ? "Calendar event" : source.Summary.Trim(),
            new DateTimeOffset(startTime), new DateTimeOffset(endTime), false,
            source.Location?.Trim() ?? string.Empty);
    }

    private static DateTime ToLocal(CalDateTime value) => value.IsFloating
        ? DateTime.SpecifyKind(value.Value, DateTimeKind.Local)
        : value.AsUtc.ToLocalTime();
}
