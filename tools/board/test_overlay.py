import json
from pathlib import Path
from PIL import Image
from overlay import render

def test_draws_marker_at_space(tmp_path: Path):
    img = tmp_path / "b.png"
    Image.new("RGB", (200, 100), "white").save(img)
    board = {"version": 1, "meta": {}, "spaces": [
        {"id": "M001", "type": "Start", "x": 0.25, "y": 0.5, "next": ["M002"]},
        {"id": "M002", "type": "Heaven", "x": 0.75, "y": 0.5, "next": []}]}
    bj = tmp_path / "board.json"
    bj.write_text(json.dumps(board))
    out = tmp_path / "o.png"
    render(bj, img, out)
    px = Image.open(out).convert("RGB").getpixel((50, 50))
    assert px != (255, 255, 255)
