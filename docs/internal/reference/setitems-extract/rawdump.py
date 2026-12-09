import sys, re, json, fitz
pdf, model, out = sys.argv[1], sys.argv[2], sys.argv[3]
P0=int(sys.argv[4])-1 if len(sys.argv)>4 else 0
doc=fitz.open(pdf)
P1=int(sys.argv[5]) if len(sys.argv)>5 else len(doc)
def clean(s):
    s=(s or "")
    for ch in "\u2212\u2013\u2014\uFFFD": s=s.replace(ch,"-")
    s="".join(c for c in s if c>=" " or c==chr(9))
    s=re.sub(r"[-]","",s)
    return re.sub(r"\s+"," ",s).strip()
DATA_RE=re.compile(r"(See p\.|p\.\s*\d|~|\bto\b|\d\d\s*or\s*\d\d|^\d\d/\d\d$)")
MODES={"SSB","AM","FM","DV","WFM","CW","RTTY","PSK","SSB-D","HF","50M","70M"}
def is2(c): return bool(re.fullmatch(r"\d\d",c))
def is4(c): return bool(re.fullmatch(r"0[0-3]\d\d",c))
GATE = (len(sys.argv)>6 and sys.argv[6]=="gate05")
rows=[]; cat=None; sub=""; mode=""; last_hi="00"; seen=set(); in05=not GATE
for pno in range(P0,P1):
    for t in doc[pno].find_tables().tables:
        for row in t.extract():
            cells=[clean(c) for c in row]; ne=[c for c in cells if c]
            joined=" ".join(cells)
            c0=cells[0] if cells else ""
            if re.fullmatch(r"1A\*?",c0) and ("05" in cells or "05" in joined): in05=True
            elif re.fullmatch(r"(19|1B|1C|1D|1E|21|25|26|27|28)\*?",c0): in05=False
            hm=re.search(r"SET >\s*(.+)",joined)
            if hm and not re.search(r"Send/read|Sets or reads|setting",joined):
                seg=[s.strip() for s in hm.group(1).split(">")]
                cat=seg[0]; sub=" > ".join(seg[1:]); mode=""; continue
            if len(ne)==1 and ne[0] in MODES: mode=ne[0]; continue
            di=next((i for i,c in enumerate(cells) if c and DATA_RE.search(c)),None)
            if di is None: continue
            data=cells[di]; desc=cells[-1] if cells[-1] else ""
            prev=[c for c in cells[:di] if c]
            if not prev: continue
            if is4(prev[-1]): hi=prev[-1][0:2]; lo=prev[-1][2:4]
            elif is2(prev[-1]): lo=prev[-1]; hi=prev[-2] if len(prev)>=2 and is2(prev[-2]) else last_hi
            else: continue
            if not in05: continue
            last_hi=hi; key=(hi,lo)
            if key in seen: continue
            seen.add(key)
            rows.append({"hi":hi,"lo":lo,"cat":cat,"sub":sub,"mode":mode,"data":data,"desc":desc,"page":pno+1})
rows.sort(key=lambda r:(int(r["hi"],16),int(r["lo"],16)))
json.dump(rows,open(out,"w",encoding="utf-8"),indent=1,ensure_ascii=False)
print(f"{model}: {len(rows)} raw rows")
