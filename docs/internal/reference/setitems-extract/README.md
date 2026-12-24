# `1A 05` Set-menu catalog extraction (two-tool, grounded)

Regenerates the per-radio `1A 05` Set-menu catalogs
(`IcomRigControl.CivEngine/SetItems/set-items.*.json`) from the Icom **CI-V reference PDFs**.

## Why two tools
A single PDF-table extractor can silently drop or mis-key rows and still look self-consistent
(this is exactly how an earlier pass shipped the IC-705 "Tone Control" block with 18 items
missing and 10 mislabeled). So **two independent extractors must agree** before any catalog is
written, and structural invariants are asserted on the result:

| Step | Tool | Method (deliberately different blind spots) |
|---|---|---|
| Tool A | `extract_setmenu.py` | **pdfplumber** (pdfminer) — ruled-grid cells, cropped per column |
| Tool B | `extract_fitzwords.py` | **PyMuPDF/fitz** (MuPDF) — word-coordinate geometry, no ruled lines |
| Cross-check | `crosscheck.py` | fails on ANY code-level disagreement; the rendered page breaks a tie. An image-verified allow-list (per model) records codes a human confirmed off the page as benign (tools differ only in captured option prose) — printed, not silently dropped |
| Typing | `type_catalog.py` | types the AGREED raw; reuses the grounded IC-7300 pair tables |
| Categorize (7300 only) | `postprocess_7300.py` | the full-manual table is flat (no headers), so categories are DERIVED: cross-referenced to the IC-705 catalog by name, keyword fallback for 7300-only items |
| Validate | `validate_catalog.py` | contiguity (gap = dropped row), count, no dupes, per-type fields, name-in-raw |

A further independent check is run by hand after regenerating: a **three-way cross-model type
consistency** diff (items shared across the three radios share one CI-V command set, so they must
type the same) — this caught the IC-705/MK2 clock-Time (`level`→`time`) and NTP-address (`date`→
`text`) mis-types that round-trip tests and the structural validator could not.

## Run
```
python run_pipeline.py [IC705|IC7300MK2|IC7300|all]   # PDFs default to ~/Downloads (ICOM_PDF_DIR overrides)
```
The pipeline **aborts** if the two extractors disagree or validation fails — it never writes a
catalog it can't stand behind. `raw.<MODEL>.A/B.json` are the two extractions (kept for review).

## CI enforcement
This pipeline needs the PDFs, so it is **not** run in CI. The same structural invariants run in
CI on every PR via `IcomRigControl.Tests/RadioMenuCatalogValidationTests` against the committed
JSON, so a dropped/duplicated/mis-typed item fails the build.

Source PDFs: IC-705 CI-V Reference (pp. 5-10 printed), IC-7300MK2 CI-V Reference (pp. 7-14).
The IC-7300 has no standalone CI-V reference — it is grounded from the IC-7300 **full manual §19**
(`IC-7300_ENG_FM_12b.pdf`, PDF pages 162-165), a flat byte-format command table (`fmt=bytes7300`).

## IC-705 items after 0238 (2026-12-24, group 7b)
The IC-705 catalog was first built from reference **4b** (`IC-705_ENG_CI-V_4b.pdf`, pages 6-11 only), which stopped
at item 0238. Items 0239-0362 now come from the **v1** reference (`IC-705_ENG_CI-V_1_20200721.pdf`, PDF pages 12-15),
set in `run_pipeline.py` as the IC705 `tail`; each merged row carries a `source` field. v1 and 4b agree on 233 of the
236 items both have. Re-check the tail against 4b when it is to hand.

Extractor fixes in the same pass: headings without ">" (`LONE_HEADERS`), footnote marks after a code (`0339*6`),
and PyMuPDF's last row no longer runs to the end of the page. The typing step now reads balanced brackets and
fills every code in an enum's range. The **MK2 raw files were not regenerated**: with the new extractors only the
"1A* 05" prefix changes (the typing step strips it), except that the "Fixed Edges" heading would regroup items
0152-0170 under SCOPE; leave them until the MK2 catalog is next rebuilt from its PDF. `postprocess_7300.py` takes
only IC-705 items up to 0238 as its reference, so the IC-7300 categories are unchanged.

## IC-7300 from manual 11a, and scope edges (2026-12-24)
The IC-7300 catalog is now built from the newer full manual **11a** (`IC-7300_ENG_IM_Advanced_11a_web.pdf`, from
icomeurope.com, PDF pages 161-165). 11a prints each item number in its own column, so both extractors gained a
`code7300` format (the 1A 05 block runs from the "05" sub command to the next sub command). Every active item typed
the same as from 12b except 0157; 11a adds items 0200-0217. `allow` = 0024, 0078, 0155 (checked on the page).

Format pages typed in `type_catalog.py`: split offset (p.19-10), colors (p.19-9), key settings (p.19-12), and the new
**edges** type for the band-scope fixed edges (p.19-9; MK2 ref p.22; IC-705 ref p.20 with four bytes per edge).
The typing step also reads "00 or 01" as a toggle and "0001 to 9999" as a level starting at 1.
