@echo off
setlocal
rem Yerel web ekranini baslatir. Durdurmak icin Ctrl+C kullanin.
dotnet run --project "%~dp0KayitHaftasi.Web\KayitHaftasi.Web.csproj" --launch-profile http
exit /b %errorlevel%
