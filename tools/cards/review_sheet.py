"""Build docs/review/cards.xlsx from data/cards/*.json for a human check against the scans.
Usage: python tools/cards/review_sheet.py data/cards docs/review/cards.xlsx
"""
import json
import sys
from pathlib import Path
from openpyxl import Workbook
from openpyxl.styles import Alignment, Font, PatternFill
from openpyxl.worksheet.datavalidation import DataValidation

FONT = Font(name="Arial", size=10)
BOLD = Font(name="Arial", size=10, bold=True)
HEAD_FILL = PatternFill("solid", fgColor="DDDDDD")
INPUT_FILL = PatternFill("solid", fgColor="FFFF00")
FLAG_FILL = PatternFill("solid", fgColor="FCE4D6")
ART = "game/Assets/_Project/Art/Cards/Original/"


def effects(c):
    return "; ".join(e["type"] + "(" + ", ".join(f"{k}={v}" for k, v in e.items() if k != "type") + ")"
                     if len(e) > 1 else e["type"] for e in c.get("effects", []))


DECKS = {
    "Activity": ("activity.json", ["id", "number", "title", "text", "instruction", "stars", "keep", "effects", "alsoKnownAs"]),
    "Scripture": ("scripture.json", ["id", "number", "heading", "text", "reference", "kjvChecked"]),
    "Fruit": ("fruit.json", ["id", "code", "fruit", "text", "cancels", "realFruit"]),
    "Crowns": ("crowns.json", ["id", "crown", "stars", "verse", "reference"]),
}


def build(data_dir, out):
    wb = Workbook()
    readme = wb.active
    readme.title = "Read me"
    lines = [
        ("Rewards of the Kingdom: card transcription review", BOLD),
        ("Each sheet lists one deck, one row per physical card, with the path of the original scan.", FONT),
        ("Open the scan, compare it with the row, then fill in the yellow 'Check' column: OK, or Fix.", FONT),
        ("If a row needs fixing, write what is wrong in the yellow 'Comment' column.", FONT),
        ("Example: Check = Fix, Comment = 'Stars should be 10, not 15'.", FONT),
        ("Rows shaded orange were marked uncertain or edited by the transcriber; check those first.", FONT),
        ("Generated from data/cards/*.json by tools/cards/review_sheet.py. Do not edit the other columns.", FONT),
    ]
    for i, (text, font) in enumerate(lines, 1):
        readme.cell(row=i, column=1, value=text).font = font
    readme.column_dimensions["A"].width = 100

    for sheet, (file, cols) in DECKS.items():
        deck = json.loads((Path(data_dir) / file).read_text(encoding="utf8"))
        ws = wb.create_sheet(sheet)
        headers = cols + ["uncertain", "edited", "note", "scan", "Check", "Comment"]
        for j, h in enumerate(headers, 1):
            cell = ws.cell(row=1, column=j, value=h)
            cell.font, cell.fill = BOLD, (INPUT_FILL if h in ("Check", "Comment") else HEAD_FILL)
        dv = DataValidation(type="list", formula1='"OK,Fix"', allow_blank=True)
        ws.add_data_validation(dv)
        for r, c in enumerate(deck["cards"], 2):
            row = []
            for h in cols:
                v = effects(c) if h == "effects" else c.get(h, "")
                row.append(", ".join(v) if isinstance(v, list) else v)
            row += [c.get("uncertain", False), c.get("edited", False), c.get("note", ""), ART + c["image"], None, None]
            flagged = c.get("uncertain") or c.get("edited")
            for j, v in enumerate(row, 1):
                cell = ws.cell(row=r, column=j, value=v)
                cell.font = FONT
                cell.alignment = Alignment(wrap_text=True, vertical="top")
                if headers[j - 1] in ("Check", "Comment"):
                    cell.fill = INPUT_FILL
                elif flagged:
                    cell.fill = FLAG_FILL
            dv.add(ws.cell(row=r, column=headers.index("Check") + 1))
        widths = {"text": 50, "instruction": 40, "verse": 60, "effects": 40, "note": 40, "scan": 45, "Comment": 40, "title": 22, "heading": 22}
        for j, h in enumerate(headers, 1):
            ws.column_dimensions[ws.cell(row=1, column=j).column_letter].width = widths.get(h, 12)
        ws.freeze_panes = "B2"
        ws.auto_filter.ref = ws.dimensions
    Path(out).parent.mkdir(parents=True, exist_ok=True)
    wb.save(out)
    print(f"wrote {out}")


if __name__ == "__main__":
    build(sys.argv[1], sys.argv[2])
