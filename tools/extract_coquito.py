"""Extrae ventanas CRED de COQUITO enero 2026 (ENFERMEROS + TEC) a JSON."""
import json
import re
import sys
from pathlib import Path

import openpyxl

VAC = set(
    "90585 90744 90723 90713 90681 90722 90670 90687 90707 90716 "
    "90669 90657 90712 90658 90717 90718".split()
)


def norm_lab(l):
    if l is None:
        return ""
    s = str(l).strip()
    if "85018" in s:
        return "85018"
    return s


def is_vac(cod, ctrl):
    s = (str(cod) + " " + str(ctrl)).upper()
    return str(cod) in VAC or "VACUNA" in s or "NEUMOC" in s or "PENTA" in s or "ROTAV" in s


def age_to_key(label):
    u = label.upper().strip()
    if "INMEDIATA" in u:
        return ("rn", 0, "inmediata")
    if "48 H" in u or "TERCER DIA" in u:
        return ("d", 3, label)
    if "10 DIA" in u:
        return ("d", 10, label)
    if "17 DIA" in u:
        return ("d", 17, label)
    m = re.search(r"(\d+)\s*M(?:ES)?", u)
    if m and "A" not in u[: m.start()]:
        return ("m", int(m.group(1)), label)
    if "1A" in u.replace(" ", "") or "1 A" in u:
        if "9M" in u.replace(" ", "") or "9 M" in u:
            return ("m", 21, label)
        if "8M" in u or "8 M" in u or "8 MESES" in u:
            return ("m", 20, label)
        if "7M" in u or "7 MESES" in u:
            return ("m", 19, label)
        if "6M" in u or "6 MESES" in u:
            return ("m", 18, label)
        if "5M" in u or "5 MESES" in u:
            return ("m", 17, label)
        if "4M" in u or "4 MESES" in u:
            return ("m", 16, label)
        if "3M" in u or "3 MESES" in u or "3MESES" in u:
            return ("m", 15, label)
    if "2 A" in u and "6" in u:
        return ("m", 30, label)
    if "2 A" in u and "5" in u:
        return ("m", 29, label)
    if "2 A" in u and "4" in u:
        return ("m", 28, label)
    if "2 A" in u and "3" in u:
        return ("m", 27, label)
    if "2 A" in u and "2" in u:
        return ("m", 26, label)
    if "2 A" in u and "1" in u:
        return ("m", 25, label)
    if u.startswith("2") and "A" in u and "MES" not in u:
        return ("m", 24, label)
    if "3" in u and "6" in u and "A" in u:
        return ("m", 42, label)
    if "3" in u and "3" in u and "A" in u:
        return ("m", 39, label)
    if "3" in u and "2" in u and "A" in u:
        return ("m", 38, label)
    if "3" in u and "1" in u and "A" in u:
        return ("m", 37, label)
    if u.strip().startswith("3") and "A" in u:
        return ("m", 36, label)
    if "4" in u and "6" in u:
        return ("m", 54, label)
    if u.strip().startswith("4"):
        return ("m", 48, label)
    if "5" in u and "11" in u:
        return ("m", 60, label)
    if "5" in u and "3" in u:
        return ("m", 63, label)
    if "5" in u and "2" in u:
        return ("m", 62, label)
    if "5" in u and "1" in u:
        return ("m", 61, label)
    if u.strip().startswith("5"):
        return ("m", 60, label)
    if "1 A" in u and "6" in u:
        return ("m", 18, label)
    if "1 A" in u and "5" in u:
        return ("m", 17, label)
    if "1 A" in u and "7" in u:
        return ("m", 19, label)
    if "1 A" in u or u == "1 AO":
        return ("m", 12, label)
    return ("?", -1, label)


def parse(ws):
    out = {}
    age = None
    items = []

    def flush():
        nonlocal age, items
        if age is None:
            return
        key = age_to_key(age)
        if key[0] == "?" and not items:
            return
        k = (key[0], key[1])
        if k not in out:
            out[k] = {"label": age, "items": []}
        for it in items:
            if it not in out[k]["items"]:
                out[k]["items"].append(it)
        items.clear()

    for row in ws.iter_rows(min_col=2, max_col=6, values_only=True):
        b, c, d, e, f = row
        b = str(b).strip() if b else ""
        f = str(f).strip() if f else ""
        c = str(c).strip() if c else ""
        if "MANUAL HIS" in b.upper() or b in ("< 1 AÑO", "RECIEN NACIDO") or c == "CONTROL":
            continue
        lab = norm_lab(e)
        if b and len(b) < 80:
            flush()
            age = b
        if not f or f == "CODIGO HIS" or is_vac(f, c) or not age:
            continue
        items.append((f, lab))
    flush()
    return out


def main():
    path = Path(r"c:\Users\ADELMO\Downloads\HIS DIT COQUITO ACTUALIZADO enero 2026.xlsx")
    out_path = Path(__file__).resolve().parents[1] / "coquito_enero2026.json"
    wb = openpyxl.load_workbook(path, read_only=True, data_only=True)
    enf = parse(wb["CRED-ENFERMEROS"])
    tec = parse(wb["CRED-TEC. ENF"])
    keys = sorted(set(enf) | set(tec), key=lambda x: (x[0] == "d", x[0] == "m", x[1]))
    report = []
    for k in keys:
        report.append(
            {
                "key": list(k),
                "label_enf": enf.get(k, {}).get("label", ""),
                "enfermeros": enf.get(k, {}).get("items", []),
                "tecnico": tec.get(k, {}).get("items", []),
            }
        )
    out_path.write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding="utf-8")
    print(f"OK: {len(report)} ventanas -> {out_path}")
    wb.close()


if __name__ == "__main__":
    main()
