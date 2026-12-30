'use strict';

const host = window.chrome?.webview;
const element = id => document.getElementById(id);
const status = element('status');
let room;
let active = false;
let cameraStarted = false;
let selectedCameraId = '';
let speechProcessing = true;
let hdVideo = true;
let qualityChanging = false;

function audioCaptureOptions() {
    return { echoCancellation: speechProcessing, noiseSuppression: speechProcessing,
        autoGainControl: speechProcessing };
}

function videoCaptureOptions() {
    return { ...(selectedCameraId ? { deviceId: { exact: selectedCameraId } } : {}),
        resolution: hdVideo ? { width: 1280, height: 720, frameRate: 30 }
            : { width: 640, height: 360, frameRate: 24 } };
}

function showQualityControls(visible) {
    for (const [id, enabled, title] of [['speech', speechProcessing, 'Speech Processing'],
        ['hd', hdVideo, 'HD Video']]) {
        const button = element(id);
        button.hidden = !visible;
        button.textContent = title + (enabled ? ' On' : ' Off');
        button.setAttribute('aria-pressed', String(enabled));
    }
}

async function toggleQuality(kind) {
    if (!active || !room || qualityChanging) return;
    qualityChanging = true;
    const currentRoom = room;
    const oldSpeech = speechProcessing;
    const oldHd = hdVideo;
    if (kind === 'speech') speechProcessing = !speechProcessing;
    else hdVideo = !hdVideo;
    element('speech').disabled = element('hd').disabled = true;
    try {
        if (kind === 'speech') {
            const publication = [...currentRoom.localParticipant.audioTrackPublications.values()]
                .find(publication => publication.track);
            if (publication) await publication.track.restartTrack(audioCaptureOptions());
        } else {
            const publication = [...currentRoom.localParticipant.videoTrackPublications.values()]
                .find(publication => publication.track);
            if (publication) await publication.track.restartTrack(videoCaptureOptions());
        }
        status.textContent = '';
    } catch {
        speechProcessing = oldSpeech;
        hdVideo = oldHd;
        status.textContent = 'Could Not Change Call Quality';
    } finally {
        if (!active || room !== currentRoom) {
            for (const publication of currentRoom.localParticipant.trackPublications.values())
                publication.track?.stop();
        }
        qualityChanging = false;
        element('speech').disabled = element('hd').disabled = false;
        showQualityControls(active);
    }
}
let selfTrack;
let ignored = false;
let waiting = false;
let preparing = false;
let familyMode = false;
let autoRecord = false;
let autoRecordStarted = false;
let invitedBy;
let directPeer;
let personName = '';
let operation = 0;
let hadParticipants = false;
let recorder;
let mixer;
let destination;
const audioSources = new Map();
const historyTopic = 'dcb.recording';
const invitationTopic = 'dcb.call';
const tiles = new Map();
const departed = new Set();

function updateGallery() {
    const gallery = element('tracks');
    const guests = active && room ? people().filter(acceptsMediaFrom).filter(person =>
        [...person.trackPublications.values()].some(publication => publication.track && !publication.isMuted)) : [];
    const identities = new Set(guests.map(person => person.identity));
    for (const [id, tile] of tiles) {
        if (!identities.has(id)) {
            tile.remove();
            tiles.delete(id);
        }
    }
    for (const person of guests) {
        if (tiles.has(person.identity)) continue;
        const tile = document.createElement('section');
        tile.className = 'person';
        const name = person.name || person.identity;
        const initial = document.createElement('span');
        initial.className = 'initial';
        initial.textContent = [...name][0]?.toUpperCase() || '?';
        const label = document.createElement('span');
        label.className = 'person-name';
        label.textContent = name;
        tile.append(initial, label);
        gallery.append(tile);
        tiles.set(person.identity, tile);
    }
    for (const person of guests) {
        const video = tiles.get(person.identity)?.querySelector('video');
        if (video) video.hidden = ![...person.videoTrackPublications.values()]
            .some(publication => publication.track && !publication.isMuted);
    }
    const columns = Math.max(1, Math.ceil(Math.sqrt(guests.length)));
    gallery.style.setProperty('--columns', columns);
}

function people() {
    return [...room.remoteParticipants.values()].filter(participant => !participant.isAgent && !departed.has(participant.identity));
}

function talkingParticipants() {
    return people().filter(person => acceptsMediaFrom(person) && [...person.audioTrackPublications.values()]
        .some(publication => !publication.isMuted));
}

function acceptsMediaFrom(participant) {
    return !directPeer || participant.identity === directPeer;
}

function report(state) {
    host?.postMessage(state);
}

function reportIncoming(name) {
    host?.postMessage({ kind: 'incoming', name: name || 'Family' });
}

function updateParticipants() {
    if (!room) return;
    updateGallery();
    const count = talkingParticipants().length;
    if (!count && hadParticipants) {
        ignored = false;
        if (host) finishWhenFamilyLeaves();
    }
    hadParticipants = count > 0;
    if (count && host && waiting && !directPeer) dispatch({ action: 'start' });
    else if (count && host && !familyMode && !active && !ignored && !preparing)
        reportIncoming(talkingParticipants()[0].name);
    if (active) {
        report(count ? 'connected' : 'ringing');
        if (count) startDefaultCamera();
        if (host && count && autoRecord && !autoRecordStarted) {
            autoRecordStarted = true;
            startRecording().catch(showRecordingError);
        }
    }
}

function startDefaultCamera() {
    if (cameraStarted) return;
    cameraStarted = true;
    setCamera(true);
}

function showSelfView(track) {
    if (selfTrack) selfTrack.detach().forEach(node => node.remove());
    selfTrack = track;
    const preview = element('self-view');
    preview.hidden = !track;
    if (track) {
        const video = track.attach();
        video.muted = true;
        preview.insertBefore(video, preview.firstChild);
    }
}

function showRecordingError() {
    element('recording').textContent = 'Recording unavailable';
    element('recording').hidden = false;
}

async function finishWhenFamilyLeaves() {
    await stopCall();
    ignored = false;
}

function addRecordingTrack(track) {
    if (!destination || track.kind !== 'audio' || audioSources.has(track)) return;
    const source = mixer.createMediaStreamSource(new MediaStream([track.mediaStreamTrack]));
    source.connect(destination);
    audioSources.set(track, source);
}

async function startRecording() {
    if (!active || !people().length || recorder) return;
    mixer = new AudioContext();
    await mixer.resume();
    if (!active) {
        await mixer.close();
        return;
    }
    destination = mixer.createMediaStreamDestination();
    for (const participant of [room.localParticipant, ...people()]) {
        for (const publication of participant.audioTrackPublications.values()) {
            if (publication.track) addRecordingTrack(publication.track);
        }
    }
    let writes = Promise.resolve();
    recorder = new MediaRecorder(destination.stream, { mimeType: 'audio/webm;codecs=opus' });
    const id = crypto.randomUUID();
    host.postMessage({ kind: 'recording-start', id });
    recorder.ondataavailable = ({ data }) => {
        if (!data.size) return;
        writes = writes.then(async () => {
            const bytes = new Uint8Array(await data.arrayBuffer());
            let binary = '';
            for (const byte of bytes) binary += String.fromCharCode(byte);
            host.postMessage({ kind: 'audio', id, data: btoa(binary) });
        });
    };
    recorder.onstop = async () => {
        await writes;
        host.postMessage({ kind: 'recording-end', id });
        await mixer.close();
        audioSources.clear();
        mixer = destination = recorder = undefined;
        element('record').disabled = false;
    };
    recorder.start(1000);
    signalRecording(true);
    element('recording').textContent = 'Recording audio';
    element('recording').hidden = false;
    element('record').textContent = 'Stop Recording';
}

function stopRecording() {
    if (recorder?.state !== 'recording') return;
    recorder.stop();
    signalRecording(false);
    element('record').disabled = true;
    element('record').textContent = 'Start Recording';
    element('recording').hidden = true;
}

function signalRecording(enabled) {
    room?.localParticipant.publishData(new Uint8Array([Number(enabled)]), {
        reliable: true, topic: historyTopic
    }).catch(() => {});
}

function enableRecordingControls() {
    element('record').hidden = false;
    element('record').onclick = async () => {
        if (recorder) stopRecording();
        else if (window.confirm('Has everyone agreed to have the call recorded?'))
            await startRecording().catch(showRecordingError);
    };
}

async function connect(url, token) {
    if (!window.LivekitClient) throw new Error('LiveKit client files are missing.');
    const { Room, RoomEvent } = LivekitClient;
    room = new Room({ adaptiveStream: true });
    if (host) room.on(RoomEvent.DataReceived, (data, participant, _, topic) => {
        if (topic !== invitationTopic || !participant || participant.isAgent) return;
        if (data[0] === 5) {
            departed.add(participant.identity);
            for (const publication of participant.trackPublications.values())
                publication.track?.detach().forEach(node => node.remove());
            updateParticipants();
            return;
        }
        if ([1, 2, 4].includes(data[0])) departed.delete(participant.identity);
        if (data[0] === 0 && invitedBy === participant.identity && !active) {
            invitedBy = undefined;
            report('ended');
        } else if (data[0] === 3 && waiting && directPeer === participant.identity) {
            stopCall();
        } else if (data[0] === 4 && waiting && directPeer === participant.identity) {
            dispatch({ action: 'start' });
        } else if ((data[0] === 1 || data[0] === 2) && !active && !waiting && !preparing && !invitedBy) {
            invitedBy = participant.identity;
            directPeer = data[0] === 2 ? participant.identity : undefined;
            reportIncoming(new TextDecoder().decode(data.subarray(1, 321)) || participant.name);
        }
    });
    if (host) room.registerTextStreamHandler('lk.transcription', async (reader, participant) => {
        if (!participant || !room.remoteParticipants.get(participant.identity)?.isAgent ||
            !recorder || recorder.state !== 'recording' ||
            reader.info.attributes?.['lk.transcription_final'] !== 'true') return;
        const currentRecording = recorder;
        const text = await reader.readAll();
        if (recorder === currentRecording && text.trim())
            host.postMessage({ kind: 'transcript', speaker: reader.info.attributes['dcb.speaker'] || 'Family', text });
    });
    room.on(RoomEvent.DataReceived, (data, participant, _, topic) => {
        if (topic !== historyTopic || !['les', 'resident'].includes(participant?.identity)) return;
        element('recording').textContent = 'Call audio is being recorded';
        element('recording').hidden = data[0] !== 1;
    });
    room.on(RoomEvent.TrackSubscribed, (track, _, participant) => {
        updateGallery();
        const target = track.kind === 'video' ? tiles.get(participant.identity) : document.body;
        if (target) {
            const player = track.attach();
            if (track.kind === 'video') target.insertBefore(player, target.lastChild);
            else target.append(player);
        }
        addRecordingTrack(track);
    });
    room.on(RoomEvent.TrackUnsubscribed, track => {
        track.detach().forEach(node => node.remove());
        audioSources.get(track)?.disconnect();
        audioSources.delete(track);
        updateGallery();
    });
    room.on(RoomEvent.TrackPublished, (publication, participant) => {
        departed.delete(participant.identity);
        if (active && acceptsMediaFrom(participant)) publication.setSubscribed(true);
        updateParticipants();
    });
    room.on(RoomEvent.TrackUnpublished, updateParticipants);
    room.on(RoomEvent.TrackMuted, updateParticipants);
    room.on(RoomEvent.TrackUnmuted, updateParticipants);
    room.on(RoomEvent.ParticipantConnected, participant => {
        departed.delete(participant.identity);
        updateParticipants();
        if (host && !participant.isAgent) {
            stopRecording();
            if (waiting && acceptsMediaFrom(participant)) sendInvitation(directPeer ? 2 : 1).catch(() => {});
        }
    });
    room.on(RoomEvent.ParticipantDisconnected, participant => {
        departed.add(participant.identity);
        if (!active && invitedBy === participant.identity) {
            invitedBy = undefined;
            directPeer = undefined;
            report('ended');
        }
        updateParticipants();
    });
    room.on(RoomEvent.AudioPlaybackStatusChanged, () => {
        element('sound').hidden = room.canPlaybackAudio;
    });
    room.on(RoomEvent.Disconnected, () => {
        stopRecording();
        operation++;
        active = false;
        showQualityControls(false);
        cameraStarted = false;
        showSelfView();
        room = undefined;
        element('tracks').replaceChildren();
        tiles.clear();
        element('leave').hidden = true;
        element('join').hidden = Boolean(host);
        status.textContent = 'Disconnected';
        report('offline');
    });
    await room.connect(url, token, { autoSubscribe: false });
    departed.clear();
    host?.postMessage({ kind: 'identity', identity: room.localParticipant.identity });
}

function subscribe(enabled) {
    for (const participant of room.remoteParticipants.values()) {
        for (const publication of participant.trackPublications.values()) {
            publication.setSubscribed(enabled && acceptsMediaFrom(participant));
        }
    }
}

async function startCall() {
    if (active || preparing) return;
    waiting = false;
    preparing = true;
    const current = room;
    const request = ++operation;
    const authorized = directPeer
        ? [directPeer, ...[...current.remoteParticipants.values()].filter(person => person.isAgent).map(person => person.identity)]
        : [];
    current.localParticipant.setTrackSubscriptionPermissions(!directPeer,
        authorized.map(participantIdentity => ({ participantIdentity, allowAll: true })));
    try { await current.localParticipant.setMicrophoneEnabled(true, audioCaptureOptions()); }
    finally { preparing = false; }
    if (request !== operation || room !== current) {
        await current.localParticipant.setMicrophoneEnabled(false);
        return;
    }
    active = true;
    showQualityControls(true);
    element('leave').hidden = false;
    if (host && directPeer && invitedBy) {
        await sendInvitation(4);
        invitedBy = undefined;
    }
    subscribe(true);
    await current.startAudio().catch(() => { element('sound').hidden = false; });
    if (host) updateParticipants();
    else startDefaultCamera();
}

async function stopCall() {
    if (room && active) sendInvitation(5).catch(() => {});
    if (room && waiting) sendInvitation(0).catch(() => {});
    if (room && invitedBy && directPeer) sendInvitation(3).catch(() => {});
    operation++;
    waiting = false;
    invitedBy = undefined;
    autoRecordStarted = false;
    active = false;
    showQualityControls(false);
    element('leave').hidden = true;
    cameraStarted = false;
    showSelfView();
    ignored = true;
    stopRecording();
    if (room) {
        subscribe(false);
        const localTracks = [...room.localParticipant.trackPublications.values()]
            .map(publication => publication.track).filter(Boolean);
        await Promise.all(localTracks.map(track => room.localParticipant.unpublishTrack(track, true)));
    }
    directPeer = undefined;
    element('tracks').replaceChildren();
    tiles.clear();
    report('ended');
}

function sendInvitation(code) {
    const name = new TextEncoder().encode(personName.slice(0, 80));
    const payload = new Uint8Array(1 + name.length);
    payload[0] = code;
    payload.set(name, 1);
    return room.localParticipant.publishData(payload, {
        reliable: true, topic: invitationTopic,
        ...(directPeer && code !== 5 ? { destinationIdentities: [directPeer] } : {})
    });
}

async function dispatch(command) {
    try {
        if (command.action === 'cameras') {
            const devices = await navigator.mediaDevices.enumerateDevices();
            host?.postMessage({ kind: 'cameras', devices: devices.filter(device => device.kind === 'videoinput')
                .map((device, index) => ({ id: device.deviceId, name: device.label || 'Camera ' + (index + 1) })) });
            return;
        }
        if (command.action === 'invite' || command.action === 'start') selectedCameraId = command.cameraId ?? selectedCameraId;
        if (['connect', 'invite', 'start'].includes(command.action)) {
            speechProcessing = command.speechProcessing ?? speechProcessing;
            hdVideo = command.hdVideo ?? hdVideo;
        }
        if (command.action === 'connect') {
            selectedCameraId = command.cameraId || '';
            familyMode = command.familyMode;
            personName = command.personName || '';
            autoRecord = command.recordingEnabled && command.autoRecord && !familyMode;
            await connect(command.url, command.token);
            if (command.recordingEnabled) enableRecordingControls();
            report('ready');
            updateParticipants();
        } else if (command.action === 'invite') {
            directPeer = command.identity || undefined;
            if (directPeer && (!room.remoteParticipants.has(directPeer) || room.localParticipant.identity === directPeer)) {
                host?.postMessage({ kind: 'call-error', message: 'Contact offline or identity mismatch. Check the identity shown on their computer.' });
                directPeer = undefined;
                report('ended');
                return;
            }
            if (!directPeer && talkingParticipants().length) await startCall();
            else {
                waiting = true;
                report('ringing');
                await sendInvitation(directPeer ? 2 : 1);
            }
        } else if (command.action === 'start') {
            await startCall();
        } else if (command.action === 'stop') {
            await stopCall();
        } else if (command.action === 'recording-error') {
            stopRecording();
            element('recording').textContent = 'Recording could not be saved';
            element('recording').hidden = false;
        }
    } catch {
        report('failed');
        await room?.disconnect();
    }
}

element('sound').onclick = () => room?.startAudio().catch(() => {});
element('speech').onclick = () => toggleQuality('speech');
element('hd').onclick = () => toggleQuality('hd');
element('leave').onclick = () => host ? stopCall() : room?.disconnect();
async function setCamera(enabled) {
    if (!room || !active) return;
    const current = room;
    try {
        const publication = await current.localParticipant.setCameraEnabled(enabled, videoCaptureOptions());
        if (room !== current || !active) {
            await current.localParticipant.setCameraEnabled(false);
            return;
        }
        showSelfView(enabled ? publication?.track : undefined);
        if (host) dispatch({ action: 'cameras' });
        status.textContent = '';
    } catch {
        status.textContent = 'Camera unavailable';
        host?.postMessage({ kind: 'camera-error' });
    }
}

if (host) {
    host.addEventListener('message', event => dispatch(event.data));
    report('loaded');
} else {
    const form = element('join');
    form.hidden = false;
    form.addEventListener('submit', async event => {
        event.preventDefault();
        form.hidden = true;
        status.textContent = 'Connecting';
        try {
            await connect(element('server').value.trim(), element('token').value.trim());
            await startCall();
            element('token').value = '';
            element('leave').hidden = false;
            status.textContent = 'In the family room';
        } catch {
            await room?.disconnect();
            status.textContent = 'Could not join. Check the server, token and microphone permission.';
            form.hidden = false;
        }
    });
}
