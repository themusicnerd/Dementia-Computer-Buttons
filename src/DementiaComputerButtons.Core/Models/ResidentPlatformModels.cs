namespace DementiaComputerButtons.Core.Models;

public static class ResidentCapabilities
{
    public const string ConsoleButtons = "console.buttons";
    public const string Calling = "calling.webrtc";
    public const string TvRemote = "tv.remote";
    public const string Newsletter = "newsletter";
    public const string UsageReports = "usage.reports";
}

public sealed record UsageEvent(
    Guid EventId,
    DateTimeOffset OccurredAtUtc,
    string ResidentId,
    string DeviceId,
    string Category,
    string Action,
    string Source,
    string Outcome,
    IReadOnlyDictionary<string, string>? Properties = null)
{
    public static UsageEvent Create(string residentId, string deviceId, string category, string action,
        string source, string outcome, IReadOnlyDictionary<string, string>? properties = null,
        DateTimeOffset? occurredAtUtc = null) =>
        new(Guid.NewGuid(), occurredAtUtc ?? DateTimeOffset.UtcNow, residentId, deviceId,
            category, action, source, outcome, properties);
}

public enum UsageReportFormat { Csv, Json }

public sealed record UsageReportRequest(
    DateTimeOffset FromInclusiveUtc,
    DateTimeOffset UntilExclusiveUtc,
    string? ResidentId = null,
    string? DeviceId = null);

public sealed record UsageCount(string Name, int Count);

public sealed record UsageReportSummary(
    int TotalEvents,
    DateTimeOffset? FirstEventUtc,
    DateTimeOffset? LastEventUtc,
    IReadOnlyList<UsageCount> Categories,
    IReadOnlyList<UsageCount> Actions);

public sealed record RemoteCommandEnvelope(
    string CommandId,
    string ResidentId,
    string DeviceId,
    string IssuedBy,
    DateTimeOffset IssuedAtUtc,
    DateTimeOffset ExpiresAtUtc,
    string Capability,
    string Action,
    IReadOnlyDictionary<string, string>? Arguments = null);

public sealed record RemoteCommandValidation(bool IsAllowed, string Reason)
{
    public static RemoteCommandValidation Allowed() => new(true, "allowed");
    public static RemoteCommandValidation Denied(string reason) => new(false, reason);
}

public enum RealtimeCallStatus
{
    Idle,
    Incoming,
    Calling,
    Ringing,
    Connecting,
    Connected,
    Reconnecting,
    Ended,
    Failed
}

public sealed record RealtimeCallSnapshot(
    RealtimeCallStatus Status,
    string CallId = "",
    string RemoteParticipantId = "",
    string RemoteDisplayName = "",
    DateTimeOffset? StartedAtUtc = null,
    DateTimeOffset? ConnectedAtUtc = null,
    string FailureReason = "");

public sealed record SharedPhotoAsset(
    string AssetId,
    string Version,
    string ImageUrl,
    DateTimeOffset? CapturedAtUtc,
    string Description,
    string Locality,
    double? Latitude,
    double? Longitude,
    DateTimeOffset UrlExpiresAtUtc);

public sealed record TvRemoteOperation(string Key, string DisplayName, bool IsAvailable);

public sealed record NewsletterSnapshot(
    string Status,
    string EditionId = "",
    DateTimeOffset? PublishedAtUtc = null,
    string DisplayTitle = "");

