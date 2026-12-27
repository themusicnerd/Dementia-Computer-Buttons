# Architecture

## Design rules

Windows is the authority for application state. The Arduino is a deterministic
input/output controller: it reports physical events and renders commanded state,
but it does not infer that a call, video or website succeeded. This distinction
is what lets a future illuminated button mean “connected to Contact 1” rather than
“the Contact 1 switch was pressed.”

Dependencies point inward toward small interfaces. WPF knows view models;
view models know service interfaces; serial, Windows audio and process-launch
details live behind those interfaces.

## Runtime flow

```text
Physical switch -> firmware debounce -> EVT BTN
    -> ArduinoService -> ButtonActionService -> SystemStateService / VolumeService
    -> real Windows state changes -> output commands -> LEDs / RGB / matrix / buzzer
```

`ArduinoService` enumerates current COM ports, opens one candidate at a time,
allows 1.7 seconds for the Uno reset, sends `HELLO DCB/1`, and accepts only a
`KS0501` reply. It then heartbeats once per second. An unplug, I/O exception or
heartbeat timeout closes that connection and returns to enumeration; the previous
working port is tried first if it still exists, but a changed COM number is fine.

The firmware stops considering Windows connected after five seconds without a
valid host message. It lights red, extinguishes green, pulses both RGB pixels
blue and displays an X while continuing to parse serial input. All timing uses
`millis()`; no animation or earcon blocks serial or button processing.

## Services

- `IArduinoService`: discovery, handshake, request correlation, events,
  heartbeat and reconnect.
- `IVolumeService`: Windows Core Audio master volume and mute.
- `IButtonActionService`: configurable physical-input-to-semantic-action route.
- `ISystemStateService`: home, media, outgoing call, `IncomingCall`, `InCall`,
  and error transitions.
- `IConfigurationService`: JSON loading, validation and safe defaults.
- `ILoggingService`: structured daily JSONL logs.
- `IUsageEventStore` and `IUsageReportService`: privacy-conscious semantic
  technology-use events plus CSV/JSON reporting.
- `IResidentPlatformClient` and `IRealtimeCallService`: disabled-by-default
  seams for the authenticated resident platform and WebRTC calling.
- `IAudioRoutingService`, `IVlcService`, `IBrowserService`, `ICallService` and
  `IIRService`: isolated integration seams. Missing integrations produce logged
  errors without crashing the controller.
- `IWallpaperService`: watches a local Google Drive folder, selects the newest
  capture day, renders overlays, rotates photographs and asks Windows to apply
  the generated wallpaper.

`IAudioRoutingService` applies a complete speaker or headphone profile: default
render endpoint plus default capture endpoint. `ICallService` receives MicroSIP
events over a local named pipe from per-user callback scripts. Incoming calls
preempt managed browser/VLC media, open a large photo/name status screen, and
put panel lighting into a nonblocking flash state.
Each contact has a normal call method/target and an independent Zoom target.
The contact buttons defer their normal action until release; a firmware `LONG`
event suppresses that pending action and launches the corresponding Zoom target.
`IZoomCallControl` inspects only top-level windows owned by Zoom and requires an
enabled accessible Accept/Answer/Join control and an enabled Decline/Reject
control in the same window before classifying it as incoming. It invokes those
accessibility controls rather than relying on display coordinates. A background
monitor publishes the incoming state so existing call-screen, media-preemption
and flashing-light behaviour is shared by SIP and Zoom.
An optional local-time quiet-hours range is checked for both outgoing actions
and incoming callbacks. Blocked incoming calls are declined before call state
or panel-light state is published. Stop/Home uses `IWindowsShellService` to send
Escape only when a known Windows Start/Search host owns the foreground window.

`DisplayScheduleService` owns a full-screen black WPF window during configured
hours. It can render a configurable digital or analogue day/date clock or remain
fully black. The blackout window captures a keyboard key or mouse button as an
explicit temporary wake request; mouse movement is ignored. A physical controller
button follows the same wake path after its mapped action runs. That wake is held
until the period ends or Stop/Home
calls `IDisplayScheduleService.RearmBlackout`; saved schedule configuration is
never changed by either action. Its blackout-state event also drives
`PanelLightingService`: an active blackout selects the lowest non-zero firmware
PWM level, while wake, calls and the end of the scheduled period restore the
operator's configured brightness.
Manual blackout uses the same state and lighting path. A Stop/Home long-press
sets a manual blackout latch; keyboard, mouse-button or controller-button input
clears it. The threshold is saved in Windows and applied to firmware after each
handshake. The Stop action still executes immediately on the initial DOWN event.

Configuration import/export stays behind `IConfigurationService`. Export writes
the complete human-readable JSON model. Import deserializes and validates a
candidate before replacing the live model, then atomically saves the accepted
configuration. Malformed input never replaces working settings.

`WindowsWallpaperService` can consume a normal local folder rather than owning
Google credentials. Google Drive for Desktop is responsible for
synchronisation and offline availability. A file watcher triggers a debounced
rescan when Drive changes the folder; a periodic timer provides both rotation
and recovery if the virtual drive temporarily disappears. Image decoding uses
read/delete sharing so Drive can finish replacing files without deadlocking the
application. Failed or partially hydrated images are skipped and logged rather
than stopping the rotation.

The alternative Google Photos source accepts only HTTPS `photos.app.goo.gl` or
`photos.google.com/share/` links. `GooglePhotosAlbumParser` extracts JSON arrays
from `AF_initDataCallback` data without evaluating page scripts. The newest
album-added record wins, with capture time and album order as tie-breakers.
Redirects and image hosts are allow-listed. The selected image, capture/addition
timestamps and description are cached locally. Album checks have a 15-minute
minimum; unchanged images are not downloaded again, descriptions refresh hourly,
and repeated failures back off exponentially to six hours. The shared link is
redacted from structured logs.

`LatestDayPhotoSelector` is platform-independent and selects all photographs
whose EXIF capture date matches the newest date. Selection order is capture time
then path, and the next index wraps. The Windows service composes a screen-sized
JPEG in `%LOCALAPPDATA%\DementiaComputerButtons\wallpaper`, applies Fill mode,
and sets it through the Windows desktop setting call. GPS photographs use one
OpenStreetMap tile with visible attribution and a Nominatim reverse lookup for
the suburb. Both results are cached locally. Network failures fall back to
cached data or coordinates without stopping wallpaper rotation.
EXIF orientation values 1 through 8 are normalised before the image is cropped.
The map viewport is assembled from only the tiles needed around the coordinate,
keeping the coordinate centred beneath the marker.

`FirmwareUpdateService` requires a live KS0501 handshake and captures that
specific COM port before stopping serial discovery. It verifies the bundled HEX
hash, uses trusted Arduino CLI tooling to upload as an Uno, restarts discovery,
and accepts success only when the controller reconnects with the bundled
firmware version.

`ResidentCalendarService` consumes a read-only HTTPS iCalendar feed and keeps a
last-good local cache. `GoogleCalendarIcsParser` expands recurring events within
a bounded two-month display window and maps timed and all-day occurrences into
platform-neutral records. The blackout window renders a Monday-first month,
circles today, marks event days and shows today's agenda. Feed URLs are never
written to logs.

`TouchPanelWebService` is disabled by default and uses Kestrel only when enabled.
It serves an ES5/XMLHttpRequest panel derived from the physical 3 x 3 layout.
The only action route accepts an allow-listed panel button and DOWN, UP or LONG
gesture, then delegates to `IButtonActionService`. All API routes require a
random 192-bit bearer token and compare its hash in constant time. The token is
placed after the URL fragment marker so the initial page request does not reveal
it. The listener is intended only for a trusted LAN or private VPN; it is not a
public internet service.

## Configuration and personal data

`appsettings.json` is human-readable and contains only non-personal defaults.
Future URLs, paths, call keys, brightness settings, external pin mappings and IR
commands belong there or in a separate user configuration, not in source code.
Invalid or missing settings produce warnings and safe defaults.

## Reliability notes

- Serial requests have IDs, two-second response timeouts and bounded line sizes.
- Firmware input uses a fixed 96-byte buffer; no dynamic `String` or JSON parser.
- Sensor telemetry is one sample per second by default and is not written to the
  structured log, preventing log floods.
- A mock Arduino service is available with `DCB_USE_MOCK=1`.
- Managed VLC/browser process ownership is kept separate from the state model.
- No network listener or unauthenticated remote API exists.

The planned cross-platform resident technology service, caregiver/family app,
security model, WebRTC topology, shared photo feed, integrations and reporting
phases are specified in [resident-platform.md](resident-platform.md).
