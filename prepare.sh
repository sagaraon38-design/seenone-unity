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

# fix dosya "sed komutu" "kontrol metni": uymazsa atlar, build durmaz
skipped=0
fix() {
  sed -i "$2" "Assets/Scripts/$1"
  grep -qF -- "$3" "Assets/Scripts/$1" || { echo "ATLANDI: $1 : $3"; skipped=$((skipped+1)); }
}

# derleme hatasi CS0136: ayni isimli degisken
sed -i '/int before=state\.saltStage;/,/TickSaltWatch();/ s/\bbefore\b/saltBefore/g' Assets/Scripts/CampaignSession.cs

# fener her zaman piksel isigi
fix IslandPlayer.cs 's/torch\.type = LightType\.Spot;/& torch.renderMode = LightRenderMode.ForcePixel;/' 'LightRenderMode.ForcePixel'

# nisan toleransi
fix IslandSession.cs 's/AimScore(ray, item\.Target, 4\.55f, 0\.84f, 0\.14f)/AimScore(ray, item.Target, 4.55f, 0.74f, 0.14f)/' '4.55f, 0.74f'
fix CampaignSession.cs 's/hunting?\.974f:\.80f,\.46f/hunting?.974f:.70f,.46f/' '.974f:.70f'
fix CampaignSession.cs 's/AimScore(ray, target, 2\.90f, 0\.94f, 0\.65f)/AimScore(ray, target, 2.90f, 0.86f, 0.65f)/' '2.90f, 0.86f'

# hedef yazisi ve Etkiles dugmesi
fix IslandHud.cs 's/"", 22, Ink, TextAnchor\.MiddleCenter, true);/"", 28, new Color(1f,.86f,.35f), TextAnchor.MiddleCenter, true);/' '"", 28, new Color'
fix IslandHud.cs 's/new Vector2(-96f, 143f), new Vector2(105f, 65f),/new Vector2(-96f, 143f), new Vector2(128f, 86f),/' 'new Vector2(128f, 86f)'

# gelgit yazisi
fix IslandHud.cs 's/"AÇIK · kapanır" : "KAPALI · açılır"/"GEÇİT AÇIK · kapanır" : "GEÇİT KAPALI · açılır"/' 'GEÇİT KAPALI'

# Kacin ve Blok yalnizca tehlike varken
fix IslandHud.cs 's/private RectTransform splitLogButton,weaponButton,guardButton,dodgeButton;/&\n        public void ShowCombat(bool on){ guardButton.gameObject.SetActive(on); dodgeButton.gameObject.SetActive(on); }/' 'public void ShowCombat'
fix IslandHud.cs 's/Inside(guardButton,position) || Inside(dodgeButton,position)/(guardButton.gameObject.activeSelf \&\& Inside(guardButton,position)) || (dodgeButton.gameObject.activeSelf \&\& Inside(dodgeButton,position))/' 'guardButton.gameObject.activeSelf && Inside'
fix IslandSession.cs 's/hud\.ShowCampControls(.*$/&\n            hud.ShowCombat(watcher.Active \&\& !state.inCave);/' 'hud.ShowCombat(watcher.Active'

# uretim menusu renkleri ve kategori adlari
fix CampaignHud.cs 's/craftButtons\[i\]\.interactable = state\.CanCraft((CraftKind)i);/{ craftButtons[i].interactable = state.CanCraft((CraftKind)i); craftButtons[i].GetComponentInChildren<Text>().color = craftButtons[i].interactable ? new Color(.65f,1f,.55f) : new Color(1f,.55f,.45f); }/' 'new Color(.65f,1f,.55f)'
fix CampaignHud.cs 's/text=\$"ÜRETİM {craftPage+1}\/{(craftButtons\.Length+3)\/4}  ›";/text=new[]{"TEMEL","SİLAH","DONANIM","ULAŞIM"}[craftPage % 4]+$"  {craftPage+1}\/{(craftButtons.Length+3)\/4}  ›";/' '"DONANIM"'

# sal uretilince nerede oldugunu soyle
fix CampSession.cs '/private void TickCraft()/,/Save();/ s/PlayFeedback();/&\n            if(kind==CraftKind.Raft) Say("Sal hazır. Derin suya gir, sal altında belirir.");/' 'sal altında belirir'

# gece: hafif ay isigi
fix IslandClimate.cs 's/new Color(0\.11f, 0\.17f, 0\.23f), night/new Color(0.24f, 0.32f, 0.42f), night/' '0.24f, 0.32f, 0.42f'
fix IslandClimate.cs 's/new Color(0\.042f, 0\.072f, 0\.093f), night/new Color(0.16f, 0.22f, 0.28f), night/' '0.16f, 0.22f, 0.28f'
fix IslandClimate.cs 's/new Color(0\.025f, 0\.035f, 0\.05f), night/new Color(0.10f, 0.13f, 0.17f), night/' '0.10f, 0.13f, 0.17f'

# baslangic ipuclari
fix IslandSession.cs 's/private void Say(string message)/private float nextHint = 8f;\n        private int hintIndex;\n        &/' 'private int hintIndex'
fix IslandSession.cs 's/hud\.ShowCombat(watcher\.Active \&\& !state\.inCave);/&\n            if(!state.axe \&\& Time.unscaledTime > nextHint \&\& Time.unscaledTime > toastUntil){ Say(new[]{"İpucu: Yerdeki eşyaya bak ve Etkileş düğmesine bas.","İpucu: Balta için 2 odun, 2 taş, 1 lif topla.","İpucu: Çanta düğmesinden taş balta üret."}[hintIndex++ % 3]); nextHint = Time.unscaledTime + 25f; }/' 'hintIndex++ % 3'

echo "Betik bitti, atlanan duzeltme sayisi: $skipped"
