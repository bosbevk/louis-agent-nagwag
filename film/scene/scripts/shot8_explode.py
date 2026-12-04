"""Shot 8, a scene of its own named Explode, frames 1 to 120: the Nagwag main unit alone on a dark studio background.
It turns slowly from facing the camera to lying face up, then comes apart along its axis into eight layers that hang
in the air, held still for the last 48 frames. Parts with no model yet are simple shapes of the right size: the
Raspberry Pi 4 board (85 by 56 mm), the camera module, the radar board, the ring of six infrared LEDs and the speaker.
No text is rendered; the edit adds the labels."""
import math

import bmesh
import bpy
from mathutils import Euler, Matrix, Vector

SOURCE = bpy.data.scenes["Scene"]
NAME = "Explode"
TURN_END, APART_START, APART_END, LAST = 44, 50, 72, 120
# Where each layer's base sits along the unit's axis when it is fully apart, back plate first, face last: even gaps
# above the 40 mm back plate.
OPEN = [0.0, 0.085, 0.14, 0.195, 0.25, 0.305, 0.36, 0.415]

if NAME in bpy.data.scenes:
    old = bpy.data.scenes[NAME]
    for obj in list(old.collection.all_objects):
        bpy.data.objects.remove(obj)
    bpy.data.scenes.remove(old)
scene = bpy.data.scenes.new(NAME)
scene.render.engine = SOURCE.render.engine
scene.render.resolution_x, scene.render.resolution_y, scene.render.resolution_percentage = 1920, 1080, 100
scene.render.fps = 24
scene.frame_start, scene.frame_end = 1, LAST
scene.view_settings.view_transform = SOURCE.view_settings.view_transform
scene.view_settings.look = SOURCE.view_settings.look
scene.view_settings.exposure = 0.0
scene.cycles.samples = 64
scene.cycles.use_denoising = True

world = bpy.data.worlds.get("NW_Studio") or bpy.data.worlds.new("NW_Studio")
world.use_nodes = True
background = next(n for n in world.node_tree.nodes if n.type == "BACKGROUND")
background.inputs["Color"].default_value = (0.006, 0.006, 0.01, 1)
background.inputs["Strength"].default_value = 1.0
scene.world = world


def material(name, colour, roughness=0.5, metallic=0.0, emission=None, strength=0.0):
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Base Color"].default_value = colour
    bsdf.inputs["Roughness"].default_value = roughness
    bsdf.inputs["Metallic"].default_value = metallic
    if emission:
        bsdf.inputs["Emission Color"].default_value = emission
        bsdf.inputs["Emission Strength"].default_value = strength
    return mat


VIOLET = (0.147, 0.074, 1.0, 1)
PCB_GREEN = material("EX_PcbGreen", (0.02, 0.18, 0.06, 1), 0.45)
PCB_BLUE = material("EX_PcbBlue", (0.02, 0.06, 0.25, 1), 0.45)
PCB_BLACK = material("EX_PcbBlack", (0.015, 0.015, 0.018, 1), 0.5)
CHIP = material("EX_Chip", (0.03, 0.03, 0.035, 1), 0.3)
METAL = material("EX_Metal", (0.75, 0.75, 0.78, 1), 0.25, 1.0)
GOLD = material("EX_Gold", (0.9, 0.62, 0.25, 1), 0.3, 1.0)
LED = material("EX_IrLed", (0.08, 0.02, 0.03, 1), 0.1, 0.0, (0.5, 0.02, 0.05, 1), 0.6)
CONE = material("EX_SpeakerCone", (0.05, 0.05, 0.055, 1), 0.8)
HALO = material("EX_Halo", (0.02, 0.02, 0.03, 1), 0.4, 0.0, VIOLET, 0.8)
SEGMENTS = material("EX_Segments", (0.02, 0.02, 0.03, 1), 0.4, 0.0, VIOLET, 0.55)

unit = bpy.data.objects.new("EX_Unit", None)
scene.collection.objects.link(unit)


def box(name, size, at, mat, parent):
    shape = bmesh.new()
    bmesh.ops.create_cube(shape, size=1.0)
    bmesh.ops.scale(shape, vec=size, verts=shape.verts)
    bmesh.ops.translate(shape, vec=at, verts=shape.verts)
    mesh = bpy.data.meshes.new(name)
    shape.to_mesh(mesh)
    shape.free()
    obj = bpy.data.objects.new(name, mesh)
    obj.data.materials.append(mat)
    scene.collection.objects.link(obj)
    obj.parent = parent
    return obj


def cylinder(name, radius, depth, at, mat, parent, segments=48, inner=0.0):
    shape = bmesh.new()
    bmesh.ops.create_cone(shape, cap_ends=True, segments=segments, radius1=radius, radius2=radius, depth=depth)
    if inner:
        hole = [v for v in shape.verts if (v.co.x ** 2 + v.co.y ** 2) ** 0.5 < radius * 0.5]
        bmesh.ops.delete(shape, geom=hole, context="VERTS")
    bmesh.ops.translate(shape, vec=at, verts=shape.verts)
    mesh = bpy.data.meshes.new(name)
    shape.to_mesh(mesh)
    shape.free()
    for poly in mesh.polygons:
        poly.use_smooth = abs(poly.normal.z) < 0.5
    obj = bpy.data.objects.new(name, mesh)
    obj.data.materials.append(mat)
    scene.collection.objects.link(obj)
    obj.parent = parent
    return obj


def layer(name, depth):
    """An empty per layer, at the layer's depth inside the unit; its children move with it when the unit comes apart."""
    holder = bpy.data.objects.new(name, None)
    scene.collection.objects.link(holder)
    holder.parent = unit
    holder.location = (0, 0, depth)
    return holder


def borrow(source_name, holder, depth, mat=None):
    """A copy of one of the scene's own unit parts, placed in its layer at the depth it has in the real unit."""
    source = bpy.data.objects[source_name]
    copy = source.copy()
    scene.collection.objects.link(copy)
    copy.parent = holder
    copy.matrix_parent_inverse.identity()
    copy.matrix_basis = Matrix.Translation((0, 0, -depth)) @ source.matrix_parent_inverse @ source.matrix_basis
    if mat:
        copy.data = source.data.copy()
        copy.data.materials.clear()
        copy.data.materials.append(mat)
    copy.animation_data_clear()
    return copy


layers = []
back = layer("EX_1_BackPlate", 0.0)
borrow("NW_Body", back, 0.0)
borrow("NW_Standoff", back, 0.0)
borrow("NW_Cap", back, 0.0)
layers.append(back)

pi = layer("EX_2_RaspberryPi", 0.012)
box("EX_PiBoard", (0.085, 0.056, 0.0016), (0, 0, 0), PCB_GREEN, pi)
box("EX_PiChip", (0.015, 0.015, 0.0024), (-0.008, 0.002, 0.002), CHIP, pi)
box("EX_PiRam", (0.012, 0.010, 0.0016), (0.010, 0.002, 0.0016), CHIP, pi)
box("EX_PiUsb", (0.017, 0.013, 0.014), (0.034, -0.014, 0.0078), METAL, pi)
box("EX_PiUsb2", (0.017, 0.013, 0.014), (0.034, 0.008, 0.0078), METAL, pi)
box("EX_PiHeader", (0.051, 0.005, 0.0085), (-0.004, 0.024, 0.005), CHIP, pi)
layers.append(pi)

camera = layer("EX_3_Camera", 0.028)
box("EX_CamBoard", (0.025, 0.024, 0.001), (0, 0, 0), PCB_GREEN, camera)
borrow("NW_Collar", camera, 0.028)
borrow("NW_Lens", camera, 0.028)
borrow("NW_LensRim", camera, 0.028)
layers.append(camera)

radar = layer("EX_4_Radar", 0.028)
box("EX_RadarBoard", (0.036, 0.020, 0.0012), (0.035, -0.035, 0), PCB_BLUE, radar)
for row in range(2):
    for column in range(2):
        box(f"EX_RadarPatch{row}{column}", (0.005, 0.005, 0.0004), (0.028 + column * 0.012, -0.040 + row * 0.010, 0.0008), GOLD, radar)
layers.append(radar)

infrared = layer("EX_5_Infrared", 0.031)
cylinder("EX_IrRing", 0.040, 0.0012, (0, 0, 0), PCB_BLACK, infrared, inner=0.5)
for index in range(6):
    angle = math.radians(index * 60 + 30)
    cylinder(f"EX_IrLed{index}", 0.0028, 0.005, (0.033 * math.cos(angle), 0.033 * math.sin(angle), 0.0025), LED, infrared, 24)
layers.append(infrared)

speaker = layer("EX_6_Speaker", 0.029)
cylinder("EX_SpeakerFrame", 0.020, 0.006, (-0.040, -0.034, 0), METAL, speaker)
cylinder("EX_SpeakerCone", 0.016, 0.002, (-0.040, -0.034, 0.0035), CONE, speaker)
layers.append(speaker)

ring = layer("EX_7_HaloRing", 0.0407)
borrow("NW_HaloRing", ring, 0.0407, HALO)
borrow("NW_Segments", ring, 0.0407, SEGMENTS)
layers.append(ring)

face = layer("EX_8_Face", 0.0405)
borrow("NW_Face", face, 0.0405)
borrow("NW_Logo", face, 0.0405)
layers.append(face)

# Turn: facing the camera at the start, lying face up by frame 44.
unit.rotation_mode = "XYZ"
FACE_UP = (math.radians(14), 0, math.radians(14))
for frame, rotation in ((1, (math.radians(80), 0, math.radians(-18))), (TURN_END, FACE_UP), (LAST, FACE_UP)):
    unit.rotation_euler = rotation
    unit.keyframe_insert("rotation_euler", frame=frame)
# The unit sinks along its own axis as it opens, so the opened stack stays centred in frame.
centre_shift = Euler(FACE_UP).to_matrix() @ Vector((0, 0, -(OPEN[-1] + 0.04) / 2))
for frame, at in ((1, Vector()), (APART_START, Vector()), (APART_END, centre_shift), (LAST, centre_shift)):
    unit.location = at
    unit.keyframe_insert("location", frame=frame)

# Apart: each layer rises along the unit's axis to its place, the lowest first and the face last.
for index, holder in enumerate(layers):
    closed = holder.location.z
    holder.keyframe_insert("location", index=2, frame=APART_START)
    holder.location.z = OPEN[index]
    holder.keyframe_insert("location", index=2, frame=APART_END)
    holder.keyframe_insert("location", index=2, frame=LAST)
    holder.location.z = closed

# Light: a soft key from the front left, a violet rim from behind, a faint fill.
for name, kind, at, energy, colour, size in (("EX_Key", "AREA", (-0.6, -0.8, 0.9), 60, (1, 0.97, 0.92), 0.6),
                                             ("EX_Rim", "AREA", (0.5, 0.7, 0.5), 80, (0.45, 0.25, 1.0), 0.4),
                                             ("EX_Fill", "AREA", (0.8, -0.6, 0.2), 8, (0.85, 0.9, 1.0), 0.8)):
    light = bpy.data.lights.new(name, kind)
    light.energy, light.color, light.size = energy, colour, size
    obj = bpy.data.objects.new(name, light)
    scene.collection.objects.link(obj)
    obj.location = at
    obj.rotation_euler = (Vector((0, 0, 0)) - Vector(at)).to_track_quat("-Z", "Y").to_euler()

camera_data = bpy.data.cameras.new("EX_Camera")
camera_data.lens = 50
lens = bpy.data.objects.new("EX_Camera", camera_data)
scene.collection.objects.link(lens)
# The camera starts close on the whole unit and eases back as it opens, so the stack fills the frame at the end.
for frame, at in ((1, Vector((0, -0.52, 0.14))), (APART_START, Vector((0, -0.62, 0.18))), (APART_END + 6, Vector((0, -1.08, 0.17))),
                  (LAST, Vector((0, -1.08, 0.17)))):
    lens.location = at
    lens.rotation_euler = (Vector((0, 0, 0)) - at).to_track_quat("-Z", "Y").to_euler()
    lens.keyframe_insert("location", frame=frame)
    lens.keyframe_insert("rotation_euler", frame=frame)
scene.camera = lens

# Frame the opened stack: aim at its middle and stand back far enough that it fills about 80 percent of the height.
bpy.context.window_manager.windows[0].scene = scene
scene.frame_set(LAST)
corners = [obj.matrix_world @ Vector(corner) for obj in scene.objects if obj.type == "MESH" for corner in obj.bound_box]
low = Vector([min(c[i] for c in corners) for i in range(3)])
high = Vector([max(c[i] for c in corners) for i in range(3)])
middle = (low + high) / 2
looking = Vector((0, -1.0, 0.16)).normalized()
distance = ((high.z - low.z) / 0.8 / 2) / math.tan(camera_data.angle_y / 2) + 0.1
bpy.context.window_manager.windows[0].scene = SOURCE
for frame in (APART_END + 6, LAST):
    lens.location = middle + looking * distance
    lens.rotation_euler = (middle - lens.location).to_track_quat("-Z", "Y").to_euler()
    lens.keyframe_insert("location", frame=frame)
    lens.keyframe_insert("rotation_euler", frame=frame)
print("stack middle", [round(v, 3) for v in middle], "distance", round(distance, 3))
print("explode scene built", len(scene.collection.all_objects))
