using DementiaComputerButtons.Core.Models;

namespace DementiaComputerButtons.Core.Services;

public static class RemoteCommandValidator
{
    private static readonly TimeSpan MaximumLifetime = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan MaximumClockSkew = TimeSpan.FromSeconds(30);

    public static RemoteCommandValidation Validate(RemoteCommandEnvelope command, string expectedResidentId,
        string expectedDeviceId, IReadOnlySet<string> allowedCapabilities, DateTimeOffset nowUtc)
    {
        if (string.IsNullOrWhiteSpace(command.CommandId) || command.CommandId.Length > 128)
            return RemoteCommandValidation.Denied("invalid-command-id");
        if (!string.Equals(command.ResidentId, expectedResidentId, StringComparison.Ordinal))
            return RemoteCommandValidation.Denied("wrong-resident");
        if (!string.Equals(command.DeviceId, expectedDeviceId, StringComparison.Ordinal))
            return RemoteCommandValidation.Denied("wrong-device");
        if (string.IsNullOrWhiteSpace(command.IssuedBy))
            return RemoteCommandValidation.Denied("missing-actor");
        if (command.ExpiresAtUtc <= command.IssuedAtUtc ||
            command.ExpiresAtUtc - command.IssuedAtUtc > MaximumLifetime)
            return RemoteCommandValidation.Denied("invalid-lifetime");
        if (command.IssuedAtUtc > nowUtc + MaximumClockSkew)
            return RemoteCommandValidation.Denied("issued-in-future");
        if (command.ExpiresAtUtc <= nowUtc)
            return RemoteCommandValidation.Denied("expired");
        if (!allowedCapabilities.Contains(command.Capability))
            return RemoteCommandValidation.Denied("capability-not-authorized");
        if (string.IsNullOrWhiteSpace(command.Action) || command.Action.Length > 80)
            return RemoteCommandValidation.Denied("invalid-action");
        return RemoteCommandValidation.Allowed();
    }
}

