# Despliegue en Azure — Sistema CRED Pediátrico

Guía paso a paso para alojar la aplicación en **Azure App Service** (recomendado) con **Azure SQL Database**.

---

## Resumen rápido

| Paso | Qué hacer |
|------|-----------|
| 1 | Crear Azure SQL + base `SistemaCredPediatrico` |
| 2 | Crear App Service (.NET 8, Windows) |
| 3 | Configurar connection string y `ASPNETCORE_ENVIRONMENT=Production` |
| 4 | Ejecutar `.\deploy\publish-azure.ps1 -Zip` |
| 5 | Subir `publish\deploy.zip` al App Service |
| 6 | Abrir la URL, login `admin@ugkum.innova` / `Admin@12345` y **cambiar contraseña** |

La app aplica migraciones EF al arrancar (`Program.cs`). No hace falta correr `dotnet ef` en el servidor.

---

## 1. Azure SQL Database

### Portal Azure

1. **Crear recurso** → **SQL Database**
2. Servidor SQL nuevo (ej. `cred-ugkum-sql.database.windows.net`)
3. Base de datos: `SistemaCredPediatrico`
4. Autenticación SQL: usuario `sqladmin` + contraseña segura
5. **Redes** → permitir IP de tu PC (para migrar datos) y **“Allow Azure services”** (obligatorio para App Service)

### Connection string (guardar para el paso 3)

```
Server=tcp:cred-ugkum-sql.database.windows.net,1433;Initial Catalog=SistemaCredPediatrico;Persist Security Info=False;User ID=sqladmin;Password=TU_PASSWORD;MultipleActiveResultSets=True;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;
```

### Opción A — BD vacía (solo esquema)

Al primer arranque en Azure la app crea tablas y el usuario admin. Importá HIS desde la consola después.

### Opción B — Migrar datos desde tu PC local

1. En SSMS: clic derecho en BD local → **Tasks → Deploy Database to Microsoft Azure SQL Database**
2. O backup `.bak` → restaurar en Azure (requiere tier compatible)

---

## 2. Azure App Service

1. **Crear recurso** → **Web App**
2. Runtime: **.NET 8 (LTS)** — stack **Windows** (recomendado con SQL Server)
3. Plan: al menos **B1** si usás background `CredSync`
4. Nombre ejemplo: `cred-ugkum-innova` → URL `https://cred-ugkum-innova.azurewebsites.net`

---

## 3. Configuración en el App Service

**Configuración → Configuración de la aplicación**

| Nombre | Valor |
|--------|--------|
| `ASPNETCORE_ENVIRONMENT` | `Production` |

**Configuración → Cadenas de conexión**

| Nombre | Valor | Tipo |
|--------|--------|------|
| `conexion` | *(connection string de Azure SQL)* | **SQLAzure** |

Alternativa equivalente (App setting):

| Nombre | Valor |
|--------|--------|
| `ConnectionStrings__conexion` | *(misma connection string)* |

**Email (opcional, cuando actives correo)**

| Nombre | Valor |
|--------|--------|
| `Email__BaseUrl` | `https://cred.ugkum-innova.pe` (tu URL pública) |
| `Email__Habilitado` | `true` |
| `Email__Usuario` | cuenta SMTP |
| `Email__Clave` | app password |

Guardar y **Reiniciar** la app.

---

## 4. Generar paquete desde tu PC

En PowerShell, desde la raíz del repo:

```powershell
.\deploy\publish-azure.ps1 -Zip
```

Salida:

- `publish\azure\` — carpeta publicada
- `publish\deploy.zip` — listo para subir

**Prueba local contra Azure SQL** (opcional):

1. Copiá `deploy\appsettings.Production.local.json.example` a  
   `src\SistemaCredPediatrico\appsettings.Production.local.json`
2. Completá connection string y URL
3. Ejecutá:

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Production"
dotnet run --project src\SistemaCredPediatrico
```

---

## 5. Subir a Azure

### Opción A — Portal (ZIP Deploy)

1. App Service → **Implementación** → **Centro de implementación**
2. **ZIP Deploy** (o arrastrar `publish\deploy.zip` en **Herramientas avanzadas → Kudu → Zip Push Deploy**)
3. Esperar reinicio

### Opción B — Visual Studio

Clic derecho en proyecto → **Publicar** → **Azure** → App Service existente

### Opción C — Azure CLI (si lo instalás)

```powershell
az login
az webapp deployment source config-zip `
  --resource-group TU-RG `
  --name cred-ugkum-innova `
  --src publish\deploy.zip
```

---

## 6. Verificación post-deploy

1. Abrir `https://TU-APP.azurewebsites.net`
2. Login: `admin@ugkum.innova` / `Admin@12345`
3. Cambiar contraseña del admin
4. Probar: Indicadores, Convenios FED, import HIS
5. Logs: App Service → **Registro de App Service** → activar **Application Logging (Filesystem)**

Si falla el arranque, revisar **Registro de transmisión** en el portal.

---

## 7. Dominio personalizado (ugkum-innova.pe)

1. App Service → **Dominios personalizados** → agregar `cred.ugkum-innova.pe`
2. DNS: registro **CNAME** apuntando al `*.azurewebsites.net`
3. **Certificados** → Managed Certificate (HTTPS gratis)
4. Actualizar `Email__BaseUrl` con la URL final

---

## 8. IIS en VM Windows (alternativa)

Si preferís una VM en Azure en lugar de App Service:

1. Instalar **.NET 8 Hosting Bundle**: https://dotnet.microsoft.com/download/dotnet/8.0
2. IIS → sitio apuntando a `publish\azure`
3. App pool: **Sin código administrado**
4. Variable de entorno del pool o `web.config`: `ASPNETCORE_ENVIRONMENT=Production`
5. Connection string en `appsettings.Production.local.json` en el servidor (no commitear)

---

## Seguridad

- **No** subas `appsettings.*.local.json` al repositorio (ya están en `.gitignore`)
- El script `publish-azure.ps1` elimina esos archivos del paquete
- Cambiá la contraseña por defecto del admin en producción
- Firewall SQL: quitá IPs temporales cuando termines la migración

---

## Solución de problemas

| Síntoma | Causa probable |
|---------|----------------|
| 500 al abrir | Connection string incorrecta o firewall SQL |
| Pantalla en blanco admin | Falta `wwwroot/admin-console/` en el zip — volver a publicar con `-Zip` |
| “No se pudo inicializar roles/admin” | SQL inaccesible; revisar logs |
| Login OK pero sin datos | BD vacía — importar HIS o migrar BD local |

---

## Contacto / checklist antes de ir a prod

- [ ] Azure SQL creado y firewall OK
- [ ] App Service .NET 8 creado
- [ ] Connection string `conexion` configurada
- [ ] `ASPNETCORE_ENVIRONMENT=Production`
- [ ] `deploy.zip` subido
- [ ] Login admin probado
- [ ] Contraseña admin cambiada
- [ ] Import HIS o datos migrados
- [ ] URL / dominio en `Email__BaseUrl` (si usás correo)
