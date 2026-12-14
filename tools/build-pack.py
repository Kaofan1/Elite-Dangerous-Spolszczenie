"""Buduje paczke spolszczenia z pelnego zbioru tekstow gry.

Zrodlo tekstow: extracted/english_uk.json z projektu ED RU FIX.
Tlumaczenia: tools/curated_pl.json (reczne) + .work/pl_cache.jsonl (maszynowe).

Uzycie: python tools/build-pack.py
"""
import json
import re
import shutil
import struct
import sys
import urllib.request
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
WORK = ROOT / ".work"
ENGLISH = WORK / "english_uk.json"
CACHE = WORK / "pl_cache.jsonl"
CURATED = ROOT / "tools" / "curated_pl.json"
GLOSSARY = ROOT / "tools" / "glossary_pl.json"
PACK = ROOT / "packs" / "Spolszczenie-PL"
DIST = ROOT / "dist" / "Spolszczenie"

ENGLISH_URL = (
    "https://raw.githubusercontent.com/Gitveu/ed-localization-fix/main/"
    "extracted/english_uk.json"
)

PACK_VERSION = "1.0.0"
PACK_NAME = "Spolszczenie PL (pełne)"
PACK_DESC = "Pełne polskie tłumaczenie interfejsu i tekstów gry. Poprawne polskie znaki."

SYMBOL_RE = re.compile(r"\$(?:#)?[A-Za-z0-9_]+;|\{[^{}]*\}")
NEWLINE_RE = re.compile(r"\\n")


def load_english():
    if not ENGLISH.exists():
        WORK.mkdir(parents=True, exist_ok=True)
        print("Pobieram teksty angielskie...")
        urllib.request.urlretrieve(ENGLISH_URL, ENGLISH)
    return json.loads(ENGLISH.read_text(encoding="utf-8-sig"))


def load_cache():
    cache = {}
    files = ([CACHE] if CACHE.exists() else []) + sorted(WORK.glob("argos_*.jsonl")) + sorted(WORK.glob("batch_*.jsonl"))
    for path in files:
        for line in path.read_text(encoding="utf-8").splitlines():
            try:
                item = json.loads(line)
                cache[item["e"]] = item["p"]
            except Exception:
                pass
    return cache


def same_items(a, b):
    return sorted(a) == sorted(b)


def line_breaks(text):
    return len(NEWLINE_RE.findall(text)) + text.count("\n")


# Poprawki najczestszych bledow tlumaczenia maszynowego.
REPLACE = [
    ("przewoźnik", "lotniskowiec"),
    ("Przewoźnik", "Lotniskowiec"),
    ("przewoźnika", "lotniskowca"),
    ("Przewoźnika", "Lotniskowca"),
    ("Regały ładunkowe", "Skrzynie ładunkowe"),
    ("regały ładunkowe", "skrzynie ładunkowe"),
    ("Swatanie", "Dopasowywanie"),
    ("swatanie", "dopasowywanie"),
    ("Gazowy gigant", "Gazowy olbrzym"),
    ("gazowy gigant", "gazowy olbrzym"),
]


def check(english, polish):
    """Zwraca liste problemow ze znacznikami."""
    problems = []
    if not same_items(SYMBOL_RE.findall(english), SYMBOL_RE.findall(polish)):
        problems.append("znaczniki")
    if line_breaks(english) != line_breaks(polish):
        problems.append("nowe-linie")
    if any(mark in polish for mark in ("\u27e6", "\u27e7", "ZQX")):
        problems.append("resztki-znacznikow")
    return problems


def main():
    english = load_english()
    cache = load_cache()
    curated = json.loads(CURATED.read_text(encoding="utf-8")) if CURATED.exists() else {}
    glossary = json.loads(GLOSSARY.read_text(encoding="utf-8")) if GLOSSARY.exists() else {}

    unknown = [k for k in curated if k not in english]
    if unknown:
        print(f"Uwaga: {len(unknown)} recznych kluczy nie ma w grze:", unknown[:5])

    entries = []
    dictionary = {}
    problems = []
    untranslated = []
    missing = []

    for key, value in english.items():
        text = str(value)
        if not text.strip():
            continue
        polish = curated.get(key) or glossary.get(text) or cache.get(text)
        if not polish:
            missing.append(key)
            polish = text
        elif polish is not curated.get(key):
            for old, new in REPLACE:
                polish = polish.replace(old, new)
        if polish.strip() == text.strip():
            untranslated.append(key)
        found = check(text, polish)
        if found:
            problems.append((key, ",".join(found), text, polish))
            continue
        entry = {
            "key": key,
            "english": text,
            "polish": polish,
            "reviewed": True,
        }
        if polish.strip().lower() == text.strip().lower():
            entry["note"] = "nazwa własna"
        entries.append(entry)
        dictionary[key.lower()] = polish

    print(f"Wpisy: {len(entries)}, bez tlumaczenia: {len(missing)}, "
          f"niezmienione: {len(untranslated)}, problemy: {len(problems)}")

    if problems:
        report = WORK / "problems.txt"
        report.write_text("\n\n".join(
            f"{k} [{p}]\nEN: {e[:300]}\nPL: {t[:300]}" for k, p, e, t in problems
        ), encoding="utf-8")
        print("Raport problemow:", report)

    if missing:
        (WORK / "missing.txt").write_text("\n".join(missing), encoding="utf-8")

    files_dir = PACK / "files"
    files_dir.mkdir(parents=True, exist_ok=True)

    payload = bytearray(b"EDLP")
    payload += struct.pack("<I", 1)
    payload += struct.pack("<I", len(dictionary))
    for key, value in dictionary.items():
        key_bytes = key.encode("utf-8")
        value_bytes = value.encode("utf-8")
        payload += struct.pack("<HI", len(key_bytes), len(value_bytes))
        payload += key_bytes
        payload += value_bytes
    (files_dir / "ed_loc_ru.bin").write_bytes(payload)
    print("Paczka bin:", len(dictionary), "wpisow,", len(payload), "bajtow")

    (PACK / "strings.json").write_text(
        json.dumps(entries, ensure_ascii=False, separators=(",", ":")),
        encoding="utf-8",
    )

    (files_dir / "ed_loc_patch.json").write_text("{}\n", encoding="utf-8")
    (files_dir / "ed_raw_patch.json").write_text("{}\n", encoding="utf-8")
    (files_dir / "ed_loc_config.ini").write_text(
        "config_version=1\n"
        "enable_loc=1\n"
        "enable_raw=1\n"
        "auto_ru_only=1\n"
        "ui_fov_fix=0\n"
        "ui_lang_en=0\n"
        "custom_fonts=0\n"
        "disable_font_fix=0\n"
        "en_key_hints=1\n"
        "overlay_lang=2\n"
        "debug_dump=0\n",
        encoding="utf-8",
    )

    manifest = {
        "name": PACK_NAME,
        "version": PACK_VERSION,
        "gameVersion": "4.5.0.0",
        "description": PACK_DESC,
        "stringsFile": "strings.json",
        "files": [
            {"source": "files/DINPUT8.dll", "target": "DINPUT8.dll"},
            {"source": "files/ed_loc_ru.bin", "target": "ed_loc_ru.bin"},
            {"source": "files/ed_loc_config.ini", "target": "ed_loc_config.ini"},
            {"source": "files/ed_loc_patch.json", "target": "ed_loc_patch.json"},
            {"source": "files/ed_raw_patch.json", "target": "ed_raw_patch.json"},
        ],
    }
    (PACK / "manifest.json").write_text(
        json.dumps(manifest, ensure_ascii=False, indent=2), encoding="utf-8")

    for name in ("manifest.json", "strings.json", "LICENSE-ED-RU-FIX.txt", "THIRD-PARTY.txt"):
        shutil.copy2(PACK / name, DIST / name)
    shutil.copytree(files_dir, DIST / "files", dirs_exist_ok=True)

    print("Paczka gotowa:", PACK)
    return 0


if __name__ == "__main__":
    sys.exit(main())
