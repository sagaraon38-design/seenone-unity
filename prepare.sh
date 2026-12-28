#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
archive=seenone-temp.zip
trap 'rm -f "$archive"' EXIT
cat Unity034.part00 Unity034.part01 Unity034.part02 Unity034.part03 > "$archive"
if command -v sha256sum >/dev/null; then
  digest=$(sha256sum "$archive")
else
  digest=$(shasum -a 256 "$archive")
fi
test "${digest%% *}" = 178050e1f5a4ca8126437168d3a561f704703864a036b074304b5209546a8f75
if command -v unzip >/dev/null; then
  unzip -oq "$archive"
else
  mkdir -p . 
  jar xf "$archive"
fi
test -s Assets/Scenes/GelgitAdasi.unity
grep -q 'bundleVersion: 0.3.4' ProjectSettings/ProjectSettings.asset
echo 'SeeNone Unity 0.3.4 ready'
