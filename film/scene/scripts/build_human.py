"""Builds the MPFB man for the Nagwag yard scene: an adult male body with a flat chest, the standard rig and the
v2 skin. The skin, hair and clothes come from dress_human.py. The old metaball figure is hidden, not deleted."""
import importlib

import bpy
from mathutils import Matrix

scene = bpy.context.scene
window = bpy.context.window_manager.windows[0]
area = next(a for a in window.screen.areas if a.type == "VIEW_3D")
region = next(r for r in area.regions if r.type == "WINDOW")
properties = importlib.import_module("bl_ext.blender_org.mpfb.entities.objectproperties").HumanObjectProperties
targets = importlib.import_module("bl_ext.blender_org.mpfb.services.targetservice").TargetService

MACROS = {"gender": 1.0, "age": 0.5, "muscle": 0.68, "weight": 0.55, "proportions": 0.65, "height": 0.6,
          "cupsize": 0.0, "firmness": 0.5}


def run(operator):
    with bpy.context.temp_override(window=window, area=area, region=region):
        result = operator()
        if bpy.context.mode != "OBJECT":
            bpy.ops.object.mode_set(mode="OBJECT")
    return result


def make_active(obj):
    for other in bpy.context.view_layer.objects:
        other.select_set(False)
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj


collection = bpy.data.collections.get("Human") or bpy.data.collections.new("Human")
if collection.name not in scene.collection.children:
    scene.collection.children.link(collection)
for obj in list(collection.objects):
    bpy.data.objects.remove(obj)
bpy.context.view_layer.active_layer_collection = bpy.context.view_layer.layer_collection.children["Human"]

scene.MPFB_NH_phenotype_gender = "male"
scene.MPFB_NH_scale_factor = "METER"
run(bpy.ops.mpfb.create_human)
human = next(o for o in collection.objects if o.type == "MESH")
human.name = "Human"
for name, value in MACROS.items():
    properties.set_value(name, value, entity_reference=human)
targets.reapply_macro_details(human)
print("macros:", targets.get_macro_info_dict_from_basemesh(human))
print("shape keys:", [(k.name, round(k.value, 2)) for k in human.data.shape_keys.key_blocks])

make_active(human)
scene.MPFB_ADR_standard_rig = "default"
run(bpy.ops.mpfb.add_standard_rig)
rig = next(o for o in collection.objects if o.type == "ARMATURE")
make_active(human)
run(bpy.ops.mpfb.create_v2_skin)

for old in ("FigJeans", "FigHoodie", "Fig_Face", "FigShoes"):
    bpy.data.objects[old].hide_render = True
    bpy.data.objects[old].hide_viewport = True
rig.parent = bpy.data.objects["Figure_StandIn"]
rig.matrix_parent_inverse = Matrix()
rig.location = (0, 0, -0.014)
print("built", [o.name for o in collection.objects])
