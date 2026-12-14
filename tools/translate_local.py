"""Tlumaczy teksty gry offline modelem Argos (EN -> PL).

Uruchamia sie w kilku procesach:
  python tools/translate_local.py 0 3
  python tools/translate_local.py 1 3
  python tools/translate_local.py 2 3

Kazdy proces zapisuje wlasny plik .work/argos_<i>.jsonl.
"""
import json
import re
import sys
import time
from pathlib import Path

import argostranslate.translate as argos

ROOT = Path(__file__).resolve().parent.parent
WORK = ROOT / ".work"
ENGLISH = WORK / "english_uk.json"
CACHE = WORK / "pl_cache.jsonl"

TOKEN_RE = re.compile(r"\$(?:#)?[A-Za-z0-9_]+;|\{[^{}]*\}|\\n|%[sd]")
CHUNK = 1500


def protect(text):
    tokens = []

    def repl(m):
        tokens.append(m.group(0))
        return f"ZQX{len(tokens) - 1}KQZ"

    return TOKEN_RE.sub(repl, text), tokens


def restore(text, tokens):
    missing = False
    for i, token in enumerate(tokens):
        pattern = re.compile(f"ZQX\\s*{i}\\s*KQZ", re.IGNORECASE)
        if not pattern.search(text):
            missing = True
            continue
        text = pattern.sub(lambda _m, t=token: t, text, count=1)
    return None if missing else text


def split_long(text, size=CHUNK):
    parts = []
    rest = text
    while len(rest) > size:
        cut = -1
        for sep in (". ", "! ", "? ", "; ", ", ", " "):
            pos = rest.rfind(sep, 0, size)
            if pos > size // 2:
                cut = pos + len(sep)
                break
        if cut <= 0:
            cut = size
        parts.append(rest[:cut])
        rest = rest[cut:]
    parts.append(rest)
    return parts


def fix_case(original, translated):
    letters = re.findall(r"[A-Za-z]", original)
    if letters and original.isupper() and len(letters) > 3:
        return translated.upper()
    return translated


def main():
    shard = int(sys.argv[1])
    count = int(sys.argv[2])
    out_path = WORK / f"argos_{shard}.jsonl"

    english = json.loads(ENGLISH.read_text(encoding="utf-8-sig"))
    values = sorted({str(v) for v in english.values() if str(v).strip()})

    done = set()
    for path in [CACHE, *sorted(WORK.glob("argos_*.jsonl"))]:
        if path.exists():
            for line in path.read_text(encoding="utf-8").splitlines():
                try:
                    done.add(json.loads(line)["e"])
                except Exception:
                    pass

    todo = [v for i, v in enumerate(values) if i % count == shard and v not in done]
    print(f"[{shard}] do zrobienia: {len(todo)}", flush=True)

    translator = argos.get_translation_from_codes("en", "pl")
    out = out_path.open("a", encoding="utf-8", newline="\n")
    start = time.time()

    for index, value in enumerate(todo, 1):
        core = value.strip()
        head = value[:len(value) - len(value.lstrip())]
        tail = value[len(value.rstrip()):]
        protected, tokens = protect(core)
        source = protected.capitalize() if core.isupper() else protected
        pieces = []
        for chunk in split_long(source):
            try:
                pieces.append(translator.translate(chunk))
            except Exception as ex:
                print(f"[{shard}] blad: {ex}", flush=True)
                pieces.append(chunk)
        text = restore("".join(pieces), tokens)
        if text is None:
            # Znacznik zniknal w tlumaczeniu: zostaw tekst angielski, zeby gra nie pokazala zepsutego wpisu.
            text = core
        text = fix_case(core, text.strip())
        result = head + text + tail
        out.write(json.dumps({"e": value, "p": result}, ensure_ascii=False) + "\n")
        if index % 200 == 0:
            out.flush()
            rate = index / (time.time() - start)
            print(f"[{shard}] {index}/{len(todo)} {rate:.1f}/s", flush=True)

    out.flush()
    out.close()
    print(f"[{shard}] gotowe", flush=True)


if __name__ == "__main__":
    main()
