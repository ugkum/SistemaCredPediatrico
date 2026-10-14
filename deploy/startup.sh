#!/bin/bash
# Azure App Service Linux — arranque estable
export ASPNETCORE_URLS=http://+:8080
cd /home/site/wwwroot
exec dotnet SistemaCredPediatrico.dll
