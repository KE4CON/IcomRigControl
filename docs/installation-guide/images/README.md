# Installation Guide — images

Photos and diagrams embedded in the Installation Guide. The build (`build.py`)
embeds each image referenced by an `{"image": {"path": "images/…"}}` chapter block.
**Until a referenced file exists here, that figure renders as the dashed "SCREENSHOT"
placeholder** (with its caption), so the build never breaks — drop the file in and
rebuild to make the real image appear.

## Expected files (chapter 3 — Connecting Your Radio Over USB)

| File | What it should show |
|---|---|
| `ic7300-usb-rear.jpg` | The **rear panel of the IC-7300 / IC-7300MK2** (identical), with the square **[USB]** type-B socket circled and the USB-B cable plugged in. |
| `ic705-usb-side.jpg` | The **left side of the IC-705**, rubber port cover open, with the **micro-USB [USB]** socket circled and a micro-USB cable plugged in. |

Use your own photos (a phone photo of each radio is ideal) or an original diagram —
do not drop in Icom's copyrighted website images. JPG or PNG are fine; keep them a
reasonable size (roughly 1–2 MP / under ~2 MB each is plenty). The build scales each
to a centered ~4.6-inch width automatically.
