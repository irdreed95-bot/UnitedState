import bpy,os,sys,json,hashlib,importlib
from pathlib import Path
from mathutils import Vector
ROOT=Path(os.environ["GITHUB_WORKSPACE"]); PACK=Path(os.environ["CSRP_GROOM_PACK_DIR"]); OUT=Path(os.environ["CSRP_GROOM_OUTPUT_DIR"]); HEAD=ROOT/"Unity/Characters/MakeHuman/HeadProfiles"
sys.path.insert(0,os.environ["MPFB_SOURCE_DIR"]); mpfb=importlib.import_module("bl_ext.user_default.mpfb")
if not getattr(mpfb,"MPFB_CONTEXTUAL_INFORMATION",None): mpfb.register()
def api(s,n):
 for k in tuple(sys.modules):
  if k.endswith(s):
   m=importlib.import_module(k)
   if hasattr(m,n): return getattr(m,n)
 raise RuntimeError("MPFB API missing "+s+"."+n)
Human=api("mpfb.services.humanservice","HumanService")
PROFILES=["Classic","SquareJaw","SoftOval","Narrow","Broad","Angular"]
def cat(p):
 s=str(p).lower(); n=p.name.lower()
 if "eyebrow" in s or "brow" in n:return "Eyebrows"
 if "eyelash" in s or "lash" in n:return "Eyelashes"
 if "beard" in s or "moustache" in s or "mustache" in s:return "Beard"
 if "hair" in s or "hairstyle" in s:return "Hair"
 if "/eyes/" in s or n.startswith(("high-poly","low-poly")):return "Eyes"
def sha(p):
 h=hashlib.sha256()
 with open(p,"rb") as f:
  for b in iter(lambda:f.read(1048576),b""):h.update(b)
 return h.hexdigest()
def render(body,path):
 sc=bpy.context.scene; sc.render.engine="BLENDER_EEVEE_NEXT"; sc.render.resolution_x=sc.render.resolution_y=640; sc.render.image_settings.file_format="PNG"
 target=Vector((0,0,1.2))
 for o in list(sc.objects):
  if o.type in {"CAMERA","LIGHT"}:bpy.data.objects.remove(o,do_unlink=True)
 cd=bpy.data.cameras.new("CSRP_PreviewCamera"); cam=bpy.data.objects.new("CSRP_PreviewCamera",cd); sc.collection.objects.link(cam); cam.location=(0,-4.8,1.2); cam.rotation_euler=(target-Vector(cam.location)).to_track_quat("-Z","Y").to_euler(); cd.type="ORTHO"; cd.ortho_scale=2; sc.camera=cam
 for nm,loc,power in [("Key",(-3,-4,3),500),("Fill",(3,-3,1.8),260),("Rim",(0,2,2.7),380)]:
  ld=bpy.data.lights.new("CSRP_"+nm,"AREA");ld.energy=power;ld.size=3;lo=bpy.data.objects.new("CSRP_"+nm,ld);sc.collection.objects.link(lo);lo.location=loc;lo.rotation_euler=(target-Vector(loc)).to_track_quat("-Z","Y").to_euler()
 sc.render.filepath=str(path);bpy.ops.render.render(write_still=True)
def repair_missing_optional_textures(pack_root):
 import struct,zlib
 repairs=[]
 def chunk(kind,data):
  return struct.pack(">I",len(data))+kind+data+struct.pack(">I",zlib.crc32(kind+data)&0xffffffff)
 def rgba_png(path,rgba):
  raw=bytes([0,*rgba])
  data=bytes([137,80,78,71,13,10,26,10])+chunk(b"IHDR",struct.pack(">2I5B",1,1,8,6,0,0,0))+chunk(b"IDAT",zlib.compress(raw))+chunk(b"IEND",b"")
  path.parent.mkdir(parents=True,exist_ok=True);path.write_bytes(data)
 texture_keys={"diffuseTexture","normalmapTexture","specularmapTexture","aomapTexture","displacementmapTexture","bumpmapTexture"}
 material_files=sorted({m for asset in pack_root.rglob("*.mhclo") if cat(asset) for m in asset.parent.glob("*.mhmat")})
 for material in material_files:
  lines=material.read_text(encoding="utf-8",errors="replace").splitlines()
  for line in lines:
   parts=line.strip().split(None,1)
   if len(parts)!=2 or parts[0] not in texture_keys:continue
   key,rel=parts
   rel=rel.strip().strip('"')
   target=(material.parent/rel).resolve()
   if target.is_file():continue
   if key=="aomapTexture":
    rgba_png(target,(255,255,255,255))
    repairs.append({"material":str(material.relative_to(pack_root)),"map":rel,"repair":"generated neutral white 1x1 AO map"})
   elif key=="displacementmapTexture":
    rgba_png(target,(128,128,128,255))
    repairs.append({"material":str(material.relative_to(pack_root)),"map":rel,"repair":"generated neutral mid-gray 1x1 displacement map (zero displacement)"})
   elif key=="bumpmapTexture":
    rgba_png(target,(128,128,255,255))
    repairs.append({"material":str(material.relative_to(pack_root)),"map":rel,"repair":"generated flat 1x1 tangent-space normal map"})
   else:
    raise RuntimeError("Required material texture missing: %s (%s in %s)"%(target,key,material))
 return repairs

def main():
 assets={}
 repairs=repair_missing_optional_textures(PACK)
 for p in PACK.rglob("*.mhclo"):
  c=cat(p)
  if c:assets.setdefault(c,[]).append(p)
 for c in assets:assets[c].sort(key=lambda p:str(p).lower())
 for c in ["Hair","Beard","Eyebrows","Eyelashes","Eyes"]:
  if not assets.get(c):raise RuntimeError("Missing category "+c)
 report={"contract":"CSRP_GROOMING_LIBRARY_V2","mpfb":"2.0.18","source_assets":{},"texture_repairs":repairs,"builds":[]}
 for c,ps in assets.items():report["source_assets"][c]=[{"path":str(p.relative_to(PACK)),"sha256":sha(p)} for p in ps]
 for gender in ["Male","Female"]:
  for profile in PROFILES:
   src=HEAD/("CSRP_Head_%s_%s.blend"%(gender,profile))
   if not src.is_file():raise FileNotFoundError(str(src))
   bpy.ops.wm.open_mainfile(filepath=str(src));body=bpy.data.objects.get("CSRP_BaseBody_"+gender);rig=bpy.data.objects.get("CSRP_Rig_"+gender);socket=bpy.data.objects.get("CSRP_HeadSocket")
   if body is None or rig is None or socket is None:raise RuntimeError("Missing character contract "+gender+"/"+profile)
   if len(rig.data.bones)!=64 or abs(float(body.dimensions.z)-1.7)>.002 or socket.parent_bone!="mixamorig:Neck":raise RuntimeError("Rig contract failed "+gender+"/"+profile)
   root=bpy.data.collections.new("CSRP_Grooming_"+gender+"_"+profile);bpy.context.scene.collection.children.link(root);records=[]
   for c in ["Hair","Beard","Eyebrows","Eyelashes","Eyes"]:
    if c=="Beard" and gender=="Female":continue
    col=bpy.data.collections.new("Variants_"+c);root.children.link(col)
    for i,p in enumerate(assets[c],1):
     obj=Human.add_mhclo_asset(str(p),body,asset_type=("Hair" if c=="Beard" else c),subdiv_levels=0,material_type="MAKESKIN",set_up_rigging=True,interpolate_weights=True,import_subrig=False,import_weights=True)
     if obj is None or obj.type!="MESH" or not obj.data.vertices or not obj.data.polygons:raise RuntimeError("Import failed "+str(p))
     obj.name="CSRP_%s_%s_%02d_%s"%(gender,c,i,p.parent.name)
     for old in list(obj.users_collection):old.objects.unlink(obj)
     col.objects.link(obj);arm=any(m.type=="ARMATURE" and m.object==rig for m in obj.modifiers);head=any(g.name=="mixamorig:Head" for g in obj.vertex_groups)
     if not arm or not head or not obj.data.materials:raise RuntimeError("Skin/material validation failed "+obj.name)
     records.append({"category":c,"name":obj.name,"source":str(p.relative_to(PACK)),"vertices":len(obj.data.vertices),"polygons":len(obj.data.polygons),"materials":len(obj.data.materials),"armature_modifier":arm,"head_weights":head})
   for c in ["Hair","Beard","Eyebrows","Eyelashes","Eyes"]:
    variants=sorted([o for o in root.all_objects if o.name.startswith("CSRP_"+gender+"_"+c+"_")],key=lambda o:o.name)
    for j,o in enumerate(variants):o.hide_viewport=j!=0;o.hide_render=j!=0
   bpy.ops.file.pack_all();missing=[im.filepath for im in bpy.data.images if im.source=="FILE" and not im.packed_file and not os.path.exists(bpy.path.abspath(im.filepath))]
   if missing:raise RuntimeError("Missing textures "+str(missing[:8]))
   folder=OUT/gender/profile;folder.mkdir(parents=True,exist_ok=True);blend=folder/("CSRP_Groomed_%s_%s.blend"%(gender,profile));png=folder/("CSRP_Groomed_%s_%s.png"%(gender,profile))
   bpy.ops.wm.save_as_mainfile(filepath=str(blend));render(body,png);bpy.ops.wm.save_as_mainfile(filepath=str(blend))
   counts={c:sum(1 for r in records if r["category"]==c) for c in assets}
   for c in ["Hair","Eyebrows","Eyelashes","Eyes"]:
    if counts[c]!=len(assets[c]):raise RuntimeError("Incomplete "+c+" set "+gender+"/"+profile)
   if gender=="Male" and counts["Beard"]!=len(assets["Beard"]):raise RuntimeError("Incomplete beard set "+profile)
   report["builds"].append({"gender":gender,"profile":profile,"blend":str(blend.relative_to(OUT)),"preview":str(png.relative_to(OUT)),"height_m":float(body.dimensions.z),"bone_count":len(rig.data.bones),"socket_parent":socket.parent_bone,"asset_counts":counts,"assets":records})
 if len(report["builds"])!=12:raise RuntimeError("Expected 12 profile outputs")
 (OUT/"grooming-library-report.json").write_text(json.dumps(report,indent=2),encoding="utf-8")
 print("CSRP_GROOMING_LIBRARY="+json.dumps({"builds":len(report["builds"]),"source_asset_counts":{k:len(v) for k,v in assets.items()}},sort_keys=True))
if __name__=="__main__":main()
