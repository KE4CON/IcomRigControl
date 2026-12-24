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
  # IC-705: items 0001-0238 come from the 4b reference (pages 6-11). Its table runs on to item 0362,
  # but only the 2020 v1 reference was to hand when that was found (2026-12-24), so items after
  # 0238 come from v1 pages 12-15 ("tail"). v1 and 4b agree on 233 of 236 items 0001-0238 (the
  # three that differ are newer in 4b), so the numbering is the same. When 4b is to hand, widen its
  # p1 to the end of its table and remove "tail".
  "IC705":     dict(pdf="IC-705_ENG_CI-V_4b.pdf",    p0=6, p1=11, fmt="code4", addr="0xA4",
                    tail=dict(pdf="IC-705_ENG_CI-V_1_20200721.pdf", p0=12, p1=15, after=238),
                    gaps="0040,0122",      allow="0291,0292,0293,0294,0310,0324,0335",   out="set-items.ic705.json"),
  "IC7300MK2": dict(pdf="IC-7300MK2_ENG_CI-V_0.pdf", p0=7, p1=14, fmt="bytes", addr="0xB6",
                    gaps="0054,0055,0056", allow="",   out="set-items.ic7300mk2.json"),
  # IC-7300: no standalone CI-V reference exists; 1A 05 lives in the FULL MANUAL (section 19,
  # PDF pages 162-165), a FLAT byte-format command table. allow = codes a human verified off the
  # rendered page as benign (tools differ only in captured option prose). post = derive categories.
  # 2026-12-24: rebuilt from the newer manual 11a (icomeurope.com IC-7300_ENG_IM_Advanced_11a_web.pdf, PDF pages
  # 161-165), which prints the item number as its own column ("code7300") and adds items 0200-0217. Every active
  # item typed the same as from 12b except 0157 (now 1-9999, as 11a prints it).
  "IC7300":    dict(pdf="IC-7300_ENG_IM_Advanced_11a_web.pdf", p0=161, p1=165, fmt="code7300", addr="0x94",
                    gaps="", allow="0024,0078,0155", post=True, out="set-items.ic7300.json"),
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
    if m.get("tail"):                                    # items after the main PDF's pages (see IC705)
        t = m["tail"]; tpdf = DL/t["pdf"]
        if not tpdf.exists(): sys.exit(f"MISSING PDF: {tpdf}  (set ICOM_PDF_DIR)")
        for tool, raw in (("extract_setmenu.py", A), ("extract_fitzwords.py", B)):
            tmp = raw.with_suffix(".tail.json")
            run(HERE/tool, tpdf, model, tmp, t["p0"], t["p1"], m["fmt"])
            rows = [r for r in json.load(open(raw, encoding="utf-8")) if int(r["code"]) <= t["after"]]
            rows += [dict(r, source=t["pdf"]) for r in json.load(open(tmp, encoding="utf-8")) if int(r["code"]) > t["after"]]
            json.dump(rows, open(raw, "w", encoding="utf-8"), indent=1, ensure_ascii=False); tmp.unlink()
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
