"""Szybkie tlumaczenie offline modelem Argos. Laczy wiele krotkich tekstow w jedno zapytanie.

Uzycie: python tools/translate_batch.py <shard> <count>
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
BATCH_CHARS = 1200

TOKEN_RE = re.compile(r"\$(?:#)?[A-Za-z0-9_]+;|\{[^{}]*\}|\\n|%[sd]")


def protect(text):
    tokens = []

    def repl(m):
        tokens.append(m.group(0))
        return f"ZQX{len(tokens) - 1}KQZ"

    return TOKEN_RE.sub(repl, text), tokens


def restore(text, tokens):
    for i, token in enumerate(tokens):
        pattern = re.compile(f"ZQX\\s*{i}\\s*KQZ", re.IGNORECASE)
        if not pattern.search(text):
            return None
        text = pattern.sub(lambda _m, t=token: t, text, count=1)
    return text


def main():
    shard = int(sys.argv[1])
    count = int(sys.argv[2])
    out_path = WORK / f"batch_{shard}.jsonl"

    english = json.loads(ENGLISH.read_text(encoding="utf-8-sig"))
    values = sorted({str(v) for v in english.values() if str(v).strip()})

    done = set()
    for path in [CACHE, *WORK.glob("argos_*.jsonl"), *WORK.glob("batch_*.jsonl")]:
        if path.exists():
            for line in path.read_text(encoding="utf-8").splitlines():
                try:
                    done.add(json.loads(line)["e"])
                except Exception:
                    pass

    todo = [v for i, v in enumerate(values) if i % count == shard and v not in done]
    single = [v for v in todo if "\n" not in v]
    multi = [v for v in todo if "\n" in v]
    print(f"[{shard}] todo={len(todo)} single={len(single)} multi={len(multi)}", flush=True)

    translator = argos.get_translation_from_codes("en", "pl")
    out = out_path.open("a", encoding="utf-8", newline="\n")
    start = time.time()
    done_count = 0

    def emit(value, translated):
        nonlocal done_count
        out.write(json.dumps({"e": value, "p": translated}, ensure_ascii=False) + "\n")
        done_count += 1
        if done_count % 200 == 0:
            out.flush()
            rate = done_count / (time.time() - start)
            print(f"[{shard}] {done_count}/{len(todo)} {rate:.1f}/s", flush=True)

    def translate_one(value):
        core = value.strip()
        head = value[:len(value) - len(value.lstrip())]
        tail = value[len(value.rstrip()):]
        source = core.capitalize() if core.isupper() else core
        protected, tokens = protect(source)
        try:
            text = translator.translate(protected)
        except Exception:
            return None
        text = restore(text, tokens)
        if text is None:
            return None
        text = text.strip()
        if core.isupper():
            text = text.upper()
        return head + text + tail

    # Krotkie teksty laczymy w paczki.
    batches = []
    current = []
    size = 0
    for value in single:
        length = len(value) + 1
        if current and size + length > BATCH_CHARS:
            batches.append(current)
            current = []
            size = 0
        current.append(value)
        size += length
    if current:
        batches.append(current)

    for batch in batches:
        cores = []
        tokens = []
        uppers = []
        for value in batch:
            core = value.strip()
            uppers.append(core.isupper())
            source = core.capitalize() if core.isupper() else core
            protected, tok = protect(source)
            cores.append(protected)
            tokens.append(tok)
        try:
            result = translator.translate("\n".join(cores))
        except Exception:
            result = None
        lines = result.split("\n") if result is not None else []
        if len(lines) == len(batch):
            ok = True
            for value, line, tok, upper in zip(batch, lines, tokens, uppers):
                text = restore(line, tok)
                if text is None:
                    ok = False
                    break
                text = text.strip()
                if upper:
                    text = text.upper()
                head = value[:len(value) - len(value.lstrip())]
                tail = value[len(value.rstrip()):]
                emit(value, head + text + tail)
            if ok:
                continue
        # Awaryjnie tlumaczymy kazdy tekst osobno.
        for value in batch:
            translated = translate_one(value)
            if translated is not None:
                emit(value, translated)

    for value in multi:
        translated = translate_one(value)
        if translated is not None:
            emit(value, translated)

    out.flush()
    out.close()
    print(f"[{shard}] gotowe po {time.time() - start:.0f}s", flush=True)


if __name__ == "__main__":
    main()
