"""Compara catálogo COQUITO enero 2026 (JSON) vs definiciones esperadas — reporte de brechas."""
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
COQUITO = ROOT / "coquito_enero2026.json"

# Ventanas mensuales de control en código (sin vacunas) — referencia manual
CATALOGO_REF = {
    ("m", 1): {
        "base": [("99381", "1"), ("96150.01", "VIF"), ("99402.09", ""), ("Z010", "N"),
                 ("99401.03", ""), ("99801", "1")],
        "lic": [("99411.01", "1")],
    },
    ("d", 17): {
        "base": [("99381.01", "3"), ("99801", "TA"), ("99401.03", "")],
        "lic": [("99411.01", "1")],
    },
    ("m", 30): {
        "base": [("99382", "2"), ("96150.01", "VIF"), ("99402.09", ""), ("99199.17", "TA"),
                 ("99199.27", "VA2"), ("99801", "TA"), ("99199.28", "2")],
        "lic": [("99411.01", "1")],
    },
}


def norm(items):
    out = set()
    for cod, lab in items:
        cod = str(cod).strip()
        lab = str(lab).strip() if lab else ""
        if "85018" in cod:
            cod = "85018"
        out.add((cod, lab))
    return out


def main():
    data = json.loads(COQUITO.read_text(encoding="utf-8"))
    by_key = {tuple(w["key"]): w for w in data}
    print(f"COQUITO: {len(data)} ventanas mapeadas\n")

    for key, ref in CATALOGO_REF.items():
        w = by_key.get(key)
        if not w:
            print(f"FALTA ventana COQUITO: {key}")
            continue
        enf = norm(w["enfermeros"])
        tec = norm(w["tecnico"])
        exp_base = norm(ref["base"])
        exp_lic = norm(ref["lic"])
        exp_enf = exp_base | exp_lic | {("Z001", "")}
        exp_tec = exp_base | {("99211", ref["base"][0][1] if ref["base"] else "")}

        # 99381/99382 lab for 99211
        cred = next((c for c, l in exp_base if c.startswith("9938")), None)
        lab_ctrl = next(l for c, l in exp_base if c.startswith("9938"))
        exp_tec = exp_base | {("99211", lab_ctrl)}

        print(f"=== {key} — {w.get('label_enf', '')} ===")
        for label, got, exp in [
            ("ENF extra", enf - exp_enf, None),
            ("ENF falta", exp_enf - enf, None),
            ("TEC extra", tec - exp_tec, None),
            ("TEC falta", exp_tec - tec, None),
            ("LIC solo ENF", exp_lic - (enf - exp_base), None),
        ]:
            if got:
                print(f"  {label}: {sorted(got)}")
        print()


if __name__ == "__main__":
    main()
