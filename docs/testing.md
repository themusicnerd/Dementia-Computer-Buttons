# Test record

Test computer date: 2026-09-26 (Australia/Sydney). Board under test: connected
Jaycar XC4417 / Keyestudio KS0501.

## Environment discovery

| Check | Result | Evidence |
|---|---|---|
| Git | PASS | 2.48.1; repository initialized on `main` |
| .NET 8 SDK | PASS | 8.0.425 installed from Microsoft winget package |
| Arduino CLI | PASS | 1.5.1 installed from `ArduinoSA.CLI` winget package |
| AVR core | PASS | `arduino:avr` 1.8.8 |
| CP2102 detection | PASS after repair | `VID_10C4&PID_EA60`, serial 0001 |
| CP210x driver | PASS | Silicon Labs 11.6.0.420; catalog signature valid from Microsoft Windows Hardware Compatibility Publisher |
| Serial port | PASS | COM3 during this session; number is not assumed by software |

Initially the CP2102 had Device Manager problem code 28 and no COM port. The
official signed Silicon Labs universal VCP package was installed, after which it
enumerated normally as `Silicon Labs CP210x USB to UART Bridge (COM3)`.

## Firmware and transport

| Check | Result | Evidence |
|---|---|---|
| Minimal Uno compile | PASS | 1,950 bytes flash, 310 bytes SRAM |
| Uno upload / bootloader | PASS | avrdude programmer `arduino`, 115200, signature `1E 95 0F` |
| Minimal boot identity | PASS | `DCB/1 READY board=KS0501 fw=0.0.1-test` |
| Minimal handshake | PASS | `HELLO DCB/1 KS0501 0.0.1-test` |
| Minimal heartbeat | PASS | `PONG 42` |
| Full firmware compile | PASS | 14,962 bytes (46%) flash; 894 bytes (43%) SRAM |
| Full firmware upload | PASS | uploaded to COM3 as Uno |
| Full identity | PASS | board KS0501, firmware 0.2.2, protocol DCB/1; direct panel flags `pb=1 pl=1` parsed |
| Windows auto-discovery | PASS | console utility enumerated and selected COM3 by handshake |
| Heartbeat | PASS | repeated PONG processing remained healthy |
| Command correlation | PASS | ACK and DATA requests completed |
| Panel command path | PASS | `PANEL ALL OFF`, LED 3 ON/OFF, and brightness 25%/100% all ACKed on the real controller |
| Telemetry | PASS | repeated A6/A7 fields received |
| WPF diagnostics startup | PASS | responsive main window remained running and logged real-board handshake |

Observed sensor samples included light 0–11 and smoothed microphone 0–9. This
confirms the analogue acquisition and serial telemetry path, but response to a
known light/sound stimulus has not yet been operator-verified.

## Peripheral status

| Peripheral | Current status | What is actually known |
|---|---|---|
| HT16K33 matrix bus | PASS | address `0x70` acknowledged; firmware reported `matrix=1` |
| Matrix pixels/orientation | FIXED, RETEST NEEDED | operator found the original 8×16 logical mapping split icons across side-by-side modules; firmware now uses the physical 16×8 arrangement |
| Red/yellow/green LEDs | PASS | operator confirmed all panel lights behave as expected |
| RGB LED 1 and 2 | UNCONFIRMED | independent colour commands ACKed; visual result not observed |
| Buzzer | UNCONFIRMED | 50 ms command ACKed and earcon firmware uploaded; audible result not yet confirmed |
| Left/right buttons | PASS | operator confirmed all eight panel buttons behave as expected |
| Ambient light sensor | PARTIAL PASS | raw values received; controlled stimulus pending |
| Microphone sensor | PARTIAL PASS | smoothed values received; controlled sound stimulus pending |
| IR | NOT INSTALLED | correctly advertised as `ir=0` |
| 8-button / 6-light panel | PASS | operator confirmed all eight buttons and all six lights behave as expected |

For the external panel set D2 and D3 DIP switches left/OFF. For onboard-button
testing set them right/ON. If the matrix reports unavailable, set A4 and A5
right/ON. Use the WPF **RUN
HARDWARE SELF TEST** workflow to obtain and record operator-confirmed results.

## Automated tests

`dotnet test DementiaComputerButtons.sln --configuration Debug` passed 30/30.
Coverage includes handshake/event/telemetry parsing, malformed and oversized
messages, state transitions, configurable button routing, configuration fallback
and validation, COM-number changes, reconnect ordering, heartbeat timeout and
mock-controller development.

On 2026-09-27 the live WPF build started responsively, enumerated Windows render
and capture endpoints without error, and re-established the KS0501 handshake on
COM3 with firmware 0.2.1. A synthetic local named-pipe call event produced
`Home -> IncomingCall -> Home` and exercised the call-screen/flashing-light path.
MicroSIP 3.22.16 was installed successfully through the console's winget action.
A real SIP account and real inbound/outbound call remain to be verified.

Subsequent live testing verified a real incoming SIP event and ringing callback.
An outgoing Adrian call progressed to connected state, remained connected for
approximately 11 seconds, and was ended successfully by the physical Stop button.
The call window's microphone and speaker endpoint meters returned live normalized
peak values. The incoming call was intentionally rejected during overlapping
operator/development button testing, so a clean answer-and-conversation test is
still required.

A later non-call synthetic sequence verified the final UI without button input:
the screen displayed `CONNECTED: PRESS STOP TO END`, an advancing `00:00:04`
duration, two distinct microphone/speaker progress meters, and then returned to
Home. The application remained responsive and logged zero errors during this
sequence. A duplicate Core Audio COM declaration discovered during testing was
replaced with CLSID activation and the volume poller then started without errors.

The September 27 follow-up makes Stop idempotent after a completed call and
observes the managed VLC process exiting naturally. VLC completion now returns
the central state to Home, which switches off the Video light. Stop during an
active SIP call also requests MicroSIP to minimize after hanging up. A daily
plain-text activity log records local timestamps, button presses, resolved
actions and media state. The automated-test total below supersedes the earlier
30/30 result after this revision is built.

The revised solution built with zero warnings and zero errors and passed 31/31
automated tests. This includes the regression that a second Stop press cannot
end an already-ended call or republish stale call state.
Direct verification against the installed MicroSIP process confirmed that the
Windows minimize operation leaves it responsive while its main window is
minimized; the ineffective running-instance `/minimized` approach was not used.

The call quiet-hours and Windows-shell revision built with zero warnings and
zero errors and passed 40/40 automated tests. Coverage includes disabled,
daytime, overnight, boundary and all-day quiet ranges; blocked outgoing calls;
quiet-hours configuration persistence; and Stop requesting shell dismissal.
A live Windows 11 test opened Start/Search (`SearchHost`), invoked Stop, and
verified that the panel closed while Dementia Computer Buttons remained
responsive. No real call was placed or rejected for this test.

The release-readiness revision also passed 47/47 tests in Release configuration
with zero build warnings or errors. The Start with Windows setting was enabled
through the real WPF console, verified against the per-user Windows Run value
with the exact published executable path, then disabled and verified removed.
The final WiX 5.0.2 MSI built with zero warnings or errors. Its Windows Installer
database reports product `Dementia Computer Buttons`, version `0.1.0`, four file
rows, one shortcut row, and five component rows. The final 57,200,640-byte MSI
has SHA-256
`B1E7351C3372A90D0F9CDB827A71E96AAC59153884A5D879E78E742D3D68871C`.
GitHub release tag parsing, update configuration, and checksum-gated update
selection are covered by the additional automated tests.

The 0.1.1 revision embeds the button-grid artwork as the executable and WPF
window icon and explicitly uses the executable icon for the notification area.
Scheduled blackout state now also selects the lowest non-zero panel-light PWM
level and restores configured brightness on keyboard/mouse wake. A live
all-day-schedule test against the connected controller logged 1% when blackout
became active, then 36% immediately after a mouse click woke the screen. The
user configuration was restored byte-for-byte after the test. The Release build
passed 48/48 automated tests. The final 57,499,648-byte 0.1.1 MSI has SHA-256
`FCDBC27D40CF89DB130D9BC60790490765104AFFEC10100B329BF17EA7D514D3`.

The 0.1.2 revision adds Stop/Home long-press blackout, atomic JSON settings
import/export and a confirmed in-application controller firmware workflow.
Automated coverage verifies immediate Stop behavior alongside the later
long-press blackout event, portable settings round trips, legacy configuration
migration, and rejection of malformed imports without replacing live settings.
The updater was then exercised through the live 0.1.2 WPF console against the
connected KS0501 on COM3. It logged firmware update start, completed the verified
Uno upload, reconnected automatically, and accepted success only after the DCB
handshake again reported firmware 0.2.1.
The final 0.1.2 Release build completed with zero warnings and passed 52/52
tests. Its 57,528,320-byte MSI has SHA-256
`3845C97BEF7AACA7CA23198058195F5A3A6C24279A66ADBF20C07BF5EB582A9B`.

## 2026-09-27 blackout clock and configurable hold timing

The 0.1.3 revision adds digital and analogue blackout clocks, 12/24-hour time,
operator-selected date formats, clock colour and brightness, custom wake text,
and a full-black option. Live 3840x2160 tests verified both clock layouts and
confirmed that mouse movement alone leaves blackout active. A mouse button and a
keyboard key each woke it, and the temporary test configuration was restored
byte-for-byte. A full-black capture measured RGB 0,0,0 at screen centre.

Any external console-button DOWN event now wakes blackout after its normal action
runs. The firmware hold threshold is configurable from 500 through 10000 ms and
defaults to 1500 ms. Firmware 0.2.2 was compiled at 14,962 bytes flash and 894
bytes SRAM, then installed through the real WPF firmware-update button on COM3.
The app reconnected and verified 0.2.2. The diagnostic utility subsequently
received ACK responses for 2500 ms and 1500 ms `PANEL LONGPRESS` commands, along
with panel lighting, heartbeat and telemetry checks. Physical hold duration was
not timed by an operator during this automated test.

The Release build completed with zero warnings and passed 53/53 automated tests.
The 57,516,032-byte 0.1.3 MSI has SHA-256
`7B93A542DEC5D02A4D71499FFB4B57DFF6783223E400338416C4A23065BE97A4`.

## 2026-09-27 notification-area close behaviour

Version 0.1.4 changes the main window's X button into a hide-to-notification-area
action. A live Windows test sent the real `WM_CLOSE` message and verified that
the main window and taskbar entry disappeared while the process remained alive
and the COM3 firmware 0.2.2 handshake remained healthy. The notification icon's
right-click menu contains the explicit **Exit Dementia Computer Buttons** command.
Windows session ending also selects the clean shutdown path.

The Release build completed with zero warnings and passed 53/53 automated tests.
The 57,532,416-byte 0.1.4 MSI has SHA-256
`032097D6E50EFE7EBB22095DDA2814518936956DD94534A142771AC0100685F9`.

## 2026-10-16 centred audio-route OSD

Version 0.1.8 adds dedicated vector speaker and headphone icons to the
speaker/headphone profile switch. A successful route change displays its icon
and label in the centre of the screen for four seconds. Endpoint volume events
are suppressed during that interval so Windows cannot replace the route card
with the normal bottom-screen volume bar. Failed switching still reports an
explicit audio-settings error instead of announcing the requested route.

A live Windows test switched to the headphone profile, captured and visually
checked the centred headphone card, then switched a second time to restore the
original profile. The Release build completed with zero warnings and passed
53/53 automated tests. The 57,495,552-byte 0.1.8 MSI has SHA-256
`42E2F958035577F5BBED0E5E76FA45E00880EDEBA6AA633D032CCC717889DAE0`.

## 2026-10-16 Google Drive wallpaper and tabbed console

Version 0.1.9 adds a local Google Drive for Desktop wallpaper source, newest-day
selection, configurable rotation, folder watching, EXIF date/GPS overlays,
manual refresh/advance controls, and a Google Drive installation check. The
engineering console was reorganised into six tabs with persistent Save, Export
and Import controls. Volume actions now snap to the configured 5% grid in the
direction pressed, including hold-repeat events.

The full solution builds with zero warnings and all 66 automated tests pass.
New tests cover newest-day photo selection, cycling and wrapping, persisted
wallpaper settings, and directional volume snapping from off-grid values such
as 23%. Google Drive for Desktop is not installed on this development machine,
so live Drive synchronisation and a real-folder wallpaper rotation remain
operator verification items. No claim is made that those external behaviours
passed on this machine. The 59,273,216-byte 0.1.9 MSI has SHA-256
`73FA2B116795CF9E2AAB4893F7C28C8A00475EEBBADA4DED5BC09554D1D4F96A`.

## 2026-10-16 wallpaper layout and startup hotfix

Version 0.1.10 fixes the 0.1.9 startup failure caused by a WPF progress bar
attempting a two-way binding to the read-only `VolumePercent` property. The
binding is explicitly one-way. Two local launches, including the packaged
Release executable, remained responsive and produced no new matching .NET or
Application Error events.

The wallpaper now renders day, date and time as separate top-right lines. A GPS
photo renders a square OpenStreetMap tile and red coordinate pin above a
reverse-geocoded suburb at the bottom right. Text uses a wider soft shadow plus
a directional drop shadow. The map and suburb are cached for offline reuse.

The real render path was exercised with a generated 1920 by 1080 JPEG carrying
EXIF coordinates for Sydney and an EXIF capture time of 3:42 PM on 16 October
2026. Visual inspection confirmed all three time lines, the square map, red pin,
suburb label, and attribution inside the map. The operator's configuration and
previous wallpaper were backed up and restored after each run. The Release
build completed with zero warnings and all 66 automated tests passed. The
59,285,504-byte 0.1.10 MSI has SHA-256
`D1B4EEA1D911DF8D340EB46F8E62A9FC644967FDEAFC8D0833416E79F2F743A2`.
An unattended upgrade correctly refused to remove the per-machine 0.1.9 install
without elevation (Windows Installer error 1730). The application updater uses
the normal `runas` UAC path; no elevation bypass was attempted. The controller
was not enumerated by Windows during the final launch, so this change does not
add a new physical-controller verification claim.

## 2026-10-16 photo orientation and map marker

Version 0.1.11 applies all eight EXIF orientation transforms before wallpaper
cropping. It also centres the map on the photograph coordinate and replaces the
small marker with a large red pin, white outline, black shadow and white centre
dot. The map viewport uses only the surrounding tiles required for its visible
square and clips them to the frame.

The actual render path was exercised with an asymmetric 1600 by 900 JPEG marked
with EXIF orientation 3, an EXIF capture time, and Sydney GPS coordinates. Visual
inspection confirmed the required 180-degree rotation, a properly clipped square
map, and the large centred marker. The application remained responsive, the
operator's settings and wallpaper were restored, and all 66 automated tests
passed. The 59,285,504-byte 0.1.11 MSI has SHA-256
`FC7DA5E97456B0224C3FA306761F3210E20E2049715CEA285D0CB0BBFDA6E719`.

## 2026-11-08 Google Photos shared albums

Version 0.1.12 adds a Google Photos shared-album wallpaper source based on the
proven parser in Dementia Daily Newsletter. Only HTTPS Google Photos share URLs
and `lh3` through `lh6.googleusercontent.com` image hosts are accepted. Embedded
JSON arrays are parsed without executing page scripts. Selection uses newest
album-added time, then capture time and album order. The source link is absent
from source files and structured logs.

A real link-shared album was tested on this computer. The service followed the
short link, parsed the current records, selected and downloaded the newest-added
photo, retrieved the matching description, preserved Google's capture timestamp,
rendered the wallpaper, and created the offline cache. The tested record had a
738-character description; visual inspection confirmed it was limited to three
small bottom lines with an ellipsis. The downloaded Google image did not contain
EXIF GPS, so the map was correctly omitted. No location was inferred.

The Google source enforces a 15-minute minimum check interval, skips image
downloads when the media ID is unchanged, refreshes descriptions hourly, and
backs repeated failures off to six hours while retaining the cached photo. The
Release build completed with zero warnings and all 75 automated tests passed.
The 59,293,696-byte 0.1.12 MSI has SHA-256
`4E0CC8721E1F546985D408765091E94B6027A37F58A9BE27452FD79ABE6387F7`.

## 2026-11-08 settings save isolation

Version 0.1.13 fixes false total-save failures caused by an optional protected
Windows policy update. Configuration is now persisted before startup and
appliance-mode side effects. A denied optional registry update is logged and
shown as a warning without discarding the other settings. Configuration import
uses the same separation. The local JSON settings file and its directory were
verified writable by the current user on this computer.

The Release build completed with zero warnings and all 75 automated tests
passed. The 59,310,080-byte 0.1.13 MSI has SHA-256
`15A855195AA7185A94181F02F3E18DEE83A53F23D344FE0F0696093E00EFD94F`.

## 2026-11-08 complete Google Photos descriptions

Version 0.1.14 removes the 600-character and three-line limits from Google
Photos descriptions. Paragraph breaks are preserved, text wraps to as many
lines as required, and the renderer progressively reduces the caption font only
when necessary to keep a long description on-screen.

The installed application rendered the current album's 738-character
description completely across five bottom lines with no ellipsis. The date and
time remained unobstructed and the application remained responsive. The
Release build completed with zero warnings and all 75 automated tests passed.
The 59,305,984-byte 0.1.14 MSI has SHA-256
`ECD1DCF296AFC24BE3961FBE5C1237A6DAA05FB95FE5310A6396EAE24A5CBE6B`.

## 2026-12-10 resident platform foundation and caption safe area

Version 0.1.15 introduces platform-neutral contracts for authenticated remote
commands and WebRTC call state, an append-only semantic usage-event store, and
30-day CSV/JSON exports in the Console tab. Remote command tests cover resident
and device binding, expiry and capability denial. Report tests cover time and
resident filtering, malformed historical records, summaries, CSV escaping,
spreadsheet formula neutralisation and JSON export. No network listener or
working remote-control transport is enabled by this foundation.

The Google Photos caption bottom margin was increased to 96 pixels. The current
real cached album photo was rendered at 1920 x 1080 and visually inspected. Its
complete two-line description remained visible with a clear taskbar-safe band
below it, while the day, date and time overlay remained unobstructed.

The Release build completed with zero warnings and all 85 automated tests
passed. Version 0.1.15 was installed on this computer and launched responsively
without an Application event-log error. The 59,322,368-byte MSI has SHA-256
`FBB8D0D53C44D5A09BF8DB2A9579B73218BA324C80ECB43C897EFE9EF679F2A5`.

## 2026-12-28 Zoom long press and incoming call controls

Version 0.1.16 gives each configured person a separate Zoom target. A short
person-button press retains the selected normal call method, while a long press
suppresses that pending action and opens the person's Zoom link. Routing tests
cover both people, release-versus-hold behaviour, suppression of the short call,
and pickup of a detected incoming Zoom invitation.

Incoming detection uses Windows UI Automation only within windows owned by the
Zoom process. It requires both accessible accept and decline controls before it
publishes an incoming call, avoiding coordinate-based automation and false
matches from an ordinary idle Zoom window. Either person button invokes the
accept control and Stop invokes decline through the existing call-state path.

The installed Zoom Workplace client on this computer was identified as version
7.2.5.51704. Its ordinary signed-in window did not expose an incoming invitation,
so a real inbound Zoom invitation still needs an end-to-end human test before
that hardware path can be recorded as verified.

The same revision adds the Google Calendar blackout view and authenticated local
touch panel. Parser tests cover timed, all-day and recurring Google-style iCal
events plus malformed input. Configuration tests cover calendar validation,
refresh settings, touch-panel port persistence and automatic strong-token
generation. The running panel returned HTTP 401 without a token, HTTP 200 with
the correct token, HTTP 400 for an authenticated but invalid button, contained
all eight physical button mappings, used XMLHttpRequest for older panel browsers,
and did not embed its access token in the served HTML. The diagnostics window's
Calendar and Touchscreen sections were visually inspected on this computer.

A real Google Calendar has not yet been connected because its private iCal URL
has not been supplied. The calendar display therefore has parser coverage but
not a live-account result. The complete Debug and Release suites passed all 94
tests with zero build warnings.

Version 0.1.16 was installed on this computer and remained responsive. The
installed authenticated panel returned the expected six live light-state keys,
the configured contact labels and the 2000 ms hold threshold. An idle signed-in
Zoom window produced no false incoming-call event. No new .NET Runtime or
Application Error event was recorded after the installed build started. The
68,734,976-byte MSI has SHA-256
`57C16E3FE0A4EE50329D9AAB13BA29F85F7E8CF926439E100853E5595843EF85`.

## 2026-12-28 photo wallpaper calendar

Version 0.1.17 adds the live Google Calendar to the photo wallpaper, independently
of the optional blackout-screen calendar. The compact Australian Monday-first
month view is placed in the top-right, with the current day circled, event days
marked, and today's appointments directly below it. The existing photo capture
day, date and time are moved below the calendar block.

The private Google Calendar feed configured on this computer refreshed
successfully and parsed two events. The application rendered the real current
Google Photos image at 1920 x 1080. The resulting JPEG was visually inspected:
the calendar appeared in the requested top-right position above the photo date,
28 December was circled, the photo caption remained above the taskbar-safe
margin, and the application remained responsive. There were no events on the
current day, so the overlay correctly displayed "No events today".

The Release solution built with zero warnings and all 94 automated tests passed
before the configuration persistence assertion for the new wallpaper-calendar
option was added. The final 68,780,032-byte MSI has SHA-256
`A053346411CAA6E142783A87D0F092FFE51E42C2B7291F649E4EA51F6C41F6A3`.
The package built successfully. A silent local upgrade could not remove the
existing machine-wide 0.1.16 installation without an Administrator token, so
the published 0.1.17 application was run directly for the live test instead.

## 2026-12-28 live wallpaper clock layout

Version 0.1.18 separates current information from photo metadata. The current
day, date and digital clock are shown above the top-right calendar. The photo
capture day, date and time use a half-sized 24-point treatment in the
bottom-right. The description is constrained to the left-hand region so it
cannot run beneath the photo metadata, map or location area.

The real Google Photos image and live Google Calendar were rendered at
1920 x 1080 and visually inspected. At 11:59 AM every element occupied its
intended region. At precisely 12:00 PM the cached wallpaper file was redrawn and
the clock changed to 12:00 PM. No Google Photos fetch was required for this
minute update. The application remained responsive.

The final layout removes the redundant month-and-year heading above the grid.
It adds bounded TODAY and NEXT 7 DAYS sections below the grid. A clipping region
ends above the photo metadata, guaranteeing that a long event list cannot draw
over the bottom-right photo-taken block. The real wallpaper was rendered again
at 1920 x 1080: the caption and photo metadata sat closer to the taskbar with a
58-pixel safety margin, remained horizontally separate, and all calendar areas
were unobstructed.

The final Release build completed with zero warnings and all 94 automated tests
passed. The 68,771,840-byte version 0.1.18 MSI has SHA-256
`6CF36B6E5120A2E923960C16D657D7E9F2C42B17DF586C55F003AD86CE2A021B`.

## 2026-12-28 adjustable wallpaper offsets

Version 0.1.19 replaces fixed overlay margins with four persisted settings:
top, right, bottom and caption-left offsets. Each is constrained to 0 through
300 pixels and is included in settings export/import. The default left and
right offsets are 24 pixels and the default bottom offset is 42 pixels.

The photo metadata is now rendered as two lines: `Photo Taken:` followed by
`26 December 2026 | 9:40pm`. The live 1920 x 1080 Google Photos wallpaper was
visually inspected. The caption began 24 pixels from the left edge, the clock,
calendar and photo metadata aligned 24 pixels from the right edge, both lower
text regions remained separate, and the application remained responsive.

The final Release build completed with zero warnings and all 94 automated tests
passed. The 68,804,608-byte version 0.1.19 MSI has SHA-256
`3542AAF7D4E60B7CE271185B3276E7C21DDBF84310B9A76A15EFB371E39EE696`.

## 2026-12-28 wallpaper spacing defaults

Version 0.1.20 changes the new-installation wallpaper defaults to Top 0, Right
12, Bottom 60 and Caption from left 20. Configuration loading tests confirm
that a settings file which does not yet contain the offset fields receives
these defaults. The same values were already saved in this computer's active
configuration.

The final Release build completed with zero warnings and all 94 automated tests
passed. The 68,796,416-byte version 0.1.20 MSI has SHA-256
`701120CAF6FAB76A465844057185E1AC2073B3465B3C2F49896FE41E68DC99A0`.

## 2026-12-28 touchscreen labels and audio status

Version 0.1.21 removes the visible Dementia Computer Buttons heading from the
touch panel and uses the full height for the 3 x 3 control grid. All eight
button labels are configurable, with YouTube replacing TV as the default label.
The middle tile shows the active audio route, selected device name, mute state,
volume percentage and bar.

The authenticated live panel was tested with the real Windows audio devices.
With Speakers active at 48 percent, the middle tile showed Speakers, the Poly
Studio P15 device name and 48 percent, while the switch button said Headphones.
After a remote button press the tile changed to Headphones and the button to
Speakers. A second press restored Speakers. The panel was then visually
inspected in Chrome at 1920 x 1080; the heading was absent, YouTube and the
configured contact names were visible, and the centre status tile was clear.

The final Release build completed with zero warnings and all 94 automated tests
passed. The 68,804,608-byte version 0.1.21 MSI has SHA-256
`6C39B6A6527178E33F24A5AED26FD2E42F2FAA5293A3DC1A5553045F02D2986D`.

## 2026-12-28 all-day calendar correction

Version 0.1.22 preserves Google Calendar `VALUE=DATE` start and exclusive end
dates without applying a timezone conversion. A regression test reproduces the
live all-day event and verifies its exact 28 to 29 December date range. Timed
event duration is also reconstructed from the original start and end values.

The real calendar feed and wallpaper were refreshed. Today's previously missing
event appeared under TODAY, and tomorrow's 10:30 AM appointment appeared under
NEXT 7 DAYS. All-day events are displayed using only their title, without an
ALL DAY prefix; future all-day events use their date and title.

The final Release build completed with zero warnings and all 95 automated tests
passed. The 68,767,744-byte version 0.1.22 MSI has SHA-256
`3DDDE9837411D6A42E4F199E83DE9608CDC31F294778BF83C5C842BF41B2B4F1`.
