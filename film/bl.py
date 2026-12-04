# Renders the Nagwag housing in 3D: shot "print" (the body printing) or "asm" (the parts coming together).
# usage: python3 bl.py shot first last step outdir [width height samples]
import bpy, sys, math, time, numpy as np, trimesh
from mathutils import Vector
shot, f0, f1, step, out = sys.argv[1], int(sys.argv[2]), int(sys.argv[3]), int(sys.argv[4]), sys.argv[5]
RW, RH, SPP = (int(sys.argv[6]), int(sys.argv[7]), int(sys.argv[8])) if len(sys.argv) > 8 else (1280, 720, 24)
FPS = 24; S = 0.01
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.use_adaptive_sampling = True
sc.render.use_persistent_data = True; sc.cycles.max_bounces = 3; sc.cycles.diffuse_bounces = 2; sc.cycles.glossy_bounces = 2
sc.render.resolution_x, sc.render.resolution_y = RW, RH; sc.render.threads_mode = 'AUTO'
sc.render.image_settings.file_format = 'PNG'; sc.view_settings.view_transform = 'Filmic' if 'Filmic' in [i.identifier for i in type(sc.view_settings).bl_rna.properties['view_transform'].enum_items] else sc.view_settings.view_transform
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True
w.node_tree.nodes['Background'].inputs[0].default_value = (0.012, 0.018, 0.06, 1); w.node_tree.nodes['Background'].inputs[1].default_value = 1.0

def mat(name, col, rough=0.5, metal=0.0, emit=None, strength=0.0):
    m = bpy.data.materials.new(name); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = (*col, 1); b.inputs['Roughness'].default_value = rough; b.inputs['Metallic'].default_value = metal
    if emit: b.inputs['Emission Color'].default_value = (*emit, 1); b.inputs['Emission Strength'].default_value = strength
    return m
def hexc(h): h = h.lstrip('#'); return tuple((int(h[i:i+2], 16) / 255) ** 2.2 for i in (0, 2, 4))
CREAM = mat('cream', hexc('#f2efe6'), 0.45); PCB = mat('pcb', hexc('#1f7a48'), 0.5); DARK = mat('dark', hexc('#141826'), 0.35)
METAL = mat('metal', hexc('#b8bcc8'), 0.3, 1.0); AMBER = mat('amber', hexc('#ffb648'), 0.3, 0, hexc('#ffb648'), 6.0)
WHITE = mat('white', hexc('#fbfaf4'), 0.25); RED = mat('ir', hexc('#7a1f2e'), 0.2); BLUE = mat('blue', hexc('#2a3aa0'), 0.4)
GOLD = mat('gold', hexc('#c9a15a'), 0.35, 1.0); BRASS = mat('brass', hexc('#c9a040'), 0.25, 1.0)
FLOOR = mat('floor', hexc('#0e1433'), 0.35); GLOW = mat('glow', hexc('#ffb648'), 0.4, 0, hexc('#ff9a2a'), 14.0)
LENS = mat('lens', hexc('#05060c'), 0.05); EYE = mat('eye', hexc('#ffb648'), 0.3, 0, hexc('#ffb648'), 0.0)

def link(o): sc.collection.objects.link(o); return o
def from_tm(name, path, mapf, m):
    t = trimesh.load(path); v = np.array([mapf(*p) for p in t.vertices]); me = bpy.data.meshes.new(name)
    me.from_pydata(v.tolist(), [], t.faces.tolist()); me.update(); o = bpy.data.objects.new(name, me); o.data.materials.append(m); return link(o)
A = lambda x, y, z: ((x - 45) * S, z * S, y * S)            # assembled: front wall faces the camera, y is up
P = lambda x, y, z: ((x - 45) * S, (y - 35) * S, z * S)     # printing: front wall down on the bed
def prim(kind, name, size, at, m, mapf=A, rot=None, parent=None):
    if kind == 'box': bpy.ops.mesh.primitive_cube_add(size=1)
    elif kind == 'cyl': bpy.ops.mesh.primitive_cylinder_add(radius=0.5, depth=1, vertices=48)
    elif kind == 'sph': bpy.ops.mesh.primitive_uv_sphere_add(radius=0.5, segments=32, ring_count=16)
    elif kind == 'cone': bpy.ops.mesh.primitive_cone_add(radius1=0.5, radius2=0.1, depth=1, vertices=32)
    o = bpy.context.object; o.name = name
    dx, dy, dz = size; o.scale = (dx * S, dz * S, dy * S) if (mapf is A and not (kind == 'cyl' and rot)) else (dx * S, dy * S, dz * S)
    o.location = mapf(*at)
    if rot: o.rotation_euler = rot
    o.data.materials.append(m)
    if kind != 'box':
        for p in o.data.polygons: p.use_smooth = True
    if parent: 
        bpy.context.view_layer.update(); o.parent = parent; o.matrix_parent_inverse = parent.matrix_world.inverted()
    return o
def empty(name):
    e = bpy.data.objects.new(name, None); return link(e)
def light(name, loc, energy, col, size, target=(0, 0.25, 0.35)):
    l = bpy.data.lights.new(name, 'AREA'); l.energy = energy; l.color = col; l.size = size; o = link(bpy.data.objects.new(name, l)); o.location = loc
    d = Vector(target) - Vector(loc); o.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler(); return o
def camera(loc, target, lens=50):
    c = bpy.data.cameras.new('cam'); c.lens = lens; o = link(bpy.data.objects.new('cam', c)); sc.camera = o
    def aim(loc, target): o.location = loc; d = Vector(target) - Vector(loc); o.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
    aim(loc, target); return aim
def ease(u): u = max(0.0, min(1.0, u)); return u * u * (3 - 2 * u)
def eout(u): u = max(0.0, min(1.0, u)); return 1 - (1 - u) ** 3

if shot == 'asm':
    bpy.ops.mesh.primitive_plane_add(size=40, location=(0, 0, -0.22)); bpy.context.object.data.materials.append(FLOOR)
    bpy.ops.mesh.primitive_plane_add(size=40, location=(0, 4.0, 0), rotation=(math.pi / 2, 0, 0)); bpy.context.object.data.materials.append(FLOOR)
    back = from_tm('back', 'asm_back.stl', A, CREAM); body = from_tm('body', 'asm_body.stl', A, CREAM); shade = from_tm('shade', 'asm_shade.stl', A, CREAM)
    G = {}
    def grp(n): G[n] = empty(n); return G[n]
    g = grp('pi'); prim('box', 'pi_b', (65, 30, 1.5), (45, 35, 44.5), PCB, parent=g); prim('box', 'pi_c', (12, 12, 1.5), (38, 35, 43), DARK, parent=g)
    prim('box', 'pi_h', (51, 5, 2.5), (45, 47, 42.6), DARK, parent=g); prim('box', 'pi_u', (8, 6, 3), (62, 23, 42.3), METAL, parent=g); prim('box', 'pi_s', (12, 11, 1.5), (16, 35, 43), METAL, parent=g)
    g = grp('cam'); prim('box', 'cam_b', (25, 24, 1.2), (45, 50, 9), PCB, parent=g); prim('box', 'cam_h', (9, 9, 5), (45, 50, 6), DARK, parent=g)
    prim('cyl', 'cam_l', (7.5, 7.5, 5), (45, 50, 2.6), LENS, rot=(math.pi / 2, 0, 0), parent=g); prim('box', 'cam_r', (16, 1, 30), (45, 40, 26), GOLD, parent=g)
    g = grp('ir')
    for x in (28, 62): prim('cyl', f'ir{x}', (5, 5, 7), (x, 52, 6.5), RED, rot=(math.pi / 2, 0, 0), parent=g); prim('sph', f'irs{x}', (5, 5, 5), (x, 52, 3), RED, parent=g)
    g = grp('pir'); prim('box', 'pir_b', (32, 24, 1.5), (45, 20, 20), PCB, parent=g); prim('box', 'pir_k', (23, 23, 12), (45, 20, 13), WHITE, parent=g); prim('sph', 'pir_d', (23, 23, 23), (45, 20, 4), WHITE, parent=g)
    g = grp('spk'); prim('cyl', 'spk_m', (26, 26, 6), (15, 22, 8), DARK, rot=(math.pi / 2, 0, 0), parent=g); prim('cyl', 'spk_r', (28, 28, 2), (15, 22, 4.5), METAL, rot=(math.pi / 2, 0, 0), parent=g); prim('cyl', 'spk_g', (14, 14, 8), (15, 22, 13), METAL, rot=(math.pi / 2, 0, 0), parent=g)
    g = grp('led'); prim('box', 'hs_b', (22, 22, 3), (73, 21, 9), METAL, parent=g)
    for i in range(6): prim('box', f'hs_f{i}', (2, 22, 12), (63.5 + i * 3.8, 21, 16.5), METAL, parent=g)
    prim('box', 'led_c', (12, 12, 2), (73, 21, 6.5), AMBER, parent=g)
    g = grp('conv'); prim('box', 'cv_b', (22, 17, 1.5), (20, 52, 30), BLUE, parent=g); prim('cyl', 'cv_c', (8, 8, 8), (15, 52, 25), DARK, rot=(math.pi / 2, 0, 0), parent=g); prim('box', 'cv_l', (8, 8, 6), (26, 52, 26), DARK, parent=g)
    eye = prim('cyl', 'eye', (17, 17, 0.8), (45, 50, -0.3), EYE, rot=(math.pi / 2, 0, 0)); pup = prim('cyl', 'pup', (9, 9, 1.0), (45, 50, -0.6), LENS, rot=(math.pi / 2, 0, 0), parent=eye); eye.hide_render = True; pup.hide_render = True
    light('key', (-2.6, -3.0, 3.2), 900, (1.0, 0.86, 0.68), 2.5); light('rim', (3.0, 2.2, 2.4), 700, (0.55, 0.6, 1.0), 2.0); light('fill', (2.5, -3.5, 0.6), 120, (0.6, 0.65, 1.0), 4.0)
    aim = camera((0, 0, 0), (0, 0, 0), 52)
    order = ['back', 'pi', 'cam', 'ir', 'pir', 'spk', 'led', 'conv']
    objs = {'back': back, **G}; home = {k: Vector(o.location) for k, o in objs.items()}
    def setup(f):
        t = f / FPS
        for i, k in enumerate(order):
            u = eout((t - (0.6 + 1.55 * i)) / 0.85); o = objs[k]
            off = Vector((-0.6, -4.2, 1.6)) if k != 'back' else Vector((0, 3.5, 2.5))
            o.location = home[k] + off * (1 - u)
            sp = (1 - u) * 1.2
            o.rotation_euler = (sp * 0.6, sp * 0.4, sp)
        u = ease((t - 13.1) / 1.0); body.location = Vector((0, -3.2, 0.3)) * (1 - u); body.hide_render = t < 12.9
        u = eout((t - 14.2) / 0.8); shade.location = Vector((0, 0, 2.2)) * (1 - u); shade.hide_render = t < 14.1
        on = ease((t - 15.2) / 0.6); eye.hide_render = on <= 0; pup.hide_render = on <= 0; EYE.node_tree.nodes['Principled BSDF'].inputs['Emission Strength'].default_value = 10 * on
        a = math.radians(-36 + 24 * ease(t / 16.4)); r = 3.8
        aim((math.sin(a) * r + 0.55, -math.cos(a) * r, 1.25 - 0.45 * ease((t - 12.5) / 3.5)), (0.55, 0.25, 0.36))
else:
    bpy.ops.mesh.primitive_plane_add(size=40, location=(0, 0, -0.06)); bpy.context.object.data.materials.append(FLOOR)
    prim('box', 'bed', (150, 150, 4), (45, 35, -2), mat('bed', hexc('#1a1f3a'), 0.25, 0.6), mapf=P)
    for i in range(-7, 8):
        prim('box', f'gx{i}', (0.5, 150, 0.2), (45 + i * 10, 35, 0.05), mat(f'gl{i}', hexc('#3a4690'), 0.5, 0, hexc('#5a66c4'), 1.2) if i == -7 else bpy.data.materials['gl-7'], mapf=P)
        prim('box', f'gy{i}', (150, 0.5, 0.2), (45, 35 + i * 10, 0.05), bpy.data.materials['gl-7'], mapf=P)
    body = from_tm('body', 'asm_body.stl', P, CREAM); hot = from_tm('hot', 'asm_body.stl', P, GLOW)
    def cutter(name, target, op='INTERSECT'):
        bpy.ops.mesh.primitive_cube_add(size=1); c = bpy.context.object; c.name = name; c.scale = (3, 3, 1); c.hide_render = True; c.display_type = 'WIRE'
        m = target.modifiers.new('cut', 'BOOLEAN'); m.operation = op; m.object = c; m.solver = 'EXACT'; return c
    c1 = cutter('c1', body); c2 = cutter('c2', hot)
    head = empty('head'); prim('cone', 'noz', (6, 6, 7), (0, 0, 3.5), BRASS, mapf=P, rot=(math.pi, 0, 0), parent=head).location.x += 0.45
    bpy.data.objects['noz'].location = (0, 0, 0.035)
    prim('box', 'blk', (16, 14, 10), (45, 35, 12), METAL, mapf=P, parent=head); bpy.data.objects['blk'].location = (0, 0, 0.12)
    prim('box', 'fan', (26, 22, 26), (45, 35, 30), DARK, mapf=P, parent=head); bpy.data.objects['fan'].location = (0, 0, 0.30)
    bar = prim('box', 'bar', (260, 8, 8), (45, 35, 30), METAL, mapf=P)
    light('key', (-2.4, -2.8, 3.0), 700, (1.0, 0.88, 0.72), 2.5, (0, 0, 0.2)); light('rim', (2.6, 2.4, 2.0), 600, (0.5, 0.56, 1.0), 2.0, (0, 0, 0.2)); light('fill', (2.2, -3.0, 0.8), 80, (0.6, 0.65, 1.0), 4.0, (0, 0, 0.2))
    aim = camera((0, 0, 0), (0, 0, 0), 50)
    LAY = 0.012
    def setup(f):
        t = f / FPS; u = min(1.0, t / 7.4); h = 0.5 * (0.02 + 0.98 * u ** 0.9)
        c1.location = (0, 0, h - LAY - 0.5); c2.scale = (3, 3, LAY); c2.location = (0, 0, h - LAY / 2)
        done = ease((t - 7.4) / 0.5); GLOW.node_tree.nodes['Principled BSDF'].inputs['Emission Strength'].default_value = 14 * (1 - done)
        if done >= 1: c1.location = (0, 0, 0.5); hot.hide_render = True
        # the nozzle runs round the wall it is laying
        per = (t * 1.6) % 1.0; W2, H2 = 0.45 - 0.0125, 0.35 - 0.0125; seg = per * 4; k = int(seg); v = seg - k
        pts = [(-W2, -H2), (W2, -H2), (W2, H2), (-W2, H2), (-W2, -H2)]; x = pts[k][0] + (pts[k + 1][0] - pts[k][0]) * v; y = pts[k][1] + (pts[k + 1][1] - pts[k][1]) * v
        lift = 0.9 * ease((t - 7.4) / 0.9)
        head.location = (x, y, h + lift); bar.location = (0, y, h + 0.30 + lift)
        a = math.radians(-40 + 28 * ease(t / 8.6)); r = 3.3 - 0.4 * ease(t / 8.6)
        aim((math.sin(a) * r, -math.cos(a) * r, 1.9 - 0.3 * ease(t / 8.6)), (0, 0, 0.22))
for f in range(f0, f1 + 1, step):
    t0 = time.time(); setup(f); sc.render.filepath = f'{out}/{f:04d}.png'; bpy.ops.render.render(write_still=True); print('frame', f, round(time.time() - t0, 1), 's', flush=True)
