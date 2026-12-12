#!/usr/bin/env python3
"""
Draw numbered region callouts onto the dashboard screenshots so the figures match the
guided-tour text in the User Manual (ch. "The Main Dashboard") and the Installation Guide
(ch. "First Launch"), which describe each region of the front panel.

This is a repeatable post-step on top of the plain screenshot captured by the in-app
harness (IcomRigControl.UI/Capture/ShotCapture.cs): re-capture the dashboard, then re-run
this script and the labeled figures regenerate. It never hand-edits a published artifact.

Each callout is {label, target:(x,y), marker:(x,y)} in base-image pixels:
  * target = the exact point on the screenshot the arrow points at
  * marker = where the numbered circle sits (nudged off the UI so it doesn't cover anything)
A legend strip listing "N  Label" is appended beneath the screenshot.

Run:
    python docs/tools/annotate_dashboard.py <base.png> <out.png> <set>
where <set> is "tour" (full front-panel tour) or "firstlaunch" (the shorter set).
"""
import os
import sys
from PIL import Image, ImageDraw, ImageFont

ACCENT      = (224, 160, 48)     # amber marker fill (matches the app's Amber accent)
MARKER_TXT  = (34, 26, 8)
LEADER      = (38, 38, 38)
LEGEND_BG   = (245, 240, 228)    # warm sand, like the app panels
LEGEND_LINE = (198, 186, 160)
TEXT        = (38, 32, 22)


def _font(size, bold=True):
    path = "C:/Windows/Fonts/arialbd.ttf" if bold else "C:/Windows/Fonts/arial.ttf"
    try:
        return ImageFont.truetype(path, size)
    except OSError:
        return ImageFont.load_default()


def _centered(draw, cx, cy, text, font, fill):
    b = draw.textbbox((0, 0), text, font=font)
    draw.text((cx - (b[2] - b[0]) / 2, cy - (b[3] - b[1]) / 2 - b[1]), text, font=font, fill=fill)


def annotate(base_path, out_path, callouts, cols=2):
    img = Image.open(base_path).convert("RGB")
    W, H = img.size
    R = 17
    num_font = _font(23)
    leg_font = _font(21, bold=False)
    leg_num_font = _font(19)
    title_font = _font(21)

    rows = (len(callouts) + cols - 1) // cols
    row_h = 34
    pad = 16
    legend_h = pad + 30 + rows * row_h + pad

    canvas = Image.new("RGB", (W, H + legend_h), (255, 255, 255))
    canvas.paste(img, (0, 0))
    d = ImageDraw.Draw(canvas)

    # markers + leader lines on the screenshot
    for i, c in enumerate(callouts, 1):
        tx, ty = c["target"]
        mx, my = c.get("marker", (tx, ty))
        d.line([(mx, my), (tx, ty)], fill=LEADER, width=2)
        d.ellipse([tx - 4, ty - 4, tx + 4, ty + 4], fill=LEADER, outline=(255, 255, 255))
        d.ellipse([mx - R, my - R, mx + R, my + R], fill=ACCENT, outline=(255, 255, 255), width=2)
        _centered(d, mx, my, str(i), num_font, MARKER_TXT)

    # legend panel beneath
    d.rectangle([8, H + 6, W - 8, H + legend_h - 6], fill=LEGEND_BG, outline=LEGEND_LINE, width=1)
    d.text((18, H + 12), "Key to the numbered regions", fill=TEXT, font=title_font)
    col_w = (W - 36) // cols
    for i, c in enumerate(callouts):
        col, row = divmod(i, rows)
        ex = 18 + col * col_w
        ey = H + pad + 30 + row * row_h
        d.ellipse([ex, ey, ex + 24, ey + 24], fill=ACCENT, outline=(255, 255, 255), width=1)
        _centered(d, ex + 12, ey + 12, str(i + 1), leg_num_font, MARKER_TXT)
        d.text((ex + 34, ey + 3), c["label"], fill=TEXT, font=leg_font)

    canvas.save(out_path)
    print(f"wrote {out_path}  {canvas.size}")


# ── Callout sets (base-image pixels; 1440x866 dashboard) ───────────────────────
# Full front-panel tour (User Manual). Targets point at each region; markers nudged clear.
# NOTE: measured on the INHIBITED base (red banner shifts the panel down ~43px vs. the
# no-banner shot). Markers are nudged into empty areas; leaders point at each region.
TOUR = [
    {"label": "Warning-banner area (Receive-Only / FCC-ID alerts appear here)", "target": (840, 34),  "marker": (1085, 34)},
    {"label": "Menu bar — every feature window",                               "target": (415, 92),  "marker": (415, 143)},
    {"label": "Station clock (local + UTC)",                                    "target": (1295, 96), "marker": (1138, 132)},
    {"label": "Radio-model badge",                                             "target": (104, 201), "marker": (258, 186)},
    {"label": "Frequency readout",                                            "target": (210, 258), "marker": (320, 300)},
    {"label": "Mode",                                                          "target": (46, 308),  "marker": (248, 332)},
    {"label": "Tuning dial",                                                   "target": (160, 388), "marker": (262, 372)},
    {"label": "Type-a-frequency box",                                          "target": (392, 263), "marker": (630, 232)},
    {"label": "PTT / Power / Receive-Only buttons",                            "target": (500, 476), "marker": (628, 452)},
    {"label": "Spectrum scope + waterfall (click to tune)",                    "target": (760, 672), "marker": (760, 560)},
    {"label": "Meter strip (S / Power / SWR / ALC / Supply / Current)",        "target": (185, 793), "marker": (185, 793)},
    {"label": "Radio Controls drawer toggle (opens modes/bands/levels)",       "target": (400, 837), "marker": (232, 837)},
]

# Shorter set for the Installation Guide first-launch figure.
# Measured on the NORMAL (no-banner) first-launch shot.
FIRSTLAUNCH = [
    {"label": "Menu bar — every feature window",         "target": (265, 41),  "marker": (640, 41)},
    {"label": "Radio-model badge",                       "target": (104, 158), "marker": (258, 143)},
    {"label": "Frequency readout",                       "target": (210, 215), "marker": (320, 258)},
    {"label": "Tuning dial",                             "target": (160, 345), "marker": (262, 330)},
    {"label": "Spectrum scope + waterfall (click to tune)", "target": (760, 630), "marker": (760, 520)},
    {"label": "Meter strip (S / Power / SWR / ALC / Supply / Current)", "target": (185, 785), "marker": (185, 785)},
]

SETS = {"tour": TOUR, "firstlaunch": FIRSTLAUNCH}

if __name__ == "__main__":
    if len(sys.argv) != 4 or sys.argv[3] not in SETS:
        print(__doc__)
        sys.exit(2)
    annotate(sys.argv[1], sys.argv[2], SETS[sys.argv[3]])
