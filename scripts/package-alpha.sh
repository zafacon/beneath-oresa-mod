#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
version=0.3.0-alpha.2
game="${ORESA_GAME_DIR:-/home/downloads/SteamLibrary/steamapps/common/Beneath Oresa}"
dotnet build src/BeneathOresa.Mod -c Release --nologo "-p:OresaGamePath=$game"
dotnet run --project tests/BeneathOresa.Tests -c Release
out="research/local/releases"
mkdir -p "$out"
python3 - "$version" "$out" <<'PY'
import hashlib, pathlib, sys, zipfile
version,out=sys.argv[1:]
base=pathlib.Path('src/BeneathOresa.Mod/bin/Release/net6.0')
files={'Mods/BeneathOresaMod.dll':base/'BeneathOresaMod.dll',
       **{'UserLibs/'+name+'.dll':base/(name+'.dll') for name in ('BeneathOresa.Model','BeneathOresa.Modules','BeneathOresa.Interfaces.Console')},
       'INSTALL.md':pathlib.Path('docs/alpha-release.md'),
       'RELEASE_NOTES.md':pathlib.Path(f'docs/v{version}-release-notes.md'),
       'LICENSE':pathlib.Path('LICENSE'),
       'THIRD-PARTY-NOTICES.md':pathlib.Path('THIRD-PARTY-NOTICES.md')}
binary=files['Mods/BeneathOresaMod.dll'].read_bytes()
for probe in (b'BossRewardTestProbe', b'CardMovementTestProbe', b'MusicTestTrace', b'FoeNameTestTrace'):
    assert probe not in binary, f'Development-only probe in release: {probe!r}'
path=pathlib.Path(out)/f'BeneathOresaMod-v{version}.zip'
with zipfile.ZipFile(path,'w',zipfile.ZIP_DEFLATED) as z:
    for name,source in files.items():
        z.write(source,name)
with zipfile.ZipFile(path) as z:
    assert z.testzip() is None and set(z.namelist())==set(files)
    for name,source in files.items():
        assert z.read(name)==source.read_bytes()
    print('\n'.join(z.namelist()))
digest=hashlib.sha256(path.read_bytes()).hexdigest()
path.with_suffix('.zip.sha256').write_text(f'{digest}  {path.name}\n')
print(digest,path)
PY
