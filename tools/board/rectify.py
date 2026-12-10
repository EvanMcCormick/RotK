"""Warp a board photo so the playing area is a flat rectangle.
Usage: python -I tools/board/rectify.py IN.jpg OUT.jpg "x,y x,y x,y x,y" [width]
Corner order: top-left, top-right, bottom-right, bottom-left (pixels in IN.jpg).
"""
import sys
import cv2
import numpy as np

def rectify(img, corners, width):
    tl, tr, br, bl = corners
    aspect = (np.linalg.norm(bl - tl) + np.linalg.norm(br - tr)) / (np.linalg.norm(tr - tl) + np.linalg.norm(br - bl))
    height = int(round(width * aspect))
    dst = np.array([[0, 0], [width - 1, 0], [width - 1, height - 1], [0, height - 1]], dtype=np.float32)
    m = cv2.getPerspectiveTransform(corners.astype(np.float32), dst)
    return cv2.warpPerspective(img, m, (width, height), flags=cv2.INTER_LANCZOS4)

def parse_corners(text):
    pts = [tuple(float(v) for v in p.split(",")) for p in text.split()]
    if len(pts) != 4:
        raise SystemExit("Need exactly 4 corner points")
    return np.array(pts, dtype=np.float32)

if __name__ == "__main__":
    src, out, corners = sys.argv[1], sys.argv[2], parse_corners(sys.argv[3])
    width = int(sys.argv[4]) if len(sys.argv) > 4 else 4096
    img = cv2.imread(src)
    if img is None:
        raise SystemExit(f"Could not read {src}")
    flat = rectify(img, corners, width)
    cv2.imwrite(out, flat, [cv2.IMWRITE_JPEG_QUALITY, 95])
    print(f"Wrote {out} {flat.shape[1]}x{flat.shape[0]}")
