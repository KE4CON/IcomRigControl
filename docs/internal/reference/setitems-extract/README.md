# SET-menu catalog extraction (reproducibility)

Regenerates the three `IcomRigControl.CivEngine/SetItems/set-items.*.json` catalogs from
Icom's CI-V reference PDFs (copyrighted — **not** committed; keep them in `~/Downloads`).

Needs: `python` + `pymupdf` (`pip install pymupdf`).

```
# 1) grounded rows from each PDF's 1A 05 table
python -I rawdump.py <IC-705 CI-V PDF>      IC705      raw.ic705.json
python -I rawdump.py <IC-7300MK2 CI-V PDF>  IC7300MK2  raw.ic7300mk2.json
python -I rawdump.py <IC-7300 FM manual>    IC7300     raw.ic7300.json 161 166 gate05
# 2) typed + categorized catalog
python -I build_catalog.py raw.ic705.json     IC705     705_catalog.json
python -I build_catalog.py raw.ic7300mk2.json IC7300MK2 mk2_catalog.json
python -I build_catalog.py raw.ic7300.json    IC7300    7300_catalog.json
# 3) final resources (schema + metadata) into the repo
python -I finalize.py <repo-root>
```

The 705 prints item numbers as one 4-digit cell; the MK2/7300 split them into two byte
cells and use "to"/"or" for ranges — `rawdump.py` handles both. The 7300's table has no
`SET >` headers, so categories there are grouped from each item's own name.
