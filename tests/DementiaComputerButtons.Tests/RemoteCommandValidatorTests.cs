using DementiaComputerButtons.Core.Models;
using DementiaComputerButtons.Core.Services;

namespace DementiaComputerButtons.Tests;

public sealed class RemoteCommandValidatorTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 1, 0, 0, TimeSpan.Zero);
    private static readonly HashSet<string> Allowed = [ResidentCapabilities.ConsoleButtons];

    [Fact]
    public void AllowsFreshCommandForExpectedDeviceAndCapability()
    {
        var command = Command();
        Assert.True(RemoteCommandValidator.Validate(command, "resident-1", "device-1", Allowed, Now).IsAllowed);
    }

    [Theory]
    [InlineData("resident-2", "device-1", "wrong-resident")]
    [InlineData("resident-1", "device-2", "wrong-device")]
    public void RejectsCommandForAnotherResidentOrDevice(string resident, string device, string reason)
    {
        var result = RemoteCommandValidator.Validate(Command() with { ResidentId = resident, DeviceId = device },
            "resident-1", "device-1", Allowed, Now);
        Assert.False(result.IsAllowed);
        Assert.Equal(reason, result.Reason);
    }

    [Fact]
    public void RejectsExpiredCommand()
    {
        var command = Command() with { IssuedAtUtc = Now.AddMinutes(-1), ExpiresAtUtc = Now };
        Assert.Equal("expired", RemoteCommandValidator.Validate(command, "resident-1", "device-1", Allowed, Now).Reason);
    }

    [Fact]
    public void RejectsCapabilityNotGrantedToCaregiver()
    {
        var command = Command() with { Capability = ResidentCapabilities.TvRemote };
        Assert.Equal("capability-not-authorized",
            RemoteCommandValidator.Validate(command, "resident-1", "device-1", Allowed, Now).Reason);
    }

    private static RemoteCommandEnvelope Command() => new("command-1", "resident-1", "device-1", "caregiver-1",
        Now, Now.AddSeconds(30), ResidentCapabilities.ConsoleButtons, "STOP");
}

