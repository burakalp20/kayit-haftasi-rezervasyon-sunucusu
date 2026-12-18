#!/usr/bin/env sh
set -eu
# Derleme iletileri JSONL ciktisina karismasin.
proje_dizini=$(CDPATH= cd -- "$(dirname -- "$0")" && pwd)
dotnet build "$proje_dizini/KayitHaftasi.Cli/KayitHaftasi.Cli.csproj" --nologo --verbosity quiet >&2
exec dotnet "$proje_dizini/KayitHaftasi.Cli/bin/Debug/net8.0/KayitHaftasi.Cli.dll" "$@"
