"""Draw board.json spaces over the rectified board image for human review.
Usage: python tools/board/overlay.py data/board.json data/board/board_rectified.jpg docs/review/board_overlay.png
"""
import json
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

COLORS = {
    "Start": "lightgreen", "Path": "gray", "Activity": "deepskyblue", "Fruit": "red", "Scripture": "pink",
    "Crown": "gold", "InstantEscape": "lime", "BonusPoints": "yellow", "TemptationSidetrack": "violet",
    "PathOfSin": "black", "SidetrackLane": "plum", "SinLane": "dimgray", "Verse": "tan", "Picture": "brown",
    "Blank": "lightgray", "EnterPathOfLife": "orange", "PromotedToGlory": "cyan", "Gates": "silver", "Heaven": "khaki",
}

def render(board_path, image_path, out_path):
    board = json.loads(Path(board_path).read_text(encoding="utf8"))
    img = Image.open(image_path).convert("RGB")
    w, h = img.size
    r = max(4, w // 300)
    draw = ImageDraw.Draw(img)
    font = ImageFont.load_default(size=max(10, w // 160))
    pos = {s["id"]: (s["x"] * w, s["y"] * h) for s in board["spaces"]}
    for s in board["spaces"]:
        for n in s.get("next", []):
            if n in pos:
                draw.line([pos[s["id"]], pos[n]], fill="magenta", width=max(1, r // 3))
        chain = [s["id"]] + [n for n in (s.get("lane") or []) if n in pos]
        if len(chain) > 1:
            draw.line([pos[i] for i in chain], fill="orange", width=max(1, r // 3))
    for s in board["spaces"]:
        x, y = pos[s["id"]]
        draw.ellipse([x - r, y - r, x + r, y + r], fill=COLORS.get(s["type"], "red"), outline="black", width=2)
        draw.text((x + r + 2, y - r), s["id"], fill="black", font=font, stroke_width=2, stroke_fill="white")
    Path(out_path).parent.mkdir(parents=True, exist_ok=True)
    img.save(out_path)

if __name__ == "__main__":
    render(*sys.argv[1:4])
