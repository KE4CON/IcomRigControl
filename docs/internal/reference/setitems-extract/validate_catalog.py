# Structural validator (third control): fails loudly on the WHOLE CLASS of extraction/typing
# error, independent of the two-tool diff. Asserts invariants a correct catalog MUST satisfy.
import sys, re, json
sys.stdout.reconfigure(encoding="utf-8", errors="replace")
cat=json.load(open(sys.argv[1], encoding="utf-8"))
NORAW = sys.argv[2]=="-"
raw={} if NORAW else {r["code"]: (r.get("data","")+" "+r.get("desc","")) if "desc" in r else r["text"]
     for r in json.load(open(sys.argv[2], encoding="utf-8"))}
KNOWN_GAPS=set(sys.argv[3].split(",")) if len(sys.argv)>3 and sys.argv[3] else set()
items=cat["items"]; errs=[]; warns=[]
codes=[it["item"] for it in items]
# 1 no duplicate codes
dups=[c for c in set(codes) if codes.count(c)>1]
if dups: errs.append(f"duplicate codes: {sorted(dups)}")
# 2 contiguity (no gaps except known-legit ones)
nums=sorted(int(c) for c in codes)
gaps=[f"{g:04d}" for g in range(nums[0],nums[-1]+1) if g not in set(nums)]
badgaps=[g for g in gaps if g not in KNOWN_GAPS]
if badgaps: errs.append(f"unexpected code gaps (dropped rows?): {badgaps}")
# 3 count matches the agreed raw
if not NORAW and len(items)!=len(raw): errs.append(f"item count {len(items)} != raw {len(raw)}")
# 4 per-type required fields
for it in items:
    t=it["type"]
    if t=="pair":
        for k in ("options","optionsB","labelA","labelB"):
            if not it.get(k): errs.append(f"{it['item']} pair missing {k}")
    if t in ("signed","level") and not it.get("range"): errs.append(f"{it['item']} {t} missing range")
    if t in ("toggle","enum") and not it.get("options"): warns.append(f"{it['item']} {t} no options parsed")
    # 5 grounding guard: each alpha name word (>=3 chars) must appear in that code's raw text
    if NORAW: continue
    rt=re.sub(r"[^a-z0-9]"," ",raw.get(it["item"],"").lower())
    rset=set(rt.split())
    for w in re.findall(r"[A-Za-z]{3,}", it["name"]):
        wl=w.lower()
        if wl in {"the","for","and"}: continue
        if wl not in rset and wl not in "".join(rset): warns.append(f"{it['item']} name word '{w}' not in raw")
# 6 'other' type = unclassified; report for review (not fatal, but should be ~0)
others=[it["item"] for it in items if it["type"]=="other"]
print(f"== {cat['model']}: {len(items)} items, {sum(1 for i in items if not i['deferred'])} active ==")
print(f"gaps={gaps or 'none'} (known-ok {sorted(KNOWN_GAPS) or 'none'})  |  type 'other'={len(others)} {others[:20]}")
print(f"ERRORS ({len(errs)}):"); [print("  !",e) for e in errs[:40]]
print(f"WARNINGS ({len(warns)}):"); [print("  ?",w) for w in warns[:30]]
print("RESULT:", "PASS" if not errs else "FAIL")
sys.exit(1 if errs else 0)
