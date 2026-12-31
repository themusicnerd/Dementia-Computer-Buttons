## Compact floating calling strip

Enable the optional borderless calling strip on the Console tab. Choose phone
calls, video calls, or both. Each button has the contact's configured name and a
phone or camera icon. Video can use LiveKit or Zoom; phone uses the existing SIP
details. The strip has no title bar, X button or ready message.

Right-click the strip for a menu with Close Panel. The notification-area menu
toggles between Show Calling Panel and Hide Calling Panel beside Exit.
Reopen it from the console or tray menu. Drag
a gap to move it, then save settings to remember its position. It stays available
when the console is in the tray, respects quiet hours, and hides during blackout
and connected full-screen LiveKit calls. Missing call details disable buttons.
Existing configurations keep the strip disabled until enabled.

All 118 automated tests pass, including configuration export/import, safe defaults,
phone/video target selection, and visibility during calls, blackout and dismissal.
The Windows application builds successfully. The panel was enabled and saved on
the development PC, and startup logs confirmed the compact strip opened.
The context menu and live calls through the new strip still need a manual check.
