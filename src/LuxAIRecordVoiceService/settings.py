"""
Backend settings loaded from environment variables.
"""
import logging
import os

logger = logging.getLogger(__name__)

WHISPER_MODEL_SIZE = os.environ.get("LUXAI_WHISPER_MODEL", "small")
WHISPER_DEVICE = os.environ.get("LUXAI_WHISPER_DEVICE", "cpu")
WHISPER_COMPUTE_TYPE = os.environ.get("LUXAI_WHISPER_COMPUTE_TYPE", "int8")
DEBUG_SAVE_AUDIO = os.environ.get("LUXAI_DEBUG_SAVE_AUDIO", "").lower() in ("1", "true", "yes")
DEBUG_AUDIO_DIR = os.environ.get("LUXAI_DEBUG_AUDIO_DIR", "").strip() or None
