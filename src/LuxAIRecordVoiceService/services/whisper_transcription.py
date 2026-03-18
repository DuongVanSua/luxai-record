"""
STT báº±ng faster-whisper (model local, khÃ´ng cáº§n API key).
DÃ¹ng cho nháº­n diá»‡n giá»ng nÃ³i tiáº¿ng Viá»‡t.
"""
import math
import logging
from pathlib import Path
from dataclasses import dataclass

from settings import WHISPER_MODEL_SIZE, WHISPER_DEVICE, WHISPER_COMPUTE_TYPE
from utils.text_normalization import normalize_vietnamese_text

logger = logging.getLogger(__name__)

_model = None

# Cac cau hallucinaton pho bien khi audio im lang/on nhe.
_HALLUCINATION_PATTERNS = (
    "hay subscribe cho kenh",
    "de khong bo lo nhung video",
    "nhung video hap dan",
    "kenh la la school",
    "kenh ghien mi go",
)
# Tá»« Ä‘Æ¡n Whisper hay sinh khi khÃ´ng nghe rÃµ (Ã â†’a, ÄÃ£â†’da, Äangâ†’dang) â€” bá» qua, khÃ´ng hiá»ƒn thá»‹.
_SHORT_HALLUCINATION_NORMALIZED = frozenset({
    "a", "da", "dang", "tieng viet", "cam on", "cac ban",
})

# Táº­p tá»« liÃªn quan Ä‘áº¿n lá»‡nh. Náº¿u transcript khÃ´ng chá»©a Báº¤T Ká»² tá»« nÃ o trong nÃ y
# â†’ cháº¯c cháº¯n lÃ  hallucination (Whisper nghe nháº§m táº¡p Ã¢m thÃ nh cÃ¢u tiáº¿ng Viá»‡t ngáº«u nhiÃªn).
_COMMAND_RELEVANT_WORDS = frozenset({
    "bat", "dau", "thu", "ket", "thuc", "dung", "ngung", "ghi", "am",
    "kich", "hoat", "micro", "lai", "microphone",
})


@dataclass
class CommandTranscriptionResult:
    text: str
    confidence: float
    avg_logprob: float
    no_speech_prob: float
    language: str


_MAX_COMMAND_WORDS = 5  # Lá»‡nh há»£p lá»‡ tá»‘i Ä‘a 4 tá»« ("bat dau ghi am"); > 5 tá»« = hallucination


def _has_command_word(normalized: str) -> bool:
    """Tráº£ True náº¿u text chá»©a Ã­t nháº¥t 1 tá»« thuá»™c táº­p lá»‡nh há»£p lá»‡."""
    return any(w in _COMMAND_RELEVANT_WORDS for w in normalized.split())


def _is_likely_hallucination(text: str) -> bool:
    normalized = normalize_vietnamese_text(text)
    if not normalized:
        return False
    if normalized.strip() in _SHORT_HALLUCINATION_NORMALIZED:
        return True
    if len(normalized.split()) > _MAX_COMMAND_WORDS:
        return True  # QuÃ¡ dÃ i so vá»›i báº¥t ká»³ lá»‡nh nÃ o â†’ hallucination
    # Náº¿u khÃ´ng cÃ³ tá»« lá»‡nh nÃ o â†’ Whisper Ä‘ang hallucinate (vÃ­ dá»¥: "nhÆ°ng mÃ  mÃ¬nh", "Má»i hÃ´m nay")
    if not _has_command_word(normalized):
        return True
    return any(p in normalized for p in _HALLUCINATION_PATTERNS)


def _get_model():
    global _model
    if _model is None:
        from faster_whisper import WhisperModel
        logger.info("Loading Whisper model %s (device=%s, compute_type=%s)...", WHISPER_MODEL_SIZE, WHISPER_DEVICE, WHISPER_COMPUTE_TYPE)
        _model = WhisperModel(WHISPER_MODEL_SIZE, device=WHISPER_DEVICE, compute_type=WHISPER_COMPUTE_TYPE)
        logger.info("Whisper model loaded.")
    return _model


def _logprob_to_confidence(logprob: float) -> float:
    # map avg_logprob (~[-3, 0]) -> [0, 1]
    return 1.0 / (1.0 + math.exp(-2.2 * (logprob + 1.2)))


def transcribe_command_audio_file(file_path: Path, language: str = "vi") -> CommandTranscriptionResult:
    """
    STT cho command mode: Ã©p language='vi', khÃ´ng dÃ¹ng previous context,
    báº­t VAD cá»§a whisper Ä‘á»ƒ bá»›t nhiá»…u Ä‘uÃ´i/Ä‘áº§u cÃ¢u.
    """
    size = file_path.stat().st_size if file_path.exists() else 0
    if not file_path.exists() or size == 0:
        logger.warning("Empty or missing file: %s", file_path)
        return CommandTranscriptionResult("", 0.0, -5.0, 1.0, language)

    try:
        model = _get_model()
        segments_iter, info = model.transcribe(
            str(file_path),
            language=language or "vi",
            beam_size=3,
            best_of=1,
            temperature=0.0,
            # Ná»›i lá»ng ngÆ°á»¡ng Ä‘á»ƒ khÃ´ng bá» sÃ³t lá»‡nh ngáº¯n nhÆ° "báº­t mic" (~0.5-1s).
            # Whisper small trÃªn CPU cho avg_logprob tháº¥p vá»›i cÃ¢u ngáº¯n â†’ dÃ¹ng -1.5 thay -1.0.
            no_speech_threshold=0.65,
            log_prob_threshold=-1.5,
            compression_ratio_threshold=2.4,
            suppress_blank=True,
            without_timestamps=True,
            # Táº¯t vad_filter: client-side VAD Ä‘Ã£ cáº¯t sáºµn utterance, Silero VAD lá»c thÃªm
            # cÃ³ thá»ƒ bá» cáº£ clip ngáº¯n há»£p lá»‡ nhÆ° "báº­t mic".
            vad_filter=False,
            condition_on_previous_text=False,
            initial_prompt=None,
        )
        # Convert iterator -> list Ä‘á»ƒ Ä‘áº£m báº£o inference cháº¡y hoÃ n táº¥t trÆ°á»›c khi xá»­ lÃ½.
        segments = list(segments_iter)
        parts = [s.text.strip() for s in segments if s.text and s.text.strip()]
        text = " ".join(parts).strip()

        avg_logprob_values = [float(getattr(s, "avg_logprob", -2.5)) for s in segments]
        no_speech_values = [float(getattr(s, "no_speech_prob", 0.5)) for s in segments]
        avg_logprob = sum(avg_logprob_values) / len(avg_logprob_values) if avg_logprob_values else -2.5
        no_speech_prob = sum(no_speech_values) / len(no_speech_values) if no_speech_values else 0.5

        conf_logprob = _logprob_to_confidence(avg_logprob)
        conf_no_speech = max(0.0, min(1.0, 1.0 - no_speech_prob))
        confidence = 0.65 * conf_logprob + 0.35 * conf_no_speech

        if _is_likely_hallucination(text):
            logger.info("faster-whisper discarded hallucination transcript: %r", text)
            return CommandTranscriptionResult("", min(confidence, 0.25), avg_logprob, no_speech_prob, getattr(info, "language", language))

        logger.info(
            "faster-whisper command transcript: %r (lang=%s, conf=%.3f, avg_logprob=%.3f, no_speech=%.3f)",
            text,
            getattr(info, "language", "?"),
            confidence,
            avg_logprob,
            no_speech_prob,
        )
        return CommandTranscriptionResult(
            text=text,
            confidence=max(0.0, min(1.0, confidence)),
            avg_logprob=avg_logprob,
            no_speech_prob=no_speech_prob,
            language=getattr(info, "language", language),
        )
    except Exception as e:
        logger.exception("faster-whisper command transcription failed: %s", e)
        return CommandTranscriptionResult("", 0.0, -5.0, 1.0, language)


def transcribe_audio_file(file_path: Path, language: str = "vi") -> str:
    """
    Chuyá»ƒn file audio thÃ nh text báº±ng faster-whisper (local).
    Tráº£ vá» chuá»—i rá»—ng náº¿u khÃ´ng nháº­n diá»‡n Ä‘Æ°á»£c hoáº·c lá»—i.
    """
    size = file_path.stat().st_size if file_path.exists() else 0
    if not file_path.exists() or size == 0:
        logger.warning("Empty or missing file: %s", file_path)
        return ""
    # WAV 16kHz mono 1s â‰ˆ 32KB; dÆ°á»›i 8KB cÃ³ thá»ƒ quÃ¡ ngáº¯n Ä‘á»ƒ nháº­n diá»‡n
    if size < 8000:
        logger.warning("File quÃ¡ ngáº¯n (%s bytes), STT cÃ³ thá»ƒ tráº£ rá»—ng.", size)

    try:
        result = transcribe_command_audio_file(file_path, language=language)
        return result.text
    except Exception as e:
        logger.exception("faster-whisper transcription failed: %s", e)
        return ""
