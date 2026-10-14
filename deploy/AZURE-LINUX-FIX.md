# Azure Linux — arreglar despliegue (App Service SistemaCredPediatrico)

Tu App Service es **Linux**. El ZIP está bien; Azure necesita **3 ajustes** que el portal no hace solo.

---

## 1. Comando de inicio (OBLIGATORIO en Linux)

App Service **SistemaCredPediatrico** → **Configuración** → **Configuración general**

| Campo | Valor |
|--------|--------|
| **Comando de inicio** | `dotnet SistemaCredPediatrico.dll` |
| **Pila** | .NET 8 (LTS) |
| **Versión** | 8.0 |

Guardar → **Reiniciar**.

> En Windows IIS esto lo hace `web.config`. En **Linux** hay que ponerlo a mano.

---

## 2. Connection string SQL (OBLIGATORIO)

**Configuración** → **Cadenas de conexión**

| Nombre | Tipo | Valor |
|--------|------|--------|
| `conexion` | SQLAzure | *(tu cadena de sistemita-web-cred)* |

**Configuración de la aplicación:**

| Nombre | Valor |
|--------|--------|
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `SCM_DO_BUILD_DURING_DEPLOYMENT` | `false` |

En **SQL Server** `sistemita-web-cred` → **Redes** → activar **Allow Azure services**.

Guardar → **Reiniciar**.

---

## 3. Subir el ZIP (forma que sí funciona)

### Opción A — Kudu Zip Deploy (recomendada)

1. Abre en el navegador:
   ```
   https://sistemacredpediatrico.scm.azurewebsites.net/ZipDeployUI
   ```
2. Login con credenciales de Azure (misma cuenta del portal).
3. Arrastra **`C:\SistemaCredPediatrico\publish\deploy.zip`**
4. Espera barra verde 100%.

### Opción B — PowerShell

1. App Service → **Implementación** → **Credenciales de implementación local** → anota usuario/contraseña.
2. En tu PC:
   ```powershell
   cd C:\SistemaCredPediatrico
   .\deploy\publish-azure.ps1 -Zip
   .\deploy\subir-a-azure.ps1 -AppName SistemaCredPediatrico -User "USUARIO" -Password "CONTRASEÑA"
   ```

### Opción C — Portal “Centro de implementación”

A veces falla con ZIPs grandes (~50 MB). Si no sube, usa **Opción A**.

---

## Regenerar ZIP

```powershell
cd C:\SistemaCredPediatrico
.\deploy\publish-azure.ps1 -Zip
```

Archivo: **`C:\SistemaCredPediatrico\publish\deploy.zip`**

---

## Probar

```
https://sistemacredpediatrico-cccmaefyddenbzf3.centralus-01.azurewebsites.net
```

Login: `admin@ugkum.innova` / `Admin@12345`

---

## Si sigue sin funcionar

App Service → **Registro de transmisión** → activar → **Reiniciar** → abrir la URL y copiar el error.

| Error | Solución |
|-------|----------|
| Application Error | Falta comando inicio o connection string |
| 502 / 503 / Segmentation fault | App crashea al arrancar — revisar transmisión; verificar connection string `conexion`; redeploy ZIP completo; comando inicio `dotnet SistemaCredPediatrico.dll` |
| No sube el ZIP | Usar ZipDeployUI (Kudu) |
