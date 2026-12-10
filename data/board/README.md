# Board image

`board_rectified.jpg` (4096×4761) is the playing area plus card bar, straightened from one photo:

- **Source:** `Reference Material/Game board/PXL_20250426_224540841.jpg` (1688×1271, the full-board shot)
- **Corners** (source pixels; output top-left, top-right, bottom-right, bottom-left): `444,1125 428,280 1414,255 1422,1100`
- **Orientation:** the card bar (Scripture / Activity / Fruit) is at the bottom, as on the physical board.
- **Command:** `python tools/board/rectify.py "<source>" data/board/board_rectified.jpg "444,1125 428,280 1414,255 1422,1100" 4096`

**Limitation:** in the source photo the board is only about 850 pixels across, so this image is roughly a 5× upscale and looks soft when zoomed in. Use it for the Christmas prototype only. Replace it with a full-resolution original photo or a fresh top-down shot when one is available, then re-run the command above. Space coordinates in `data/board.json` are normalised (0–1), so they survive the swap as long as the same corners are used.

Stitching the close-up photos (`tools/board/stitch.py`, OpenCV SCANS mode) was tried on 2026-12-10. It only joined a partial region, because the shots vary in rotation and lighting.
