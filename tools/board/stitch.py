"""Stitch overlapping close-up photos of the flat board into one mosaic.
Usage: python -I tools/board/stitch.py OUT.jpg IMG1.jpg IMG2.jpg ...
"""
import sys
import cv2

def main(out_path: str, paths: list[str]) -> int:
    images = [cv2.imread(p) for p in paths]
    missing = [p for p, im in zip(paths, images) if im is None]
    if missing:
        print("Could not read:", *missing, sep="\n  ")
        return 2
    stitcher = cv2.Stitcher_create(cv2.Stitcher_SCANS)
    status, pano = stitcher.stitch(images)
    if status != cv2.Stitcher_OK:
        print(f"Stitch failed with status {status}")
        return 1
    cv2.imwrite(out_path, pano, [cv2.IMWRITE_JPEG_QUALITY, 95])
    print(f"Wrote {out_path} {pano.shape[1]}x{pano.shape[0]}")
    return 0

if __name__ == "__main__":
    sys.exit(main(sys.argv[1], sys.argv[2:]))
