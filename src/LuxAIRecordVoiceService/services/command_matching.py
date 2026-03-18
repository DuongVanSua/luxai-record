"""Score-based command mapper cho command mode tiếng Việt."""
from dataclasses import dataclass
from difflib import SequenceMatcher
from typing import Literal

CommandType = Literal["START_RECORD", "STOP_RECORD", "UNKNOWN"]
AppStateType = Literal["idle", "recording", "playing"]

START_CANDIDATES = [
    "bat dau",
    "bat dau di",
    "bat dau nhe",
    "bat dau ghi am",
    "ghi am",
    "thu",
    "thu di",
    "thu nhe",
    "thu am",
    "thu am di",
    "thu am nhe",
]

STOP_CANDIDATES = [
    "ket thuc",
    "ket thuc di",
    "ket thuc nhe",
    "dung ghi am",
    "ngung ghi am",
    "dung lai",
]


@dataclass
class CommandMatchResult:
    command: CommandType
    score: float
    ambiguous: bool


def _ratio(a: str, b: str) -> float:
    return SequenceMatcher(None, a, b).ratio()


def _best_similarity(text: str, candidates: list[str]) -> float:
    best = 0.0
    for item in candidates:
        score = _ratio(text, item)
        if item in text:
            score = max(score, min(1.0, 0.82 + (len(item) / max(len(text), 1)) * 0.15))
        best = max(best, score)
    return best


def match_command(normalized_text: str, min_match_score: float = 0.72, ambiguity_delta: float = 0.06) -> CommandMatchResult:
    text = (normalized_text or "").strip()
    if not text:
        return CommandMatchResult(command="UNKNOWN", score=0.0, ambiguous=False)

    start_score = _best_similarity(text, START_CANDIDATES)
    stop_score = _best_similarity(text, STOP_CANDIDATES)
    best = max(start_score, stop_score)

    if best < min_match_score:
        return CommandMatchResult(command="UNKNOWN", score=best, ambiguous=False)

    top2 = sorted([start_score, stop_score], reverse=True)
    if top2[0] - top2[1] < ambiguity_delta:
        return CommandMatchResult(command="UNKNOWN", score=best, ambiguous=True)

    return CommandMatchResult(
        command="START_RECORD" if start_score > stop_score else "STOP_RECORD",
        score=best,
        ambiguous=False,
    )


def is_command_allowed_by_state(app_state: AppStateType, command: CommandType) -> bool:
    if app_state == "playing":
        return False
    if app_state == "idle":
        return command == "START_RECORD"
    if app_state == "recording":
        return command == "STOP_RECORD"
    return False


def transcript_to_command(normalized_text: str) -> CommandType:
    """Giữ tương thích ngược với API cũ."""
    return match_command(normalized_text).command
