#!/usr/bin/env python3
"""Regenerate a radio's 1A 05 Set-menu catalog from its CI-V reference PDF.

TWO INDEPENDENT EXTRACTORS must agree before any catalog is written:
  Tool A  extract_setmenu.py   - pdfplumber (pdfminer) grid cells, column-cropped.
  Tool B  extract_fitzwords.py - PyMuPDF (MuPDF) word-coordinate geometry.
Different library AND different algorithm, so their blind spots differ. crosscheck.py
fails on ANY code-level disagreement; where they differ, the rendered page breaks the tie.
Then type_catalog.py types the AGREED raw (reusing the grounded IC-7300 pair tables) and
validate_catalog.py asserts the structural invariants (contiguity/count/dupes/fields).

Not run in CI (needs the PDFs). CI enforcement is the C# RadioMenuCatalogValidationTests,
which runs validate's invariants against the committed JSON on every PR.

Usage:  python run_pipeline.py [IC705|IC7300MK2|all]   (PDFs default to ~/Downloads)
"""
import os, sys, subprocess, json, pathlib
HERE = pathlib.Path(__file__).resolve().parent
ROOT = HERE.parents[3]                                   # repo root
DL   = pathlib.Path(os.environ.get("ICOM_PDF_DIR", pathlib.Path.home()/"Downloads"))
REF  = ROOT/"IcomRigControl.CivEngine/SetItems/set-items.ic7300.json"
MODELS = {
  "IC705":     dict(pdf="IC-705_ENG_CI-V_4b.pdf",    p0=6, p1=11, fmt="code4", addr="0xA4",
                    gaps="0040,0122",      allow="",   out="set-items.ic705.json"),
  "IC7300MK2": dict(pdf="IC-7300MK2_ENG_CI-V_0.pdf", p0=7, p1=14, fmt="bytes", addr="0xB6",
                    gaps="0054,0055,0056", allow="",   out="set-items.ic7300mk2.json"),
  # IC-7300: no standalone CI-V reference exists; 1A 05 lives in the FULL MANUAL (section 19,
  # PDF pages 162-165), a FLAT byte-format command table. allow = codes a human verified off the
  # rendered page as benign (tools differ only in captured option prose). post = derive categories.
  "IC7300":    dict(pdf="IC-7300_ENG_FM_12b.pdf",    p0=162, p1=165, fmt="bytes7300", addr="0x94",
                    gaps="", allow="0024,0078,0094,0155,0199", post=True, out="set-items.ic7300.json"),
}
def run(*a):
    r = subprocess.run([sys.executable, "-I", *map(str, a)], capture_output=True, text=True)
    sys.stdout.write(r.stdout); 
    if r.returncode: sys.stderr.write(r.stderr)
    return r.returncode
def build(model):
    m = MODELS[model]; pdf = DL/m["pdf"]
    if not pdf.exists(): sys.exit(f"MISSING PDF: {pdf}  (set ICOM_PDF_DIR)")
    A, B = HERE/f"raw.{model}.A.json", HERE/f"raw.{model}.B.json"
    out  = ROOT/"IcomRigControl.CivEngine/SetItems"/m["out"]
    run(HERE/"extract_setmenu.py",   pdf, model, A, m["p0"], m["p1"], m["fmt"])
    run(HERE/"extract_fitzwords.py", pdf, model, B, m["p0"], m["p1"], m["fmt"])
    if run(HERE/"crosscheck.py", A, B, m.get("allow", "")):
        sys.exit(f"ABORT {model}: the two extractors disagree — resolve against the page image before writing a catalog.")
    run(HERE/"type_catalog.py", A, REF, out, model, m["addr"])
    if m.get("post"):                                    # 7300 only: derive categories (flat table)
        run(HERE/"postprocess_7300.py", out, ROOT/"IcomRigControl.CivEngine/SetItems/set-items.ic705.json")
    if run(HERE/"validate_catalog.py", out, A, m["gaps"]):
        sys.exit(f"ABORT {model}: structural validation failed.")
    print(f"WROTE {out}\n")
if __name__ == "__main__":
    which = sys.argv[1] if len(sys.argv) > 1 else "all"
    for model in (MODELS if which == "all" else [which]):
        print(f"===== {model} ====="); build(model)
