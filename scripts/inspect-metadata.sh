#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
game="${1:-/home/downloads/SteamLibrary/steamapps/common/Beneath Oresa}"
tool="${CPP2IL_DLL:-/home/downloads/gallop-glory-analysis/tools/Cpp2IL/Cpp2IL/bin/Release/net10.0/Cpp2IL.dll}"
mkdir -p research/local
dotnet "$tool" --game-path "$game" --exe-name beneath-oresa --output-as dummydll --output-to research/local/dummy > research/local/cpp2il.log 2>&1
for pair in typedef:types method:methods fields:fields; do
  monodis --"${pair%%:*}" research/local/dummy/Assembly-CSharp.dll > "research/local/${pair#*:}.txt"
done
