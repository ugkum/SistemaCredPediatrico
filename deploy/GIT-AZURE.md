# Subir código a GitHub y conectar con Azure

## 1. Arreglar el error de `.vs` (Permission denied)

Ese error es Visual Studio intentando indexar archivos **bloqueados** que **no deben ir a Git**.

1. **Cierra Visual Studio** completamente.
2. Ya está actualizado `.gitignore` (ignora `.vs/`, `bin/`, `obj/`, `publish/`).

## 2. Marcar la carpeta como segura (solo una vez)

En PowerShell:

```powershell
git config --global --add safe.directory C:/SistemaCredPediatrico
```

(Si no haces esto, Git puede decir "dubious ownership".)

## 3. Subir a GitHub

```powershell
cd C:\SistemaCredPediatrico

git add .gitignore
git add SistemaCredPediatrico.sln global.json src/ deploy/ .github/
git status
```

Verifica que **NO** aparezca nada de `.vs/` ni `publish/`.

```powershell
git commit -m "Agregar sistema CRED pediatrico y pipeline de despliegue Azure"
git push origin master
```

Si pide login GitHub: usa tu usuario `ugkum` y un **Personal Access Token** como contraseña.

Repositorio: https://github.com/ugkum/SistemaCredPediatrico

---

## 4. Conectar GitHub → Azure (automático en cada push)

### A) Descargar perfil de publicación

1. Azure → App Service **SistemaCredPediatrico**
2. **Descargar perfil de publicación** (botón arriba)
3. Abre el `.PublishSettings` con bloc de notas — copia **todo** el XML

### B) Secreto en GitHub

1. https://github.com/ugkum/SistemaCredPediatrico → **Settings**
2. **Secrets and variables** → **Actions** → **New repository secret**
3. Nombre: `AZURE_WEBAPP_PUBLISH_PROFILE`
4. Valor: pega el XML completo del perfil

### C) Configuración en Azure (una sola vez)

App Service → **Configuración**:

- Comando de inicio (Linux): `dotnet SistemaCredPediatrico.dll`
- Cadena de conexión: `conexion` → Azure SQL
- `ASPNETCORE_ENVIRONMENT` = `Production`

### D) Probar

Cada `git push` a `master` ejecuta el workflow **Deploy Azure App Service** y sube la app sola.

Ver progreso: GitHub → pestaña **Actions**.

---

## Actualizaciones futuras

```powershell
# editas código...
git add .
git commit -m "Descripcion del cambio"
git push
```

Azure se actualiza solo en 3–5 minutos.

---

## Si `git add .` vuelve a fallar

- Cierra Visual Studio
- No uses "Add all" del IDE; usa PowerShell con los `git add` de arriba
- Nunca subas `appsettings.*.local.json` (contraseñas)
