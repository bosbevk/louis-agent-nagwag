"""Nagwag night camera housing, version 0.1, a first fit-test print.
Run: python3 housing.py  (needs manifold3d, trimesh, matplotlib). All sizes in millimetres.
Read at source 2026-12-04: Pi Zero 2 W board 65 x 30, 5.2 high (Farnell data sheet, Raspberry Pi docs);
its drawing RP-008358-DS shows 3.5 and 23, taken here as the holes' inset and spacing (58 x 23), not labelled in the text read.
Camera Module 3: 25 x 24 x 11.5 (Raspberry Pi product page). HC-SR501: board 32 x 24, lens base 23, 25 high."""
import numpy as np, trimesh
from manifold3d import Manifold as M

W, H, D, T = 90.0, 70.0, 50.0, 2.5          # body outside width, height, depth; wall
CAM = (45.0, 50.0); CAM_HOLE = 9.0           # lens hole centre on the front, and its diameter
PIR = (45.0, 20.0); PIR_HOLE = 23.4          # dome hole: lens base 23 plus 0.4 to fit
PI_HOLES = (58.0, 23.0); PIN = 2.3; POST = 6.0; POST_H = 4.0; PIN_H = 3.0
LIP_T, LIP_D, GAP = 1.8, 6.0, 0.2

def box(x, y, z, at=(0, 0, 0)): return M.cube([x, y, z]).translate(at)
def cyl(d, h, at=(0, 0, 0), d2=None): return M.cylinder(h, d / 2, (d2 or d) / 2, 64).translate(at)
def cyl_x(d, h, at): return M.cylinder(h, d / 2, d / 2, 48).rotate([0, 90, 0]).translate(at)
def cyl_y(d, h, at): return M.cylinder(h, d / 2, d / 2, 48).rotate([-90, 0, 0]).translate(at)

# the body: a box open at the back, the front wall at z = 0
body = box(W, H, D) - box(W - 2 * T, H - 2 * T, D, (T, T, T))
body -= cyl(CAM_HOLE, T + 0.2, (CAM[0], CAM[1], -0.1), d2=CAM_HOLE)          # the lens looks through here
body -= cyl(CAM_HOLE + 6, 1.2, (CAM[0], CAM[1], -0.1), d2=CAM_HOLE)          # widened outside, so the wall is not in the picture
body -= cyl(PIR_HOLE, T + 0.2, (PIR[0], PIR[1], -0.1))                       # the sensor's dome pushes through here
body -= cyl_y(10.0, T + 0.2, (70.0, -0.1, 35.0))                             # the power cable comes in from below
body -= cyl_y(3.0, T + 0.2, (10.0, -0.1, 8.0))                               # a drain, so water never stands inside
for x in (-0.1, W - T - 0.1): body -= cyl_x(3.2, T + 0.2, (x, H / 2, D - LIP_D / 2))  # a screw each side holds the back on

# the back: a plate that screws to the wall, with a lip the body slides over and posts for the Pi
back = box(W, H + 40, 3.0, (0, -20, D))
for y in (-10.0, H + 10.0): back -= cyl(4.5, 3.2, (W / 2, y, D - 0.1))       # two wall screws
lip_o = box(W - 2 * T - 2 * GAP, H - 2 * T - 2 * GAP, LIP_D, (T + GAP, T + GAP, D - LIP_D))
lip_i = box(W - 2 * T - 2 * GAP - 2 * LIP_T, H - 2 * T - 2 * GAP - 2 * LIP_T, LIP_D + 0.2, (T + GAP + LIP_T, T + GAP + LIP_T, D - LIP_D - 0.1))
lip = lip_o - lip_i
for x in (T + GAP, W - T - GAP - 6.0):                                        # thicker where the side screws bite
    lip += box(6.0, 10.0, LIP_D, (x, H / 2 - 5, D - LIP_D))
back += lip
for x in (T, W - T - 8.0): back -= cyl_x(2.6, 8.2, (x - 0.1, H / 2, D - LIP_D / 2))
back -= box(14.0, T + 4, LIP_D + 0.1, (63.0, T, D - LIP_D - 0.05))            # room in the lip for the cable
for sx in (-1, 1):
    for sy in (-1, 1):
        px, py = W / 2 + sx * PI_HOLES[0] / 2, H / 2 + sy * PI_HOLES[1] / 2
        back += cyl(POST, POST_H, (px, py, D - POST_H)) + cyl(PIN, PIN_H, (px, py, D - POST_H - PIN_H))

# the shade: sits on top and reaches 20 forward, against rain and low sun
shade = box(W + 6, T, D + 20, (-3, H + 0.3, -20))
for x in (-3.0, W + 0.3): shade += box(2.7, 10.0, D + 20, (x, H - 9.7 + 0.3, -20))

def save(m, name, turn=None):
    g = m.to_mesh(); t = trimesh.Trimesh(np.asarray(g.vert_properties)[:, :3], np.asarray(g.tri_verts))
    if turn is not None: t.apply_transform(turn)
    t.apply_translation(-t.bounds[0]); t.export(name)
    print(name, 'watertight' if t.is_watertight else 'NOT watertight', np.round(t.extents, 1), 'mm,', round(t.volume / 1000, 1), 'cm3')
    return t
R = trimesh.transformations.rotation_matrix
save(body, 'nagwag-camera-body.stl')                                   # prints front face down, as modelled
save(back, 'nagwag-camera-back.stl', R(np.pi, [1, 0, 0]))              # prints plate down, posts up
save(shade, 'nagwag-camera-shade.stl', R(-np.pi / 2, [1, 0, 0]))       # prints top plate down
parts = {'body': body, 'back': back.translate([0, 0, 22]), 'shade': shade.translate([0, 16, 0])}

import matplotlib; matplotlib.use('Agg'); import matplotlib.pyplot as plt
from mpl_toolkits.mplot3d.art3d import Poly3DCollection
fig = plt.figure(figsize=(16, 8), facecolor='#0b1026')
for i, (el, az, title) in enumerate([(18, -62, 'From the front: lens hole above, sensor hole below'), (20, 118, 'From behind, pulled apart: the back with posts for the Pi')]):
    ax = fig.add_subplot(1, 2, i + 1, projection='3d', facecolor='#0b1026')
    for (n, m), c in zip(parts.items(), ['#f2efe6', '#8b93c4', '#ffb648']):
        g = m.to_mesh(); v = np.asarray(g.vert_properties)[:, :3][:, [0, 2, 1]]; f = np.asarray(g.tri_verts)
        tri = v[f]; nrm = np.cross(tri[:, 1] - tri[:, 0], tri[:, 2] - tri[:, 0]); nrm /= (np.linalg.norm(nrm, axis=1)[:, None] + 1e-9)
        sh = 0.45 + 0.55 * np.abs(nrm @ np.array([0.4, -0.6, 0.7]))
        col = np.array(matplotlib.colors.to_rgb(c))[None, :] * sh[:, None]
        ax.add_collection3d(Poly3DCollection(tri, facecolors=np.clip(col, 0, 1), edgecolors='none'))
    ax.set_xlim(-10, 100); ax.set_ylim(-25, 85); ax.set_zlim(-20, 90); ax.set_box_aspect((1, 1, 1)); ax.view_init(el, az); ax.axis('off')
    ax.set_title(title, color='#f2efe6', fontsize=15)
fig.suptitle('Nagwag night camera housing, version 0.1 (fit test): body 90 x 70 x 50 mm', color='#f2efe6', fontsize=18)
fig.savefig('housing-preview.png', dpi=110, facecolor=fig.get_facecolor()); print('preview saved')
