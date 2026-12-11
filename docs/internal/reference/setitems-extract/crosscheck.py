# Cross-check gate: two independent extractors (pdfplumber grid vs fitz word-geometry)
# must agree per item code, or FAIL. Content-strict (catches code<->wrong-label/value
# scrambles) but tolerant of pure rendering noise (the caution glyph, page refs, dupes).
import sys, re, json
sys.stdout.reconfigure(encoding="utf-8", errors="replace")
A = {r["code"]: r for r in json.load(open(sys.argv[1], encoding="utf-8"))}
B = {r["code"]: r for r in json.load(open(sys.argv[2], encoding="utf-8"))}
# Codes a human VERIFIED against the rendered page as benign (the two tools captured the same
# item but different amounts of its option/trailing prose). Passed as a comma-separated arg so
# the gate stays honest -- it prints which codes were human-confirmed, not silently dropped.
ALLOW = set(c for c in (sys.argv[3].split(",") if len(sys.argv) > 3 and sys.argv[3] else []) if c)
STOP = {"see","the","and","for","setting","settings"}
def raw(r):
    t = (r.get("desc","")+" "+r.get("data","")) if "desc" in r else r.get("text","")
    t = re.sub(r"\bL(?=[A-Z])", " ", t)     # caution glyph glued to a capital (LYou -> You)
    t = re.sub(r"\bL\b", " ", t)            # standalone caution glyph
    t = t.lower().replace(r["code"], " ")
    return re.sub(r"\bp\.?\s*\d[\d-]*", " ", t)   # drop page refs
def words(r): return set(w for w in re.findall(r"[a-z]{3,}", raw(r)) if w not in STOP)
def nums(r):  return set(re.findall(r"\d+", raw(r)))   # distinct numeric tokens
onlyA = sorted(set(A)-set(B)); onlyB = sorted(set(B)-set(A))
dis_w = [(c, sorted(words(A[c])^words(B[c]))) for c in set(A)&set(B) if words(A[c])!=words(B[c]) and c not in ALLOW]
dis_n = [(c, sorted(nums(A[c])^nums(B[c]))) for c in set(A)&set(B) if nums(A[c])!=nums(B[c]) and c not in ALLOW]
verified = sorted(c for c in ALLOW if c in A and c in B and (words(A[c])!=words(B[c]) or nums(A[c])!=nums(B[c])))
print(f"codes: A={len(A)} B={len(B)} | only-A={onlyA} | only-B={onlyB}")
if verified: print(f"image-verified benign (human-confirmed, tools differ only in captured prose): {verified}")
print(f"word-set disagreements: {len(dis_w)}   numeric disagreements: {len(dis_n)}")
for c, d in sorted(dis_w)[:25]: print(f"  WORDS {c}: symdiff={d}")
for c, d in sorted(dis_n)[:25]: print(f"  NUM   {c}: symdiff={d}")
ok = not onlyA and not onlyB and not dis_w and not dis_n
print("RESULT:", "PASS - two independent tools agree on every item" if ok else "FAIL - verify against page image")
sys.exit(0 if ok else 1)
