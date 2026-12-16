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

PACK_VERSION = "1.4.0"
PACK_NAME = "Spolszczenie PL (pełne)"
PACK_DESC = "Pełne polskie tłumaczenie interfejsu i tekstów gry. Poprawne polskie znaki."

SYMBOL_RE = re.compile(r"\$[^;<>]*;|\{[^{}]*\}")
NEWLINE_RE = re.compile(r"\\n")
TAG_RE = re.compile(r"<[ \t]*/?[ \t]*[A-Za-z][^<>]*>")
VALID_TAG_RE = re.compile(
    r"</?(?:a|b|br|em|i|u|li|ol|ul|p|font|span|sighs|faction)(?:\s[^<>]*)?/?>", re.IGNORECASE)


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


def repair_html(english, polish):
    """Naprawia znaczniki i usuwa resztki, ktore nie sa poprawnym znacznikiem."""
    text, state = repair_html_impl(english, polish)
    cleaned = TAG_RE.sub(
        lambda match: (
            match.group(0)
            if VALID_TAG_RE.fullmatch(match.group(0)) or len(match.group(0)) > 40
            else ""
        ),
        text,
    )
    if cleaned != text:
        state = "naprawione"
    if any(not VALID_TAG_RE.fullmatch(tag) for tag in TAG_RE.findall(cleaned)):
        # Nie da sie naprawic: lepiej pokazac angielski niz resztki znacznikow.
        return english, "angielski"
    return cleaned, state


def repair_html_impl(english, polish):
    """Przywraca znaczniki HTML z tekstu angielskiego.

    Tlumaczenie maszynowe rozbija znaczniki, np. ``<b>`` na ``< b >``.
    Znaczniki w polskim tekscie zachowuja kolejnosc, wiec wystarczy podmienic
    je po kolei na te z angielskiego. Gdy liczba znacznikow sie rozni, usuwamy
    uszkodzone znaczniki, zeby w grze nie bylo widac smieci.

    Zwraca (tekst, stan), gdzie stan to ``ok``, ``naprawione`` lub ``usuniete``.
    """
    english_tags = TAG_RE.findall(english)
    if not english_tags:
        return polish, "ok"
    polish_tags = TAG_RE.findall(polish)
    if polish_tags == english_tags:
        return polish, "ok"
    if len(polish_tags) == len(english_tags):
        tags = iter(english_tags)
        return TAG_RE.sub(lambda _: next(tags), polish), "naprawione"

    cleaned = TAG_RE.sub("", polish)

    # Caly tekst otoczony jednym <font>...</font>.
    whole = re.fullmatch(r"(<font[^>]*>)(.*)(</font>)", english, re.S)
    if whole and len(english_tags) == 2 and not TAG_RE.findall(cleaned):
        return whole.group(1) + cleaned + whole.group(3), "naprawione"

    # Krotki przedrostek bez spacji, np. "[hint]", a potem <font>...</font>.
    prefix = re.fullmatch(r"(\S+)(<font[^>]*>)(.*)(</font>)", english, re.S)
    if prefix and len(english_tags) == 2 and not TAG_RE.findall(cleaned):
        first = re.match(r"(\S+[ \t]*)", cleaned)
        if first:
            return first.group(1) + prefix.group(2) + cleaned[first.end():] + prefix.group(4), "naprawione"

    # Tylko <br>: tlumaczenie zamienilo je na podwojne spacje.
    if all(tag == "<br>" for tag in english_tags) and "\n" not in cleaned:
        if len(re.findall(r"[ \t]{2,}", cleaned)) == len(english_tags):
            return re.sub(r"[ \t]{2,}", "<br>", cleaned), "naprawione"
        restored = place_breaks(english, cleaned, len(english_tags))
        if restored:
            return restored, "naprawione"

    # Akapity z <br> i ostatni akapit w <font>: ustaw znaczniki na granicach akapitow.
    restored = restore_segments(english, cleaned)
    if restored:
        return restored, "naprawione"

    return cleaned, "usuniete"


def restore_segments(english, polish):
    """Przywraca <br> i <font> w tekscie bez znacznikow, gdy angielski ma akapity."""
    if TAG_RE.findall(polish):
        return None
    tokens = re.split(r"(<[^<>]*>)", english)
    blocks = []
    pending_breaks = 0
    pending_font = None
    buf = ""
    for tok in tokens:
        if not tok:
            continue
        if tok.startswith("<") and tok.endswith(">"):
            low = tok.lower()
            if re.fullmatch(r"<br\s*/?>", low):
                if buf:
                    blocks.append([buf, pending_breaks, pending_font])
                    buf, pending_font, pending_breaks = "", None, 0
                pending_breaks += 1
            elif low.startswith("<font"):
                if buf:
                    blocks.append([buf, pending_breaks, pending_font])
                    buf, pending_font, pending_breaks = "", None, 0
                pending_font = tok
            elif low == "</font>":
                if buf:
                    blocks.append([buf, pending_breaks, pending_font])
                    buf, pending_font, pending_breaks = "", None, 0
            else:
                return None
        else:
            buf += tok
    if buf:
        blocks.append([buf, pending_breaks, pending_font])
        pending_breaks = 0
    trailing_breaks = pending_breaks
    if not blocks or (len(blocks) == 1 and not blocks[0][2] and not trailing_breaks):
        return None
    texts = [TAG_RE.sub("", t).strip() for t, _, _ in blocks]
    if any(not t for t in texts):
        return None
    total = sum(len(t) for t in texts)
    prefix = polish[:len(polish) - len(polish.lstrip())]
    suffix = polish[len(polish.rstrip()):]
    pl = polish.strip()
    if total == 0 or not pl:
        return None
    sent = [m.end() for m in re.finditer(r"[.!?\u2026][\u201d\"'\u2019)]*(?=\s|$)", pl)
            if m.end() < len(pl)]
    words = [m.end() for m in re.finditer(r"\s+", pl) if m.end() < len(pl)]
    cuts = []
    prev = 0
    cum = 0
    for i in range(len(blocks) - 1):
        cum += len(texts[i])
        target = cum / total * len(pl)
        ends_sentence = bool(re.search(r"[.!?\u2026][\u201d\"'\u2019)]*$", texts[i]))
        pool = (sent if ends_sentence else words)
        avail = [c for c in pool if c > prev]
        if not avail:
            avail = [c for c in words if c > prev]
        if not avail:
            return None
        cut = min(avail, key=lambda c: abs(c - target))
        if cut <= prev:
            return None
        cuts.append(cut)
        prev = cut
    parts = []
    last = 0
    for cut in cuts:
        parts.append(pl[last:cut].strip())
        last = cut
    parts.append(pl[last:].strip())
    if any(not p for p in parts):
        return None
    out = [prefix]
    for idx, (_, brk, font) in enumerate(blocks):
        piece = parts[idx]
        if font:
            piece = font + piece + "</font>"
        out.append("<br>" * brk + piece)
    out.append(suffix)
    out.append("<br>" * trailing_breaks)
    return "".join(out)


def place_breaks(english, polish, count):
    """Wstawia <br> na koncach zdan, proporcjonalnie do tekstu angielskiego."""
    plain_english = TAG_RE.sub("", english)
    if not plain_english or not polish:
        return None
    ends = [match.end() for match in re.finditer(r"[.!?\u2026](?=\s)", polish)]
    if len(ends) < count:
        return None
    length = len(plain_english)
    breaks = [match.start() for match in re.finditer(r"<br>", english)]
    targets = [index / length for index in breaks]
    chosen = []
    for target in targets:
        wanted = target * len(polish)
        free = [end for end in ends if end not in chosen]
        if not free:
            return None
        chosen.append(min(free, key=lambda end: abs(end - wanted)))
    chosen.sort()
    out = []
    last = 0
    for position in chosen:
        out.append(polish[last:position].rstrip())
        out.append("<br>")
        last = position
        while last < len(polish) and polish[last].isspace():
            last += 1
    out.append(polish[last:])
    return "".join(out)


def repair_symbols(english, polish):
    """Przywraca symbole gry (np. ``$#value:number:separated=1;``) z tekstu angielskiego."""
    en_syms = SYMBOL_RE.findall(english)
    if not en_syms:
        return polish
    pl_syms = SYMBOL_RE.findall(polish)
    if pl_syms == en_syms:
        return polish
    if len(pl_syms) == len(en_syms):
        tokens = iter(en_syms)
        return SYMBOL_RE.sub(lambda _: next(tokens), polish)
    return polish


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
    tags_repaired = 0
    tags_removed = []
    tags_english = []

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
        polish, tag_state = repair_html(text, polish)
        polish = repair_symbols(text, polish)
        if tag_state == "naprawione":
            tags_repaired += 1
        elif tag_state == "usuniete":
            tags_removed.append(key)
        elif tag_state == "angielski":
            tags_english.append(key)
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
    print(f"Naprawione znaczniki HTML: {tags_repaired}, "
          f"usuniete znaczniki (inna liczba): {len(tags_removed)}, "
          f"zostal angielski: {len(tags_english)}")
    if tags_removed:
        (WORK / "tags_removed.txt").write_text("\n".join(tags_removed), encoding="utf-8")
    if tags_english:
        (WORK / "tags_english.txt").write_text("\n".join(tags_english), encoding="utf-8")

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
