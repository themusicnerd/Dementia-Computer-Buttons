# Resident technology platform

## Goal

The next product layer connects a resident's Dementia Computer Buttons PC to
trusted family and caregivers. It provides WebRTC calls, permission-controlled
remote assistance, integrations with the TV remote and Dementia Daily
Newsletter projects, shared photo backgrounds, and exportable technology-use
reports.

This is a platform, not a public remote-control port on the resident PC. Every
resident device makes an outbound encrypted connection to an authenticated
service. The service never exposes Arduino serial control, Windows automation,
or an unauthenticated local HTTP listener.

## Components

```text
Family/caregiver app (installable web app)
    | HTTPS + authenticated WSS       | WebRTC media
    v                                 v
Resident Platform API/SignalR      LiveKit SFU + TURN
    |
    +-- identity, households, roles, pairing and command audit
    +-- short-lived WebRTC room tokens
    +-- usage-event store and report generation
    +-- photo/newsletter metadata and signed media URLs
    +-- TV Remote and Daily Newsletter adapters
    |
    | outbound authenticated WSS
    v
Dementia Computer Buttons resident agent
    +-- existing ButtonActionService and SystemStateService
    +-- WebRTC call view hosted in WebView2
    +-- Arduino lights, screen OSD, audio routes and hardware buttons
```

The companion starts as a responsive Progressive Web App. That gives one UI on
Windows, macOS, Linux, iOS and Android and permits installation from modern
browsers. Optional native shells can later add platform-only integrations while
retaining the same web UI and protocol.

## WebRTC calls

Use LiveKit rather than implementing RTP, congestion control, reconnection and
TURN authentication in this repository. The resident WPF application hosts the
LiveKit JavaScript client in WebView2; companion clients use the same room
protocol. The platform backend alone holds the LiveKit API secret and issues a
short-lived, room-scoped participant token after authorizing the caller.

WebRTC still requires signalling and normally needs TURN for difficult NAT and
firewall environments. A production self-hosted LiveKit deployment requires
trusted TLS certificates and correctly exposed media/TURN ports. LiveKit Cloud
is the lower-operations pilot option; self-hosting remains possible later.

Calls use the existing `ICallService` states and appliance behaviour:

- an incoming call stops managed media and flashes all panel lights;
- any resident button can answer and Stop rejects;
- a connected call uses the existing large name/photo call screen and meters;
- Stop ends the call, restores Home and hides the call interface;
- auto-answer is off by default and can be limited to explicitly trusted people;
- call recording is off by default and is a separate consent-controlled feature.

The new `IRealtimeCallService` is deliberately only a contract in this phase.
No fake WebRTC path is presented as working before the signalling service and a
second test device exist.

References:

- [WebRTC signalling overview](https://developer.mozilla.org/en-US/docs/Web/API/WebRTC_API/Signaling_and_video_calling)
- [LiveKit connection and fallback behaviour](https://docs.livekit.io/intro/basics/connect/)
- [LiveKit self-hosting deployment](https://docs.livekit.io/transport/self-hosting/deployment/)
- [WebView2 camera and microphone permissions](https://learn.microsoft.com/microsoft-edge/webview2/reference/winrt/microsoft_web_webview2_core/corewebview2permissionkind)

## Identity, pairing and authorization

Caregivers sign in to the platform through an OpenID Connect provider with MFA
or passkeys. A household contains residents, caregiver memberships and paired
devices. Roles are not enough by themselves: each membership receives explicit
capabilities such as `calling.webrtc`, `console.buttons`, `tv.remote`,
`newsletter`, or `usage.reports`.

Device pairing uses a one-time code or QR code shown on the resident console.
The resulting rotating device credential belongs in Windows Credential Manager
or a DPAPI-protected file, never `appsettings.json`. API keys and LiveKit secrets
exist only on the server.

Every remote command contains a unique ID, resident and device IDs, actor,
capability, issue time and expiry. The resident agent checks identity,
capability, lifetime, replay and current local policy before dispatch. Commands
expire within seconds and are idempotent. The initial implementation includes
the platform-neutral envelope and lifetime/capability validator; authenticated
transport and replay storage come with the server.

Remote assistance has three local modes per capability:

1. Disabled.
2. Ask on the resident screen.
3. Allow named trusted caregivers.

Remote actions go through the same semantic action dispatcher as physical
buttons. They do not synthesize mouse coordinates or bypass call/media state.
The resident screen and event report clearly identify a remote action and its
actor. ASP.NET Core SignalR hubs must require authentication and authorize each
method; allowed CORS origins are explicit rather than wildcarded.

References:

- [SignalR authentication and authorization](https://learn.microsoft.com/aspnet/core/signalr/authn-and-authz)
- [SignalR security considerations](https://learn.microsoft.com/aspnet/core/signalr/security)

## Shared photo backgrounds

One resident photo-feed service normalizes each image into a `PhotoAsset` with
capture time, description, optional GPS/location, orientation, checksum and
privacy policy. It caches the source once and supplies signed, expiring image
URLs to authorized devices. Google Photos shared links are kept server-side and
are never sent to every family client.

All platforms can display the same rotating photo, date/time, location, map and
description inside the companion app. OS wallpaper integration is a separate
capability:

- Windows, macOS and Linux native shells may set the desktop background;
- Android may set wallpaper after the user grants the relevant permission;
- iOS clients show the live background inside the app and offer an explicit
  save/share workflow because silent automatic system-wallpaper replacement is
  not a portable app capability.

Each client retains a small offline cache and only downloads a changed asset.
Caption layout uses platform safe areas so it stays above taskbars, home
indicators and navigation bars.

## TV Remote and newsletter integration

The platform defines adapters rather than linking repositories directly into
the desktop executable:

- `ITvRemoteConnector`: reports supported commands and sends an authorized
  command to the TV remote project. Friendly operations include power, volume,
  input and channel functions. Raw IR codes remain on the resident side.
- `INewsletterConnector`: reads the current newsletter status, requests a safe
  refresh/print action, and links the family app to an edition. Newsletter
  content and Google credentials remain owned by the newsletter system.

Both connectors run server-side with scoped credentials, timeouts, health
status, audit events and graceful failure. The companion sees capabilities,
not implementation-specific URLs or secrets.

## Usage events and reports

The desktop now writes a separate append-only JSON Lines event stream under
`%LOCALAPPDATA%\DementiaComputerButtons\usage`. Events use stable semantic names
such as `button.press`, `media.youtube.open`, `media.spotify.open`,
`media.orientation-video.play`, `call.start`, `audio.route-toggle` and
`display.blackout`. Call targets, media URLs and photo descriptions are not put
in the report stream.

The Console tab exports the previous 30 days as CSV or JSON. CSV cells are
escaped and spreadsheet-formula prefixes are neutralized. Malformed historical
lines are skipped rather than preventing a report. The server can later ingest
the same schema, deduplicate by event ID and produce resident/time/category
summaries. Reports must distinguish requested actions from confirmed outcomes;
they must not claim that a resident watched content merely because it opened.

Retention is configurable, access is a separate capability, and every report
export is itself audited. Reports are intended to understand whether the
technology is useful and reliable, not to infer health or cognition.

## Delivery phases

1. **Local foundation (current):** shared contracts, secure remote-command
   validation, append-only usage events, CSV/JSON exports, cross-platform design.
2. **Two-PC WebRTC pilot:** authenticated platform service, LiveKit pilot,
   WebView2 call screen, second Windows companion browser, explicit pairing.
3. **Companion PWA:** household login, contacts, calls, remote console preview,
   shared photo background and usage dashboard on all target platforms.
4. **System adapters:** connect TV Remote and Dementia Daily Newsletter through
   capability-scoped server adapters.
5. **Native enhancements:** optional desktop/mobile wrappers for OS wallpaper,
   notifications and device-specific accessibility while preserving the PWA.

