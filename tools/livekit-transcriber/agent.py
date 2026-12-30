"""LiveKit agent that forwards final speech segments while the resident records."""

import asyncio
import logging
import os

from livekit import rtc
from livekit.agents import AgentServer, JobContext, cli, inference, stt

server = AgentServer()
logger = logging.getLogger(__name__)


@server.rtc_session(agent_name="dcb-transcriber")
async def transcribe(ctx: JobContext):
    if ctx.room.name != os.environ["DCB_FAMILY_ROOM"]:
        return

    tasks = {}
    recording = False
    model = inference.STT(model="deepgram/nova-3-general", language="en")

    async def stream_track(track, participant):
        audio = rtc.AudioStream.from_track(track=track, sample_rate=16000, num_channels=1)
        try:
            async with model.stream() as stream:
                async def feed():
                    async for frame in audio:
                        stream.push_frame(frame.frame)

                feeder = asyncio.create_task(feed())
                try:
                    async for event in stream:
                        if event.type == stt.SpeechEventType.FINAL_TRANSCRIPT and event.alternatives:
                            await ctx.room.local_participant.send_text(
                                event.alternatives[0].text,
                                topic="lk.transcription",
                                destination_identities=["les"],
                                attributes={
                                    "lk.transcription_final": "true",
                                    "lk.transcribed_track_id": track.sid,
                                    "dcb.speaker": participant.name or participant.identity,
                                },
                            )
                finally:
                    feeder.cancel()
                    await asyncio.gather(feeder, return_exceptions=True)
        except asyncio.CancelledError:
            raise
        except Exception:
            logger.warning("A call audio track could not be transcribed")
        finally:
            await audio.aclose()

    def start_track(track, participant):
        if recording and track.kind == rtc.TrackKind.KIND_AUDIO and track.sid not in tasks:
            tasks[track.sid] = asyncio.create_task(stream_track(track, participant))

    def stop_track(sid):
        task = tasks.pop(sid, None)
        if task:
            task.cancel()

    def stop_all():
        for sid in list(tasks):
            stop_track(sid)

    @ctx.room.on("track_subscribed")
    def track_subscribed(track, publication, participant):
        start_track(track, participant)

    @ctx.room.on("track_unsubscribed")
    def track_unsubscribed(track, publication, participant):
        stop_track(track.sid)

    @ctx.room.on("participant_disconnected")
    def participant_disconnected(participant):
        nonlocal recording
        if participant.identity in ("les", "resident"):
            recording = False
            stop_all()

    @ctx.room.on("data_received")
    def data_received(packet):
        nonlocal recording
        if packet.topic != "dcb.recording" or not packet.participant or packet.participant.identity not in ("les", "resident"):
            return
        recording = packet.data == b"\x01"
        if recording:
            for participant in ctx.room.remote_participants.values():
                for publication in participant.track_publications.values():
                    if publication.track:
                        start_track(publication.track, participant)
        else:
            stop_all()

    async def shutdown():
        pending = list(tasks.values())
        stop_all()
        await asyncio.gather(*pending, return_exceptions=True)
        await model.aclose()

    ctx.add_shutdown_callback(shutdown)
    await ctx.connect()


if __name__ == "__main__":
    cli.run_app(server)
