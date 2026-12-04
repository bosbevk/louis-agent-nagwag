# Renders the film's scenes as 3D stills: the yard at night, the door by day, the unit close up,
# each from the viewer's side and from the unit's own camera (the feed).
# usage: python3 yard.py outdir width height samples name [name ...]
import bpy, sys, math, numpy as np, trimesh, time
from mathutils import Vector
out, RW, RH, SPP = sys.argv[1], int(sys.argv[2]), int(sys.argv[3]), int(sys.argv[4]); names = sys.argv[5:]
def hexc(h): h = h.lstrip('#'); return tuple((int(h[i:i+2], 16) / 255) ** 2.2 for i in (0, 2, 4))

def fresh():
    bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
    sc.render.engine = 'CYCLES'; sc.cycles.samples = SPP; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4
    sc.render.resolution_x, sc.render.resolution_y = RW, RH; sc.render.image_settings.file_format = 'PNG'
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; return sc
def world(sc, col, strength): b = sc.world.node_tree.nodes['Background']; b.inputs[0].default_value = (*col, 1); b.inputs[1].default_value = strength
def mat(name, col, rough=0.6, metal=0.0, emit=None, strength=0.0, bump=0.0, scale=40.0):
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = (*col, 1); b.inputs['Roughness'].default_value = rough; b.inputs['Metallic'].default_value = metal
    if emit: b.inputs['Emission Color'].default_value = (*emit, 1); b.inputs['Emission Strength'].default_value = strength
    if bump:
        n = nt.nodes.new('ShaderNodeTexNoise'); n.inputs['Scale'].default_value = scale; n.inputs['Detail'].default_value = 8
        bp = nt.nodes.new('ShaderNodeBump'); bp.inputs['Strength'].default_value = bump; nt.links.new(n.outputs['Fac'], bp.inputs['Height']); nt.links.new(bp.outputs['Normal'], b.inputs['Normal'])
        mix = nt.nodes.new('ShaderNodeMixRGB'); mix.blend_type = 'MULTIPLY'; mix.inputs[0].default_value = 0.35; mix.inputs[1].default_value = (*col, 1)
        nt.links.new(n.outputs['Fac'], mix.inputs[2]); nt.links.new(mix.outputs[0], b.inputs['Base Color'])
    return m
def box(name, size, at, m, rot=None):
    bpy.ops.mesh.primitive_cube_add(size=1, location=at); o = bpy.context.object; o.name = name; o.scale = size
    if rot: o.rotation_euler = rot
    o.data.materials.append(m); return o
def cyl(name, r, h, at, m, rot=None, v=24):
    bpy.ops.mesh.primitive_cylinder_add(radius=r, depth=h, vertices=v, location=at); o = bpy.context.object; o.name = name
    if rot: o.rotation_euler = rot
    o.data.materials.append(m)
    for p in o.data.polygons: p.use_smooth = True
    return o
def sph(name, r, at, m, scale=(1, 1, 1)):
    bpy.ops.mesh.primitive_uv_sphere_add(radius=r, location=at, segments=32, ring_count=16); o = bpy.context.object; o.name = name; o.scale = scale; o.data.materials.append(m)
    for p in o.data.polygons: p.use_smooth = True
    return o
def aim(o, target): d = Vector(target) - o.location; o.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
def cam(sc, loc, target, lens=35):
    c = bpy.data.cameras.new('cam'); c.lens = lens; o = bpy.data.objects.new('cam', c); sc.collection.objects.link(o); o.location = loc; aim(o, target); sc.camera = o; return o
def lamp(sc, kind, name, loc, energy, col, target=None, size=0.5, spot=None, blend=0.3):
    l = bpy.data.lights.new(name, kind); l.energy = energy; l.color = col
    if kind == 'AREA': l.size = size
    if kind == 'SPOT': l.spot_size = spot; l.spot_blend = blend; l.shadow_soft_size = 0.03
    if kind == 'POINT': l.shadow_soft_size = size
    o = bpy.data.objects.new(name, l); sc.collection.objects.link(o); o.location = loc
    if target: aim(o, target)
    return o
def skin(name, pts, edges, m, at=(0, 0, 0), rz=0.0, sub=2):
    me = bpy.data.meshes.new(name); me.from_pydata([p[:3] for p in pts], edges, []); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o)
    o.modifiers.new('skin', 'SKIN'); o.modifiers.new('sub', 'SUBSURF').levels = sub; o.modifiers['sub'].render_levels = sub
    for i, p in enumerate(pts): me.skin_vertices[0].data[i].radius = (p[3], p[3])
    me.skin_vertices[0].data[0].use_root = True
    o.data.materials.append(m); o.location = at; o.rotation_euler = (0, 0, rz)
    for p in me.polygons: p.use_smooth = True
    return o
def person(name, at, rz, cloth, carry=False):
    # a figure in a hooded top, built as a skeleton with thickness
    pts = [(0, 0, .98, .13), (0, 0, 1.22, .15), (0, 0, 1.42, .16), (0, 0, 1.56, .07), (0, 0, 1.70, .12),
           (-.21, 0, 1.44, .075), (-.27, 0, 1.15, .06), (-.26, -.06 if not carry else -.30, .90 if not carry else 1.12, .05),
           (.21, 0, 1.44, .075), (.27, 0, 1.15, .06), (.26, -.06 if not carry else -.30, .90 if not carry else 1.12, .05),
           (-.11, 0, .90, .10), (-.12, -.02, .50, .075), (-.12, 0, .09, .06), (-.12, -.16, .05, .05),
           (.11, 0, .90, .10), (.12, -.02, .50, .075), (.12, 0, .09, .06), (.12, -.16, .05, .05)]
    edges = [(0, 1), (1, 2), (2, 3), (3, 4), (2, 5), (5, 6), (6, 7), (2, 8), (8, 9), (9, 10), (0, 11), (11, 12), (12, 13), (13, 14), (0, 15), (15, 16), (16, 17), (17, 18)]
    o = skin(name, pts, edges, cloth, at, rz)
    hood = sph(name + '_hood', .155, (0, .02, 1.70), cloth, (1, 1.05, 1.08)); hood.parent = o
    return o
def cat(name, at, rz, m):
    pts = [(0, 0, .26, .075), (0, -.18, .27, .08), (0, -.34, .29, .06), (0, -.43, .33, .065),
           (0, .16, .27, .07), (0, .30, .32, .025), (0, .40, .44, .02), (0, .42, .56, .018),
           (-.05, -.30, .14, .028), (-.05, -.31, .02, .022), (.05, -.30, .14, .028), (.05, -.31, .02, .022),
           (-.05, .12, .14, .03), (-.05, .13, .02, .022), (.05, .12, .14, .03), (.05, .13, .02, .022)]
    edges = [(0, 1), (1, 2), (2, 3), (0, 4), (4, 5), (5, 6), (6, 7), (2, 8), (8, 9), (2, 10), (10, 11), (4, 12), (12, 13), (4, 14), (14, 15)]
    o = skin(name, pts, edges, m, at, rz)
    for sx in (-1, 1):
        bpy.ops.mesh.primitive_cone_add(radius1=.03, radius2=0, depth=.07, location=(sx * .035, -.44, .42)); e = bpy.context.object; e.data.materials.append(m); e.parent = o
    return o
def unit(sc, at, scale, face, eye_on=True, lamp_on=False):
    # the real housing: body, back plate and shade, with the lens, the sensor dome, and the eye. 'face' is the way it looks.
    S = 0.001 * scale
    cream = mat('u_cream', hexc('#f2efe6'), 0.45); lens = mat('u_lens', hexc('#05060c'), 0.05); white = mat('u_white', hexc('#fbfaf4'), 0.25)
    eye = mat('u_eye', hexc('#ffb648'), 0.3, 0, hexc('#ffb648'), 12.0 if eye_on else 0.0)
    led = mat('u_led', hexc('#fff3d0'), 0.3, 0, hexc('#fff3d0'), 60.0 if lamp_on else 0.0)
    root = bpy.data.objects.new('unit', None); sc.collection.objects.link(root)
    for n in ('body', 'back', 'shade'):
        t = trimesh.load(f'asm_{n}.stl'); v = np.array([((p[0] - 45) * S, p[2] * S, (p[1] - 35) * S) for p in t.vertices]); me = bpy.data.meshes.new(n)
        me.from_pydata(v.tolist(), [], t.faces.tolist()); me.update(); o = bpy.data.objects.new('u_' + n, me); o.data.materials.append(cream); sc.collection.objects.link(o); o.parent = root
    def c(nm, d, h, x, y, z, m):
        o = cyl(nm, d / 2 * S, h * S, ((x - 45) * S, z * S, (y - 35) * S), m, rot=(math.pi / 2, 0, 0), v=48); o.parent = root; return o
    c('u_ring', 19, 1.0, 45, 50, -0.4, eye); c('u_pup', 10, 1.4, 45, 50, -0.8, lens)
    d = sph('u_dome', 11.5 * S, (0, 4 * S, (20 - 35) * S), white); d.parent = root
    c('u_led', 12, 1.0, 73, 21, -0.4, led); c('u_spk', 14, 0.6, 15, 22, -0.2, mat('u_spk', hexc('#3a3d4a'), 0.6))
    root.location = at; fx, fy = face; root.rotation_euler = (0, 0, math.atan2(-fx, fy) + math.pi)   # model front is -Y
    return root

def yard(sc, man=False, lit=False, cat_on=False, feed=False):
    world(sc, (0.010, 0.016, 0.05), 0.55 if not feed else 0.15)
    paving = mat('paving', hexc('#4a4d57'), 0.85, bump=0.25, scale=14); plaster = mat('plaster', hexc('#b9b2a2'), 0.9, bump=0.12, scale=60)
    steel = mat('steel', hexc('#15171c'), 0.45, 0.8); grass = mat('grass', hexc('#16301a'), 1.0, bump=0.6, scale=220); road = mat('road', hexc('#1c1d22'), 0.8, bump=0.2, scale=30)
    dark = mat('dark', hexc('#07080c'), 0.9); hoodie = mat('hoodie', hexc('#2b2d33'), 0.95); fur = mat('fur', hexc('#1a1714'), 0.9)
    box('ground', (40, 40, .2), (0, 0, -.1), grass); box('drive', (3.6, 16, .02), (1.2, 2, .01), paving); box('street', (40, 6, .02), (0, 12, .012), road)
    box('housewall', (.3, 9, 3.4), (-2.6, -1.5, 1.7), plaster)
    for x0, x1 in ((-12, -0.8), (3.2, 12)): box(f'wall{x0}', (x1 - x0, .25, 1.9), ((x0 + x1) / 2, 7, .95), plaster); box(f'cap{x0}', (x1 - x0, .33, .08), ((x0 + x1) / 2, 7, 1.94), plaster)
    for x in (-0.8, 3.2): box(f'pil{x}', (.5, .5, 2.2), (x, 7, 1.1), plaster); box(f'pilcap{x}', (.62, .62, .1), (x, 7, 2.25), plaster)
    for i in range(22): cyl(f'bar{i}', .018, 1.75, (-0.47 + i * 0.159, 7, .93), steel, v=12)
    for z in (.18, 1.7): box(f'rail{z}', (3.5, .05, .05), (1.2, 7, z), steel)
    for i, (x, y, h) in enumerate(((-7, 16, 5), (6, 17, 6), (11, 15, 4.5), (-12, 18, 7))): box(f'house{i}', (5, 5, h), (x, y, h / 2), dark)
    for i, (x, y) in enumerate(((-3.5, 13.5), (8.5, 13), (2, 19))): sph(f'tree{i}', 2.2, (x, y, 3.6), dark, (1, 1, 1.3)); cyl(f'trunk{i}', .2, 2.5, (x, y, 1.25), dark)
    cyl('pole', .06, 5, (5.2, 10.2, 2.5), steel); sph('bulb', .14, (5.2, 9.8, 4.9), mat('bulb', (1, .7, .35), 0.3, 0, (1, .62, .28), 40))
    lamp(sc, 'POINT', 'street', (5.2, 9.8, 4.75), 900, (1, .62, .28), size=.15)
    s = lamp(sc, 'SUN', 'moon', (0, 0, 10), 0.10, (.55, .65, 1.0)); s.rotation_euler = (math.radians(50), 0, math.radians(150))
    sph('moondisc', 2.2, (30, 80, 34), mat('moonm', (1, 1, .9), 0.5, 0, (.95, .93, .85), 3.5))
    upos = (-2.44, -0.6, 2.35); target = (1.2, 6.2, .9)
    u = unit(sc, upos, 2.6, (1, 0), eye_on=True, lamp_on=lit)
    d = Vector(target) - Vector(upos); u.rotation_euler = (math.radians(-12), 0, math.atan2(-d.x, d.y) + math.pi) if False else u.rotation_euler
    if lit: lamp(sc, 'SPOT', 'unitlamp', (-2.25, -0.55, 2.3), 5200, (1, .93, .78), target=target, spot=math.radians(46))
    if man: person('man', (1.5, 5.9, 0.02), math.radians(200), hoodie)
    if cat_on: cat('cat', (0.9, 3.6, 0.01), math.radians(75), fur)
    if feed:
        lamp(sc, 'SPOT', 'ir', (-2.2, -0.5, 2.35), 2600 if not lit else 0, (1, 1, 1), target=target, spot=math.radians(95), blend=0.6)
        cam(sc, (-2.2, -0.5, 2.3), (1.3, 6.0, 0.7), lens=17)
    else:
        cam(sc, (2.4, -5.2, 1.65), (-0.3, 3.0, 1.55), lens=30)

def door(sc, courier=False, parcel=False, feed=False):
    world(sc, (0.55, 0.7, 1.0), 1.0)
    plaster = mat('plaster', hexc('#e3d8c2'), 0.9, bump=0.1, scale=60); wood = mat('wood', hexc('#6b3f23'), 0.5, bump=0.15, scale=8); frame = mat('frame', hexc('#f2efe6'), 0.5)
    tile = mat('tile', hexc('#9a6a4f'), 0.6, bump=0.1, scale=6); brass = mat('brass', hexc('#c9a040'), 0.25, 1.0); shirt = mat('shirt', hexc('#1f4f9a'), 0.9); card = mat('card', hexc('#b98952'), 0.8)
    box('floor', (30, 30, .2), (0, 0, -.1), tile); box('wall', (14, .3, 5), (0, 0, 2.5), plaster)
    box('door', (.95, .06, 2.1), (0, -.14, 1.05), wood); box('fl', (.1, .14, 2.2), (-.53, -.17, 1.1), frame); box('fr', (.1, .14, 2.2), (.53, -.17, 1.1), frame); box('ft', (1.16, .14, .1), (0, -.17, 2.2), frame)
    for z in (.55, 1.5): box(f'pan{z}', (.7, .02, .75), (0, -.18, z), wood)
    sph('knob', .035, (.36, -.22, 1.02), brass); box('step', (1.8, .9, .12), (0, -.6, .06), tile); box('mat', (.9, .5, .015), (0, -.55, .13), mat('matm', hexc('#3a2f28'), 1.0, bump=.5, scale=200))
    box('win', (1.2, .05, 1.2), (2.6, -.14, 1.6), mat('glass', hexc('#22324a'), 0.05, 0.3)); box('winf', (1.34, .04, 1.34), (2.6, -.12, 1.6), frame)
    cyl('pot', .22, .4, (-1.5, -.5, .2), tile); sph('bush', .38, (-1.5, -.5, .72), mat('leaf', hexc('#2e5a2a'), 0.9, bump=.6, scale=90))
    s = lamp(sc, 'SUN', 'sun', (0, 0, 10), 3.2, (1, .95, .86)); s.rotation_euler = (math.radians(52), 0, math.radians(-38)); s.data.angle = math.radians(2)
    unit(sc, (-1.05, -.16, 1.85), 2.0, (0, -1), eye_on=True)
    if courier:
        p = person('courier', (.45, -1.25, 0.12), math.radians(165), shirt, carry=True); box('cap', (.2, .24, .07), (.45 - .01, -1.25 + .03, 0.12 + 1.82), mat('capm', hexc('#16305e'), .8))
        box('parcel_h', (.36, .28, .26), (.45 + .08, -1.25 + .29, 0.12 + 1.12), card, rot=(0, 0, math.radians(165)))
    if parcel: box('parcel_f', (.36, .28, .26), (.25, -.62, .25), card, rot=(0, 0, math.radians(12)))
    if feed: cam(sc, (-1.05, -.3, 1.85), (.35, -1.6, 1.0), lens=17)
    else: cam(sc, (1.9, -4.4, 1.55), (-.25, 0, 1.3), lens=38)

def hero(sc, eye_on):
    world(sc, (0.010, 0.016, 0.05), 0.6)
    brick = mat('brick', hexc('#3a3f58'), 0.9, bump=0.25, scale=30); box('wall', (8, .3, 6), (0, .15, 2), brick)
    unit(sc, (0, -.004, 1.6), 1.0, (0, -1), eye_on=eye_on)
    lamp(sc, 'AREA', 'key', (-.5, -.7, 2.0), 6, (.6, .68, 1.0), target=(0, 0, 1.6), size=.6); lamp(sc, 'AREA', 'rim', (.5, -.25, 1.75), 2.5, (1, .8, .55), target=(0, 0, 1.6), size=.3)
    cam(sc, (.16, -.42, 1.57), (0, 0, 1.6), lens=50)

SHOTS = {
 'yard_dark': lambda sc: yard(sc), 'yard_man': lambda sc: yard(sc, man=True), 'yard_man_lit': lambda sc: yard(sc, man=True, lit=True), 'yard_lit': lambda sc: yard(sc, lit=True),
 'yard_cat': lambda sc: yard(sc, cat_on=True), 'feed_cat': lambda sc: yard(sc, cat_on=True, feed=True), 'feed_man': lambda sc: yard(sc, man=True, lit=True, feed=True), 'feed_empty': lambda sc: yard(sc, feed=True),
 'door_empty': lambda sc: door(sc), 'door_courier': lambda sc: door(sc, courier=True), 'door_parcel': lambda sc: door(sc, parcel=True), 'feed_courier': lambda sc: door(sc, courier=True, feed=True),
 'hero_off': lambda sc: hero(sc, False), 'hero_on': lambda sc: hero(sc, True)}
for n in names:
    t0 = time.time(); sc = fresh(); SHOTS[n](sc); sc.render.filepath = f'{out}/{n}.png'; bpy.ops.render.render(write_still=True); print('shot', n, round(time.time() - t0, 1), 's', flush=True)
