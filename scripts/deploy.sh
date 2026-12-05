#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
game="${ORESA_GAME_DIR:-/home/downloads/SteamLibrary/steamapps/common/Beneath Oresa}"
project=src/BeneathOresa.Mod/BeneathOresa.Mod.csproj
is_running() { pgrep -f '^[A-Za-z]:.*beneath-oresa\.exe$' >/dev/null; }
if is_running; then echo 'Close Beneath Oresa before deploying.' >&2; exit 1; fi
test -f "$game/MelonLoader/net6/MelonLoader.dll"
dotnet build "$project" -c Release --nologo "-p:OresaGamePath=$game"
if is_running; then echo 'Game started during build; aborting.' >&2; exit 1; fi
dll=src/BeneathOresa.Mod/bin/Release/net6.0/BeneathOresaMod.dll
mkdir -p research/local/loader-backup "$game/Mods"
if [[ -f "$game/Mods/BeneathOresaMod.dll" ]]; then
    cp -a "$game/Mods/BeneathOresaMod.dll" "research/local/loader-backup/BeneathOresaMod-$(date +%Y%m%d-%H%M%S).dll"
fi
install -m 644 "$dll" "$game/Mods/BeneathOresaMod.dll"
cmp "$dll" "$game/Mods/BeneathOresaMod.dll"
echo 'Deployment verified.'
