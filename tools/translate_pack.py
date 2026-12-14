"""Tlumaczy wszystkie teksty gry z jezyka angielskiego na polski.

Wysyla wiele krotkich tekstow w jednym zapytaniu, zeby zmiescic calosc w rozsadnym czasie.
Wynik zapisuje do .work/pl_cache.jsonl i wznawia prace po przerwie.
Uzycie: python tools/translate_pack.py
"""
import json
import random
import re
import threading
import time
import urllib.error
import urllib.parse
import urllib.request
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
WORK = ROOT / ".work"
ENGLISH = WORK / "english_uk.json"
CACHE = WORK / "pl_cache.jsonl"

API = "https://translate.googleapis.com/translate_a/single"
TOKEN_RE = re.compile(r"\$(?:#)?[A-Za-z0-9_]+;|\{[^{}]*\}|\\n|%[sd]|\d+(?:[.,]\d+)+|\d{4,}|\bCr\b|\bLY\b|\bLs\b")
MARK = "\u27e6{}\u27e7"
BATCH_CHARS = 2000

lock = threading.Lock()
done = 0
failed = 0

# Google blokuje zbyt szybkie zapytania. Trzymamy ok. 2 zapytan na sekunde.
RATE_LOCK = threading.Lock()
NEXT_SLOT = [0.0]
MIN_INTERVAL = 0.45


def wait_for_slot():
    with RATE_LOCK:
        now = time.time()
        slot = max(now, NEXT_SLOT[0])
        NEXT_SLOT[0] = slot + MIN_INTERVAL
    delay = slot - time.time()
    if delay > 0:
        time.sleep(delay)


def protect(text):
    tokens = []

    def repl(m):
        tokens.append(m.group(0))
        return MARK.format(len(tokens) - 1)

    return TOKEN_RE.sub(repl, text), tokens


def restore(text, tokens):
    for i, token in enumerate(tokens):
        for variant in (MARK.format(i), "[" + str(i) + "]", "(" + str(i) + ")"):
            text = text.replace(variant, token)
    return text


def request(text):
    body = urllib.parse.urlencode({"q": text}).encode()
    url = API + "?client=gtx&sl=en&tl=pl&dt=t"
    req = urllib.request.Request(url, data=body, headers={
        "User-Agent": "Mozilla/5.0",
        "Content-Type": "application/x-www-form-urlencoded;charset=UTF-8",
    })
    with urllib.request.urlopen(req, timeout=60) as r:
        data = json.load(r)
    return "".join(part[0] for part in data[0] if part and part[0])


def translate_chunk(text):
    for attempt in range(8):
        wait_for_slot()
        try:
            return request(text)
        except urllib.error.HTTPError as ex:
            if ex.code in (400, 413):
                return None
            if ex.code == 429:
                time.sleep(30 + 15 * attempt)
            else:
                time.sleep(min(60, 2 ** attempt) + random.random())
        except Exception:
            time.sleep(min(60, 2 ** attempt) + random.random())
    return None


def split_long(line, size=BATCH_CHARS):
    parts = []
    rest = line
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


def translate_line(line):
    if not re.search(r"[A-Za-z]", line):
        return line
    head = line[:len(line) - len(line.lstrip())]
    tail = line[len(line.rstrip()):]
    core = line.strip()
    if not core:
        return line
    protected, tokens = protect(core)
    out = []
    for chunk in split_long(protected):
        result = translate_chunk(chunk)
        if result is None:
            return None
        out.append(result)
    text = restore("".join(out), tokens)
    text = text.replace("&quot;", '"').replace("&#39;", "'").replace("&amp;", "&")
    return head + text.strip() + tail


def translate_value(value):
    stripped = value.strip()
    if not stripped or not re.search(r"[A-Za-z]", stripped):
        return value
    lines = value.split("\n")
    result = []
    for line in lines:
        if "\\n" in line:
            pieces = re.split(r"(\\\\n)", line)
            translated = []
            for piece in pieces:
                if piece == "\\n":
                    translated.append(piece)
                else:
                    res = translate_line(piece)
                    if res is None:
                        return None
                    translated.append(res)
            result.append("".join(translated))
        else:
            res = translate_line(line)
            if res is None:
                return None
            result.append(res)
    return "\n".join(result)


def make_batches(values):
    """Grupuje jednolinijkowe teksty w paczki po ok. BATCH_CHARS znakow."""
    batches = []
    current = []
    size = 0
    for value in values:
        length = len(value) + 1
        if current and size + length > BATCH_CHARS:
            batches.append(current)
            current = []
            size = 0
        current.append(value)
        size += length
    if current:
        batches.append(current)

    def run(batch):
        cores = []
        tokens = []
        for value in batch:
            core = value.strip()
            protected, tok = protect(core)
            cores.append(protected)
            tokens.append(tok)
        text = "\n".join(cores)
        result = translate_chunk(text)
        if result is not None:
            lines = result.split("\n")
            if len(lines) == len(batch):
                out = {}
                for value, line, tok in zip(batch, lines, tokens):
                    head = value[:len(value) - len(value.lstrip())]
                    tail = value[len(value.rstrip()):]
                    fixed = restore(line, tok)
                    fixed = fixed.replace("&quot;", '"').replace("&#39;", "'").replace("&amp;", "&")
                    out[value] = head + fixed.strip() + tail
                return out
        # Zbiorczy wynik sie nie zgadza: tlumacz pojedynczo.
        out = {}
        for value in batch:
            res = translate_value(value)
            if res is not None:
                out[value] = res
        return out

    return batches, run


def main():
    global done, failed
    english = json.loads(ENGLISH.read_text(encoding="utf-8-sig"))
    values = sorted({str(v) for v in english.values() if str(v).strip()})

    cache = {}
    if CACHE.exists():
        for line in CACHE.read_text(encoding="utf-8").splitlines():
            try:
                item = json.loads(line)
                cache[item["e"]] = item["p"]
            except Exception:
                pass
    print(f"Do przetlumaczenia: {len(values)}, w pamieci: {len(cache)}", flush=True)

    todo = [v for v in values if v not in cache]
    print(f"Pozostalo: {len(todo)}", flush=True)

    single = [v for v in todo if "\n" not in v]
    multi = [v for v in todo if "\n" in v]
    batches, run_batch = make_batches(single)
    print(f"Paczki: {len(batches)}, wielolinijkowe: {len(multi)}", flush=True)

    out = CACHE.open("a", encoding="utf-8", newline="\n")

    def save(results):
        global done, failed
        with lock:
            for value, translated in results.items():
                done += 1
                if translated is None:
                    failed += 1
                else:
                    cache[value] = translated
                    out.write(json.dumps({"e": value, "p": translated}, ensure_ascii=False) + "\n")
            if done % 500 < len(results):
                out.flush()
                print(f"{done}/{len(todo)} bledy={failed}", flush=True)

    def safe_run(batch):
        try:
            return run_batch(batch)
        except Exception:
            return {}

    try:
        with ThreadPoolExecutor(max_workers=3) as pool:
            for results in pool.map(safe_run, batches):
                save(results)
            for value in multi:
                res = translate_value(value)
                save({value: res})
    finally:
        out.flush()
        out.close()
    print(f"Gotowe. Nowe: {done}, bledy: {failed}", flush=True)


if __name__ == "__main__":
    main()
