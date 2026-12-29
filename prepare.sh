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

# fener duzeltmesi: el feneri her zaman piksel isigi olsun
sed -i 's/torch\.type = LightType\.Spot;/& torch.renderMode = LightRenderMode.ForcePixel;/' Assets/Scripts/IslandPlayer.cs
grep -q "torch.renderMode = LightRenderMode.ForcePixel" Assets/Scripts/IslandPlayer.cs
echo "Fener duzeltmesi uygulandi"

# FPS: Dusuk grafik modunu hafiflet
cam=Assets/Scripts/CoastCamera.cs
sed -i 's/QualitySettings\.antiAliasing=2;/QualitySettings.antiAliasing=high?2:0;/' "$cam"
sed -i 's/QualitySettings\.shadowDistance=high?58:30;/QualitySettings.shadowDistance=high?45:18;/' "$cam"
sed -i 's/ShadowResolution\.High:ShadowResolution\.Medium;/ShadowResolution.Medium:ShadowResolution.Low;/' "$cam"
sed -i 's/sun\.shadows=LightShadows\.Soft;/sun.shadows=high?LightShadows.Soft:LightShadows.Hard;/' "$cam"
grep -q 'antiAliasing=high?2:0' "$cam"
grep -q 'shadowDistance=high?45:18' "$cam"
grep -q 'ShadowResolution.Low' "$cam"
grep -q 'LightShadows.Hard' "$cam"
echo "FPS ayari uygulandi"

# uretim sonrasi ne oldugunu soyle
ses=Assets/Scripts/CampaignSession.cs
sed -i '/private void Craft(CraftKind kind)/,/Save();/ s/player\.SetLantern(state\.lantern);/&\n            Say(kind==CraftKind.Raft ? "Sal hazır. Derin suya gir, sal altında belirir." : "Üretildi, çantana eklendi.");/' "$ses"
grep -q 'sal altında belirir' "$ses"
echo "Uretim mesaji eklendi"

# hedef tutturma: nisan toleransini genislet
s=Assets/Scripts/IslandSession.cs
c=Assets/Scripts/CampaignSession.cs
h=Assets/Scripts/IslandHud.cs
ch=Assets/Scripts/CampaignHud.cs
sed -i 's/AimScore(ray, item\.Target, 4\.55f, 0\.84f, 0\.14f)/AimScore(ray, item.Target, 4.55f, 0.74f, 0.14f)/' "$s"
sed -i 's/hunting?\.974f:\.80f,\.46f/hunting?.974f:.70f,.46f/' "$c"
sed -i 's/AimScore(ray, target, 2\.90f, 0\.94f, 0\.65f)/AimScore(ray, target, 2.90f, 0.86f, 0.65f)/' "$c"
grep -q '4.55f, 0.74f' "$s"; grep -q '.974f:.70f' "$c"; grep -q '2.90f, 0.86f' "$c"

# hedef yazisi: buyuk ve sari
sed -i 's/"", 22, Ink, TextAnchor\.MiddleCenter, true);/"", 28, new Color(1f,.86f,.35f), TextAnchor.MiddleCenter, true);/' "$h"
grep -q '"", 28, new Color' "$h"

# uretim menusu: yapilabilir olan yesil, eksik olan kirmizi
sed -i 's/craftButtons\[i\]\.interactable = state\.CanCraft((CraftKind)i);/{ craftButtons[i].interactable = state.CanCraft((CraftKind)i); craftButtons[i].GetComponentInChildren<Text>().color = craftButtons[i].interactable ? new Color(.65f,1f,.55f) : new Color(1f,.55f,.45f); }/' "$ch"
grep -q 'new Color(.65f,1f,.55f)' "$ch"
echo "Etkilesim ve menu duzeltmesi uygulandi"

# Etkiles dugmesini buyut
sed -i 's/new Vector2(-96f, 143f), new Vector2(105f, 65f),/new Vector2(-96f, 143f), new Vector2(128f, 86f),/' "$h"
grep -q 'new Vector2(128f, 86f)' "$h"
echo "Etkiles dugmesi buyutuldu"

# gece: hafif ay isigi
sed -i 's/new Color(0\.11f, 0\.17f, 0\.23f), night/new Color(0.24f, 0.32f, 0.42f), night/' "$s"
sed -i 's/new Color(0\.042f, 0\.072f, 0\.093f), night/new Color(0.16f, 0.22f, 0.28f), night/' "$s"
sed -i 's/new Color(0\.025f, 0\.035f, 0\.05f), night/new Color(0.10f, 0.13f, 0.17f), night/' "$s"
grep -q '0.10f, 0.13f, 0.17f' "$s"

# gelgit yazisi anlasilsin
sed -i 's/"AÇIK · kapanır" : "KAPALI · açılır"/"GEÇİT AÇIK · kapanır" : "GEÇİT KAPALI · açılır"/' "$h"
grep -q 'GEÇİT KAPALI' "$h"

# Kacin ve Blok yalnizca tehlike varken gorunsun
sed -i 's/private RectTransform splitLogButton,weaponButton,guardButton,dodgeButton;/&\n        public void ShowCombat(bool on){ guardButton.gameObject.SetActive(on); dodgeButton.gameObject.SetActive(on); }/' "$h"
sed -i 's/Inside(guardButton,position) || Inside(dodgeButton,position)/(guardButton.gameObject.activeSelf \&\& Inside(guardButton,position)) || (dodgeButton.gameObject.activeSelf \&\& Inside(dodgeButton,position))/' "$h"
sed -i 's/hud\.ShowCampControls(.*$/&\n            hud.ShowCombat(watcher.Active \&\& !state.inCave);/' "$s"
grep -q 'public void ShowCombat' "$h"
grep -q 'guardButton.gameObject.activeSelf && Inside' "$h"
grep -q 'hud.ShowCombat(watcher.Active' "$s"
echo "Gece ve ekran duzeltmesi uygulandi"

# uretim menusu: sayfalara kategori adi
sed -i 's/text=\$"ÜRETİM {craftPage+1}\/{(craftButtons\.Length+3)\/4}  ›";/text=new[]{"TEMEL","SİLAH","DONANIM","ULAŞIM"}[craftPage % 4]+$"  {craftPage+1}\/{(craftButtons.Length+3)\/4}  ›";/' "$ch"
grep -q '"DONANIM"' "$ch"

# baslangic ipuclari: balta yapilana kadar
sed -i 's/private void Say(string message)/private float nextHint = 8f;\n        private int hintIndex;\n        &/' "$s"
sed -i 's/hud\.ShowCombat(watcher\.Active \&\& !state\.inCave);/&\n            if(!state.axe \&\& Time.unscaledTime > nextHint \&\& Time.unscaledTime > toastUntil){ Say(new[]{"İpucu: Yerdeki eşyaya bak ve Etkileş düğmesine bas.","İpucu: Balta için 2 odun, 2 taş, 1 lif topla.","İpucu: Çanta düğmesinden taş balta üret."}[hintIndex++ % 3]); nextHint = Time.unscaledTime + 25f; }/' "$s"
grep -q 'private int hintIndex' "$s"
grep -q 'hintIndex++ % 3' "$s"
echo "Kategori ve ipuclari eklendi"
a
