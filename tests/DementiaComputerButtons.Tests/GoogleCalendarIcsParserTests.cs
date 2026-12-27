using DementiaComputerButtons.Core.Services;

namespace DementiaComputerButtons.Tests;

public sealed class GoogleCalendarIcsParserTests
{
    [Fact]
    public void ReadsTimedAllDayAndRecurringGoogleCalendarEvents()
    {
        const string ics = """
BEGIN:VCALENDAR
VERSION:2.0
PRODID:-//Google Inc//Google Calendar 70.9054//EN
BEGIN:VEVENT
UID:appointment@example
DTSTART:20261228T100000
DTEND:20261228T110000
RRULE:FREQ=DAILY;COUNT=3
SUMMARY:Doctor appointment
LOCATION:Main Street Clinic
END:VEVENT
BEGIN:VEVENT
UID:birthday@example
DTSTART;VALUE=DATE:20261230
DTEND;VALUE=DATE:20261231
SUMMARY:Family birthday
END:VEVENT
END:VCALENDAR
""";

        var result = GoogleCalendarIcsParser.Parse(ics, new DateTime(2026, 12, 28));

        Assert.Equal(new DateOnly(2026, 12, 1), result.DisplayMonth);
        Assert.Equal(4, result.Events.Count);
        Assert.Equal(3, result.Events.Count(item => item.Title == "Doctor appointment"));
        Assert.Contains(result.Events, item => item.Location == "Main Street Clinic");
        Assert.Contains(result.Events, item => item.Title == "Family birthday" && item.IsAllDay);
    }

    [Fact]
    public void RejectsMalformedCalendarData()
    {
        Assert.ThrowsAny<Exception>(() => GoogleCalendarIcsParser.Parse("not a calendar", DateTime.Today));
    }
}
