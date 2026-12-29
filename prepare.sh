#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"

url="https://github.com/sagaraon38-design/seenone-unity/releases/download/build/seenone.zip"
archive=seenone-temp.zip

curl -fL --retry 3 -o "$archive" "$url"
rm -rf zip-temp
mkdir zip-temp
cd zip-temp
if command -v unzip >/dev/null 2>&1; then
  unzip -oq "../$archive"
else
  jar xf "../$archive"
fi
cd ..

# zip icindeki proje klasorunu bul (klasor adi onemli degil)
pv=$(find zip-temp -path '*ProjectSettings/ProjectVersion.txt' | head -n1)
test -n "$pv"
root=${pv%/ProjectSettings/ProjectVersion.txt}

# depodaki dosyalari sil, zip'tekileri koy
rm -rf Assets Packages ProjectSettings
for d in Assets Packages ProjectSettings; do
  mv "$root/$d" .
done
rm -rf zip-temp "$archive"

test -f ProjectSettings/ProjectVersion.txt
echo "SeeNone ZIP ready: $(head -n1 ProjectSettings/ProjectVersion.txt)"
