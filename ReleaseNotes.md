# Release Notes

## Release 1.3.13
Released 2026-12-15

### Changes

- **Runs on .NET 11.** The downloads are still self-contained: nothing else needs to be installed. On a Raspberry Pi with the 32-bit OS, Raspberry Pi OS 12 (Bookworm) or later is needed: the 32-bit server no longer runs on Raspberry Pi OS 11 (Bullseye). The 64-bit server still does.
- New downloads for Windows on ARM (`win-arm64`) and Linux PCs (`linux-x64`), prepared in 1.3.12, which was not released.
- LocoNet: driving now works with Digitrax DCS210/DCS240 and other command stations that ignore commands to a loco slot not in use (Tellurian.Trains.Communications 1.9.0).
- The default serial port is `COM4`.

### Bug Fixes

- Web dashboard now tracks active loco addresses per device, not globally. Releasing a loco from a wiFRED now turns its slot from green to red even when another wiFRED (or a leftover zombie session) still has the same address acquired.
- Duplicate hardware IDs now trigger zombie-session cleanup: when a wiFRED reconnects (e.g. after toggling address switches) before the previous TCP session has dropped, the old session is closed and its addresses are released. Previously zombie sessions kept the address tagged as active indefinitely.

### Tests

- Added regression tests for the missing `MT-` release path, per-device active tracking, and zombie cleanup on duplicate hardware ID.

## Release 1.3.12

### Enhancements

- Added publish profiles and CI/CD pipeline support for win-arm64 and linux-x64 platforms.

## Release 1.3.11

### Bug Fixes

- Fixed heartbeat timeout incorrectly releasing locos from the active address tracker, which caused three regressions introduced in 1.3.10:
  - Web dashboard no longer updated when changing active loco slot (addresses always showed as inactive).
  - Disconnected wiFREDs remained visible in the web dashboard (session went into unmonitored zombie state).
  - Locos could no longer be driven after a heartbeat timeout/recovery cycle.
- Heartbeat timeout now emergency stops locos without releasing them from the tracker. Only quit or TCP disconnect releases addresses.

### Tests

- Added regression tests for tracker state through acquire, e-stop, quit, disconnect, and heartbeat recovery lifecycle.

## Release 1.3.10

### Bug Fixes

- Fixed heartbeat timeout causing repeated emergency stops that prevented wired Freds from controlling the same loco address. When a wiFRED loses heartbeat due to WiFi congestion, the server now emergency stops once for safety and then releases the addresses, instead of re-stopping every 10 seconds for as long as the TCP connection remains open.
- If the wiFRED recovers (WiFi comes back), heartbeat monitoring and address tracking resume automatically when the next heartbeat is received.

## Release 1.3.9

### Bug Fixes

- Updated LocoNet/Z21 adapter packages to 1.7.3, fixing:
  - Reversed F1-F4 function key bit order in LocoNet DIRF commands, which caused F1↔F4 and F2↔F3 to be swapped.
  - LocoNet slot cache going stale after sending function commands, which caused toggling one function to reset others (since LocoNet packs multiple functions into a single byte).
  - LocoNet adapter now listens for speed, direction, and function changes from other throttles on the bus, keeping its slot cache in sync.

## Release 1.3.8

### Bug Fixes

- Updated LocoNet/Z21 adapter packages to 1.7.1, fixing reversed F1-F4 function key bit order in LocoNet DIRF commands. This caused F1↔F4 and F2↔F3 to be swapped when controlling locomotives via USB-to-serial or other LocoNet connections.

## Release 1.3.7

### Web Dashboard

- Loco address editing is now restricted to inactive (red) addresses only. Active (green) addresses cannot be changed while in use.
- Added a hint below the page header explaining that red addresses can be clicked to change them.
- Automatic periodic refresh of wiFRED device configuration (default every 5 minutes per device), keeping battery level and loco addresses up to date without manual intervention.

### wiFRED WiFi Workaround

- Automatic fix for a wiFRED firmware issue where a device with multiple enabled WiFi networks connects to WiFi but fails to open the WiThrottle TCP session after being power-cycled in a different location (e.g. moving between a club network and a home network). When the server detects a wiFRED with multiple enabled WiFi networks, it temporarily disables the extra networks and restarts the device to force a fresh mDNS server discovery, then re-enables all networks so they remain available for the next location change. (The exact firmware cause is unconfirmed — likely a timing issue where the first mDNS query returns no server; see [wiFred issue #72](https://github.com/newHeiko/wiFred/issues/72).)

### Command Station Connection

- Graceful handling of command station disconnection (e.g. USB adapter unplugged). The server retries twice and then shuts down cleanly instead of crashing with a stack trace.

### Diagnostics

- Added logging to the active loco address tracker for easier troubleshooting of address state changes.
- Added debug-level logging of incoming WiThrottle protocol messages.

### Documentation

- Added [Getting Started Guide](docs/getting-started.md) with plain-language setup instructions, connection diagrams, and troubleshooting — aimed at users who are not technically experienced.
- Streamlined the README to focus on technical reference, linking to the Getting Started Guide for installation steps.
- Added USB-to-Serial on Linux section to README (stable device paths, permissions, drivers, troubleshooting).

## Release 1.3.6

### Bug Fixes

- Fixed heartbeat timeout releasing loco addresses from the dashboard tracker, causing addresses to permanently show as red (inactive) even though the session was still alive and commands were being sent. This was most visible when using LocoNet via serial port, where slot requests can take up to 3 seconds each, blocking the TCP read loop long enough to trigger the heartbeat timeout.

### Build

- Fixed release workflow to keep `staticwebassets.endpoints.json` in published zips, as the server requires it at runtime.

### Documentation

- Reorganized README sections for better readability.

## Release 1.3.5

### Web Dashboard

- Battery level now shown as percentage (0–100%) using a realistic LiPo discharge curve, instead of a raw millivolt value. Low battery is highlighted in red.
- Configure button now shows a warning dialog before opening the wiFRED's configuration page, explaining that it may cause heartbeat timeouts and emergency stops while trains are running.

### Localization

- Added new resource strings for the configure warning dialog and cancel button in all languages (en, sv, de, da, nb).

## Release 1.3.4

### Bug Fixes

- Fixed device name, loco addresses, firmware version, and battery voltage not displaying on the web dashboard. The XML parsing did not match the actual wiFRED firmware XML structure (attribute-based values, `<LOCO>/<DCCadress>` elements).
- Added debug-level logging of raw XML received from wiFRED devices.
- Removed firmware version column from dashboard (available via the Configure button).
- Fixed inline loco address update: addresses above 127 now correctly set DCC long addressing mode on the wiFRED.
- Added Refresh button per device to re-fetch configuration from the wiFRED.

## Release 1.3.2

### Bug Fixes

- Fixed XML configuration not loading from wiFRED devices. The wiFRED firmware emits an uppercase `<?XML ...?>` declaration which violates the XML spec; the server now normalizes this before parsing.

## Release 1.3.1

### WiThrottle Protocol

- Loco acquisition now queries the command station for the current locomotive state (speed, direction, functions) and reports it back to the wiFRED, instead of always reporting a clean slate.

### Web Dashboard

- `Configure` button on each device row opens the wiFRED's own configuration page in a new tab.
- Active loco address indication: addresses currently acquired by a connected wiFRED session are shown with a green background, inactive addresses with a red background.

### Platforms

- Updated README with supported platforms.

## Release 1.3.0

### Web Dashboard

- Expanded device table with firmware version and battery voltage columns.
- Each of the 4 loco address slots shown as a separate column (Loco 1–4).
- Inline editing of loco addresses: click an address to edit, save to push the change to the wiFRED via its HTTP API, then re-fetch the XML configuration to confirm.

## Release 1.2.0

### Web Dashboard

- Built-in Blazor Server web dashboard showing all connected wiFRED devices.
- Displays device name, IP address, configured loco addresses, and last seen timestamp.
- Highlights loco address conflicts when multiple wiFREDs control the same loco.
- Auto-refreshes every 5 seconds.
- Localized UI with support for English, Swedish, Norwegian, Danish, and German (detected from browser language).
- Optional auto-open browser on startup via `WiFred:OpenBrowserOnStart` setting.

## Release 1.1.0

### wiFRED Device Discovery

- UDP discovery service that listens for wiFRED broadcast messages on port 51289.
- Automatically fetches and stores device XML configuration from discovered devices.
- Tracks active/inactive state: devices are marked inactive when their WiFred TCP session ends.
- Detects loco address conflicts when multiple wiFRED devices are configured with the same address.

## Release 1.0.0

Initial release of the WiFred server for wiFRED throttles.

### WiThrottle Protocol

- Implements WiThrottle protocol v2.0, the subset used by wiFRED devices.
- Loco acquire/release, speed, direction, emergency stop, and function commands.
- Wildcard target (`*`) for controlling all acquired locos with a single command.
- Up to 4 locos per wiFRED, with multiple concurrent wiFRED connections.
- Functions F0-F28 with momentary and latching modes.

### Command Station Support

- **Roco Z21** (UDP) — direct network communication, no LocoNet bus needed.
- **LocoNet via serial port** — USB-to-LocoNet devices such as RR-Cirkits LocoBuffer-NG.
- **LocoNet over TCP** — connects to LoconetOverTcp servers (JMRI, Rocrail, LbServer).
- **LocoNet over UDP multicast** — via multicast gateways (loconetd, GCA101 LocoBuffer-UDP).

### Safety

- Heartbeat monitoring with configurable timeout and automatic emergency stop.
- Emergency stop on client disconnect and loco release.

### Performance

- Per-loco speed debouncing with configurable time and step thresholds.
- Global rate limiting (token bucket) to avoid overloading the command station.

### Network

- mDNS service advertisement (`_withrottle._tcp`) for automatic server discovery.

### Platforms

- Self-contained single-file executables for Windows x64, Linux ARM, and Linux ARM64 (Raspberry Pi).
- GitHub Actions release workflow for automated builds.
