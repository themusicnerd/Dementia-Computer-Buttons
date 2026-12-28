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

## Zoom outgoing calls

Each person has a normal call action and a separate Hold for Zoom link. A short
press uses the selected normal method. Holding the person's button for the
configured long-press time opens the Zoom link.

To obtain a Zoom link, ask that person to copy their Personal Meeting Room
invite link from the Zoom web portal under Meetings, Personal Room, or from the
Zoom Workplace Meetings area. Paste the entire HTTPS link, including any
`pwd=` section, into Hold for Zoom.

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
