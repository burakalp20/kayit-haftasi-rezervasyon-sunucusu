@echo off
setlocal
rem Derleme iletileri JSONL ciktisina karismasin.
dotnet build "%~dp0KayitHaftasi.Cli\KayitHaftasi.Cli.csproj" --nologo --verbosity quiet 1>&2
if errorlevel 1 exit /b 1
dotnet "%~dp0KayitHaftasi.Cli\bin\Debug\net8.0\KayitHaftasi.Cli.dll" %*
exit /b %errorlevel%
