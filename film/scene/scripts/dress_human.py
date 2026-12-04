"""Dresses the MPFB man from the MakeHuman asset packs Louis downloaded: skin, eyes, eyebrows, eyelashes, short hair,
a knitted sweater, cargo trousers and sneakers, all fitted to his body and rigged by MPFB's own loaders."""
import os

import bpy

DATA = os.path.join(bpy.utils.user_resource("EXTENSIONS"), ".user", "blender_org", "mpfb", "data")
scene = bpy.context.scene
window = bpy.context.window_manager.windows[0]
area = next(a for a in window.screen.areas if a.type == "VIEW_3D")
region = next(r for r in area.regions if r.type == "WINDOW")
human = bpy.data.objects["Human"]

scene.MPFB_ASLS_skin_type = "ENHANCED_SSS"
scene.MPFB_ASLS_set_up_rigging = True
scene.MPFB_ASLS_fit_to_body = True
scene.MPFB_ASLS_delete_group = True
scene.MPFB_ASLS_add_subdiv_modifier = False

PIECES = [
    ("Eyes", "eyes/high-poly/high-poly.mhclo"),
    ("Eyebrows", "eyebrows/eyebrow001/eyebrow001.mhclo"),
    ("Eyelashes", "eyelashes/eyelashes01/eyelashes01.mhclo"),
    ("Hair", "hair/short02/short02.mhclo"),
    ("Clothes", "clothes/mindfront_knitted_sweater_02/mindfront_knitted_sweater_02.mhclo"),
    ("Clothes", "clothes/cortu_cargo_pants/cortu_cargo_pants.mhclo"),
    ("Clothes", "clothes/punkduck_running_shoes_01/punkduck_running_shoes_01.mhclo"),
]


def select_only(obj):
    for other in bpy.context.view_layer.objects:
        other.select_set(False)
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj


def run(operator, **arguments):
    with bpy.context.temp_override(window=window, area=area, region=region):
        result = operator(**arguments)
        if bpy.context.mode != "OBJECT":
            bpy.ops.object.mode_set(mode="OBJECT")
    return result


select_only(human)
print("skin:", run(bpy.ops.mpfb.load_library_skin, filepath=os.path.join(DATA, "skins", "young_caucasian_male", "young_caucasian_male.mhmat")))
for kind, relative in PIECES:
    path = os.path.join(DATA, *relative.split("/"))
    if not os.path.exists(path):
        print("missing:", relative)
        continue
    select_only(human)
    print(kind, relative, run(bpy.ops.mpfb.load_library_clothes, filepath=path, object_type=kind, material_type="MAKESKIN"))
print("now:", [(o.name, o.type) for o in human.parent.children_recursive] if human.parent else [o.name for o in bpy.data.collections["Human"].objects])
