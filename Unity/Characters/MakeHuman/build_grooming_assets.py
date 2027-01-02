import bpy, os, sys, json, hashlib, importlib
from pathlib import Path
from mathutils import Vector

ROOT=Path(os.environ["GITHUB_WORKSPACE"])
PACK=Path(os.environ["CSRP_GROOM_PACK_DIR"])
OUT=Path(os.environ["CSRP_GROOM_OUTPUT_DIR"])
HEAD=ROOT/"Unity/Characters/MakeHuman/HeadProfiles"
sys.path.insert(0,os.environ["MPFB_SOURCE_DIR"])
mpfb=importlib.import_module("bl_ext.user_default.mpfb")
if not getattr(mpfb,"MPFB_CONTEXTUAL_INFORMATION",None):
    mpfb.register()

def api(suffix,symbol):
    for name in tuple(sys.modules):
        if name.endswith(suffix):
            module=importlib.import_module(name)
            if hasattr(module,symbol):
                return getattr(module,symbol)
    raise RuntimeError("MPFB API missing "+suffix+"."+symbol)

Human=api("mpfb.services.humanservice","HumanService")
PROFILES=["Classic","SquareJaw","SoftOval","Narrow","Broad","Angular"]
EXPECTED={"Hair":35,"Beard":5,"Eyebrows":26,"Eyelashes":9,"Eyes":2}

def cat(path):
    # Classify by the canonical MakeHuman library directory first.
    # Never substring-match "brow": the word "brown" occurs in hair names.
    parts={part.lower() for part in path.parts}
    if "hair" in parts or "hairstyle" in parts:
        return "Hair"
    if "eyebrows" in parts:
        return "Eyebrows"
    if "eyelashes" in parts:
        return "Eyelashes"
    if "eyes" in parts or path.stem.lower() in {"high-poly","low-poly"}:
        return "Eyes"
    tokens=set(path.stem.lower().replace("-","_").replace(".","_").split("_"))
    if tokens.intersection({"beard","moustache","mustache"}):
        return "Beard"
    return None

def sha(path):
    digest=hashlib.sha256()
    with open(path,"rb") as stream:
        for block in iter(lambda:stream.read(1048576),b""):
            digest.update(block)
    return digest.hexdigest()

def render(body,path):
    scene=bpy.context.scene
    scene.render.engine="BLENDER_EEVEE_NEXT"
    scene.render.resolution_x=scene.render.resolution_y=640
    scene.render.image_settings.file_format="PNG"
    target=Vector((0,0,1.2))
    for obj in list(scene.objects):
        if obj.type in {"CAMERA","LIGHT"}:
            bpy.data.objects.remove(obj,do_unlink=True)
    camera_data=bpy.data.cameras.new("CSRP_PreviewCamera")
    camera=bpy.data.objects.new("CSRP_PreviewCamera",camera_data)
    scene.collection.objects.link(camera)
    camera.location=(0,-4.8,1.2)
    camera.rotation_euler=(target-Vector(camera.location)).to_track_quat("-Z","Y").to_euler()
    camera_data.type="ORTHO"
    camera_data.ortho_scale=2
    scene.camera=camera
    for name,location,power in [
        ("Key",(-3,-4,3),260),
        ("Fill",(3,-3,1.8),140),
        ("Rim",(0,2,2.7),190)
    ]:
        light_data=bpy.data.lights.new("CSRP_"+name,"AREA")
        light_data.energy=power
        light_data.size=3
        light=bpy.data.objects.new("CSRP_"+name,light_data)
        scene.collection.objects.link(light)
        light.location=location
        light.rotation_euler=(target-Vector(location)).to_track_quat("-Z","Y").to_euler()
    scene.render.filepath=str(path)
    bpy.ops.render.render(write_still=True)

def repair_missing_optional_textures(pack_root):
    import struct,zlib
    repairs=[]
    def chunk(kind,data):
        return struct.pack(">I",len(data))+kind+data+struct.pack(">I",zlib.crc32(kind+data)&0xffffffff)
    def rgba_png(path,rgba):
        raw=bytes([0,*rgba])
        data=(bytes([137,80,78,71,13,10,26,10])+
              chunk(b"IHDR",struct.pack(">2I5B",1,1,8,6,0,0,0))+
              chunk(b"IDAT",zlib.compress(raw))+chunk(b"IEND",b""))
        path.parent.mkdir(parents=True,exist_ok=True)
        path.write_bytes(data)
    texture_keys={"diffuseTexture","normalmapTexture","specularmapTexture","aomapTexture","displacementmapTexture","bumpmapTexture"}
    materials=sorted({material for asset in pack_root.rglob("*.mhclo") if cat(asset)
                      for material in asset.parent.glob("*.mhmat")})
    for material in materials:
        lines=material.read_text(encoding="utf-8",errors="replace").splitlines()
        for line in lines:
            fields=line.strip().split(None,1)
            if len(fields)!=2 or fields[0] not in texture_keys:
                continue
            key,relative=fields
            relative=relative.strip().strip('"')
            target=(material.parent/relative).resolve()
            if target.is_file():
                continue
            if key=="aomapTexture":
                rgba_png(target,(255,255,255,255))
                repairs.append({"material":str(material.relative_to(pack_root)),"map":relative,"repair":"generated neutral white 1x1 AO map"})
            elif key=="displacementmapTexture":
                rgba_png(target,(128,128,128,255))
                repairs.append({"material":str(material.relative_to(pack_root)),"map":relative,"repair":"generated neutral mid-gray 1x1 displacement map (zero displacement)"})
            elif key=="bumpmapTexture":
                rgba_png(target,(128,128,255,255))
                repairs.append({"material":str(material.relative_to(pack_root)),"map":relative,"repair":"generated flat 1x1 tangent-space normal map"})
            else:
                raise RuntimeError("Required material texture missing: %s (%s in %s)"%(target,key,material))
    return repairs

def normalize_character_root(body,rig,socket,character_collection,gender,profile):
    height_before=float(body.dimensions.z)
    if height_before<=0:
        raise RuntimeError("Invalid body height before normalization: "+gender+"/"+profile)
    factor=1.7/height_before
    if abs(factor-1.0)>.01:
        raise RuntimeError("Height correction exceeds 1% for "+gender+"/"+profile+": "+str(factor))
    assembly={body,rig,socket}
    assembly.update(character_collection.all_objects)
    for obj in list(assembly):
        parent=obj.parent
        while parent is not None:
            if parent in assembly:
                break
            assembly.add(parent)
            parent=parent.parent
    scale_root=bpy.data.objects.new("CSRP_CharacterScaleRoot_"+gender+"_"+profile,None)
    bpy.context.scene.collection.objects.link(scale_root)
    scale_root.empty_display_type="PLAIN_AXES"
    scale_root.empty_display_size=.12
    for obj in list(assembly):
        if obj.parent is None:
            world=obj.matrix_world.copy()
            obj.parent=scale_root
            obj.matrix_world=world
    scale_root.scale=(factor,factor,factor)
    bpy.context.view_layer.update()
    floor_before=min((body.matrix_world @ Vector(corner)).z for corner in body.bound_box)
    scale_root.location.z-=floor_before
    bpy.context.view_layer.update()
    height_after=float(body.dimensions.z)
    floor_after=min((body.matrix_world @ Vector(corner)).z for corner in body.bound_box)
    if abs(height_after-1.7)>.0001:
        raise RuntimeError("Canonical 1.70m height failed after normalization for "+gender+"/"+profile+": "+str(height_after))
    if abs(floor_after)>.0001:
        raise RuntimeError("Character floor alignment failed for "+gender+"/"+profile+": "+str(floor_after))
    if socket.parent!=rig or socket.parent_bone!="mixamorig:Neck":
        raise RuntimeError("Head socket lost its neck attachment during normalization")
    return height_before,factor,height_after,floor_after,scale_root

def main():
    assets={}
    repairs=repair_missing_optional_textures(PACK)
    for path in PACK.rglob("*.mhclo"):
        category=cat(path)
        if category:
            assets.setdefault(category,[]).append(path)
    for category in assets:
        assets[category].sort(key=lambda path:str(path).lower())
    actual={category:len(assets.get(category,[])) for category in EXPECTED}
    if actual!=EXPECTED:
        raise RuntimeError("Grooming source asset count mismatch: "+str(actual))
    report={
        "contract":"CSRP_GROOMING_LIBRARY_V3",
        "mpfb":"2.0.18",
        "source_assets":{},
        "texture_repairs":repairs,
        "builds":[]
    }
    for category,paths in assets.items():
        report["source_assets"][category]=[
            {"path":str(path.relative_to(PACK)),"sha256":sha(path)} for path in paths
        ]
    for gender in ["Male","Female"]:
        for profile in PROFILES:
            source=HEAD/("CSRP_Head_%s_%s.blend"%(gender,profile))
            if not source.is_file():
                raise FileNotFoundError(str(source))
            bpy.ops.wm.open_mainfile(filepath=str(source))
            body=bpy.data.objects.get("CSRP_BaseBody_"+gender)
            rig=bpy.data.objects.get("CSRP_Rig_"+gender)
            socket=bpy.data.objects.get("CSRP_HeadSocket")
            if body is None or rig is None or socket is None:
                raise RuntimeError("Missing character contract "+gender+"/"+profile)
            if len(rig.data.bones)!=64 or abs(float(body.dimensions.z)-1.7)>.002 or socket.parent_bone!="mixamorig:Neck":
                raise RuntimeError("Source rig contract failed "+gender+"/"+profile)
            collection=bpy.data.collections.new("CSRP_Grooming_"+gender+"_"+profile)
            bpy.context.scene.collection.children.link(collection)
            records=[]
            for category in ["Hair","Beard","Eyebrows","Eyelashes","Eyes"]:
                if category=="Beard" and gender=="Female":
                    continue
                variants_collection=bpy.data.collections.new("Variants_"+category)
                collection.children.link(variants_collection)
                for index,path in enumerate(assets[category],1):
                    obj=Human.add_mhclo_asset(
                        str(path),body,
                        asset_type=("Hair" if category=="Beard" else category),
                        subdiv_levels=0,
                        material_type="MAKESKIN",
                        set_up_rigging=True,
                        interpolate_weights=True,
                        import_subrig=False,
                        import_weights=True
                    )
                    if obj is None or obj.type!="MESH" or not obj.data.vertices or not obj.data.polygons:
                        raise RuntimeError("Import failed "+str(path))
                    obj.name="CSRP_%s_%s_%02d_%s"%(gender,category,index,path.parent.name)
                    for old_collection in list(obj.users_collection):
                        old_collection.objects.unlink(obj)
                    variants_collection.objects.link(obj)
                    armature_bound=any(mod.type=="ARMATURE" and mod.object==rig for mod in obj.modifiers)
                    head_weighted=obj.vertex_groups.get("mixamorig:Head") is not None
                    if not armature_bound or not head_weighted or not obj.data.materials:
                        raise RuntimeError("Skin/material validation failed "+obj.name)
                    records.append({
                        "category":category,
                        "name":obj.name,
                        "source":str(path.relative_to(PACK)),
                        "vertices":len(obj.data.vertices),
                        "polygons":len(obj.data.polygons),
                        "materials":len(obj.data.materials),
                        "armature_modifier":armature_bound,
                        "head_weights":head_weighted
                    })
            for category in ["Hair","Beard","Eyebrows","Eyelashes","Eyes"]:
                variants=sorted(
                    [obj for obj in collection.all_objects if obj.name.startswith("CSRP_"+gender+"_"+category+"_")],
                    key=lambda obj:obj.name
                )
                for index,obj in enumerate(variants):
                    obj.hide_viewport=index!=0
                    obj.hide_render=index!=0
            height_before,factor,height_after,floor_after,scale_root=normalize_character_root(
                body,rig,socket,collection,gender,profile
            )
            bpy.ops.file.pack_all()
            missing=[image.filepath for image in bpy.data.images
                     if image.source=="FILE" and not image.packed_file
                     and not os.path.exists(bpy.path.abspath(image.filepath))]
            if missing:
                raise RuntimeError("Missing textures "+str(missing[:8]))
            folder=OUT/gender/profile
            folder.mkdir(parents=True,exist_ok=True)
            blend=folder/("CSRP_Groomed_%s_%s.blend"%(gender,profile))
            preview=folder/("CSRP_Groomed_%s_%s.png"%(gender,profile))
            bpy.ops.wm.save_as_mainfile(filepath=str(blend))
            render(body,preview)
            bpy.ops.wm.save_as_mainfile(filepath=str(blend))
            counts={category:sum(1 for item in records if item["category"]==category)
                    for category in EXPECTED}
            expected_for_gender=dict(EXPECTED)
            if gender=="Female":
                expected_for_gender["Beard"]=0
            if counts!=expected_for_gender:
                raise RuntimeError("Incomplete grooming variants for "+gender+"/"+profile+": "+str(counts))
            report["builds"].append({
                "gender":gender,
                "profile":profile,
                "blend":str(blend.relative_to(OUT)),
                "preview":str(preview.relative_to(OUT)),
                "height_before_scale_m":height_before,
                "uniform_scale_factor":factor,
                "height_m":height_after,
                "floor_z_m":floor_after,
                "scale_root":scale_root.name,
                "bone_count":len(rig.data.bones),
                "socket_parent":socket.parent_bone,
                "asset_counts":counts,
                "assets":records
            })
    if len(report["builds"])!=12:
        raise RuntimeError("Expected 12 profile outputs")
    (OUT/"grooming-library-report.json").write_text(json.dumps(report,indent=2),encoding="utf-8")
    print("CSRP_GROOMING_LIBRARY="+json.dumps({
        "contract":report["contract"],
        "builds":len(report["builds"]),
        "source_asset_counts":actual
    },sort_keys=True))

if __name__=="__main__":
    main()
