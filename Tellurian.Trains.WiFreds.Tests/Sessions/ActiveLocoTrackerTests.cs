using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Tellurian.Trains.WiFreds.Sessions;

namespace Tellurian.Trains.WiFreds.Tests.Sessions;

[TestClass]
public class ActiveLocoTrackerTests
{
    private static ActiveLocoTracker CreateTracker() =>
        new(NullLogger<ActiveLocoTracker>.Instance);

    [TestMethod]
    public void IsActiveForDevice_OnlyTrueForSessionsOfThatDevice()
    {
        var tracker = CreateTracker();
        var deviceA = IPAddress.Parse("192.168.1.10");
        var deviceB = IPAddress.Parse("192.168.1.11");

        tracker.RegisterSession("s-a", deviceA);
        tracker.RegisterSession("s-b", deviceB);

        tracker.MarkAcquired(1234, "s-a");

        Assert.IsTrue(tracker.IsActiveForDevice(1234, deviceA), "Device A acquired the address");
        Assert.IsFalse(tracker.IsActiveForDevice(1234, deviceB), "Device B did not acquire the address");
        Assert.IsTrue(tracker.IsActive(1234), "Globally the address is active");
    }

    [TestMethod]
    public void IsActiveForDevice_FalseForZombieSessionAfterNewDeviceReleases()
    {
        // Models the bug fix: a zombie session of the same device IP shouldn't keep the cell green
        // after the live session releases. (The zombie session entry on the same IP still keeps it
        // green for that device, which is intentional — auto-cleanup of zombies is the other fix.)
        var tracker = CreateTracker();
        var ip = IPAddress.Parse("192.168.1.10");
        tracker.RegisterSession("zombie", ip);
        tracker.RegisterSession("live", ip);
        tracker.MarkAcquired(1234, "zombie");
        tracker.MarkAcquired(1234, "live");

        tracker.MarkReleased(1234, "live");

        // The zombie still holds it, so per-device is still true.
        Assert.IsTrue(tracker.IsActiveForDevice(1234, ip));

        // After the zombie also releases (which is what CloseZombieSessionsAsync triggers via disconnect),
        // the cell must turn red.
        tracker.MarkReleased(1234, "zombie");
        Assert.IsFalse(tracker.IsActiveForDevice(1234, ip));
    }

    [TestMethod]
    public void IsActiveForDevice_FalseWhenOnlyOtherWiFredHoldsAddress()
    {
        var tracker = CreateTracker();
        var thisDevice = IPAddress.Parse("192.168.1.10");
        var otherDevice = IPAddress.Parse("192.168.1.11");

        tracker.RegisterSession("other", otherDevice);
        tracker.MarkAcquired(1234, "other");

        Assert.IsFalse(tracker.IsActiveForDevice(1234, thisDevice),
            "Another wiFRED holding the address must not keep this device's slot green");
        Assert.IsTrue(tracker.IsActive(1234), "Globally the address is still active");
    }

    [TestMethod]
    public void UnregisterSession_ClearsIpMapping()
    {
        var tracker = CreateTracker();
        var ip = IPAddress.Parse("192.168.1.10");
        tracker.RegisterSession("s1", ip);
        tracker.MarkAcquired(1234, "s1");

        tracker.UnregisterSession("s1");

        // Without the IP mapping, the address can no longer be matched to a device.
        Assert.IsFalse(tracker.IsActiveForDevice(1234, ip));
    }
}
