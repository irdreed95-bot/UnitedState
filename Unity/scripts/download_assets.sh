#!/usr/bin/env bash
set -euo pipefail
BASE="https://raw.githubusercontent.com/Hidencod/tge-assets/main"
ROOT="Assets/Resources/External"
mkdir -p "$ROOT/city" "$ROOT/vehicles" "$ROOT/character"
fetch(){ curl -fL --retry 3 --retry-delay 2 --connect-timeout 20 --max-time 180 "$1" -o "$2"; test -s "$2"; }
fetch "$BASE/packs/city-kit-commercial/building-a.glb" "$ROOT/city/commercial_a.glb"
fetch "$BASE/packs/city-kit-commercial/building-b.glb" "$ROOT/city/commercial_b.glb"
fetch "$BASE/packs/city-kit-commercial/building-c.glb" "$ROOT/city/commercial_c.glb"
fetch "$BASE/packs/city-kit-commercial/building-d.glb" "$ROOT/city/commercial_d.glb"
fetch "$BASE/packs/city-kit-commercial/building-e.glb" "$ROOT/city/commercial_e.glb"
fetch "$BASE/packs/city-kit-commercial/building-f.glb" "$ROOT/city/commercial_f.glb"
fetch "$BASE/packs/city-kit-commercial/building-skyscraper-a.glb" "$ROOT/city/skyscraper_a.glb"
fetch "$BASE/packs/city-kit-commercial/building-skyscraper-b.glb" "$ROOT/city/skyscraper_b.glb"
fetch "$BASE/packs/city-kit-commercial/building-skyscraper-c.glb" "$ROOT/city/skyscraper_c.glb"
fetch "$BASE/packs/city-kit-suburban/building-type-a.glb" "$ROOT/city/suburban_a.glb"
fetch "$BASE/packs/city-kit-suburban/building-type-b.glb" "$ROOT/city/suburban_b.glb"
fetch "$BASE/packs/city-kit-suburban/building-type-c.glb" "$ROOT/city/suburban_c.glb"
fetch "$BASE/packs/city-kit-suburban/building-type-d.glb" "$ROOT/city/suburban_d.glb"
fetch "$BASE/packs/city-kit-suburban/building-type-e.glb" "$ROOT/city/suburban_e.glb"
fetch "$BASE/packs/city-kit-suburban/building-type-f.glb" "$ROOT/city/suburban_f.glb"
fetch "$BASE/packs/car-kit/sedan.glb" "$ROOT/vehicles/sedan.glb"
fetch "$BASE/packs/car-kit/suv.glb" "$ROOT/vehicles/suv.glb"
fetch "$BASE/packs/car-kit/taxi.glb" "$ROOT/vehicles/taxi.glb"
fetch "$BASE/packs/car-kit/police.glb" "$ROOT/vehicles/police.glb"
fetch "$BASE/packs/car-kit/ambulance.glb" "$ROOT/vehicles/ambulance.glb"
fetch "$BASE/packs/car-kit/firetruck.glb" "$ROOT/vehicles/firetruck.glb"
fetch "$BASE/packs/car-kit/van.glb" "$ROOT/vehicles/van.glb"
fetch "https://raw.githubusercontent.com/programasweights/avatar/main/public/assets/character.glb" "$ROOT/character/citizen.glb"

# Quaternius Universal Base Characters — female humanoid source (CC0 1.0).
# Keep the glTF and its external buffers/textures together so Unity's glTF importer
# can preserve the real mesh, materials, skin weights and Humanoid skeleton.
QBASE="https://raw.githubusercontent.com/olccamy/CanvasPro/master/assets/characters/quaternius/universal-base"
FEMALE="$ROOT/character/female"
mkdir -p "$FEMALE"
fetch "$QBASE/Superhero_Female_FullBody.gltf" "$FEMALE/Superhero_Female_FullBody.gltf"
fetch "$QBASE/Superhero_Female_FullBody.bin" "$FEMALE/Superhero_Female_FullBody.bin"
fetch "$QBASE/T_Hair_2_Normal.png" "$FEMALE/T_Hair_2_Normal.png"
fetch "$QBASE/T_Hair_2_BaseColor.png" "$FEMALE/T_Hair_2_BaseColor.png"
fetch "$QBASE/T_Eye_Normal_png.png" "$FEMALE/T_Eye_Normal_png.png"
fetch "$QBASE/T_Eye_Brown.png" "$FEMALE/T_Eye_Brown.png"
fetch "$QBASE/T_Superhero_Female_Normal.png" "$FEMALE/T_Superhero_Female_Normal.png"
fetch "$QBASE/T_Superhero_Female_Dark_BaseColor.png" "$FEMALE/T_Superhero_Female_Dark_BaseColor.png"
fetch "$QBASE/T_Superhero_Female_Roughness.png" "$FEMALE/T_Superhero_Female_Roughness.png"
fetch "https://creativecommons.org/publicdomain/zero/1.0/" "$FEMALE/CC0-LICENSE-URL.txt"

# Twelve distinct rigged casual humans by vinish.dev.
# Each GLB includes embedded textures plus Idle, Walk and Run clips.
# Licensed CC BY 4.0; in-game credits are added by the project.
CASUAL="DownloadedAssets/character/casual"
mkdir -p "$CASUAL"
for character in \
  man-in-hoodie \
  man-in-shorts-and-cap \
  man-in-flannel-shirt \
  older-man-in-cardigan \
  man-with-backpack \
  man-in-polo-shirt \
  woman-in-summer-dress \
  woman-in-denim-jacket \
  woman-in-oversized-sweater \
  woman-in-puffer-jacket \
  woman-in-dungarees \
  woman-in-tracksuit
do
  fetch "https://vinish-models.pages.dev/casual-people/${character}.glb" "$CASUAL/${character}.glb"
done


echo "Unity migration assets downloaded."
