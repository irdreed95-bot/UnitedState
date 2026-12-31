"""Build real MakeHuman grooming/face assets on both approved CSRP body rigs.

Uses MPFB2 v2.0.18 MHCLO loader. No primitive geometry is generated.
"""
import bpy, os, sys, json, zipfile, hashlib, glob, importlib.util
from pathlib import Path

ROOT = Path(os.environ["GITHUB_WORKSPACE"])
MPFB_SRC = os.environ["MPFB_SOURCE_DIR"]
PACK_DIR = Path(os.environ["CSRP_GROOM_PACK_DIR"])
OUT = Path(os.environ.get("CSRP_GROOM_OUTPUT_DIR", "/tmp/csrp-groom-output"))
sys.path.insert(0, MPFB_SRC)
mpfb = __import__("bl_ext.user_default.mpfb", fromlist=["register"])
if not getattr(mpfb, "MPFB_CONTEXTUAL_INFORMATION", None):
    mpfb.register()

def dynamic(suffix, symbol):
    for name in tuple(sys.modules):
        if name.endswith(suffix):
            mod = __import__(name, fromlist=[symbol])
            if hasattr(mod, symbol): return getattr(mod, symbol)
    raise RuntimeError("MPFB symbol unavailable: "+suffix+"."+symbol)

HumanService = dynamic("mpfb.services.humanservice", "HumanService")
ObjectService = dynamic("mpfb.services.objectservice", "ObjectService")

spec = importlib.util.spec_from_file_location("csrp_standardize", ROOT/"Unity/Characters/MakeHuman/standardize_bodies_and_rig.py")
std = importlib.util.module_from_spec(spec); spec.loader.exec_module(std)
std.OUTPUT_DIR = str(OUT/"standardized")
std.SOURCE_DIR = str(ROOT/"Unity/Characters/MakeHuman/Source")

def sha(path):
    h=hashlib.sha256()
    with open(path,"rb") as f:
        for b in iter(lambda:f.read(1024*1024),b""): h.update(b)
    return h.hexdigest()

def classify(path):
    s=str(path).lower()
    n=path.name.lower()
    if "eyebrow" in s or "brow" in n: return "Eyebrows"
    if "eyelash" in s or "lash" in n: return "Eyelashes"
    if "beard" in s or "moustache" in s or "mustache" in s: return "Beard"
    if "hair" in s or "hairstyle" in s: return "Hair"
    if "eye" in s: return "Eyes"
    return None

def mesh_stats(obj):
    return {"vertices":len(obj.data.vertices),"polygons":len(obj.data.polygons),
            "materials":len(obj.data.materials),"vertex_groups":len(obj.vertex_groups),
            "bounds":[round(float(v),5) for v in obj.dimensions]}

def main():
    assets=[]
    for p in PACK_DIR.rglob("*.mhclo"):
        cat=classify(p)
        if cat: assets.append((cat,p))
    by={}
    for cat,p in sorted(assets,key=lambda x:str(x[1]).lower()):
        by.setdefault(cat,[]).append(p)
    required=["Hair","Eyebrows","Eyelashes","Eyes"]
    missing=[x for x in required if not by.get(x)]
    if missing: raise RuntimeError("Missing MHCLO category assets: "+", ".join(missing))
    OUT.mkdir(parents=True,exist_ok=True)
    report={"contract":"CSRP_GROOMING_BUILD_V1","mpfb":"2.0.18","asset_count":len(assets),"bodies":{},"source_assets":{}}
    for cat,paths in by.items():
        report["source_assets"][cat]=[{"file":str(p.relative_to(PACK_DIR)),"sha256":sha(p)} for p in paths]
    for gender in ("Male","Female"):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        # standardize module helper creates the approved body and 64-bone rig
        result=std.generate(gender)
        bodies=[o for o in bpy.context.scene.objects if o.type=="MESH" and o.name=="CSRP_BaseBody_"+gender]
        if len(bodies)!=1: raise RuntimeError(gender+": standardized basemesh not found")
        body=bodies[0]
        rig=next((o for o in bpy.context.scene.objects if o.type=="ARMATURE" and o.name=="CSRP_Rig_"+gender),None)
        if rig is None: raise RuntimeError(gender+": rig not found")
        # Keep the existing head socket and body contract untouched.
        socket=bpy.data.objects.get("CSRP_HeadSocket")
        if socket is None: raise RuntimeError(gender+": head socket missing")
        imported=[]
        for cat in ("Hair","Beard","Eyebrows","Eyelashes","Eyes"):
            choices=by.get(cat,[])
            if not choices:
                if cat=="Beard" and gender=="Female": continue
                if cat=="Beard": continue
                raise RuntimeError(gender+": no "+cat+" asset")
            # Select a deterministic real asset; male beard only. All candidates remain listed in manifest.
            selected=choices[0]
            if cat=="Beard" and gender=="Female": continue
            before=set(bpy.context.scene.objects)
            asset_type="Hair" if cat=="Beard" else cat
            obj=HumanService.add_mhclo_asset(str(selected),body,asset_type=asset_type,
                subdiv_levels=0,material_type="MAKESKIN",set_up_rigging=False,
                interpolate_weights=False,import_subrig=False,import_weights=False)
            if obj is None or obj.type!="MESH" or len(obj.data.vertices)==0 or len(obj.data.polygons)==0:
                raise RuntimeError(gender+": invalid imported mesh for "+cat)
            obj.name="CSRP_"+gender+"_"+cat
            # Rigid facial/grooming pieces follow the head bone; MHCLO fit remains authoritative.
            obj.parent=rig
            obj.parent_type="BONE"
            obj.parent_bone="mixamorig:Head"
            obj.matrix_parent_inverse=rig.matrix_world.inverted()
            bpy.context.view_layer.update()
            imported.append({"category":cat,"source":str(selected.relative_to(PACK_DIR)),
                "object":obj.name,**mesh_stats(obj),
                "material_names":[m.name for m in obj.data.materials if m],
                "parent_bone":obj.parent_bone})
        bones=rig.data.bones
        if len(bones)!=64: raise RuntimeError(gender+": bone count changed: "+str(len(bones)))
        bpy.context.view_layer.update()
        if abs(float(body.dimensions.z)-1.70)>0.002: raise RuntimeError(gender+": body height changed")
        if bpy.data.objects.get("CSRP_HeadSocket") is None: raise RuntimeError(gender+": head socket lost")
        out=OUT/(gender); out.mkdir(parents=True,exist_ok=True)
        blend=out/("CSRP_Groomed_"+gender+".blend")
        bpy.ops.wm.save_as_mainfile(filepath=str(blend))
        report["bodies"][gender]={"height_m":round(float(body.dimensions.z),6),"bone_count":len(bones),
            "head_socket":"CSRP_HeadSocket","rig":"CSRP_Rig_"+gender,"assets":imported,
            "blend":str(blend.relative_to(OUT))}
    (OUT/"grooming-build-report.json").write_text(json.dumps(report,indent=2),encoding="utf-8")
    print("CSRP_GROOMING_REPORT="+json.dumps(report,sort_keys=True))

if __name__=="__main__": main()
