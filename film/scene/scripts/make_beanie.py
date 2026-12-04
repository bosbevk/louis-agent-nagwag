"""Makes a dark knit beanie for the MPFB man, since none of the MakeHuman packs has one: a dome over his short hair
with a turned-up cuff, tilted so it sits low at the back, parented to the rig's head bone. Run with the rig in rest pose."""
import math

import bmesh
import bpy
from mathutils import Matrix, Vector

CENTRE = Vector((0.337, 1.643, 1.778))
AXES = Vector((0.12, 0.145, 0.17))
TILT = math.radians(-15)
CUFF = 0.035
SNUG = 0.011
LOOSE = 0.012

for old in [o for o in bpy.data.objects if o.name.startswith("Human.beanie")]:
    bpy.data.objects.remove(old)

mesh = bpy.data.meshes.new("Human.beanie")
bm = bmesh.new()
bmesh.ops.create_uvsphere(bm, u_segments=48, v_segments=32, radius=1.0)
bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.z < -0.02], context="VERTS")
for v in bm.verts:
    z = max(v.co.z, 0.0)
    v.co = Vector((v.co.x * AXES.x, v.co.y * AXES.y, z * AXES.z))
bmesh.ops.rotate(bm, verts=bm.verts, cent=Vector(), matrix=Matrix.Rotation(TILT, 3, "X"))
bmesh.ops.translate(bm, verts=bm.verts, vec=CENTRE)
bm.to_mesh(mesh)
bm.free()
for poly in mesh.polygons:
    poly.use_smooth = True

beanie =bpy.data.objects.new("Human.beanie", mesh)
bpy.data.collections["Human"].objects.link(beanie)

# Hug the skull: wrap the dome onto the body just outside the hair, then loosen the crown and thicken the cuff.
wrap = beanie.modifiers.new("Wrap", "SHRINKWRAP")
wrap.target = bpy.data.objects["Human"]
wrap.wrap_method = "NEAREST_SURFACEPOINT"
wrap.wrap_mode = "OUTSIDE_SURFACE"
wrap.offset = SNUG
bpy.context.view_layer.update()
depsgraph = bpy.context.evaluated_depsgraph_get()
wrapped = bpy.data.meshes.new_from_object(beanie.evaluated_get(depsgraph))
beanie.modifiers.remove(wrap)
beanie.data = wrapped
bpy.data.meshes.remove(mesh)
mesh = wrapped
mesh.name = "Human.beanie"
low = min(v.co.z for v in mesh.vertices)
high = max(v.co.z for v in mesh.vertices)
for v in mesh.vertices:
    rise = (v.co.z - low) / (high - low)
    outward = (v.co - CENTRE)
    outward.z *= 0.3
    outward.normalize()
    extra = LOOSE * rise * rise + (0.004 if rise < 0.18 else 0.0)
    v.co += outward * extra

# Keep the knit outside the hair: cast in from outside and move any point that sits under the hair's outer surface.
from mathutils.bvhtree import BVHTree

hair = bpy.data.objects["Human.short02"].evaluated_get(depsgraph)
hair_mesh = hair.to_mesh()
hair_tree = BVHTree.FromPolygons([hair.matrix_world @ v.co for v in hair_mesh.vertices],
                                 [tuple(p.vertices) for p in hair_mesh.polygons])
hair.to_mesh_clear()
for v in mesh.vertices:
    direction = (v.co - CENTRE).normalized()
    hit, _, _, _ = hair_tree.ray_cast(CENTRE + direction * 0.4, -direction, 0.4)
    if hit is None:
        continue
    needed = (hit - CENTRE).length + 0.004
    if (v.co - CENTRE).length < needed:
        v.co = CENTRE + direction * needed
for poly in mesh.polygons:
    poly.use_smooth = True
beanie.modifiers.new("Thickness", "SOLIDIFY").thickness = 0.006
beanie.modifiers.new("Smooth", "SUBSURF").levels = 1
beanie.modifiers["Smooth"].render_levels = 2

material = bpy.data.materials.get("NW_BeanieKnit") or bpy.data.materials.new("NW_BeanieKnit")
material.use_nodes = True
nodes = material.node_tree.nodes
bsdf = next(n for n in nodes if n.type == "BSDF_PRINCIPLED")
bsdf.inputs["Base Color"].default_value = (0.025, 0.025, 0.028, 1)
bsdf.inputs["Roughness"].default_value = 0.95
wave = nodes.get("Rib") or nodes.new("ShaderNodeTexWave")
wave.name = "Rib"
wave.wave_type = "BANDS"
wave.bands_direction = "X"
wave.inputs["Scale"].default_value = 60.0
bump = nodes.get("RibBump") or nodes.new("ShaderNodeBump")
bump.name = "RibBump"
bump.inputs["Strength"].default_value = 0.35
material.node_tree.links.new(wave.outputs["Fac"], bump.inputs["Height"])
material.node_tree.links.new(bump.outputs["Normal"], bsdf.inputs["Normal"])
beanie.data.materials.append(material)

rig = bpy.data.objects["Human.rig"]
bpy.context.view_layer.update()
world = beanie.matrix_world.copy()
beanie.parent = rig
beanie.parent_type = "BONE"
beanie.parent_bone = "head"
bpy.context.view_layer.update()
beanie.matrix_world = world
print("beanie made", len(mesh.vertices))
