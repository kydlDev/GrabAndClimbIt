"""Contact sheets per camera view from a GameProbe session: each shot is labelled with the test camera (azimuth) and the held clip time
read from the game log (ClimbCameraHooks / test freeze lines) by timestamp. Usage: python shot_sheets.py <session dir> <out dir> <prefix>"""
import json, os, re, sys
from datetime import datetime
from PIL import Image, ImageDraw, ImageFont

session, out_dir, prefix = sys.argv[1], sys.argv[2], sys.argv[3]
NAMES = {0: "behind", 45: "back-right", 90: "right", 135: "front-right", 180: "front", 225: "front-left", 270: "left", 315: "back-left"}
day = None
shots = []
for line in open(os.path.join(session, "events.jsonl"), encoding="utf-8"):
    e = json.loads(line)
    if e.get("kind") == "screenshot":
        t = datetime.fromisoformat(e["t"])
        day = t.date()
        shots.append((t, os.path.join(session, e["file"])))
cams, freezes = [], []
for line in open(os.path.join(session, "LogOutput.log"), encoding="utf-8", errors="replace"):
    m = re.search(r"(\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}\.\d{3}) - ClimbCameraHooks: camera at .*\(azimuth (\d+)", line)
    if m: cams.append((datetime.strptime(m.group(1), "%Y-%m-%d %H:%M:%S.%f"), int(m.group(2))))
    m = re.search(r"(\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}\.\d{3}) - LedgeClimb: test freeze - frozen at t=([\d.]+)s", line)
    if m: freezes.append((datetime.strptime(m.group(1), "%Y-%m-%d %H:%M:%S.%f"), m.group(2)))

def last(lst, t):
    best = None
    for x in lst:
        if x[0] <= t: best = x
    return best

groups = []
for t, f in shots:
    cam = last(cams, t)
    fr = last(freezes, t)
    key = (cam[0], cam[1]) if cam else (None, -1)
    if not groups or groups[-1][0] != key: groups.append((key, []))
    groups[-1][1].append((f, fr[1] if fr else "?"))
try:
    font = ImageFont.truetype("arial.ttf", 22)
except OSError:
    font = ImageFont.load_default()
os.makedirs(out_dir, exist_ok=True)
for n, ((_, az), items) in enumerate(groups):
    cols = 4 if len(items) > 9 else 3
    rows = (len(items) + cols - 1) // cols
    tile = 420
    sheet = Image.new("RGB", (cols * tile, rows * tile), (20, 15, 11))
    for k, (f, tm) in enumerate(items):
        im = Image.open(f)
        w, h = im.size
        side = min(h - 100, 1150)
        box = (w // 2 - side // 2, h // 2 - side // 2, w // 2 + side // 2, h // 2 + side // 2)
        im = im.crop(box).resize((tile, tile))
        sheet.paste(im, ((k % cols) * tile, (k // cols) * tile))
        ImageDraw.Draw(sheet).text(((k % cols) * tile + 8, (k // cols) * tile + 6), f"{NAMES.get(az, az)} t={tm}", fill=(255, 220, 0), font=font)
    path = os.path.join(out_dir, f"{prefix}-{n:02d}-{NAMES.get(az, str(az))}.png")
    sheet.save(path)
    print(path, len(items), "shots")
