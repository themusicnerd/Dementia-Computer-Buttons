# Dementia Computer Buttons setup guide

This guide is also installed with the application. Open the console, select
Apps & System, then choose Open setup help.

## Save settings

Choose Save settings after making changes. Export settings creates a portable
JSON backup. The export contains private calendar and panel access links, so
store it securely.

## Google Calendar

1. Open Google Calendar in a web browser.
2. Open Settings, then select the calendar under Settings for my calendars.
3. Open Integrate calendar.
4. Copy Secret address in iCal format. Do not use the public address.
5. In Dementia Computer Buttons, open Display & Photos.
6. Enable Show Google Calendar and Show calendar on the photo wallpaper.
7. Paste the full HTTPS address into Secret iCal URL, then save settings.
8. Choose Refresh now. The status line reports the last successful refresh.

The feed is read-only and refreshes every 15 minutes by default. The current
date and live digital clock appear above the month grid in the top-right.
Sections for today's appointments and the next seven days appear below the
grid, and the current day is circled. The
clock is redrawn locally once per minute without downloading the album again.
The smaller photo capture date remains in the bottom-right. The same calendar
can also be shown on the clock and blackout screen.

Wallpaper spacing can be adjusted directly in Display & Photos. Top moves the
current date, clock and calendar down from the top edge. Right moves every
right-side overlay inward. Bottom moves the caption and photo information up
from the taskbar. Caption from left controls the caption's left margin. Values
are in pixels from 0 to 300; choose Save settings to apply them.
The defaults are Top 0, Right 12, Bottom 60 and Caption from left 20.

Treat the secret iCal URL like a password. Anyone who has it can read the
calendar. Google lets you reset the URL if it is accidentally shared.

## LiveKit family calls with automatic renewal

On each PC, open Media & Calls, paste its private pairing link into Pairing link
and choose Pair this PC. This fills in the server URL, name and Resident or Family
role. Wait for the family room to show as connected. The pairing credential is
protected by Windows for the signed-in user and stays outside settings exports.
Use the same Windows account that will normally run this app.

Use the exact LiveKit identity for each contact you want to call directly.
Use `les` for Les, `yvonne` for Yvonne and `adrian` for Adrian. For the
one-time service setup and link generation, see tools/livekit-token-service/README.md
in the source repository.

## LiveKit family calls with a manual test token

In LiveKit Cloud, open Settings, API keys, then open the three-dot menu on
an existing API key and select Generate token.

The pilot uses a private LiveKit Cloud room. Create a room with an opaque name
and issue separate room-scoped join tokens for Les and each family member.
Use the identity `les` for Les. Keep the LiveKit API secret in the Cloud
project or token service. The app takes only the project WSS URL and a resident
join token. Treat join tokens as passwords. Settings exports include the saved
resident token.

In Media & Calls, enter the person's name and computer label under This computer.
Mark family installations as Family computer. Enable LiveKit family calls,
enter the URL and the token issued for this computer, and save. In each contact's
settings, enter the exact identity from that person's token under LiveKit identity.
Choose LiveKit for Short Press or Long Press to ring just that identity. Use Join family
call to invite the group in
the shared family room. Each family member opens the bundled WebRtc/index.html
page, enters their own token and selects Call / join. Serve the complete WebRtc
folder over HTTPS for remote browser use. Localhost works for a same-PC test.
Several family members can join using distinct identities. The pilot uses one
shared room. With the Windows app running and connected on both ends,
starting a call rings the other online Windows participants in the room.
A PC marked Family computer waits for an invitation or for its user to select
Join family call. Browser guests can use the join page copied from Media & Calls
and their own token. Joining from a browser with the microphone active rings Les.
Each computer needs a distinct identity. An offline PC needs the browser link
or needs to start the app. Automatic token renewal requires a token service.

Les answers with any button except Stop. Stop declines or ends the call.
Enable auto-answer only for a private room whose join tokens go exclusively to
trusted callers. Call quiet hours also apply to these calls.

Enable the recording control if wanted. After everyone agrees, select Start
recording on Les's connected call screen, or enable auto-record for this
private room after everyone agrees to automatic recording. Tell participants they can join a
recorded call and obtain agreement again if someone joins mid-call. The app
stops recording when membership changes. Open call history in Media & Calls
to find date-stamped WebM audio and any matching TXT transcript.

For transcription, run or deploy the Python worker in tools/livekit-transcriber
using project credentials in its environment. Set DCB_FAMILY_ROOM to the room
name and dispatch the named dcb-transcriber agent to that room. The worker uses
LiveKit Inference for speech-to-text and forwards final segments back to Les's
PC while recording is active. A worker must be present at recording start.

Build prerequisite for this client:

```powershell
Push-Location src/DementiaComputerButtons/WebRtc
npm ci --ignore-scripts
Pop-Location
```

## Floating calling panel

On the Console tab, enable **Floating calling panel**, choose **Phone Calls**,
**Video Calls**, or both, and select LiveKit or Zoom for video. Click **Save
settings**. The strip stays available when the console is minimized to the tray
and starts automatically with the app when enabled. New installations leave it
disabled until selected.

Buttons show each person's configured name with a phone or video-camera icon.
Phone calls use that person's short-press SIP target, or the separate Long Press
SIP target when their short-press method is something else. Video calls use their
LiveKit identity or Zoom link from Media & Calls. Missing details disable the
corresponding button; its tooltip explains what to configure. LiveKit also offers
a **Family** video button. Quiet hours still apply.

The strip has no heading, close button or ready message. Right-click anywhere
on it and choose **Close Panel** to hide it without quitting the app or ending a
call. The notification-area icon's right-click menu has **Show Calling Panel**
or **Hide Calling Panel** beside the app's Exit option. Reopen it with that menu
or **Show Calling Panel** in the console.
Drag the background or a gap between buttons to reposition it. Save settings in
the console to remember the position. Settings export/import includes these
choices. The strip hides during blackout and connected full-screen LiveKit calls,
and returns afterward unless you dismissed it. Answer/decline and leave buttons
appear when relevant. Call failures use the existing on-screen display.

## Zoom outgoing calls

Each person has separate Short Press and Long Press call methods. Select SIP,
Zoom or LiveKit for each under Media & Calls. If Long Press is set to Zoom,
pressing the person's button for the configured time opens their Zoom link.
Set the shared Long Press Time beside the clickable preview on the Console
tab, then save settings. The preview supports both Short Press and Long Press.

To obtain a Zoom link, ask that person to copy their Personal Meeting Room
invite link from the Zoom web portal under Meetings, Personal Room, or from the
Zoom Workplace Meetings area. Paste the entire HTTPS link, including any
`pwd=` section, into the Long Press Zoom link field.

A Personal Meeting Room link joins the room. It does not itself ring the owner.
The owner must start the meeting, or enable Join Before Host if that behaviour
is suitable. A Waiting Room may require the owner to admit the resident. On the
first use, the browser may ask permission to open Zoom Workplace. Select the
remember or always allow option when Windows offers one.

## Zoom incoming calls

Zoom Workplace must be installed, running and signed in. Do Not Disturb must be
off. Add the resident and callers as Zoom contacts. The caller starts a meeting,
opens Participants, chooses Invite, then selects the resident from Contacts.

When Zoom presents accessible Join and Decline controls, all panel lights flash.
Either person button answers; Stop declines. No Zoom auto-answer setting is
required or recommended. Dementia Computer Buttons activates Zoom's Join button
so the resident still controls whether the call is answered. This must be
tested once with the Zoom version and account used on the resident computer.

Zoom Phone is a separate paid telephone product and is not required for direct
Zoom meeting invitations.

## Media

In Media & Calls, select Edge or Chrome and enter the full YouTube or live-stream
address. Enter the Spotify address used by a long TV-button press. Browse to a
local video for VLC. VLC videos play once. The Stop closes video option controls
whether Stop ends a launched local video.

## Touchscreen web panel

In Apps & System, enable the local virtual button panel, save settings, and copy
the displayed panel address. Open that address on a trusted touchscreen on the
same private network. The access token authorises button actions; do not expose
the panel directly to the public internet.

The eight button names can be changed in the Touchscreen web buttons section.
The TV action is labelled YouTube by default. The centre tile shows the active
Speakers or Headphones route, selected Windows device, mute state, volume
percentage and a level bar. The audio-switch button describes its destination:
it says Headphones while speakers are active and Speakers while headphones are
active. Both destination labels are editable.

## Troubleshooting

The Controller tab shows the serial port, firmware and live input values. The
Apps & System tab reports missing applications and can install supported apps
from trusted package sources. Plain-text and structured logs are stored under:

`%LOCALAPPDATA%\DementiaComputerButtons\logs`

If the calendar does not appear, confirm that wallpaper rotation, Google
Calendar, and Show calendar on the photo wallpaper are enabled. Choose Save
settings, Refresh now, then check the calendar status line.
