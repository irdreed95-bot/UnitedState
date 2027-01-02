import bpy, os, json
from pathlib import Path
from mathutils import Vector

gender=os.environ["CSRP_GROOM_QA_GENDER"]
blend=Path(os.environ["CSRP_GROOM_QA_BLEND"])
out=Path(os.environ["CSRP_GROOM_QA_OUTPUT"])
if gender not in ("Male","Female") or not blend.is_file():
    raise RuntimeError("Invalid gender or missing grooming blend: "+str(blend))
bpy.ops.wm.open_mainfile(filepath=str(blend))
body=bpy.data.objects.get("CSRP_BaseBody_"+gender)
rig=bpy.data.objects.get("CSRP_Rig_"+gender)
if body is None or rig is None or len(rig.data.bones)!=64:
    raise RuntimeError("Character body/64-bone rig contract missing")
categories=["Hair","Beard","Eyebrows","Eyelashes","Eyes"]
prefixes={c:"CSRP_"+gender+"_"+c+"_" for c in categories}
objects={c:sorted([o for o in bpy.data.objects if o.type=="MESH" and o.name.startswith(prefixes[c])],key=lambda o:o.name) for c in categories}
if gender=="Female":
    objects["Beard"]=[]
for c in categories:
    if c!="Beard" or gender=="Male":
        if not objects[c]:
            raise RuntimeError("No "+c+" meshes found for "+gender)
for obj in sum(objects.values(),[]):
    obj.hide_render=True
for obj in [o for o in bpy.data.objects if o.type in {"CAMERA","LIGHT"}]:
    bpy.data.objects.remove(obj,do_unlink=True)
scene=bpy.context.scene
scene.render.engine="BLENDER_EEVEE_NEXT"
scene.render.resolution_x=320
scene.render.resolution_y=320
scene.render.resolution_percentage=100
scene.render.image_settings.file_format="PNG"
scene.render.image_settings.color_mode="RGB"
scene.render.film_transparent=False
target=Vector((0,0,1.5))
camera_data=bpy.data.cameras.new("CSRP_GroomQA_Camera")
camera=bpy.data.objects.new("CSRP_GroomQA_Camera",camera_data)
scene.collection.objects.link(camera)
scene.camera=camera
for name,loc,power in [("Key",(-2.6,-3.5,2.6),360),("Fill",(2.8,-3.0,1.7),180),("Rim",(0,1.8,2.3),260)]:
    data=bpy.data.lights.new("CSRP_GroomQA_"+name,"AREA")
    data.energy=power
    data.size=2.2
    obj=bpy.data.objects.new("CSRP_GroomQA_"+name,data)
    scene.collection.objects.link(obj)
    obj.location=loc
    obj.rotation_euler=(target-Vector(loc)).to_track_quat("-Z","Y").to_euler()
manifest={"gender":gender,"blend":str(blend),"rig_bones":len(rig.data.bones),"categories":{}}
for category in categories:
    variants=objects[category]
    if not variants:
        continue
    if category=="Hair":
        target_z=1.48; ortho=1.18; distance=3.0
    elif category=="Beard":
        target_z=1.55; ortho=.58; distance=2.0
    else:
        target_z=1.57; ortho=.48; distance=2.0
    target=Vector((0,0,target_z))
    camera.location=(0,-distance,target_z)
    camera.rotation_euler=(target-Vector(camera.location)).to_track_quat("-Z","Y").to_euler()
    camera_data.type="ORTHO"
    camera_data.ortho_scale=ortho
    entries=[]
    for index,asset in enumerate(variants,1):
        for other in variants:
            other.hide_render=(other!=asset)
        body.hide_render=False
        scene.render.filepath=str(out/gender/category/(asset.name+".png"))
        Path(scene.render.filepath).parent.mkdir(parents=True,exist_ok=True)
        bpy.context.view_layer.update()
        bpy.ops.render.render(write_still=True)
        entries.append({"name":asset.name,"vertices":len(asset.data.vertices),"polygons":len(asset.data.polygons),"materials":len(asset.data.materials),"armature_bound":any(m.type=="ARMATURE" and m.object==rig for m in asset.modifiers),"has_head_weights":asset.vertex_groups.get("mixamorig:Head") is not None})
    manifest["categories"][category]=entries
(out/"manifest-"+gender+".json").write_text(json.dumps(manifest,indent=2),encoding="utf-8")
print("GROOM_VARIANT_VISUALS_RENDERED",gender,{k:len(v) for k,v in manifest["categories"].items()})
