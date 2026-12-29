"""Build a fresh local cache from user-owned MP3/FLAC, embedded artwork and LRC."""
import argparse
import json
from pathlib import Path
import re
import subprocess

parser = argparse.ArgumentParser()
parser.add_argument("songs", type=Path)
parser.add_argument("output", type=Path)
parser.add_argument("--lyrics", type=Path)
args = parser.parse_args()
args.output.mkdir(parents=True, exist_ok=True)
if any(args.output.iterdir()):
    parser.error("Choose an empty output directory to avoid mixing caches.")
tracks = []
stamp = re.compile(r"\[\d+:\d+")
for song in sorted(args.songs.iterdir()):
    if song.suffix.lower() not in {".mp3", ".flac"} or not song.is_file():
        continue
    info = json.loads(subprocess.check_output([
        "ffprobe", "-v", "error", "-show_format", "-show_streams", "-of", "json", str(song)
    ]))
    if not any(s.get("disposition", {}).get("attached_pic") for s in info["streams"]):
        continue
    tags = {k.lower(): v for k, v in info["format"].get("tags", {}).items()}
    lyrics = next((v for v in tags.values() if stamp.search(v)), "")
    side = (args.lyrics or song.parent) / (song.stem + ".lrc")
    if not lyrics and side.exists():
        try:
            lyrics = side.read_text("utf-8-sig")
        except UnicodeDecodeError:
            lyrics = side.read_text("gb18030", errors="replace")
    if not stamp.search(lyrics):
        continue
    prefix = args.output / str(len(tracks))
    for ext, options in [
        (".jpg", ["-map", "0:v:0", "-frames:v", "1", "-vf", "scale=256:256"]),
        (".ogg", ["-vn", "-map_metadata", "-1", "-c:a", "libvorbis", "-q:a", "5"]),
    ]:
        subprocess.run(["ffmpeg", "-loglevel", "error", "-nostdin", "-i", str(song),
                        *options, str(prefix.with_suffix(ext))], check=True)
    prefix.with_suffix(".lrc").write_text(lyrics, encoding="utf-8")
    tracks.append(" / ".join(filter(None, [tags.get("title", song.stem), tags.get("artist")])))
(args.output / "index.txt").write_text("\n".join(" ".join(t.splitlines()) for t in tracks), encoding="utf-8")
print(f"Imported {len(tracks)} tracks.")
