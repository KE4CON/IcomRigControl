# Tool A: pdfplumber (ruled-grid cell extraction), column-cropped, 1A-05 scoped.
# Reads ALL table blocks per column (extract_tables, plural).
import sys, re, json, pdfplumber
sys.stdout.reconfigure(encoding="utf-8", errors="replace")
pdf, model, out = sys.argv[1], sys.argv[2], sys.argv[3]
P0, P1 = int(sys.argv[4]), int(sys.argv[5])
FMT = sys.argv[6] if len(sys.argv) > 6 else "code4"
def norm(s):
    s = (s or "").replace("\n", " ")
    for ch in "\u2212\u2013\u2014\uFFFD": s = s.replace(ch, "-")
    return re.sub(r"\s+", " ", "".join(c for c in s if c >= " " or c == "\t")).strip()
CODE4 = re.compile(r"^0[0-3]\d\d$"); BYTE = re.compile(r"^\d\d$")
# Section titles in the IC-705 table that carry no ">" (read off the rendered pages 11, 13 and 14 of the
# v1 reference, 2026-12-24): a row/line that is exactly one of these starts a new category.
LONE_HEADERS = {"VOICE", "VOX", "CD", "GPS Position", "NB", "GPS"}
# A code cell can carry a footnote mark ("0339*6"); the mark is not part of the item number.
FOOTNOTE = re.compile(r"\*\d*$")
MODES = {"SSB","AM","FM","CW","RTTY","DV","WFM","SSB-D","PSK"}
DATA_RE = re.compile(r"See p\.|p\.\s*\d|~|\bto\b|^\d\d/\d\d$|^\d\d or \d\d$|0000")  # "00 or 01": IC-7300 manual 11a (0035, 0049, 0059)
def is_header(cells, joined):
    return (">" in joined and "Send" not in joined and "Sets" not in joined
            and not any(CODE4.fullmatch(c) for c in cells))
rows = []
in05 = False   # code7300: inside the 1A 05 block (sub command column = "05" until the next sub command)
with pdfplumber.open(pdf) as doc:
    for pno in range(P0, P1 + 1):
        page = doc.pages[pno - 1]; w = page.width
        for bbox in [(0, 0, w/2 + 4, page.height), (w/2 - 4, 0, w, page.height)]:
            cat = ""; modectx = None
            if FMT == "code7300": cat = "SET" if in05 else ""
            for tbl in page.crop(bbox).extract_tables():
                for r in tbl:
                    cells = [norm(c) for c in r]; ne = [c for c in cells if c]
                    joined = " | ".join(cells)
                    cells = [FOOTNOTE.sub("", c) if CODE4.fullmatch(FOOTNOTE.sub("", c)) else c for c in cells]
                    if ne and ne[-1] in LONE_HEADERS and not any(CODE4.fullmatch(c) for c in cells):
                        cat = ne[-1]; modectx = None; continue   # "VOX" or "1A* | 05 | VOX" at a page top
                    if is_header(cells, joined):
                        hm = re.search(r"SET >\s*(.+)", joined)
                        cat = norm(hm.group(1)) if hm else (re.sub(r"^1A\*?\s*05\s*", "", " ".join(ne)) or cat); modectx = None; continue  # every heading counts, not only the first
                    if len(ne) == 1 and ne[0] in MODES:   # lone mode sub-header (MK2 byte format)
                        modectx = ne[0]; continue
                    code = None
                    if FMT == "code7300":
                        # IC-7300 full manual 11a: Cmd | Sub cmd | item | Data | Description; the item
                        # number is its own 4-digit cell; the 1A 05 block runs until the next sub command.
                        if len(cells) > 2 and cells[1]:
                            in05 = cells[1] == "05" and (cells[0] in ("", "1A", "1A*") or in05)
                        if in05 and len(cells) > 2 and CODE4.fullmatch(cells[2]):
                            code = cells[2]; cat = "SET"
                        else:
                            continue
                    elif FMT == "code4":
                        code = next((c for c in cells if CODE4.fullmatch(c)), None)
                    elif FMT == "bytes7300":
                        # full-manual: code = first byte-pair with hi in {00,01} (the 1A05 range)
                        for k in range(len(cells) - 1):
                            if BYTE.fullmatch(cells[k]) and cells[k] in ("00","01") and BYTE.fullmatch(cells[k+1]):
                                code = cells[k] + cells[k+1]; break
                        if code: cat = cat or "SET"   # flat list: no headers; category derived in typing
                    else:
                        bys = [c for c in cells if BYTE.fullmatch(c)]
                        if len(bys) >= 2: code = bys[0] + bys[1]
                    if not code or not cat: continue
                    desc = cells[-1] if cells and cells[-1] else (ne[-1] if ne else "")
                    data = next((c for c in cells if DATA_RE.search(c)), "")
                    rows.append({"code": code, "cat": cat, "mode": modectx, "data": data, "desc": desc, "page": pno})
seen = {}
for r in rows: seen.setdefault(r["code"], r)
uniq = sorted(seen.values(), key=lambda x: int(x["code"]))
json.dump(uniq, open(out, "w", encoding="utf-8"), indent=1, ensure_ascii=False)
codes = [int(r["code"]) for r in uniq]
gaps = [c for c in range(codes[0], codes[-1]+1) if c not in codes] if codes else []
print(f"{model} [pdfplumber]: {len(uniq)} items, {codes[0]:04d}..{codes[-1]:04d}, {len(gaps)} gaps {['%04d'%g for g in gaps[:8]]}")
