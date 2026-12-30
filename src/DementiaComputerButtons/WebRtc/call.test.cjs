const { test } = require('node:test');
const assert = require('node:assert/strict');
const vm = require('node:vm');
const fs = require('node:fs');

function client() {
    const elements = new Map();
    function node() {
        return { style: { setProperty() {} }, append() {}, remove() {}, insertBefore() {},
            replaceChildren() {}, querySelector() {}, addEventListener() {}, setAttribute() {} };
    }
    const context = vm.createContext({
        window: { chrome: { webview: { postMessage() {}, addEventListener() {} } } },
        document: { getElementById(id) { if (!elements.has(id)) elements.set(id, node()); return elements.get(id); },
            createElement: node, body: node() },
        TextEncoder, TextDecoder, console
    });
    vm.runInContext(fs.readFileSync(__dirname + '/call.js', 'utf8'), context);
    return context;
}

test('direct invitations address the exact selected identity', async () => {
    const context = client();
    const packets = [];
    context.send = (...args) => { packets.push(args); return Promise.resolve(); };
    await vm.runInContext(`
        room = { remoteParticipants: new Map([['yvonne', {identity:'yvonne'}]]),
            localParticipant: { identity:'adrian', publishData: send } };
        dispatch({action:'invite', identity:'yvonne'});
    `, context);
    assert.equal(packets.length, 1);
    assert.equal(packets[0][0][0], 2);
    assert.deepEqual(Array.from(packets[0][1].destinationIdentities), ['yvonne']);
});

test('a departed participant is removed even while their room tracks remain', () => {
    const context = client();
    context.removed = 0;
    vm.runInContext(`
        room = { remoteParticipants: new Map([['yvonne', { identity:'yvonne', trackPublications:
            new Map([['video', {track:{}, isMuted:false}]]) }]]) };
        active = true;
        tiles.set('yvonne', {remove() { removed++; }});
        departed.add('yvonne');
        updateGallery();
    `, context);
    assert.equal(context.removed, 1);
    assert.equal(vm.runInContext("tiles.size", context), 0);
});

test('HD and speech processing start enabled and can be changed live', async () => {
    const context = client();
    const restarted = [];
    context.restart = async options => restarted.push(options);
    await vm.runInContext(`
        room = { localParticipant: { audioTrackPublications: new Map([['audio', {track:{restartTrack:restart}}]]),
            videoTrackPublications: new Map([['video', {track:{restartTrack:restart}}]]) } };
        active = true;
        toggleQuality('speech');
    `, context);
    assert.equal(restarted[0].echoCancellation, false);
    assert.equal(restarted[0].noiseSuppression, false);
    assert.equal(restarted[0].autoGainControl, false);
    assert.equal(vm.runInContext('hdVideo', context), true);
    assert.equal(vm.runInContext('videoCaptureOptions().resolution.height', context), 720);
    await vm.runInContext("toggleQuality('hd')", context);
    assert.equal(restarted[1].resolution.height, 360);
    await vm.runInContext("toggleQuality('hd')", context);
    assert.equal(restarted[2].resolution.height, 720);
});
