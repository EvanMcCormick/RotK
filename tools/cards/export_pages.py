"""Export each card PDF page as a JPEG about 1024 px on its long side.
Usage: python tools/cards/export_pages.py "<pdf>" <deck> <out_dir>
"""
import sys
from pathlib import Path
import fitz  # PyMuPDF (installed here under the legacy name)

LONG_SIDE = 1024

def export(pdf, deck, out_dir):
    out = Path(out_dir)
    out.mkdir(parents=True, exist_ok=True)
    doc = fitz.open(pdf)
    for i, page in enumerate(doc):
        zoom = LONG_SIDE / max(page.rect.width, page.rect.height)
        pix = page.get_pixmap(matrix=fitz.Matrix(zoom, zoom))
        pix.save(out / f"{deck}_{i + 1:03d}.jpg", jpg_quality=85)
    print(f"{deck}: {doc.page_count} pages -> {out}")

if __name__ == "__main__":
    export(*sys.argv[1:4])
