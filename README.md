# Dementia Computer Buttons

An optional compact floating calling strip is available under **Console >
Floating calling panel**. Enable phone calls, video calls, or both, then save.
Each button shows the configured person's name with a phone or camera icon.
Right-click the strip and choose Close Panel to hide it. The tray menu has
Show/Hide Calling Panel; it can also be reopened from the console.
See [the setup guide](docs/setup-guide.md#floating-calling-panel).

The Console tab's clickable preview supports **Short Press** and **Long Press**.
Set **Long Press Time** beside the preview for all buttons (500 to 10000 ms),
then **Save settings** to apply it to the physical controller and touchscreen.
The preview uses the selected time immediately. Holding a volume button ramps
the volume; a long press on a call button uses its configured Long Press method.

A reliability-first Windows 11 accessibility controller that makes a PC behave
more like an appliance. A WPF application owns the true system state and drives
an Arduino Uno-compatible Keyestudio/Jaycar KS0501 controller. Physical button
lights therefore describe what Windows is actually doing, rather than merely
echoing the last switch press.

The current phase provides an engineering diagnostics application, production-
shaped serial transport, onboard hardware firmware, Windows master-volume
control, a central application state model, automated tests, and extension
points for VLC, browser content, Zoom, MicroSIP and future IR hardware.

## Repository layout

- `src/DementiaComputerButtons.Core`: protocol, state, configuration, service
  interfaces, serial discovery/reconnect, button routing and mock controller.
- `src/DementiaComputerButtons`: .NET 8 WPF diagnostics UI and Windows service
  implementations.
- `firmware/keyestudio-max`: maintainable ATmega328P firmware.
- `firmware/board-identification`: retained minimal first-flash proof sketch.
- `tools/ControllerDiagnostic`: headless discovery/handshake integration check.
- `tests/DementiaComputerButtons.Tests`: parser, state, routing,
  configuration, reconnect, malformed-input and heartbeat tests.
- `installer`: WiX source for the versioned x64 MSI package.
- `docs`: architecture, protocol, hardware, testing and future IR design.

The planned authenticated resident technology platform, WebRTC calling,
cross-platform caregiver/family app, shared photo backgrounds, TV Remote and
Daily Newsletter adapters, and usage reporting are described in
[`docs/resident-platform.md`](docs/resident-platform.md).

For an operator-oriented walkthrough of photos, Google Calendar, media, Zoom
and the touchscreen panel, see [`docs/setup-guide.md`](docs/setup-guide.md).

## Prerequisites

- Windows 11
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Arduino CLI](https://arduino.github.io/arduino-cli/latest/installation/)
- Arduino AVR Boards core and Adafruit NeoPixel library
- Silicon Labs CP210x VCP driver for the KS0501 USB bridge

The development computer currently has .NET SDK 8.0.425, Arduino CLI 1.5.1,
Arduino AVR core 1.8.8 and Adafruit NeoPixel 1.15.5 installed.

## Build and run the Windows application

```powershell
dotnet restore DementiaComputerButtons.sln
dotnet build DementiaComputerButtons.sln --configuration Debug
dotnet run --project src/DementiaComputerButtons/DementiaComputerButtons.csproj
```

Run without hardware by setting `DCB_USE_MOCK=1` in that terminal first. Logs
are JSON Lines files under
`%LOCALAPPDATA%\DementiaComputerButtons\logs`.

The window is organised into Console, Media & Calls, Display & Photos,
Apps & System, Controller, and Hardware Tests tabs. It includes a clickable
3 x 3 preview of the physical panel. Its media settings save a YouTube video/live-stream URL, let the operator browse
for a local VLC video, and chooses whether Stop/Home closes VLC. Settings are
stored under `%LOCALAPPDATA%\DementiaComputerButtons`, outside the executable.
Minimizing the window or clicking its X button hides it from the taskbar and
leaves a Dementia Computer Buttons icon in the notification area beside the
clock. Double-click that icon to restore the console. To stop the controller
application, right-click the icon and select **Exit Dementia Computer Buttons**.

Contact 1 and Contact 2 can each independently use a Zoom link or a standard `sip:`
address for a normal press. Each contact also has a separate **Hold for Zoom**
link. Holding that person's physical button for the configured long-press time
opens the Zoom link without first starting the normal call. MicroSIP is preferred because its command line supports both dialling
and `/hangupall`, allowing Stop/Home to end calls without screen automation. A
registered generic softphone remains a fallback. No credentials are stored in
source code.

TV content starts at the original YouTube watch/live URL in a dedicated
fullscreen browser profile. It deliberately avoids top-level `/embed/` URLs,
which YouTube rejects without a referring page as Error 153. Local video starts
fullscreen and always-on-top in VLC. Stop/Home closes only content launched by Dementia Computer Buttons;
VLC is left running when its checkbox is cleared.

A normal TV-button press opens the configured YouTube URL on release. Holding
the physical TV button for the configured long-press time suppresses that TV
action and opens the configured Spotify URL instead. The setup page allows a
500-10000 ms threshold and defaults to 1500 ms.

The setup page selects Edge or Chrome for both YouTube and Spotify. It also
provides optional contact photos, configurable call names, speaker/headphone
audio profiles, and a display blackout schedule such as 22:00–07:00. Calls wake
the blacked-out display temporarily and take priority over managed media.
Successful audio-profile changes show a large centred speaker or headphone icon;
the ordinary master-volume bar remains at the bottom of the screen.
Blackout can be fully black or show a configurable digital or analogue clock,
day, date and instruction such as `PRESS A BUTTON TO BEGIN`. The operator can
choose 12/24-hour time, date format, colour and brightness. During a scheduled
blackout, any keyboard key, mouse button or physical console button temporarily
wakes the display; mouse movement alone does not. The physical Stop/Home button
re-arms the schedule and blacks the
screen again immediately when the current time is still inside the set period.
While the screen is black, the six illuminated panel buttons use the
controller's lowest non-zero PWM level. Waking the screen restores the configured
panel brightness.
Holding the physical Stop/Home button for the configured long-press time also
blacks out the screen immediately. Its normal Stop action still runs on
button-down, so media and calls are stopped without waiting for the threshold.

The setup page can export all console settings to an indented JSON file and
import that file on another computer. Imports are validated and saved atomically;
an invalid file leaves the current settings unchanged. Media files and contact
photos are referenced by path and must be copied separately.

## Photo wallpaper

The Display & Photos tab can use a local folder maintained by Google Drive for
Desktop. Choose a mirrored folder, or mark a streamed folder as available
offline, then enable wallpaper rotation. The application watches the folder for
new photographs and also rescans it at the configured interval.

Alternatively, select **Google Photos shared album** and paste a link-shared
album URL. No Google sign-in or API key is required. The application checks the
album every 15 minutes, selects the newest-added photo with capture time as the
tie-breaker, and uses Google's capture timestamp for the overlay. The image is
downloaded only when its media ID changes. Its matching description is refreshed
hourly and displayed in full in smaller text along the bottom. A cached copy
remains available during outages; repeated failures back off up to six hours.
The sharing link is not written to logs, but it is included in configuration
exports and must be treated like a password.

Only photographs belonging to the newest capture date are included in the
rotation. EXIF capture time is preferred; the file modification time is used
when a photograph has no capture timestamp. The interval is configurable from
1 to 1440 minutes, subfolders are optional, and **Show next now** advances
immediately. Separate day, date and time lines are rendered at the top right
with a soft glow and directional shadow. When readable EXIF GPS data is present,
a square OpenStreetMap view with a red pin appears above the suburb name at the
bottom right. The location is centred under a large high-contrast pin. EXIF
orientation is applied before scaling, so portrait and upside-down phone photos
display correctly. Map tiles and suburb lookups are cached for offline reuse. The official OFL-licensed
Google Sans Flex variable font and its licence are bundled with the application.
Google Photos downloads often omit EXIF GPS. A map is shown only when the
downloaded image retains valid coordinates; no location is guessed.

Google Drive for Desktop appears in Required applications and can be installed
through the trusted `Google.GoogleDrive` winget package. This implementation
does not require Google account credentials or OAuth tokens inside Dementia
Computer Buttons. Drive performs synchronisation and the application consumes
the resulting local files, so existing wallpaper photos remain usable offline.

Optional call quiet hours can block both incoming and outgoing calls during a
daily local-time range, including ranges across midnight such as 22:00–07:00.
Incoming MicroSIP calls are declined without flashing the panel or showing the
call screen. Setting start and end to the same time blocks calls all day.
Stop/Home also dismisses the Windows Start or Search panel when it is open.

For SIP calls, install MicroSIP and select **Connect MicroSIP incoming calls**.
After restarting MicroSIP, its supported callbacks drive the large call screen
and panel lights. All six controllable lights flash while ringing; any physical
button except Stop answers, while Stop declines. During a call, Stop hangs up.
The call screen shows calling/ringing/connecting/connected state, connected-call
duration, the configured contact photo, and live microphone/speaker peak meters.
The meters use Windows endpoint levels only and never record audio.

When Zoom exposes an incoming call or meeting invitation with accessible Accept
and Decline controls, the application detects it without screen coordinates.
The panel lights flash and either person button answers it; Stop declines it.
Zoom must be running and signed in. Incoming Zoom behaviour should be verified
after Zoom client updates because its accessibility interface is owned by Zoom.

## Calendar and touchscreen panel

The Display & Photos tab accepts Google Calendar's **Secret address in iCal
format**. It is read-only, refreshes every 15 minutes by default, understands
recurring and all-day events, and retains the last good calendar during an
outage. When enabled, the blackout clock screen shows the current month with
today circled, marks dates containing events, and lists today's events below.
The iCal address grants access to the calendar and is included in settings
exports, so treat both as sensitive files.

The Apps & System tab can serve a Crestron-friendly 3 x 3 virtual panel on the
local network. It follows the physical layout and sends button down, up and hold
gestures through the same `ButtonActionService`; it does not duplicate action
logic. Every state and action API request requires the generated 192-bit access
token. The token is held in the URL fragment, which browsers do not send in the
initial page request, then supplied as an authorisation header. Use the panel
only on a trusted LAN or private VPN because its local HTTP traffic is not TLS
encrypted. Regenerate the token if its link is disclosed.

Run all automated tests:

```powershell
dotnet test DementiaComputerButtons.sln
```

## Activity history

The diagnostics window has an **Open activity log folder** button. Each day it
creates a readable `activity-YYYY-MM-DD.txt` file under
`%LOCALAPPDATA%\DementiaComputerButtons\logs`. Entries use local date and time
and record physical button presses, their resolved actions, and state changes
such as YouTube playing, Spotify playing, video playing/finished, calls and Home.
The separate JSONL files in the same folder remain the detailed engineering log.

Run the console connection check:

```powershell
dotnet run --project tools/ControllerDiagnostic/ControllerDiagnostic.csproj
```

## Publish and install on another PC

Create the self-contained application and Windows Installer package:

```powershell
.\tools\Publish-DadConsole.ps1
.\tools\Build-Msi.ps1
msiexec.exe /i .\dist\DementiaComputerButtons-0.1.30-x64.msi
```

The MSI is self-contained and creates an all-users Start Menu shortcut. The
engineering console checks VLC, Zoom, MicroSIP, Spotify and Chrome and offers
trusted `winget` installation actions when needed. The CP210x driver normally
comes through Windows Update. Enable automatic launch with the **Start Dementia
Computer Buttons automatically after Windows sign-in** setting in the console.
Optional appliance-session protection hides ordinary Sign out and Lock actions
and prevents sleep while the controller runs. Its automatic sign-in button uses
Microsoft Sysinternals Autologon; the app never stores the account password.
See [build-and-install.md](docs/build-and-install.md) for clean-machine build,
installation, logging, firmware, upgrade and release instructions.

The Required applications list also checks Arduino CLI. The Arduino connection
section can flash the bundled KS0501 firmware after explicit confirmation. It
only permits the operation after a successful DCB handshake, checks the bundled
HEX file with SHA-256, releases the detected COM port, uploads as
`arduino:avr:uno`, reconnects, and verifies the reported firmware version.

The application checks the public GitHub release channel at startup. A newer
version is offered only when its MSI has a matching SHA-256 release asset;
installation still uses the normal Windows Installer and UAC confirmation.

## Compile and upload firmware

```powershell
arduino-cli core install arduino:avr
arduino-cli lib install "Adafruit NeoPixel"
arduino-cli board list
arduino-cli compile --fqbn arduino:avr:uno firmware/keyestudio-max
arduino-cli upload --fqbn arduino:avr:uno --port COM3 firmware/keyestudio-max
```

Replace `COM3` with the port shown on the machine at upload time. The Windows
application does **not** save or assume that port: it enumerates every available
serial port and accepts only a successful versioned DCB handshake.

## Hardware diagnostics

Move A4 and A5 to right/ON for the matrix. Use D2 and D3 right/ON when testing
the onboard buttons, or left/OFF when the external volume buttons are connected.
Start the WPF application,
wait for “Connected and healthy”, then use individual output controls or **RUN
HARDWARE SELF TEST**. Visual and audible steps ask the operator for confirmation;
they are never marked passed merely because the serial command was acknowledged.

The LEFT button maps to volume down 5%; RIGHT maps to volume up 5%. Volume
changes snap in the pressed direction to the configured 5% grid, so Up from 23%
becomes 25% instead of 28%. Holding for 500 ms then ramps in 5% steps
approximately every 180 ms until release. Their buzzer
earcons are deliberately distinct: descending for down, ascending for up, with a
three-note cue for a long press. All patterns are short and nonblocking.

Windows polls the real Core Audio master volume twice per second. Changes made
through physical buttons, media keys, or the Windows taskbar briefly display a
horizontal volume bar on the matrix before it returns to the connected icon.

The full panel connects eight active-low switches and six on/off LED outputs
directly to the Arduino headers; no extra control chips are required. The two
call buttons have no lights. Every bare LED needs its own series resistor. The
sixth light is ON for the headphone profile and OFF for the speaker profile.
Each profile selects both a Windows output device and microphone; the same
microphone may be chosen for both. Voicemeeter is not required. See
[hardware.md](docs/hardware.md) for the complete pin table before wiring.

## Current hardware state

USB driver, Uno bootloader upload, DCB handshake, heartbeat, controller identity,
matrix I²C acknowledgement and sensor telemetry have been verified on the
connected board. Output commands were acknowledged, and the external
eight-button/six-light panel was operator-confirmed. Some onboard RGB, buzzer
and controlled sensor stimulus checks remain outstanding. See
[testing.md](docs/testing.md) for the precise evidence.
