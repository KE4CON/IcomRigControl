# Radio SET-menu item catalogs (CI-V `1A 05`)

These three JSON files are the **single source of truth** for the radios' SET-menu
(`1A 05 <itemHi> <itemLo> <data…>`) mirror used by the Radio Menu screen. One file per
supported radio, because the item numbers differ by model (e.g. "Beep Level" is item
`0029` on the IC-705 but `0022` on the IC-7300MK2).

| File | Radio | CI-V addr | Source |
| --- | --- | --- | --- |
| `set-items.ic705.json` | IC-705 | 0xA4 | IC-705 CI-V Reference, `1A 05` table |
| `set-items.ic7300mk2.json` | IC-7300MK2 | 0xB6 | IC-7300MK2 CI-V Reference, `1A 05` table |
| `set-items.ic7300.json` | IC-7300 | 0x94 | IC-7300 Full Manual §19 CI-V, `1A 05` table |

## How they were produced (never-guess grounding)
Extracted mechanically from the **real CI-V reference tables** in Icom's own PDFs (not in
this repo — copyrighted) with PyMuPDF table detection, then spot-verified against the
rendered pages. The extraction scripts live in `docs/internal/reference/setitems-extract/`
(`rawdump.py` → grounded rows → `build_catalog.py` → typed catalog → `finalize.py` → these
resources); the grounded intermediate rows are kept as `raw.*.json` for provenance.

- **Grounded + spot-verified:** every item's command bytes (`itemHi`/`itemLo`), value
  `type`, and `range`/`dataRaw` come straight from the reference table.
- **Grouped from each item's own name:** `category` is assigned by keyword from the item's
  own setting name (bleed-proof), since the 7300's table carries no category headers.
- **A few verbose names** on the IC-7300 are the radio's own sentence-style wording.
- **`deferred: true`** items are catalogued but hidden from v1 (compound/"See p." entries,
  band-edge tables, and anything outside the core SET categories).

## Per-item schema
`item` (4-hex printed form), `itemHi`/`itemLo` (the two command bytes), `category`,
`subpath`, `name`, `type` (`toggle`/`enum`/`signed`/`level`/`deferred`), `range`,
`options` (code→label), `dataRaw` (the reference's raw Data column), `readOnly`,
`deferred`, `civPage`.

**Do not hand-edit casually** — fix an item by correcting the extraction/mapping and
regenerating, so the catalog stays a faithful mirror of the reference.
