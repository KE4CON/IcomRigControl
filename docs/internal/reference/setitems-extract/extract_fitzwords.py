# Tool B: PyMuPDF/fitz word-coordinate extractor (independent of Tool A's pdfplumber grid).
# Clusters words into rows by y, columns by x. Deliberately does NOT use ruled lines, so its
# blind spots differ from the grid tool's. Learnings baked in (each prevents a seen error):
#  - footer y-cutoff: page-number footer was bleeding into the last item of each page.
#  - is_header keys off ">" + no description verb, NOT off digit tokens: the byte-format
#    header row "1A* 05 SET >" itself contains "05".
#  - code-byte tokens are excluded from the stored text, else they pollute the numeric diff.
#  - lone mode sub-headers ("SSB"/"AM"/...) are skipped, else they bleed into the prev item.
import sys, re, json, fitz
sys.stdout.reconfigure(encoding="utf-8", errors="replace")
pdf, model, out = sys.argv[1], sys.argv[2], sys.argv[3]
P0, P1 = int(sys.argv[4]), int(sys.argv[5])
FMT = sys.argv[6] if len(sys.argv) > 6 else "code4"
CODE4 = re.compile(r"^0[0-3]\d\d$"); BYTE = re.compile(r"^\d\d$")
MODES = {"SSB","AM","FM","CW","RTTY","DV","WFM","SSB-D","PSK","HF","50M","70M","144M","430M"}
def norm(s):
    s = (s or "")
    for ch in "\u2212\u2013\u2014\uFFFD": s = s.replace(ch, "-")
    return re.sub(r"\s+", " ", "".join(c for c in s if c >= " ")).strip()
def is_header(text, toks):
    return ((">" in text or re.match(r"[A-Z][A-Z0-9 /*]{2,}:", text))
            and "Send" not in text and "Sets" not in text and "Reads" not in text
            and not any(CODE4.fullmatch(t) for t in toks))
rows = []
doc = fitz.open(pdf)
for pno in range(P0, P1 + 1):
    page = doc[pno - 1]; W = page.rect.width; FOOT = page.rect.height * 0.95
    words = [w for w in page.get_text("words") if w[1] < FOOT]
    for xlo, xhi in [(0, W/2), (W/2, W)]:
        col = [w for w in words if xlo <= (w[0]+w[2])/2 < xhi]
        col.sort(key=lambda w: (round(w[1]), w[0]))
        lines = []
        for w in col:
            if lines and abs(lines[-1][0] - w[1]) < 3: lines[-1][1].append(w)
            else: lines.append([w[1], [w]])
        cat = None; cur = None; modectx = None
        for _, ws in lines:
            ws.sort(key=lambda w: w[0]); toks = [w[4] for w in ws]
            text = norm(" ".join(toks))
            if is_header(text, toks):
                hm = re.search(r"SET >\s*(.+)", text)
                cm = re.match(r"([A-Z][A-Z0-9 /*]{2,}):", text)
                cat = norm(hm.group(1)) if hm else (norm(cm.group(1)) if cm else (cat or text)); cur = None; modectx = None; continue
            if len(toks) == 1 and toks[0] in MODES:    # lone mode sub-header: track it, don't append
                modectx = toks[0]; continue
            if re.fullmatch(r"\d+\.\d+\s*~\s*\d+\.\d+", text):   # band-range section sub-header
                continue
            codews = []
            if FMT == "code4":
                codews = [w for w in ws if CODE4.fullmatch(w[4])][:1]
                code = codews[0][4] if codews else None
            elif FMT == "bytes7300":  # code = leftmost byte(00/01) immediately followed by a byte
                code = None
                for k in range(len(ws) - 1):
                    if BYTE.fullmatch(ws[k][4]) and ws[k][4] in ("00","01") and BYTE.fullmatch(ws[k+1][4]):
                        codews = ws[:k+2]; code = ws[k][4] + ws[k+1][4]; break  # drop 1A*/05 prefix too
                if code and cat is None: cat = "SET"
            else:  # two leftmost 2-digit tokens = hi, lo (hi is repeated every row, not merged)
                bys = [w for w in ws if BYTE.fullmatch(w[4])]
                codews = bys[:2]; code = (bys[0][4] + bys[1][4]) if len(bys) >= 2 else None
            if code and cat and (FMT in ("code4","bytes7300") or any(v in text for v in ("Send","Sets","Reads"))):  # verb guard (MK2 bytes only)
                body = norm(" ".join(w[4] for w in ws if w not in codews))  # exclude code bytes
                cur = {"code": code, "cat": cat, "mode": modectx, "text": body, "page": pno}; rows.append(cur)
            elif cur is not None:
                cur["text"] += " " + text
seen = {}
for r in rows: seen.setdefault(r["code"], r)
uniq = sorted(seen.values(), key=lambda x: int(x["code"]))
json.dump(uniq, open(out, "w", encoding="utf-8"), indent=1, ensure_ascii=False)
codes = [int(r["code"]) for r in uniq]
gaps = [c for c in range(codes[0], codes[-1]+1) if c not in codes] if codes else []
print(f"{model} [fitz-words]: {len(uniq)} items, {codes[0]:04d}..{codes[-1]:04d}, {len(gaps)} gaps {['%04d'%g for g in gaps[:12]]}")
