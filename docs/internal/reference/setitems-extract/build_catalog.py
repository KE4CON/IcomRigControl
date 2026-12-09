import sys, re, json
raw=json.load(open(sys.argv[1],encoding="utf-8")); model=sys.argv[2]; out=sys.argv[3]
def clean(s):
    s=(s or "")
    for ch in "−–—�": s=s.replace(ch,"-")
    s="".join(c for c in s if c>=" " or c==chr(9))
    s=re.sub(r"[\u0080-\u009f]","",s)
    return re.sub(r"\s+"," ",s).strip()
def norm_data(d):
    d=clean(d); d=re.sub(r"\bto\b","~",d); d=re.sub(r"(\d\d)\s*or\s*(\d\d)",r"\1/\2",d)
    return d
def classify(data,desc):
    dn=norm_data(data); d=clean(desc)
    if re.search(r"See p\.|p\.\s*\d",dn): return "deferred"
    if re.fullmatch(r"00/01",dn): return "toggle"
    if re.search(r"00\s*00\s*~\s*02\s*55|0000\s*~\s*0255",dn): return "level"
    if re.fullmatch(r"00\s*~\s*10",dn) and re.search(r"-5",d): return "signed"
    if re.fullmatch(r"\d\d\s*~\s*\d\d",dn): return "enum"
    return "other"
def parse_options(desc):
    o={}
    # strip nested parens for option scan but keep the outer "NN=.." groups
    for pm in re.finditer(r"(\d\d)\s*=\s*([^,()]+)", desc):
        o[int(pm.group(1))]=clean(pm.group(2))
    return o or None
def namepath(desc):
    d=clean(desc)
    pm=re.match(r"^((?:[A-Za-z0-9/+.\-#'& ]+?>\s*)+)",d)
    if pm: d=d[pm.end():]
    d=re.sub(r"^(Sets or reads|Send/read|Send|Read)( the)?\s*","",d,flags=re.I)
    d=re.split(r"(?i)setting|\s*\(|\s*\*", d)[0]           # cut at setting (even glued) / ( / *
    return d.strip().rstrip(".").strip()
def kw_category(desc,name):
    d=(desc+" "+name).lower()
    if re.search(r"\bdv\b|d-star|standby beep|rx repeater|\bdsql\b|\bcsql\b|digital call|fast data|auto reply|dv data|near repeater",d): return "DV Set"
    if re.search(r"qso log|rx history|log to sd|csv|record .* sd|\brec\b .* log",d): return "QSO/RX Log"
    if re.search(r"ntp|date/time|time zone|\butc\b|auto time|time correct|\bclock\b",d): return "Time Set"
    if re.search(r"\busb\b|\bacc\b|ci-v|\blan\b|network|dhcp|ip address|external|\bmod\b|data off|af/if output|af output|if output|\bbaud\b|\bdac\b|send output|phones|ptt port|keyboard|external speaker",d): return "Connectors"
    if re.search(r"\blcd\b|display|screen|backlight|\bfont\b|waterfall|scope|meter|dimmer|color|\brbw\b|peak|graphic|dial function",d): return "Display"
    if re.search(r"tone \((bass|treble)|tx bandwidth|hpf/lpf|\btbw\b|rx hpf|rx tone|tx tone",d): return "Tone Control/TBW"
    if re.search(r"keyer|paddle|dot/dash|cw memory|key repeat|\bkey\b.*(speed|pitch)|side tone|elec-key",d): return "CW-KEY Set"
    if re.search(r"\bnetwork\b|wlan|wi-fi|ssid",d): return "Network"
    return "Function"
CORE={"Tone Control/TBW","Function","DV Set","QSO/RX Log","Connectors","Display","Time Set","Network","CW-KEY Set"}
DROPCAT={"SD Card"}
HAS_HEADERS=any(r["cat"] for r in raw)
cat=[]
for r in raw:
    # drop non-SET and radio-local rows: header radios drop None (pre-SET) + SD Card
    if HAS_HEADERS and (r["cat"] is None or r["cat"] in DROPCAT): continue
    H=int(r["hi"],16); L=int(r["lo"],16)
    typ=classify(r["data"],r["desc"]); name=namepath(r["desc"])
    rc=kw_category(r["desc"],name)                 # categorize from each item's own words (bleed-proof)
    sub=" > ".join(x for x in [r.get("sub",""),r.get("mode","")] if x)
    deferred=(typ in("deferred","other")) or (H>=2) or (rc not in CORE)
    cat.append({"hi":"0x%02X"%H,"lo":"0x%02X"%L,"category":rc,"subpath":sub,"name":name,
                "type":typ,"options":parse_options(r["desc"]),"data":clean(r["data"]),
                "civPage":r["page"],"deferred":deferred})
json.dump(cat,open(out,"w",encoding="utf-8"),indent=1,ensure_ascii=False)
from collections import OrderedDict
a=[c for c in cat if not c["deferred"]]; cc=OrderedDict()
for c in a: cc[c["category"]]=cc.get(c["category"],0)+1
print(f"{model}: {len(a)} active / {len(cat)} catalogued -> "+", ".join(f"{k}:{v}" for k,v in cc.items()))
