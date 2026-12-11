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
| Cross-check | `crosscheck.py` | fails on ANY code-level disagreement; the rendered page breaks a tie |
| Typing | `type_catalog.py` | types the AGREED raw; reuses the grounded IC-7300 pair tables |
| Validate | `validate_catalog.py` | contiguity (gap = dropped row), count, no dupes, per-type fields, name-in-raw |

## Run
```
python run_pipeline.py [IC705|IC7300MK2|all]      # PDFs default to ~/Downloads (ICOM_PDF_DIR overrides)
```
The pipeline **aborts** if the two extractors disagree or validation fails — it never writes a
catalog it can't stand behind. `raw.<MODEL>.A/B.json` are the two extractions (kept for review).

## CI enforcement
This pipeline needs the PDFs, so it is **not** run in CI. The same structural invariants run in
CI on every PR via `IcomRigControl.Tests/RadioMenuCatalogValidationTests` against the committed
JSON, so a dropped/duplicated/mis-typed item fails the build.

Source PDFs: IC-705 CI-V Reference (pp. 5-10 printed), IC-7300MK2 CI-V Reference (pp. 7-14).
The IC-7300 catalog is grounded from the IC-7300 full manual §19 (different, interleaved format).
