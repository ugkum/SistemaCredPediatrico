"""Análisis CRED calidad - archivo plano ene-jul 2026."""
import pandas as pd
from pathlib import Path

path = Path(r"c:\Users\ADELMO\Downloads\ARCHIVO_PLANO_ENERO_A_JULIO_2026.xlsx")
df = pd.read_excel(path, sheet_name=0)
cols = list(df.columns)
C = {k: cols[i] for i, k in enumerate([
    "id_cita", "anio", "mes", "dia", "depto", "prov", "dist", "microred", "eess",
    "tipodoc", "dni", "hc", "paciente", "genero", "etnia", "fnac", "tipo_edad", "edad_reg",
    "edad_anos", "edad_meses", "edad_dias", "grupo", "fecha_atenc", "lote", "hoja", "registro",
]) if i < len(cols)}
for c in cols:
    if "digo" in c.lower() and "diag" in c.lower(): C["dx"] = c
    if c == "Lab": C["lab"] = c
    if "tipo" in c.lower() and "diag" in c.lower(): C["tdx"] = c

df["dx"] = df[C["dx"]].astype(str).str.strip().str.upper()
df["lab"] = df[C["lab"]].astype(str).replace("nan", "")
df["dni"] = df[C["dni"]].astype(str)
edad_a = pd.to_numeric(df[cols[18]], errors="coerce")
edad_m = pd.to_numeric(df[cols[19]], errors="coerce")
tipo_edad = df[cols[16]].astype(str)

ped = df[edad_a <= 4].copy()
ped["edad_m"] = edad_m[edad_a <= 4]

# 99211 sin lab
t = ped[ped["dx"] == "99211"]
print("99211 en <=4a:", len(t))
print("99211 LAB vacio:", (t["lab"].str.strip() == "").sum())
print("99211 LAB top:", t["lab"].value_counts().head(10).to_string())

# 99381 vs edad
g = ped[ped["dx"] == "99381"]
print("\n99381 por edad_m:")
print(g.groupby("edad_m")["lab"].value_counts().head(20))

# 99199.17 sin consejería en misma cita (muestra)
h = ped[ped["dx"] == "99199.17"]
citas_h = set(h[C["id_cita"]])
cons = ped[(ped["dx"] == "99403.01") | (ped["dx"] == "99401.03")]
citas_c = set(cons[C["id_cita"]])
sin_ancla = citas_h - citas_c - set(ped[ped["dx"].isin(["99381","99382","99383"])][C["id_cita"]])
print(f"\n99199.17 ped: {len(h)} filas, citas sin 99403/99401.03 ni control CRED: {len(sin_ancla)}")

# Anemia tratamiento 6-18M
an = ped[(ped["dx"].isin(["D509","D649"])) | (
    (ped["dx"]=="99199.17") & (ped["edad_m"].between(6,18))
)]
print(f"\nAnemia+trat hierro 6-18M filas: {len(an)}")

# RN 0 dias
rn = df[(tipo_edad == "D") & (pd.to_numeric(df[cols[17]], errors="coerce") == 0)]
print(f"\nRN 0 dias filas: {len(rn)}")
print("RN 0d codigos:", rn["dx"].value_counts().head(10).to_string())

# Gestante en archivo pediatrico
gest = df[df["dx"].str.startswith("Z3") | df["dx"].isin(["Z359","Z348","Z34"])]
print(f"\nRegistros gestante (Z3*): {len(gest)}")

# Huampami / microred
print("\nMicroRed unica:", df[C["microred"]].unique()[:3])
print("Top EESS:")
print(df[C["eess"]].value_counts().head(8).to_string())

# Vacunas top ped
vac = ped[ped["dx"].str.startswith("907") | ped["dx"].str.startswith("906")]
print(f"\nVacunas <=4a: {len(vac)} filas")
print(vac["dx"].value_counts().head(10).to_string())
