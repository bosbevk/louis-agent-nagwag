"""Shot 7, frames 601 to 696: the man climbs over the gate into the yard. As he crosses the top the halo and the rim
lights go red and the spotlight snaps onto him, and the scene goes darker for this shot only, with a thin haze so the
beam shows as a cone. Keys only frames from 600 on, so shots 1 to 6 are unchanged."""
import math

import bpy
from mathutils import Matrix, Quaternion, Vector

scene = bpy.context.scene
rig = bpy.data.objects["Human.rig"]
bones = rig.pose.bones
figure = bpy.data.objects["Figure_StandIn"]
X = Vector((1, 0, 0))
Y = Vector((0, 1, 0))
Z = Vector((0, 0, 1))
FIRST, LAST = 601, 696


def local(name, rotation):
    rest = rig.data.bones[name].matrix_local.to_quaternion()
    return rest.inverted() @ rotation @ rest


def hang(side):
    """The upper arm from the A pose down, close to the body's side."""
    along = rig.data.bones[f"upperarm01.{side}"].matrix_local.to_3x3().col[1].normalized()
    down = Vector((0.05 if side == "L" else -0.05, 0.02, -1)).normalized()
    return along.rotation_difference(down)


def straighten(side):
    upper = rig.data.bones[f"upperarm01.{side}"].matrix_local.to_3x3().col[1].normalized()
    fore = rig.data.bones[f"lowerarm01.{side}"].matrix_local.to_3x3().col[1].normalized()
    return fore.rotation_difference((upper + Vector((0, -0.08, 0))).normalized())


HANG = {"L": hang("L"), "R": hang("R")}
STRAIGHT = {"L": straighten("L"), "R": straighten("R")}
POSED = ["upperleg01.L", "upperleg01.R", "lowerleg01.L", "lowerleg01.R", "upperarm01.L", "upperarm01.R",
         "lowerarm01.L", "lowerarm01.R", "spine01", "spine03", "head", "neck01"]


def put(name, rotation):
    bones[name].rotation_mode = "QUATERNION"
    bones[name].rotation_quaternion = local(name, rotation)


def pose(frame, at, lean=0, arms=(0, 0), elbows=(0, 0), thighs=(0, 0), knees=(4, 4), spread=(0, 0), look=(0, 0)):
    """One key of the climb. Angles in degrees: a positive arm or thigh angle lifts it forward, a knee bends back,
    lean tips the chest forward, spread swings a leg out to its side, look is up and towards his left."""
    figure.location = at
    figure.rotation_euler = (0, 0, 0)
    figure.keyframe_insert("location", frame=frame)
    figure.keyframe_insert("rotation_euler", frame=frame)
    for index, (side, sign) in enumerate((("L", 1), ("R", -1))):
        put(f"upperarm01.{side}", Quaternion(X, math.radians(-arms[index])) @ HANG[side])
        put(f"lowerarm01.{side}", Quaternion(X, math.radians(-elbows[index])) @ STRAIGHT[side])
        put(f"upperleg01.{side}", Quaternion(Y, math.radians(spread[index] * sign)) @ Quaternion(X, math.radians(-thighs[index])))
        put(f"lowerleg01.{side}", Quaternion(X, math.radians(knees[index])))
    put("spine01", Quaternion(X, math.radians(lean * 0.5)))
    put("spine03", Quaternion(X, math.radians(lean * 0.5)))
    put("head", Quaternion(Z, math.radians(look[1])) @ Quaternion(X, math.radians(-look[0])))
    put("neck01", Quaternion(X, math.radians(-look[0] * 0.5)))
    for name in POSED:
        bones[name].keyframe_insert("rotation_quaternion", frame=frame)


# The climb: hands on the top rail, a foot on the middle rail, the right leg over, the left leg over, the drop.
pose(601, (0.35, 0.58, 0.04), lean=5, arms=(112, 118), elbows=(35, 30))
pose(608, (0.35, 0.56, 0.0), lean=8, arms=(118, 122), elbows=(40, 38), thighs=(0, 70), knees=(10, 95))
pose(618, (0.35, 0.50, 0.52), lean=16, arms=(70, 74), elbows=(70, 66), thighs=(5, 15), knees=(35, 20))
pose(630, (0.35, 0.40, 0.90), lean=30, arms=(30, 34), elbows=(15, 12), thighs=(0, 100), knees=(15, 85), spread=(0, 25))
pose(640, (0.35, 0.28, 1.10), lean=26, arms=(14, 18), elbows=(8, 8), thighs=(60, 75), knees=(80, 90), spread=(10, 15))
pose(650, (0.35, 0.05, 0.98), lean=18, arms=(38, 42), elbows=(20, 18), thighs=(35, 30), knees=(60, 55))
pose(658, (0.35, -0.28, 0.40), lean=10, arms=(55, 60), elbows=(20, 18), thighs=(15, 18), knees=(25, 28))
pose(663, (0.35, -0.45, -0.22), lean=35, arms=(35, 38), elbows=(30, 30), thighs=(82, 80), knees=(112, 110))
pose(672, (0.35, -0.45, -0.18), lean=30, arms=(25, 28), elbows=(25, 25), thighs=(78, 76), knees=(105, 104), look=(25, 30))
pose(684, (0.35, -0.47, 0.04), lean=2, look=(22, 35))
pose(LAST, (0.35, -0.47, 0.04), lean=2, look=(22, 35))

# The camera: inside the yard, low and wide, the man on the gate and the unit on the pillar both large.
camera = bpy.data.objects.get("Cam_Climb")
if camera is None:
    camera = bpy.data.objects.new("Cam_Climb", bpy.data.cameras.new("Cam_Climb"))
    bpy.data.collections["Cameras"].objects.link(camera)
camera.location = (-0.75, -3.1, 0.45)
target = Vector((0.95, 0.15, 1.55))
camera.rotation_euler = (target - camera.location).to_track_quat("-Z", "Y").to_euler()
camera.data.lens = 18
marker = scene.timeline_markers.get("shot7") or scene.timeline_markers.new("shot7", frame=FIRST)
marker.frame = FIRST
marker.camera = camera
scene.frame_end = LAST

# The unit: amber while he climbs, red as his body crosses the top.
AMBER, RED = (1.0, 0.45, 0.08, 1), (1.0, 0.02, 0.01, 1)
for material_name, base in (("NW_Halo", 0.45), ("NW_Segments", 0.3)):
    bsdf = next(n for n in bpy.data.materials[material_name].node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    for frame, colour, strength in ((600, AMBER, base), (633, AMBER, base), (637, RED, base * 1.5), (LAST, RED, base * 1.5)):
        bsdf.inputs["Emission Color"].default_value = colour
        bsdf.inputs["Emission Strength"].default_value = strength
        bsdf.inputs["Emission Color"].keyframe_insert("default_value", frame=frame)
        bsdf.inputs["Emission Strength"].keyframe_insert("default_value", frame=frame)

# The spotlight: looking ahead, then it snaps onto him and follows him down.
pivot = bpy.data.objects["SP_BallPivot"]
beam = bpy.data.objects["SP_Beam"]
glow = next(n for n in bpy.data.materials["SP_LensGlow"].node_tree.nodes if n.type == "BSDF_PRINCIPLED")
parent_rotation = pivot.parent.matrix_world.to_quaternion()
beam_axis = beam.matrix_local.to_quaternion() @ Vector((0, 0, -1))


def aim(point):
    wanted = parent_rotation.inverted() @ (Vector(point) - pivot.matrix_world.translation).normalized()
    return beam_axis.rotation_difference(wanted)


AHEAD = Quaternion((0, -1, 0, 0))
pivot.rotation_mode = "QUATERNION"
for frame, rotation, energy in ((600, AHEAD, 0), (633, AHEAD, 0), (637, aim((0.35, 0.3, 2.2)), 260),
                                (650, aim((0.35, 0.05, 2.0)), 260), (660, aim((0.35, -0.3, 1.3)), 260),
                                (666, aim((0.35, -0.45, 0.9)), 260), (684, aim((0.35, -0.47, 1.4)), 260),
                                (LAST, aim((0.35, -0.47, 1.4)), 260)):
    pivot.rotation_quaternion = rotation
    pivot.keyframe_insert("rotation_quaternion", frame=frame)
    beam.data.energy = energy
    beam.data.keyframe_insert("energy", frame=frame)
    glow.inputs["Emission Strength"].default_value = 6.0 if energy else 0.0
    glow.inputs["Emission Strength"].keyframe_insert("default_value", frame=frame)

# Night for this shot only: darker sky and lamps, keyed constant so the earlier shots keep their light.
background = scene.world.node_tree.nodes["Background"]
moon = bpy.data.objects["Moon"].data
lamp = bpy.data.objects["StreetLamp"].data
for frame, sky, moonlight, lamplight in ((1, 0.11, 0.2, 900), (FIRST, 0.035, 0.06, 260)):
    background.inputs["Strength"].default_value = sky
    background.inputs["Strength"].keyframe_insert("default_value", frame=frame)
    moon.energy = moonlight
    moon.keyframe_insert("energy", frame=frame)
    lamp.energy = lamplight
    lamp.keyframe_insert("energy", frame=frame)

# A thin haze in the air in front of the pillar, so the beam reads as a cone. Rendered in shot 7 only.
haze = bpy.data.objects.get("Haze")
if haze is None:
    import bmesh

    box = bmesh.new()
    bmesh.ops.create_cube(box, size=1.0)
    cube = bpy.data.meshes.new("Haze")
    box.to_mesh(cube)
    box.free()
    haze = bpy.data.objects.new("Haze", cube)
    bpy.data.collections["Nagwag"].objects.link(haze)
haze.location = (0.9, -0.6, 1.5)
haze.scale = (4.0, 3.2, 3.0)
material = bpy.data.materials.get("NW_Haze") or bpy.data.materials.new("NW_Haze")
material.use_nodes = True
nodes = material.node_tree.nodes
for node in list(nodes):
    if node.type != "OUTPUT_MATERIAL":
        nodes.remove(node)
volume = nodes.new("ShaderNodeVolumePrincipled")
volume.inputs["Density"].default_value = 0.012
output = next(n for n in nodes if n.type == "OUTPUT_MATERIAL")
material.node_tree.links.new(volume.outputs[0], output.inputs["Volume"])
haze.data.materials.clear()
haze.data.materials.append(material)
haze.display_type = "BOUNDS"
for frame, hidden in ((1, True), (FIRST, False)):
    haze.hide_render = hidden
    haze.keyframe_insert("hide_render", frame=frame)

# Everything keyed for the night and the haze switches at once, not by easing.
for datablock in (scene.world.node_tree, moon, lamp, haze):
    action = datablock.animation_data.action
    for layer in action.layers:
        for strip in layer.strips:
            for bag in strip.channelbags:
                for curve in bag.fcurves:
                    for point in curve.keyframe_points:
                        point.interpolation = "CONSTANT"
scene.frame_set(640)
print("shot 7 keyed")
