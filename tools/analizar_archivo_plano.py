"""Análisis exploratorio ARCHIVO PLANO HIS ene-jul 2026."""
import pandas as pd
from pathlib import Path

path = Path(r"c:\Users\ADELMO\Downloads\ARCHIVO_PLANO_ENERO_A_JULIO_2026.xlsx")
df = pd.read_excel(path, sheet_name=0)
cols = list(df.columns)

C = {}
keys = [
    "id_cita", "anio", "mes", "dia", "depto", "prov", "dist", "microred", "eess",
    "tipodoc", "dni", "hc", "paciente", "genero", "etnia", "fnac", "tipo_edad", "edad_reg",
    "edad_anos", "edad_meses", "edad_dias", "grupo", "fecha_atenc", "lote", "hoja", "registro",
]
for i, k in enumerate(keys):
    if i < len(cols):
        C[k] = cols[i]

for c in cols:
    cl = c.lower()
    if "digo" in cl and "diag" in cl:
        C["dx"] = c
    if c == "Lab":
        C["lab"] = c
    if "tipo" in cl and "diag" in cl:
        C["tdx"] = c
    if "profes" in cl:
        C["prof"] = c
    if "hgb" in cl.lower():
        C["hgb"] = c

df["mes"] = pd.to_numeric(df[C["mes"]], errors="coerce")
df["fecha_atenc"] = pd.to_datetime(df[C["fecha_atenc"]], errors="coerce")
df["dni"] = df[C["dni"]].astype(str)
df["dx"] = df[C["dx"]].astype(str).str.strip().str.upper()
df["lab"] = df[C["lab"]].astype(str).replace("nan", "")
df["tdx"] = df[C["tdx"]].astype(str).str.upper()
edad_a = pd.to_numeric(df[C["edad_anos"]], errors="coerce")
df["edad_m"] = pd.to_numeric(df[C["edad_meses"]], errors="coerce")

print("FILAS:", len(df))
print("Id_Cita:", df[C["id_cita"]].nunique())
print("Pacientes:", df["dni"].nunique())
print("EESS:", df[C["eess"]].nunique())
print("MicroRed:", df[C["microred"]].nunique())
print("Items/cita prom:", round(len(df) / df[C["id_cita"]].nunique(), 2))

ped = df[edad_a <= 4]
print("Filas <=4a:", len(ped), f"({100 * len(ped) / len(df):.1f}%)")
print("Pacientes <=4a:", ped["dni"].nunique())

print("\nTOP 25 DX:")
print(df["dx"].value_counts().head(25).to_string())

cred = [
    "99381", "99382", "99383", "99211", "Z001", "Z002", "99199.17", "85018", "85018.01",
    "D509", "D649", "99403.01", "99401.03", "96150.01", "99801", "99411.01", "99402.09",
    "99436", "P073", "P0712",
]
print("\nCODIGOS CLAVE:")
for c in cred:
    n = (df["dx"] == c).sum()
    if n:
        print(f"  {c}: {n:,}")

h = df[df["dx"] == "99199.17"]
print("\n99199.17 por LAB:")
print(h["lab"].value_counts().head(12).to_string())

dup = df.groupby(["dni", "dx", "lab"]).size()
dm = dup[dup > 1]
print(f"\nDuplicados DNI+DX+Lab: {len(dm):,} combos, {int(dm.sum()):,} filas totales en combos dup")

z = df[df["dx"] == "Z001"]
z_lab = z["lab"].str.strip() != ""
print(f"Z001: {len(z)}, con LAB indebido: {z_lab.sum()}")

cred_ped = df[(edad_a <= 4) & (df["dx"].isin(["99381", "99382", "99381.01", "99211", "Z001"]))]
print("\nControles CRED por edad mes:")
print(cred_ped.groupby("edad_m").size().sort_index().head(24).to_string())

print("\nProfesion:")
print(df[C["prof"]].value_counts().head(6).to_string())

a = df[df["dx"].isin(["D509", "D649"])]
print(f"\nAnemia D509/D649: {len(a)}")
print(a["lab"].value_counts().head(8).to_string())

if C.get("hgb"):
    hb = pd.to_numeric(df[C["hgb"]], errors="coerce")
    hb_filas = df["dx"].isin(["85018", "85018.01"])
    print(f"\nColumna Hgb poblada: {hb.notna().sum():,}")
    print(f"85018/01 con Hgb en columna: {df.loc[hb_filas, C['hgb']].notna().sum()} de {hb_filas.sum()}")

# Calidad por mes
print("\nRegistros/mes:")
print(df.groupby("mes").size().sort_index().to_string())
