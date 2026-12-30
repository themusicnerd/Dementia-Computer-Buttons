import assert from 'node:assert/strict';
import { test } from 'node:test';
import worker from './worker.js';

const code = 'ab'.repeat(32);
const env = {
    LIVEKIT_URL: 'wss://test.livekit.cloud',
    LIVEKIT_API_KEY: 'testkey',
    LIVEKIT_API_SECRET: 'only-for-unit-tests-'.repeat(3),
    DCB_ROOM: 'private-test-room',
    DCB_DEVICES: JSON.stringify([{ code, identity: 'resident', name: 'Test Resident' }])
};

function request(credential, body) {
    return new Request('https://tokens.example/token', {
        method: 'POST', headers: credential ? { Authorization: 'Bearer ' + credential } : {}, body
    });
}

test('rejects missing and unrecognized device credentials', async () => {
    assert.equal((await worker.fetch(request(), env)).status, 401);
    assert.equal((await worker.fetch(request('cd'.repeat(32)), env)).status, 401);
});

test('issues fresh short-lived room access for the paired identity only', async () => {
    const response = await worker.fetch(request(code, '{"room":"other","identity":"adrian"}'), env);
    assert.equal(response.status, 200);
    assert.equal(response.headers.get('cache-control'), 'no-store');
    const access = await response.json();
    const claims = JSON.parse(Buffer.from(access.participantToken.split('.')[1], 'base64url'));
    assert.equal(access.serverUrl, env.LIVEKIT_URL);
    assert.equal(claims.sub, 'resident');
    assert.equal(claims.video.room, env.DCB_ROOM);
    assert.equal(claims.video.roomJoin, true);
    assert.equal(claims.video.canPublishData, true);
    assert.deepEqual(claims.video.canPublishSources, ['microphone', 'camera']);
    assert.ok(!claims.video.roomAdmin && !claims.video.roomRecord);
    assert.ok(claims.exp - claims.nbf <= 900);
});
