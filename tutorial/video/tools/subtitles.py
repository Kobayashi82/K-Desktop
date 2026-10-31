"""Translated subtitles of a short video, with the timing of its narration.

    python tools/subtitles.py --short 09-phone-remote [--lang es]     → out/shorts/<id>/K-Desktop-<id>-es.srt
    python tools/subtitles.py --all                                   every short that has a translation
    python tools/subtitles.py --short <id> --missing                  the sentences without translation, as JSON to fill

The translation lives beside the script, shorts/<id>/<lang>-subtitles.json: {"keep": [phrases never cut],
"sentences": {"English sentence": "translated sentence", …}}, keyed by each sentence of en.json as said (without the
{cue} marks). Each translated sentence keeps the time the English one has in the .srt made by tts.py (from its first
subtitle to its last) and is cut into subtitles the same way (tts.subtitle_lines), sharing that time by length.
render.mjs runs it after a short video's render.
"""
import argparse
import json
import re
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from tts import CUE, NBSP, VOICE_TAG, sentences, srt_time, subtitle_lines  # noqa: E402

ROOT = Path(__file__).resolve().parent.parent


def read_srt(path: Path) -> list[tuple[float, float, str]]:
    def seconds(s: str) -> float:
        h, m, rest = s.split(":")
        sec, ms = rest.split(",")
        return int(h) * 3600 + int(m) * 60 + int(sec) + int(ms) / 1000

    cues = []
    for block in re.split(r"\n\s*\n", path.read_text(encoding="utf-8").strip()):
        lines = block.splitlines()
        a, b = lines[1].split(" --> ")
        cues.append((seconds(a), seconds(b), " ".join(lines[2:])))
    return cues


def script_sentences(short: str) -> list[str]:
    """Every sentence of the English script, in order, as tts.py says and subtitles it."""
    script = json.loads((ROOT / "shorts" / short / "en.json").read_text(encoding="utf-8"))
    out = []
    for chapter in script["chapters"]:
        for beat in chapter["beats"]:
            for marked in sentences(beat["text"]):
                tag = VOICE_TAG.match(marked)
                out.append(CUE.sub("", marked[tag.end():] if tag else marked))
    return out


def build(short: str, lang: str, missing: bool) -> bool:
    folder = ROOT / "out" / "shorts" / short
    english = folder / "subtitles.en.srt"
    file = ROOT / "shorts" / short / f"{lang}-subtitles.json"
    said = script_sentences(short)
    data = json.loads(file.read_text(encoding="utf-8")) if file.exists() else {"keep": [], "sentences": {}}
    table = data["sentences"]
    lacking = [s for s in said if not table.get(s)]
    if missing:
        print(json.dumps({s: "" for s in lacking}, ensure_ascii=False, indent=2))
        return not lacking
    if lacking:
        print(f"{short}: {len(lacking)} sentences without translation in {file.name} (--missing lists them)", file=sys.stderr)
        return False
    if not english.exists():
        print(f"{short}: no {english.name} (python tools/tts.py --lang en --short {short})", file=sys.stderr)
        return False

    # The English subtitles, grouped back into their sentences.
    cues = read_srt(english)
    width = json.loads((ROOT / "shorts" / short / "en.json").read_text(encoding="utf-8")).get("subtitles", {}).get("width", 42)
    out, i = [], 0
    for sentence in said:
        start, text = i, ""
        while i < len(cues) and text != sentence:
            text = (text + " " + cues[i][2]).strip()
            i += 1
        if text != sentence:
            print(f"{short}: the .srt does not match the script at «{sentence}» (run tts.py again)", file=sys.stderr)
            return False
        a, b = cues[start][0], cues[i - 1][1]
        # A name between «» (a button, an option) is never cut, if it fits on a line.
        text = re.sub(r"«[^»]+»", lambda m: m.group(0).replace(" ", NBSP) if len(m.group(0)) <= width else m.group(0), table[sentence])
        lines = subtitle_lines(text, width, data.get("keep", []))
        weights = [len(x) + 6 for x in lines]
        at = a
        for line, weight in zip(lines, weights):
            share = (b - a) * weight / sum(weights)
            out.append((at, at + share, line))
            at += share

    target = folder / f"K-Desktop-{short}-{lang}.srt"
    target.write_text("\n".join(f"{n}\n{srt_time(a)} --> {srt_time(b)}\n{t}\n" for n, (a, b, t) in enumerate(out, 1)), encoding="utf-8")
    unused = set(table) - set(said)
    if unused:
        print(f"{short}: {len(unused)} translations no longer in the script (can be deleted)", file=sys.stderr)
    print(target)
    return True


def main() -> None:
    sys.stdout.reconfigure(encoding="utf-8")
    sys.stderr.reconfigure(encoding="utf-8")
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--short")
    parser.add_argument("--all", action="store_true")
    parser.add_argument("--lang", default="es")
    parser.add_argument("--missing", action="store_true")
    args = parser.parse_args()
    shorts = sorted(p.parent.name for p in (ROOT / "shorts").glob(f"*/{args.lang}-subtitles.json")) if args.all else [args.short]
    ok = all([build(s, args.lang, args.missing) for s in shorts])
    sys.exit(0 if ok else 1)


if __name__ == "__main__":
    main()
