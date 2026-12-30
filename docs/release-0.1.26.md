## Call identity and gallery cleanup

The connection status now shows the actual LiveKit identity of this computer.
Use that exact value in the contact settings on the calling computer. Les's
issued pairing identity is resident. An offline or mismatched direct-call target
now shows a configuration message.

Leaving a call sends a departure notification and releases local media tracks.
Other connected users remove the departed person's tile and resize the gallery.

Two JavaScript regression tests cover targeted invitation routing and stale
gallery cleanup. A new call between the family PCs is needed to confirm the
fix in the live environment.
