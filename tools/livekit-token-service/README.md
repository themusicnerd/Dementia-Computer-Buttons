# Family call token service

Deploy one Cloudflare Worker for the household. Each Windows PC gets one
private pairing link. It can then request new 15-minute LiveKit tokens when
starting the app or reconnecting. A healthy call stays connected.

## Set up once

Open PowerShell in this directory. Sign in to your Cloudflare account through
Wrangler and complete the browser prompt. Your account needs a workers.dev
subdomain or another HTTPS address for the Worker.

```powershell
npm ci
npx wrangler login
npx wrangler deploy
```

Save the deployment’s HTTPS address for the next step. The token endpoint
rejects requests until its secrets are configured. Run each command below and
paste the requested value into Wrangler’s prompt.

| Command | Value to enter |
|---|---|
| `npx wrangler secret put LIVEKIT_URL` | LiveKit project WSS URL |
| `npx wrangler secret put LIVEKIT_API_KEY` | Existing LiveKit project API key |
| `npx wrangler secret put LIVEKIT_API_SECRET` | Matching LiveKit API secret |
| `npx wrangler secret put DCB_ROOM` | One private room name for the household |

Run `node setup-links.mjs`. Enter the Worker’s HTTPS address, then add these
identities and names. Press Enter at the next identity prompt to finish.

| Identity | Name | Role assigned by the app |
|---|---|---|
| `resident` | Les | Resident |
| `yvonne` | Yvonne | Family |
| `adrian` | Adrian | Family |

Run `npx wrangler secret put DCB_DEVICES` and paste the JSON printed by the
helper. Keep that JSON private. Share only each PC’s own link with its operator.
In **Media & Calls**, paste the link into **Pairing link** and select **Pair this
PC**. The first successful connection starts the room.

The device mapping is the authority for the room and identity. The app protects
each pairing link with Windows user encryption. A settings export carries
neither the link nor the short-lived token issued by the Worker.

To revoke a device, remove its entry from the DCB_DEVICES secret. Leave the other
entries in place when updating the secret. This blocks future token issuance.
To remove an already-connected device immediately, remove that participant from
the LiveKit room as well.

Run `npm test` to verify token issuance and device authorization locally.
