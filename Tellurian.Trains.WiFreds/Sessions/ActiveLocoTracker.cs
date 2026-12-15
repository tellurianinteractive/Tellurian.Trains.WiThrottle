using System.Collections.Concurrent;
using System.Net;

namespace Tellurian.Trains.WiFreds.Sessions;

/// <summary>
/// Tracks which loco addresses are currently acquired by active sessions.
/// Thread-safe singleton shared between TCP session handlers and Blazor UI.
/// </summary>
public sealed class ActiveLocoTracker(ILogger<ActiveLocoTracker> logger)
{
    // Maps loco address number → set of session IDs that have acquired it
    private readonly ConcurrentDictionary<int, ConcurrentDictionary<string, byte>> _activeAddresses = new();
    // Maps session ID → device IP, so the UI can ask "is this address active for this device?"
    private readonly ConcurrentDictionary<string, IPAddress> _sessionDeviceIps = new();
    private readonly ILogger _logger = logger;

    public void RegisterSession(string sessionId, IPAddress deviceIp) =>
        _sessionDeviceIps[sessionId] = deviceIp;

    public void UnregisterSession(string sessionId) =>
        _sessionDeviceIps.TryRemove(sessionId, out _);

    public void MarkAcquired(int addressNumber, string sessionId)
    {
        var sessions = _activeAddresses.GetOrAdd(addressNumber, _ => new ConcurrentDictionary<string, byte>());
        sessions[sessionId] = 0;
        if (_logger.IsEnabled(LogLevel.Information))
            _logger.LogInformation("Address {Address} marked ACTIVE by session {SessionId}", addressNumber, sessionId);
    }

    public void MarkReleased(int addressNumber, string sessionId)
    {
        if (_activeAddresses.TryGetValue(addressNumber, out var sessions))
        {
            sessions.TryRemove(sessionId, out _);
            if (sessions.IsEmpty)
                _activeAddresses.TryRemove(addressNumber, out _);
            if (_logger.IsEnabled(LogLevel.Information))
                _logger.LogInformation("Address {Address} marked RELEASED by session {SessionId}", addressNumber, sessionId);
        }
    }

    public void ReleaseAll(string sessionId)
    {
        if (_logger.IsEnabled(LogLevel.Information))
            _logger.LogInformation("Releasing ALL addresses for session {SessionId}", sessionId);
        foreach (var (address, sessions) in _activeAddresses)
        {
            sessions.TryRemove(sessionId, out _);
            if (sessions.IsEmpty)
                _activeAddresses.TryRemove(address, out _);
        }
    }

    public bool IsActive(int addressNumber) =>
        _activeAddresses.TryGetValue(addressNumber, out var sessions) && !sessions.IsEmpty;

    /// <summary>
    /// Returns true only if a session belonging to the given device IP currently holds the address.
    /// Used by the dashboard so a slot only shows green for the device that is actually driving it
    /// — other wiFREDs (or zombie sessions) on the same address don't keep it green here.
    /// </summary>
    public bool IsActiveForDevice(int addressNumber, IPAddress deviceIp)
    {
        if (!_activeAddresses.TryGetValue(addressNumber, out var sessions)) return false;
        foreach (var sessionId in sessions.Keys)
        {
            if (_sessionDeviceIps.TryGetValue(sessionId, out var ip) && ip.Equals(deviceIp))
                return true;
        }
        return false;
    }
}
