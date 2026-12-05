# Three concept shapes for the Nagwag housing, one render each. usage: python3 shapes.py A|B|C out.png
import bpy, sys, math
from mathutils import Vector
which, out = sys.argv[1], sys.argv[2]
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene; sc.render.engine = 'CYCLES'; sc.cycles.samples = 40; sc.cycles.use_denoising = True
sc.render.resolution_x = 900; sc.render.resolution_y = 900; sc.cycles.max_bounces = 4
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True
w.node_tree.nodes['Background'].inputs[0].default_value = (0.02, 0.03, 0.09, 1); w.node_tree.nodes['Background'].inputs[1].default_value = 0.6
def hexc(h): h = h.lstrip('#'); return tuple((int(h[i:i+2], 16) / 255) ** 2.2 for i in (0, 2, 4))
def mat(n, col, rough=0.5, metal=0, emit=None, st=0):
    m = bpy.data.materials.new(n); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = (*col, 1); b.inputs['Roughness'].default_value = rough; b.inputs['Metallic'].default_value = metal
    if emit: b.inputs['Emission Color'].default_value = (*emit, 1); b.inputs['Emission Strength'].default_value = st
    return m
CREAM = mat('cream', hexc('#f2efe6'), 0.55); GLASS = mat('glass', hexc('#0b0d18'), 0.08); LENS = mat('lens', (0.002, 0.002, 0.004), 0.03)
AMBER = mat('amber', hexc('#ffb648'), 0.3, 0, hexc('#ffb648'), 8); WARM = mat('warm', hexc('#ffe2b0'), 0.3, 0, hexc('#ffd9a0'), 14)
DOME = mat('dome', hexc('#f7f5ee'), 0.3); WALL = mat('wall', hexc('#b9b2a4'), 0.9); NAVY = mat('navy', hexc('#141b3d'), 0.5)
S = 0.001  # mm
def add(kind, size, at, m, bevel=0, rot=None, seg=64):
    if kind == 'box': bpy.ops.mesh.primitive_cube_add(size=1)
    elif kind == 'cyl': bpy.ops.mesh.primitive_cylinder_add(radius=0.5, depth=1, vertices=seg)
    elif kind == 'sph': bpy.ops.mesh.primitive_uv_sphere_add(radius=0.5, segments=48, ring_count=24)
    elif kind == 'tor': bpy.ops.mesh.primitive_torus_add(major_radius=0.5, minor_radius=size[3] / size[0] / 2, major_segments=64, minor_segments=16)
    o = bpy.context.object; o.scale = (size[0] * S, size[1] * S, size[2] * S); o.location = (at[0] * S, at[1] * S, at[2] * S)
    if rot: o.rotation_euler = rot
    bpy.ops.object.transform_apply(scale=True, rotation=True)
    if bevel:
        b = o.modifiers.new('b', 'BEVEL'); b.width = bevel * S; b.segments = 10; b.limit_method = 'ANGLE'
    for p in o.data.polygons: p.use_smooth = True
    o.data.materials.append(m); return o
X90 = (math.pi / 2, 0, 0)
# wall: x right, z up, y toward the viewer is negative; the unit's back sits at y = 0
add('box', (1200, 40, 1200), (0, 20, 0), WALL)
def lens(x, z, y, d=16):
    add('cyl', (d, d, 4), (x, y, z), LENS, rot=X90); add('tor', (d + 8, d + 8, 3, 3), (x, y + 1, z), AMBER, rot=X90)
if which == 'A':   # Lantern: rounded box, dark glass front, sloped visor, light bar under it
    add('box', (100, 58, 124), (0, -29, 0), CREAM, 12)
    add('box', (80, 4, 100), (0, -58.5, -2), GLASS, 6)
    add('box', (116, 86, 6), (0, -43, 66), CREAM, 2.5, rot=(math.radians(-8), 0, 0))
    lens(0, 24, -61); add('sph', (26, 26, 26), (0, -56, -22), DOME)
    add('box', (70, 6, 5), (0, -52, -66), WARM, 2)
elif which == 'B': # Moon: a round disc, the lens is the eye, a crescent of light along the lower rim
    add('cyl', (130, 130, 52), (0, -26, 0), CREAM, 9, rot=X90, seg=96)
    add('cyl', (104, 104, 3), (0, -53, 0), GLASS, 0, rot=X90, seg=96)
    lens(0, 12, -56, 18); add('sph', (24, 24, 24), (0, -50, -30), DOME)
    for i in range(-5, 6):
        a = math.radians(-90 + i * 9); add('box', (10, 5, 4), (58 * math.cos(a), -50, 58 * math.sin(a)), WARM, 1.5, rot=(0, -a - math.pi / 2, 0))
    add('box', (150, 70, 5), (0, -35, 70), CREAM, 2.5, rot=(math.radians(-6), 0, 0))
elif which.startswith('O'):  # Orbi: the louis-agent orb as a product, a silver disc whose ring shows what the AI is doing
    SILVER = mat('silver', hexc('#d9dce1'), 0.32, 0.9); INK = mat('ink', hexc('#15171a'), 0.25)
    st = which[1:]
    RING = mat('ring', (1, 1, 1), 0.3, 0, (1, 1, 1) if st != 'alert' else hexc('#ffb648'), {'idle': 1.2, 'think': 7, 'alert': 16}[st])
    OFF = mat('off', hexc('#2a2d33'), 0.4)
    add('cyl', (132, 132, 46), (0, -23, 0), INK, 8, rot=X90, seg=128)            # the body, dark, so the ring floats
    add('cyl', (112, 112, 8), (0, -48, 0), SILVER, 3, rot=X90, seg=128)          # the silver disc, Orbi's face
    n = 72
    for i in range(n):                                                          # the ring: lit all round, or an arc when thinking
        a = 2 * math.pi * i / n; lit = st != 'think' or (math.pi * 0.15 < a < math.pi * 0.85)
        add('box', (5.6, 4, 4), (61 * math.cos(a), -47.5, 61 * math.sin(a)), RING if lit else OFF, 1.5, rot=(0, -a - math.pi / 2, 0))
    add('cyl', (30, 30, 5), (0, -52, 0), INK, 1.5, rot=X90); add('cyl', (17, 17, 4), (0, -54, 0), LENS, 0, rot=X90)   # the lens, the pupil
    add('sph', (18, 18, 14), (0, -51, -36), SILVER)                              # the motion sensor, a small silver dome
    WALL.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (*hexc('#3b3d42'), 1)
elif which in ('V2', 'V3'):
    SILVER = mat('silver', hexc('#d9dce1'), 0.32, 0.9); INK = mat('ink', hexc('#15171a'), 0.25)
    RING = mat('ring', (1, 1, 1), 0.3, 0, (1, 1, 1), 7); OFF = mat('off', hexc('#2a2d33'), 0.4)
    WALL.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (*hexc('#3b3d42'), 1)
    def ring(r, y, n, w, lo=0.15, hi=0.85, m_on=RING):
        for i in range(n):
            a = 2 * math.pi * i / n; lit = math.pi * lo < a < math.pi * hi
            add('box', (w, 4, 4), (r * math.cos(a), y, r * math.sin(a)), m_on if lit else OFF, 1.5, rot=(0, -a - math.pi / 2, 0))
    if which == 'V2':   # the eye: a dark glass face in a silver band, the ring is the iris round the lens
        add('cyl', (132, 132, 44), (0, -22, 0), SILVER, 8, rot=X90, seg=128)
        add('cyl', (116, 116, 4), (0, -45, 0), GLASS, 1.5, rot=X90, seg=128)
        ring(27, -47, 40, 4.4)
        add('cyl', (40, 40, 4), (0, -47.5, 0), INK, 1, rot=X90); add('cyl', (20, 20, 4), (0, -50, 0), LENS, 0, rot=X90)
        add('sph', (16, 16, 12), (0, -46, -42), SILVER)
    else:               # the halo: a silver pebble that floats off the wall, the ring is behind it and lights the wall
        add('cyl', (96, 96, 14), (0, -7, 0), INK, 2, rot=X90, seg=96)
        ring(55, -12, 64, 5.6)
        o = add('sph', (136, 44, 136), (0, -36, 0), SILVER)
        add('cyl', (136, 136, 22), (0, -25, 0), SILVER, 6, rot=X90, seg=128)
        add('cyl', (34, 34, 5), (0, -57, 0), INK, 1.5, rot=X90); add('cyl', (18, 18, 4), (0, -59.5, 0), LENS, 0, rot=X90)
        add('sph', (16, 16, 12), (0, -54, -40), INK)
        h = bpy.data.lights.new('halo', 'POINT'); h.energy = 1.6; h.shadow_soft_size = 0.04; ho = bpy.data.objects.new('halo', h); sc.collection.objects.link(ho); ho.location = (0, -0.012, 0.06)
elif which.startswith('E'):   # the eye, refined: glass face, iris ring, a spotlight and two night-vision windows in the silver band
    st = which[1:]
    SILVER = mat('silver', hexc('#d9dce1'), 0.28, 0.95); INK = mat('ink', hexc('#15171a'), 0.25)
    col = hexc('#ffb648') if st == 'alert' else (1, 0.02, 0.02) if st == 'danger' else hexc('#6b4dff') if st == 'violet' else (1, 1, 1)
    RING = mat('ring', col, 0.3, 0, col, 22 if st == 'violet' else 14 if st == 'danger' else 9 if st == 'alert' else 6); OFF = mat('off', hexc('#1c1e24'), 0.3)
    IR = mat('irw', hexc('#1a0508'), 0.08, 0, hexc('#ff1a2a'), 0.9 if st == 'night' else 0.0)
    SPOT = mat('spot', hexc('#fff3dd') if st in ('alert', 'danger') else hexc('#0b0d18'), 0.1, 0, hexc('#ffe2b0'), 30 if st in ('alert', 'danger') else 0.0)
    WALL.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (*hexc('#3b3d42'), 1)
    add('cyl', (152, 152, 40), (0, -20, 0), SILVER, 10, rot=X90, seg=160)              # the body, a silver band with a soft edge
    add('cyl', (96, 96, 4), (0, -41, 0), GLASS, 1.5, rot=X90, seg=160)                  # the dark glass face, centred
    n = 150
    for i in range(n):                                                                # the iris: one smooth line of light round the lens
        a = 2 * math.pi * i / n; lit = st not in ('think', 'violet') or (math.pi * 0.12 < a < math.pi * 0.88)
        add('cyl', (3.4, 3.4, 2.4), (29 * math.cos(a), -43.5, 29 * math.sin(a)), RING if lit else OFF, 0, rot=X90, seg=12)
    add('cyl', (44, 44, 4), (0, -43.5, 0), INK, 1, rot=X90); add('cyl', (22, 22, 4), (0, -46, 0), LENS, 0, rot=X90)
    R = 61                                                                            # four equal ports in the band, at the compass points
    for (px, pz, m) in ((0, R, GLASS), (-R, 0, IR), (R, 0, IR), (0, -R, SPOT)):        # top: motion sensor; sides: night vision; foot: spotlight
        add('cyl', (17, 17, 5), (px, -38.2, pz), INK, 1.2, rot=X90, seg=48); add('cyl', (12, 12, 4), (px, -39.6, pz), m, 0, rot=X90, seg=48)
elif which.startswith('N'):   # the ball, refined: black glass ball in a silver collar; the line of light is the thinking ring
    st = which[1:]; on = st in ('alert', 'danger')
    GRAPH = mat('graph', hexc('#2b2d33'), 0.34, 0.9); SILVER = mat('silver', hexc('#d9dce1'), 0.25, 0.95); INK = mat('ink', hexc('#101114'), 0.3)
    BG = mat('bglass', hexc('#050608'), 0.03)
    col = hexc('#ffb648') if st == 'alert' else (1, 0.03, 0.03) if st == 'danger' else hexc('#6b4dff')
    LINE = mat('line', col, 0.3, 0, col, 9 if st == 'danger' else 6 if st == 'alert' else 5)
    IRM = mat('irm', hexc('#1a0508'), 0.1, 0, hexc('#ff1a2a'), 1.2 if st == 'night' else 0.0)
    SP = mat('sp', hexc('#fff3dd') if on else hexc('#0b0d18'), 0.1, 0, hexc('#ffe2b0'), 30 if on else 0.0)
    add('cyl', (46, 46, 34), (0, -17, 0), GRAPH, 0, rot=X90); add('cyl', (106, 106, 30), (0, -47, 0), SILVER, 9, rot=X90, seg=160)
    add('sph', (116, 116, 116), (0, -80, 0), BG); add('tor', (114, 114, 114, 3.2), (0, -63.5, 0), LINE, rot=X90)
    add('cyl', (26, 26, 6), (0, -136, 0), LENS, 0, rot=X90); add('tor', (31, 31, 31, 1.6), (0, -135.4, 0), SILVER, rot=X90)
    for i in range(6):                                                    # night vision: six small lights round the lens, behind the glass
        a = math.pi / 6 + i * math.pi / 3; r = 26; y = -80 - math.sqrt(58 * 58 - r * r) - 0.3
        add('sph', (5, 5, 3), (r * math.cos(a), y, r * math.sin(a)), IRM)
    add('cyl', (20, 20, 8), (0, -47, -51), INK, 1.5, seg=48); add('cyl', (14, 14, 3), (0, -47, -55), SP, 0, seg=48)   # the spotlight, under the collar, aimed down
    add('sph', (14, 14, 10), (0, -47, 53), SILVER)                         # the motion sensor, a small dome on top of the collar
elif which.startswith('M'):   # the ball on a dish: the ring of light is a halo round the ball, two spotlights and the motion sensor sit in the dish, facing out
    st = which[1:].rstrip('+'); on = st in ('alert', 'danger')
    GRAPH = mat('graph', hexc('#2b2d33'), 0.34, 0.9); SILVER = mat('silver', hexc('#d9dce1'), 0.25, 0.95); INK = mat('ink', hexc('#101114'), 0.3)
    BG = mat('bglass', hexc('#050608'), 0.03)
    col = hexc('#ffb648') if st == 'alert' else (1, 0.03, 0.03) if st == 'danger' else hexc('#6b4dff')
    LINE = mat('line', col, 0.3, 0, col, 9 if st == 'danger' else 6 if st == 'alert' else 5)
    IRM = mat('irm', hexc('#1a0508'), 0.1, 0, hexc('#ff1a2a'), 1.2 if st == 'night' else 0.0)
    SP = mat('sp', hexc('#fff3dd') if on else hexc('#0b0d18'), 0.1, 0, hexc('#ffe2b0'), 40 if on else 0.0)
    add('cyl', (60, 60, 14), (0, -7, 0), GRAPH, 0, rot=X90); add('cyl', (164, 164, 24), (0, -26, 0), SILVER, 8, rot=X90, seg=160)
    add('sph', (112, 112, 112), (0, -66, 0), BG); add('tor', (121, 121, 121, 3.6), (0, -38.5, 0), LINE, rot=X90)
    add('cyl', (26, 26, 6), (0, -120, 0), LENS, 0, rot=X90); add('tor', (31, 31, 31, 1.6), (0, -119.4, 0), SILVER, rot=X90)
    for i in range(6):
        a = math.pi / 6 + i * math.pi / 3; r = 26; y = -66 - math.sqrt(56 * 56 - r * r) - 0.3
        add('sph', (5, 5, 3), (r * math.cos(a), y, r * math.sin(a)), IRM)
    plus = which.endswith('+')
    if plus:                                                               # the back light: a soft glow behind the dish, onto the wall
        BL = mat('bl', hexc('#ffe9c8'), 0.3, 0, hexc('#ffe2b0'), 26 if on else 3)
        add('tor', (150, 150, 150, 7), (0, -9, 0), BL, rot=X90)
        add('sph', (23, 23, 16), (0, -27, -83), mat('pircap', hexc('#e9e7e1'), 0.4))               # the heat sensor's cap, under the dish
    for deg, m, d in (() if plus else ((90, BG, 13), (270, SP, 15))):       # with the add-on build the face is clean: radar inside, heat sensor under the dish                          # top: motion sensor; foot: the small light
        a = math.radians(deg); add('cyl', (d + 5, d + 5, 4), (71 * math.cos(a), -37.5, 71 * math.sin(a)), INK, 1, rot=X90, seg=48); add('cyl', (d, d, 4), (71 * math.cos(a), -38.6, 71 * math.sin(a)), m, 0, rot=X90, seg=48)
    if plus:                                                               # the add-on: a small black ball of light on a silver neck, on top of the unit; it turns and tilts
        z = 150; t = math.radians(-16); p = math.radians(20)
        add('cyl', (30, 30, 10), (0, -5, z + 12), GRAPH, 0, rot=X90); add('cyl', (78, 78, 16), (0, -18, z + 12), SILVER, 6, rot=X90, seg=128)   # its own small dish on the wall
        add('tor', (70, 70, 70, 2.4), (0, -26.5, z + 12), LINE, rot=X90)                          # its own thin ring, the same colour as the unit's
        add('sph', (58, 58, 58), (0, -44, z + 12), BG)                                          # the head, a small ball that tilts in its cradle
        dy, dx, dz = -math.cos(t) * math.cos(p), -math.sin(p) * math.cos(t), math.sin(t)
        add('cyl', (34, 34, 4), (dx * 27.5, -44 + dy * 27.5, z + 12 + dz * 27.5), SP, 0, rot=(math.pi / 2 + t, 0, -p), seg=96)
        add('tor', (38, 38, 38, 2), (dx * 26.6, -44 + dy * 26.6, z + 12 + dz * 26.6), SILVER, rot=(math.pi / 2 + t, 0, -p))
elif which.startswith('D'):   # the flat dark disc (Louis's pick, 2026-12-04): a dark face in a thick gloss rim, a thin halo, the lens level with its collar; the spotlight is its own unit above
    st = which[1:].rstrip('+'); on = st in ('alert', 'danger')
    GRAPH = mat('graph', hexc('#2b2d33'), 0.34, 0.9); SILVER = mat('silver', hexc('#d9dce1'), 0.25, 0.95); INK = mat('ink', hexc('#0c0d10'), 0.12)
    FACE = mat('face', hexc('#0d0f1c'), 0.06); BG = mat('bglass', hexc('#050608'), 0.03)
    col = hexc('#ffb648') if st == 'alert' else (1, 0.03, 0.03) if st == 'danger' else hexc('#6b4dff')
    LINE = mat('line', col, 0.3, 0, col, 9 if st == 'danger' else 6 if st == 'alert' else 5)
    SEG = mat('seg', hexc('#cfd0ff'), 0.3, 0, hexc('#cfd0ff'), 2.2); MARK = mat('mark', (1, 1, 1), 0.3, 0, (1, 1, 1), 2.5)
    SP = mat('sp', hexc('#fff3dd') if on else hexc('#0b0d18'), 0.1, 0, hexc('#ffe2b0'), 40 if on else 0.0)
    BL = mat('bl', hexc('#ffe9c8'), 0.3, 0, hexc('#ffe2b0'), 26 if on else 3)
    add('cyl', (60, 60, 8), (0, -4, 0), GRAPH, 0, rot=X90); add('tor', (150, 150, 150, 7), (0, -8, 0), BL, rot=X90)      # the back light, onto the wall
    add('cyl', (164, 164, 28), (0, -22, 0), INK, 12, rot=X90, seg=160)                                                  # the body with its thick gloss rim
    add('cyl', (142, 142, 3), (0, -36.2, 0), FACE, 0.8, rot=X90, seg=160)                                               # the flat dark face
    add('tor', (136, 136, 136, 1.8), (0, -37.6, 0), LINE, rot=X90)                                                     # the thin halo in the state colour
    for i in range(34):                                                                                                # the arc of small lights along the top of the rim
        a = math.radians(40 + i * 100 / 33); add('box', (3.2, 2.4, 3.6), (76 * math.cos(a), -33.5, 76 * math.sin(a)), SEG, 0.6, rot=(0, -a - math.pi / 2, 0))
    add('box', (2.6, 1.2, 13), (0, -38, 42), MARK, 1.0); add('box', (5, 1.2, 2.6), (1.6, -38, 36.5), MARK, 1.0)            # the small l
    add('cyl', (32, 32, 5), (0, -38.5, 0), GRAPH, 1.5, rot=X90, seg=64); add('sph', (22, 22, 10), (0, -40.5, 0), LENS)     # the lens, level with its collar
    add('sph', (23, 23, 16), (0, -24, -84), mat('pircap', hexc('#16171b'), 0.4))                                          # the heat sensor's cap, hidden under the disc
    z = 150; t = math.radians(-16); p = math.radians(20)                                                                # the spotlight unit, unchanged
    add('cyl', (30, 30, 10), (0, -5, z + 12), GRAPH, 0, rot=X90); add('cyl', (78, 78, 16), (0, -18, z + 12), INK, 6, rot=X90, seg=128)
    add('tor', (70, 70, 70, 2.4), (0, -26.5, z + 12), LINE, rot=X90); add('sph', (58, 58, 58), (0, -44, z + 12), BG)
    dy, dx, dz = -math.cos(t) * math.cos(p), -math.sin(p) * math.cos(t), math.sin(t)
    add('cyl', (34, 34, 4), (dx * 27.5, -44 + dy * 27.5, z + 12 + dz * 27.5), SP, 0, rot=(math.pi / 2 + t, 0, -p), seg=96)
    add('tor', (38, 38, 38, 2), (dx * 26.6, -44 + dy * 26.6, z + 12 + dz * 26.6), SILVER, rot=(math.pi / 2 + t, 0, -p))
elif which.startswith('S'):   # three forms with depth, graphite and black glass, one thin violet line of light
    GRAPH = mat('graph', hexc('#2b2d33'), 0.34, 0.9); SILVER = mat('silver', hexc('#d9dce1'), 0.25, 0.95); INK = mat('ink', hexc('#101114'), 0.3)
    BG = mat('bglass', hexc('#050608'), 0.03); V = hexc('#6b4dff'); LINE = mat('line', V, 0.3, 0, V, 5)
    def rrect(w, h, r, d, y, m, z=0):
        add('box', (w - 2 * r, d, h), (0, y, z), m); add('box', (w, d, h - 2 * r), (0, y, z), m)
        for sx in (-1, 1):
            for sz in (-1, 1): add('cyl', (2 * r, 2 * r, d), (sx * (w / 2 - r), y, z + sz * (h / 2 - r)), m, 0, rot=X90, seg=64)
    def eye(y, z=0, d=24):
        add('cyl', (d + 16, d + 16, 4), (0, y, z), INK, 1, rot=X90); add('cyl', (d, d, 4), (0, y - 2.5, z), LENS, 0, rot=X90); add('tor', (d + 6, d + 6, d + 6, 1.6), (0, y - 2.2, z), SILVER, rot=X90)
    if which == 'S1':     # the orb: a black glass ball held in a silver collar, the line of light where they meet
        add('cyl', (46, 46, 34), (0, -17, 0), GRAPH, 0, rot=X90); add('cyl', (106, 106, 30), (0, -47, 0), SILVER, 9, rot=X90, seg=160)
        add('sph', (116, 116, 116), (0, -80, 0), BG); add('tor', (114, 114, 114, 3.2), (0, -63.5, 0), LINE, rot=X90)
        add('cyl', (26, 26, 6), (0, -136, 0), LENS, 0, rot=X90); add('tor', (31, 31, 31, 1.6), (0, -135.4, 0), SILVER, rot=X90)
    elif which == 'S2':   # the tile: a soft square that floats off the wall, the line of light round its glass
        add('box', (78, 10, 78), (0, -5, 0), INK); add('box', (128, 50, 128), (0, -35, 0), GRAPH, 14)
        rrect(97, 97, 16, 3, -59.6, LINE); rrect(93, 93, 14, 4, -60.4, BG); eye(-62.5)
    else:                 # the capsule: a tall pill on a short arm, the eye up top, the spotlight at its foot
        add('box', (46, 12, 100), (0, -6, 0), INK); add('box', (80, 52, 196), (0, -38, 0), GRAPH, 25.5)
        rrect(51, 161, 25.5, 3, -63.4, LINE); rrect(47, 157, 23.5, 4, -64.2, BG); eye(-66.3, 42)
        add('cyl', (20, 20, 4), (0, -66.5, -52), mat('sp', hexc('#fff3dd'), 0.1, 0, hexc('#ffe2b0'), 3), 0, rot=X90)
else:              # Capsule: a tall pill, dark strip down the front, light facing down at the foot
    add('cyl', (74, 74, 96), (0, -30, 0), CREAM, 0, seg=96); add('sph', (74, 74, 74), (0, -30, 48), CREAM); add('sph', (74, 74, 74), (0, -30, -48), CREAM)
    add('box', (74, 30, 170), (0, -15, 0), CREAM, 6)
    add('box', (30, 6, 132), (0, -66, 0), GLASS, 3)
    lens(0, 44, -70, 14); add('sph', (22, 22, 22), (0, -64, 4), DOME)
    add('box', (24, 6, 26), (0, -67, -44), WARM, 2)
# warm pool of light on the wall below, the unit's own lamp
l = bpy.data.lights.new('lamp', 'SPOT'); l.energy = (22 if which in ('Oalert', 'Ealert', 'Edanger', 'Nalert', 'Ndanger', 'Malert', 'Mdanger') else 0.0 if which[0] in 'OVESNMD' else 6); l.color = (1, 0.82, 0.6); l.spot_size = math.radians(110); l.spot_blend = 0.6
lo = bpy.data.objects.new('lamp', l); sc.collection.objects.link(lo); lo.location = (0, -0.09, -0.09); lo.rotation_euler = (math.radians(20), 0, 0)
def area(loc, e, col, size):
    a = bpy.data.lights.new('a', 'AREA'); a.energy = e; a.color = col; a.size = size; o = bpy.data.objects.new('a', a); sc.collection.objects.link(o)
    o.location = loc; o.rotation_euler = (Vector((0, -0.03, 0)) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
area((-0.5, -0.6, 0.45), 9, (0.55, 0.65, 1.0), 0.5); area((0.6, -0.5, 0.1), 3, (1, 0.85, 0.7), 0.4)
c = bpy.data.cameras.new('c'); c.lens = 70; co = bpy.data.objects.new('c', c); sc.collection.objects.link(co); sc.camera = co
co.location = (0.30, -0.62, 0.10) if not which.endswith('+') else (0.36, -0.76, 0.15); co.rotation_euler = (Vector((0, -0.03, -0.01 if not which.endswith('+') else 0.055)) - Vector(co.location)).to_track_quat('-Z', 'Y').to_euler()
sc.render.filepath = out; bpy.ops.render.render(write_still=True)
