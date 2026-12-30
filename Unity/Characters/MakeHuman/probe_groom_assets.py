"""Inspect official MakeHuman Community grooming/eye asset packs before production import.

This is a discovery/validation utility. It never modifies the approved base body files.
"""
import json, os, zipfile, hashlib
from pathlib import Path

ROOT = Path(os.environ.get("ASSET_PROBE_DIR", "/tmp/csrp-groom-probe"))
PACKS = {
    "hair01": {"license": "CC0", "url": "https://files.makehumancommunity.org/asset_packs/hair01/hair01_cc0.zip"},
    "bodyparts05": {"license": "CC0", "url": "https://files.makehumancommunity.org/asset_packs/bodyparts05/bodyparts05_cc0.zip"},
    "eyebrows01": {"license": "CC0", "url": "https://files.makehumancommunity.org/asset_packs/eyebrows01/eyebrows01_cc0.zip"},
    "eyelashes01": {"license": "CC0", "url": "https://files.makehumancommunity.org/asset_packs/eyelashes01/eyelashes01_cc0.zip"},
    "makehuman_system_assets": {"license": "CC0", "url": "https://files.makehumancommunity.org/asset_packs/makehuman_system_assets/makehuman_system_assets_cc0.zip"},
}
report = {"contract": "CSRP_GROOM_ASSET_DISCOVERY_V1", "packs": {}, "findings": []}
for name, meta in PACKS.items():
    path = ROOT / "downloads" / (name + ".zip")
    if not path.is_file() or path.stat().st_size < 1024:
        raise RuntimeError("Missing or suspiciously small asset pack: " + str(path))
    digest = hashlib.sha256(path.read_bytes()).hexdigest()
    with zipfile.ZipFile(path) as z:
        files = [x for x in z.infolist() if not x.is_dir()]
        mhclo = [x.filename for x in files if x.filename.lower().endswith(".mhclo")]
        obj = [x.filename for x in files if x.filename.lower().endswith((".obj", ".mhx2"))]
        textures = [x.filename for x in files if x.filename.lower().endswith((".png", ".jpg", ".jpeg", ".tif", ".tga"))]
        blend = [x.filename for x in files if x.filename.lower().endswith(".blend")]
        report["packs"][name] = {
            "license": meta["license"], "source_url": meta["url"],
            "zip_bytes": path.stat().st_size, "sha256": digest,
            "file_count": len(files), "mhclo_count": len(mhclo),
            "mesh_source_count": len(obj), "texture_count": len(textures),
            "blend_count": len(blend), "mhclo_files": mhclo,
            "mesh_source_files": obj, "blend_files": blend,
        }
        if name in ("hair01", "bodyparts05", "eyebrows01", "eyelashes01") and not mhclo:
            raise RuntimeError(name + " has no MHCLO bodypart assets")
        report["findings"].append(name + ": " + str(len(mhclo)) + " MHCLO assets, " + str(len(textures)) + " textures")
out = ROOT / "groom-asset-discovery.json"
out.parent.mkdir(parents=True, exist_ok=True)
out.write_text(json.dumps(report, indent=2), encoding="utf-8")
print(json.dumps(report, indent=2))
