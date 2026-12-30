## Clickable preview and press timing

The Console tab preview now supports Short Press and Long Press, using the same
action routing as the physical controller and touchscreen. Holding a volume
button ramps the volume. Secondary actions run once, without also launching the
short-press action on release. Stop retains its immediate stop behaviour before
entering blackout on a long press.

Set Long Press Time beside the preview (500 to 10000 milliseconds). It applies to
every button. Save settings to update the physical controller and touchscreen;
the preview uses the displayed value immediately. Contact settings now use the
terms Short Press and Long Press.

The timing regression tests cover short presses, the exact threshold, repeat
behaviour and the controller's timing limits.

Validation: all 100 .NET tests passed and the MSI built without warnings or
errors. On this Windows PC the Console tab loaded the saved 2000 ms threshold;
preview mouse clicks produced one DOWN/UP pair and changed volume by one 5%
step. Volume was restored afterward. Sustained mouse holding still needs a
manual check; automated timing tests passed. No serial ports were detected
during this check, so the physical controller was not retested.
