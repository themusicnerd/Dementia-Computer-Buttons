import { AccessToken, TrackSource } from 'livekit-server-sdk';
import { timingSafeEqual } from 'node:crypto';

export default {
    async fetch(request, env) {
        const headers = { 'Cache-Control': 'no-store' };
        if (new URL(request.url).pathname !== '/token' || request.method !== 'POST') {
            return new Response(null, { status: 404, headers });
        }
        const match = /^Bearer ([a-f0-9]{64})$/i.exec(request.headers.get('Authorization') ?? '');
        if (!match) return new Response(null, { status: 401, headers });

        try {
            const devices = JSON.parse(env.DCB_DEVICES);
            const device = devices.find(entry => /^[a-f0-9]{64}$/i.test(entry.code) &&
                timingSafeEqual(Buffer.from(match[1], 'hex'), Buffer.from(entry.code, 'hex')));
            if (!device) return new Response(null, { status: 401, headers });
            if (new URL(env.LIVEKIT_URL).protocol !== 'wss:' || !env.DCB_ROOM ||
                !device.identity || !env.LIVEKIT_API_KEY || !env.LIVEKIT_API_SECRET)
                throw new Error('Invalid token service configuration');

            const token = new AccessToken(env.LIVEKIT_API_KEY, env.LIVEKIT_API_SECRET, {
                identity: device.identity, name: device.name, ttl: '15m'
            });
            token.addGrant({
                roomJoin: true, room: env.DCB_ROOM, canPublish: true, canSubscribe: true,
                canPublishData: true, canPublishSources: [TrackSource.MICROPHONE, TrackSource.CAMERA]
            });
            return Response.json({ serverUrl: env.LIVEKIT_URL, participantToken: await token.toJwt(),
                identity: device.identity, name: device.name }, { headers });
        } catch {
            return new Response(null, { status: 503, headers });
        }
    }
};
