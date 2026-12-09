import json, re, sys
META={
 "705":("IC-705","0xA4","IC-705 CI-V Reference (command 1A 05 SET-menu table)","set-items.ic705.json"),
 "mk2":("IC-7300MK2","0xB6","IC-7300MK2 CI-V Reference (command 1A 05 SET-menu table)","set-items.ic7300mk2.json"),
 "7300":("IC-7300","0x94","IC-7300 Full Manual sec.19 CI-V (command 1A 05 SET-menu table)","set-items.ic7300.json"),
}
WT=sys.argv[1]
def rng(c):
    t=c["type"]; d=c["data"]
    if t=="signed": return [-5,5]
    if t=="level": return [0,255]
    if t=="enum":
        m=re.search(r"~\s*(\d\d)", d.replace(" to "," ~ "))
        return [0, int(m.group(1))] if m else None
    return None
for key,(model,addr,src,fname) in META.items():
    cat=json.load(open(key+"_catalog.json",encoding="utf-8"))
    items=[]
    for c in cat:
        items.append({
            "item": c["hi"][2:]+c["lo"][2:],   # e.g. "0022"
            "itemHi": c["hi"], "itemLo": c["lo"],
            "category": c["category"], "subpath": c["subpath"] or None,
            "name": c["name"], "type": c["type"],
            "range": rng(c), "options": c["options"],
            "dataRaw": c["data"], "readOnly": False,
            "deferred": c["deferred"], "civPage": c["civPage"],
        })
    doc={"model":model,"civAddress":addr,"command":"1A 05",
         "source":src,
         "note":"Machine-extracted from the CI-V reference table and spot-verified against the rendered pages (never-guess). Command bytes/type/range are grounded; category is grouped from each item's own setting name; a few names are the radio's own verbose wording. See setitems-extract/README.md.",
         "activeCount":sum(1 for i in items if not i["deferred"]),
         "totalCount":len(items),
         "items":items}
    out=f"{WT}/IcomRigControl.CivEngine/SetItems/{fname}"
    json.dump(doc,open(out,"w",encoding="utf-8"),indent=1,ensure_ascii=False)
    print(f"wrote {fname}: {doc['activeCount']} active / {doc['totalCount']} total")
