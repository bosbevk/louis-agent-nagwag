# The housing's three printed parts in assembly position (front wall at z=0), from housing.py's sizes.
import numpy as np, trimesh
from manifold3d import Manifold as M
W, H, D, T = 90.0, 70.0, 50.0, 2.5
CAM = (45.0, 50.0); CAM_HOLE = 9.0; PIR = (45.0, 20.0); PIR_HOLE = 23.4
PI_HOLES = (58.0, 23.0); PIN = 2.3; POST = 6.0; POST_H = 4.0; PIN_H = 3.0; LIP_T, LIP_D, GAP = 1.8, 6.0, 0.2
def box(x, y, z, at=(0, 0, 0)): return M.cube([x, y, z]).translate(at)
def cyl(d, h, at=(0, 0, 0), d2=None): return M.cylinder(h, d / 2, (d2 or d) / 2, 64).translate(at)
def cyl_x(d, h, at): return M.cylinder(h, d / 2, d / 2, 48).rotate([0, 90, 0]).translate(at)
def cyl_y(d, h, at): return M.cylinder(h, d / 2, d / 2, 48).rotate([-90, 0, 0]).translate(at)
body = box(W, H, D) - box(W - 2 * T, H - 2 * T, D, (T, T, T))
body -= cyl(CAM_HOLE, T + 0.2, (CAM[0], CAM[1], -0.1), d2=CAM_HOLE)
body -= cyl(CAM_HOLE + 6, 1.2, (CAM[0], CAM[1], -0.1), d2=CAM_HOLE)
body -= cyl(PIR_HOLE, T + 0.2, (PIR[0], PIR[1], -0.1))
body -= cyl_y(10.0, T + 0.2, (70.0, -0.1, 35.0)); body -= cyl_y(3.0, T + 0.2, (10.0, -0.1, 8.0))
for x in (-0.1, W - T - 0.1): body -= cyl_x(3.2, T + 0.2, (x, H / 2, D - LIP_D / 2))
back = box(W, H + 40, 3.0, (0, -20, D))
for y in (-10.0, H + 10.0): back -= cyl(4.5, 3.2, (W / 2, y, D - 0.1))
lip = box(W - 2 * T - 2 * GAP, H - 2 * T - 2 * GAP, LIP_D, (T + GAP, T + GAP, D - LIP_D)) - box(W - 2 * T - 2 * GAP - 2 * LIP_T, H - 2 * T - 2 * GAP - 2 * LIP_T, LIP_D + 0.2, (T + GAP + LIP_T, T + GAP + LIP_T, D - LIP_D - 0.1))
back += lip
for sx in (-1, 1):
    for sy in (-1, 1):
        px, py = W / 2 + sx * PI_HOLES[0] / 2, H / 2 + sy * PI_HOLES[1] / 2
        back += cyl(POST, POST_H, (px, py, D - POST_H)) + cyl(PIN, PIN_H, (px, py, D - POST_H - PIN_H))
shade = box(W + 6, T, D + 20, (-3, H + 0.3, -20))
for x in (-3.0, W + 0.3): shade += box(2.7, 10.0, D + 20, (x, H - 9.7 + 0.3, -20))
for m, n in ((body, 'body'), (back, 'back'), (shade, 'shade')):
    g = m.to_mesh(); trimesh.Trimesh(np.asarray(g.vert_properties)[:, :3], np.asarray(g.tri_verts)).export(f'asm_{n}.stl')
print('ok')
