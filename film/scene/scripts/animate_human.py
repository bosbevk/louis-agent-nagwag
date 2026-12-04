"""Hand-keys the MPFB man: arms down at rest, a walk cycle for shots 2 and 5, and a look up at the unit in shot 3.
Each bone turns about an axis given in armature space, converted to the bone's own frame."""
import math

import bpy
from mathutils import Matrix, Quaternion, Vector

rig = bpy.data.objects["Human.rig"]
bones = rig.pose.bones
WORLD_X = Vector((1, 0, 0))
CYCLE = 24


def local(bone_name, rotation):
    rest = rig.data.bones[bone_name].matrix_local.to_quaternion()
    return rest.inverted() @ rotation @ rest


def hang(side):
    """Turns an upper arm from the A pose down to the body's side."""
    rest = rig.data.bones[f"upperarm01.{side}"].matrix_local.to_3x3()
    along = rest.col[1].normalized()
    down = Vector((0.12 if side == "L" else -0.12, 0.05, -1)).normalized()
    return along.rotation_difference(down)


HANG = {"L": hang("L"), "R": hang("R")}


def straighten(side):
    """Turns the forearm out of the A pose's bend to follow the upper arm, with a slight natural bend forward."""
    upper = rig.data.bones[f"upperarm01.{side}"].matrix_local.to_3x3().col[1].normalized()
    fore = rig.data.bones[f"lowerarm01.{side}"].matrix_local.to_3x3().col[1].normalized()
    target = (upper + Vector((0, -0.12, 0))).normalized()
    return fore.rotation_difference(target)


STRAIGHT = {"L": straighten("L"), "R": straighten("R")}


def set_bone(name, rotation):
    bone = bones[name]
    bone.rotation_mode = "QUATERNION"
    bone.rotation_quaternion = local(name, rotation)


def pose(walk_phase=None, look_up=0.0, look_side=0.0):
    swing = 0.0 if walk_phase is None else math.sin(walk_phase)
    lift = 0.0 if walk_phase is None else math.cos(walk_phase)
    for side, sign in (("L", 1), ("R", -1)):
        leg = math.radians(-24 * swing * sign)
        set_bone(f"upperleg01.{side}", Quaternion(WORLD_X, leg))
        knee = math.radians(4 + (34 * max(0.0, lift * sign) if walk_phase is not None else 0))
        set_bone(f"lowerleg01.{side}", Quaternion(WORLD_X, knee))
        arm = math.radians(16 * swing * sign)
        set_bone(f"upperarm01.{side}", Quaternion(WORLD_X, arm) @ HANG[side])
        set_bone(f"lowerarm01.{side}", STRAIGHT[side])
    set_bone("head", Quaternion(Vector((0, 0, 1)), look_side) @ Quaternion(WORLD_X, -look_up))
    set_bone("neck01", Quaternion(WORLD_X, -look_up * 0.5))


def key(frame):
    for name in ("upperleg01.L", "upperleg01.R", "lowerleg01.L", "lowerleg01.R", "upperarm01.L", "upperarm01.R",
                 "lowerarm01.L", "lowerarm01.R", "head", "neck01"):
        bones[name].keyframe_insert("rotation_quaternion", frame=frame)


def stand(frame, look_up=0.0, look_side=0.0):
    pose(None, look_up, look_side)
    key(frame)


def walk(first, last):
    for frame in range(first, last + 1, 3):
        pose(2 * math.pi * (frame - first) / CYCLE)
        key(frame)


if rig.animation_data and rig.animation_data.action:
    rig.animation_data.action = None
# Shot 1: standing at the gate.
stand(1)
stand(96)
# Shot 2: walks along the street, stops at the gate.
walk(101, 172)
stand(178)
stand(196)
# Shot 3: looks up at the unit.
stand(201)
stand(214)
stand(232, look_up=math.radians(24), look_side=math.radians(-12))
stand(272, look_up=math.radians(24), look_side=math.radians(-12))
# Shot 4: still looking up.
stand(301, look_up=math.radians(24), look_side=math.radians(-12))
stand(396, look_up=math.radians(24), look_side=math.radians(-12))
# Shot 5: in the beam, turns away and walks off.
stand(401, look_up=math.radians(20), look_side=math.radians(-12))
stand(430, look_up=math.radians(20), look_side=math.radians(-12))
stand(440)
walk(442, 496)
# Shot 6: gone.
stand(501)
stand(596)

figure = bpy.data.objects["Figure_StandIn"]
for curve in figure.animation_data.action.layers[0].strips[0].channelbags[0].fcurves if hasattr(figure.animation_data.action, "layers") else figure.animation_data.action.fcurves:
    if curve.data_path == "rotation_euler" and curve.array_index == 0:
        for point in curve.keyframe_points:
            point.co.y = 0.0
            point.handle_left.y = 0.0
            point.handle_right.y = 0.0
print("keyed the man")
