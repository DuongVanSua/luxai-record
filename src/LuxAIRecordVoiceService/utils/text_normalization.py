"""
Chuẩn hóa text tiếng Việt: lowercase, trim, bỏ dấu, gộp khoảng trắng.
"""
import re
import unicodedata

_COMMON_COMMAND_REPLACEMENTS = {
    # bat dau variants
    "bac dau": "bat dau",
    "bat dao": "bat dau",
    "bat dauw": "bat dau",
    "bat dauu": "bat dau",
    # thu am variants
    "tu am": "thu am",
    "thu a": "thu am",
    "thuam": "thu am",
    # ket thuc variants
    "ket duc": "ket thuc",
    "xet thuc": "ket thuc",
    "khet thuc": "ket thuc",
}


def normalize_vietnamese_text(text: str) -> str:
    """
    - lowercase
    - trim space hai đầu
    - bỏ dấu tiếng Việt (NFD + remove Mn)
    - collapse nhiều khoảng trắng thành 1
    """
    if not text or not isinstance(text, str):
        return ""
    s = text.lower().strip()
    s = re.sub(r"\s+", " ", s)
    s = s.replace("\u0111", "d").replace("\u0110", "d")
    nfd = unicodedata.normalize("NFD", s)
    no_diac = "".join(c for c in nfd if unicodedata.category(c) != "Mn")
    return re.sub(r"\s+", " ", no_diac).strip()


def normalize_command_text(text: str) -> str:
    """
    Chuẩn hóa mạnh hơn cho command mode:
    - bỏ dấu câu/ký tự nhiễu
    - ánh xạ các biến thể STT phổ biến về cụm chuẩn
    """
    s = normalize_vietnamese_text(text)
    if not s:
        return ""
    s = re.sub(r"[^a-z0-9\s]", " ", s)
    s = re.sub(r"\s+", " ", s).strip()
    for src, dst in _COMMON_COMMAND_REPLACEMENTS.items():
        s = s.replace(src, dst)
    return re.sub(r"\s+", " ", s).strip()
