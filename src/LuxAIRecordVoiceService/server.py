"""
LuxAI Record voice backend.
Nhận audio từ desktop app, chạy STT command mode và trả quyết định thực thi.
"""
import logging
import shutil
import tempfile
import uuid
from pathlib import Path

from flask import Flask, jsonify, request
from flask_cors import CORS

from settings import DEBUG_AUDIO_DIR, DEBUG_SAVE_AUDIO
from services.command_matching import is_command_allowed_by_state, match_command
from services.whisper_transcription import transcribe_command_audio_file
from utils.text_normalization import normalize_command_text

logging.basicConfig(
    level=logging.INFO,
    format="%(asctime)s [%(levelname)s] %(name)s: %(message)s",
)
logger = logging.getLogger(__name__)

app = Flask(__name__)
CORS(app)
app.config["MAX_CONTENT_LENGTH"] = 25 * 1024 * 1024

ALLOWED_EXTENSIONS = {".wav", ".mp3", ".m4a", ".mpga", ".mpeg", ".mp4", ".webm", ".ogg", ".flac"}


@app.route("/health", methods=["GET"])
@app.route("/api/health", methods=["GET"])
def health():
    return jsonify({"status": "ok"})


@app.route("/api/voice/command", methods=["POST"])
def voice_command():
    if "audio" not in request.files:
        return jsonify({"detail": "Missing audio file"}), 400

    audio = request.files["audio"]
    if not audio.filename:
        return jsonify({"detail": "Missing filename"}), 400

    suffix = Path(audio.filename).suffix.lower()
    if suffix not in ALLOWED_EXTENSIONS:
        return jsonify({"detail": f"Unsupported format. Allowed: {', '.join(sorted(ALLOWED_EXTENSIONS))}"}), 400

    content = audio.read()
    if not content:
        return jsonify({"detail": "Empty file"}), 400

    app_state = (request.form.get("app_state") or "idle").strip().lower()
    if app_state not in {"idle", "recording", "playing"}:
        app_state = "idle"

    is_playing = (request.form.get("is_playing") or "false").strip().lower() in {"1", "true", "yes"}

    temp_path = None
    try:
        with tempfile.NamedTemporaryFile(delete=False, suffix=suffix) as temp_file:
            temp_file.write(content)
            temp_path = Path(temp_file.name)

        if DEBUG_SAVE_AUDIO:
            debug_directory = Path(DEBUG_AUDIO_DIR) if DEBUG_AUDIO_DIR else Path(tempfile.gettempdir()) / "luxai_record_voice_debug"
            debug_directory.mkdir(parents=True, exist_ok=True)
            debug_path = debug_directory / f"voice_{uuid.uuid4().hex[:8]}{suffix}"
            shutil.copy(temp_path, debug_path)
            logger.info("Saved debug audio to %s", debug_path)

        logger.info(
            "Voice command received: bytes=%s temp=%s app_state=%s is_playing=%s",
            len(content),
            temp_path,
            app_state,
            is_playing,
        )
        transcription = transcribe_command_audio_file(temp_path, language="vi")
        transcript = transcription.text or ""
        if not transcript.strip():
            logger.warning("Empty transcript returned for audio payload (%s bytes)", len(content))
    finally:
        if temp_path and temp_path.exists():
            temp_path.unlink(missing_ok=True)

    normalized_text = normalize_command_text(transcript)
    matched_command = match_command(normalized_text)
    command = matched_command.command

    effective_state = "playing" if is_playing else app_state
    allowed_by_state = is_command_allowed_by_state(effective_state, command)

    final_score = (0.45 * transcription.confidence) + (0.55 * matched_command.score)
    execute = bool(transcript.strip()) and not matched_command.ambiguous and command != "UNKNOWN" and allowed_by_state and final_score >= 0.62

    reject_reason = ""
    if not transcript.strip():
        reject_reason = "empty_transcript"
    elif matched_command.ambiguous:
        reject_reason = "ambiguous_match"
    elif command == "UNKNOWN":
        reject_reason = "no_command_match"
    elif not allowed_by_state:
        reject_reason = "state_blocked"
    elif final_score < 0.62:
        reject_reason = "low_confidence"

    logger.info(
        "transcript=%r normalized=%r command=%s score(match=%.3f stt=%.3f final=%.3f) state=%s execute=%s reject=%s",
        transcript,
        normalized_text,
        command,
        matched_command.score,
        transcription.confidence,
        final_score,
        effective_state,
        execute,
        reject_reason,
    )

    return jsonify(
        {
            "success": True,
            "transcript": transcript,
            "normalized_text": normalized_text,
            "command": command,
            "language": "vi",
            "stt_confidence": round(transcription.confidence, 4),
            "match_score": round(matched_command.score, 4),
            "final_score": round(final_score, 4),
            "ambiguous": matched_command.ambiguous,
            "allowed_by_state": allowed_by_state,
            "execute": execute,
            "reject_reason": reject_reason,
        }
    )


if __name__ == "__main__":
    logger.info("LuxAI Record voice backend is ready at POST /api/voice/command")
    app.run(host="127.0.0.1", port=8765, threaded=True)
