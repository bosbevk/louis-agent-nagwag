# Nagwag main unit, layout 0.2: a measured drawing. Every size is a named value; 'src' says where it comes from.
import matplotlib; matplotlib.use('Agg')
import matplotlib.pyplot as plt
from matplotlib.patches import Circle, Rectangle, Wedge, FancyArrowPatch, Arc
# ---- read at a source (never changed to make things fit)
pi_l, pi_w = 65, 30            # Raspberry Pi Zero 2 W board, its mechanical drawing
phat_h = 15                    # ReSpeaker 2-Mics pHAT 65 x 30 x 15, PiShop's page
cam_w, cam_h, cam_d = 25, 24, 12.4   # Camera Module 3 Wide, Raspberry Pi's camera documentation
pir_cap, pir_l, pir_w = 23, 32, 24   # HC-SR501, lens base and board, read earlier today
spk_l, spk_w, spk_d = 100, 45, 21    # 8 ohm 5 W enclosed speaker, Communica's page
# ---- ours (chosen, can change)
dome_d = 110                   # the dark dome, outer; to be confirmed by the maker's quote
collar_h = 26                  # printed black collar under the dome
dish_d, dish_h = 164, 26       # printed dish
halo_o, halo_i = 128, 112      # clear printed ring in the dish face
wall, gap_wall = 2.4, 8        # print wall; stand-off from the house wall for the back light
INK, SIL, VIO, DIM = '#15171a', '#c9ccd2', '#6b4dff', '#3a6ea5'
fig, (a, b) = plt.subplots(1, 2, figsize=(16, 9), dpi=140); fig.patch.set_facecolor('white')
def dim(ax, p, q, text, off=(0, 0), ha='center', va='bottom'):
    ax.add_patch(FancyArrowPatch(p, q, arrowstyle='<->', mutation_scale=9, color=DIM, lw=1))
    ax.text((p[0] + q[0]) / 2 + off[0], (p[1] + q[1]) / 2 + off[1], text, color=DIM, fontsize=9.5, ha=ha, va=va)
def note(ax, xy, to, text):
    ax.annotate(text, xy=xy, xytext=to, fontsize=9, color='#222', arrowprops=dict(arrowstyle='-', color='#888', lw=.8), va='center')
# ---------------- front view
a.set_title('Front view', fontsize=13, loc='left')
a.add_patch(Circle((0, 0), dish_d / 2, fc=SIL, ec='#555', lw=1.2))
a.add_patch(Wedge((0, 0), halo_o / 2, 0, 360, width=(halo_o - halo_i) / 2, fc=VIO, ec='none', alpha=.85))
a.add_patch(Circle((0, 0), dome_d / 2, fc=INK, ec='#000'))
a.add_patch(Rectangle((-pi_l / 2, -pi_w / 2 - 14), pi_l, pi_w, fc='none', ec='#7fd18b', lw=1.2, ls='--'))
a.add_patch(Rectangle((-cam_w / 2, -cam_h / 2 + 8), cam_w, cam_h, fc='none', ec='#f0c040', lw=1.2, ls='--'))
a.add_patch(Circle((0, 8), 6, fc='#000', ec='#f0c040'))
a.add_patch(Circle((0, -(dish_d / 2 - 9 - pir_cap / 2) - 0, ), pir_cap / 2, fc='#eee', ec='#555'))
a.add_patch(Rectangle((-spk_l / 2, 0), 0, 0))
dim(a, (-dish_d / 2, -98), (dish_d / 2, -98), f'dish {dish_d}', (0, 1.5))
dim(a, (-dome_d / 2, 92), (dome_d / 2, 92), f'dome {dome_d} (maker to confirm)', (0, 1.5))
dim(a, (-halo_o / 2, 103), (halo_o / 2, 103), f'ring of light {halo_o} outside, {halo_i} inside', (0, 1.5))
for x in (-dish_d / 2, dish_d / 2): a.plot([x, x], [0, -100], color=DIM, lw=.5, ls=':')
for x in (-dome_d / 2, dome_d / 2): a.plot([x, x], [0, 94], color=DIM, lw=.5, ls=':')
for x in (-halo_o / 2, halo_o / 2): a.plot([x, x], [0, 105], color=DIM, lw=.5, ls=':')
note(a, (pi_l / 2, -20), (88, -30), f'Pi Zero 2 with the\nmicrophone board on top\n{pi_l} x {pi_w} (inside)')
note(a, (cam_w / 2, 12), (88, 20), f'camera {cam_w} x {cam_h},\nlens at the dome centre line')
note(a, (8, -(dish_d / 2 - 9 - pir_cap / 2)), (88, -72), f'motion sensor cap {pir_cap}')
note(a, (-halo_o / 2 + 4, 30), (-150, 50), 'ring of light:\nclear printed ring over\na strip of colour LEDs')
a.set_xlim(-160, 160); a.set_ylim(-115, 115); a.set_aspect('equal'); a.axis('off')
# ---------------- side section (wall on the left, front to the right)
b.set_title('Side view, cut through the middle', fontsize=13, loc='left')
b.add_patch(Rectangle((-14, -110), 14, 220, fc='#d8d2c6', ec='none')); b.text(-7, 100, 'wall', rotation=90, ha='center', fontsize=9, color='#666')
b.add_patch(Rectangle((0, -30), gap_wall, 60, fc='#999', ec='#555'))                       # mounting boss
b.add_patch(Rectangle((gap_wall, -dish_d / 2), dish_h, dish_d, fc=SIL, ec='#555', lw=1.2))   # dish
x0 = gap_wall + dish_h
b.add_patch(Rectangle((x0, -dome_d / 2 - 1), collar_h, dome_d + 2, fc='#2a2c31', ec='#000'))  # collar
b.add_patch(Wedge((x0 + collar_h, 0), dome_d / 2, -90, 90, fc=INK, ec='#000'))               # dome
b.add_patch(Rectangle((x0 - 4, halo_i / 2), 4, (halo_o - halo_i) / 2, fc=VIO, ec='none')); b.add_patch(Rectangle((x0 - 4, -halo_o / 2), 4, (halo_o - halo_i) / 2, fc=VIO, ec='none'))
b.add_patch(Rectangle((gap_wall + 3, 18), spk_d, 45, fc='none', ec='#e08a3c', lw=1.2, ls='--'))                      # speaker, upper half
b.add_patch(Rectangle((x0 + 2, -pi_w / 2 - 14), 5.2 + phat_h, pi_w, fc='none', ec='#7fd18b', lw=1.2, ls='--'))        # Pi + pHAT stack
b.add_patch(Rectangle((x0 + collar_h + 22, 8 - cam_h / 2), cam_d, cam_h, fc='none', ec='#f0c040', lw=1.2, ls='--'))   # camera
b.add_patch(Rectangle((gap_wall + dish_h - 25, -(dish_d / 2 - 9) ), 25, pir_cap, fc='none', ec='#999', lw=1.2, ls='--'))
b.add_patch(Rectangle((2, dish_d / 2 - 10), 4, 6, fc='#ffe2b0', ec='none')); b.add_patch(Rectangle((2, -dish_d / 2 + 4), 4, 6, fc='#ffe2b0', ec='none'))
tot = gap_wall + dish_h + collar_h + dome_d / 2
dim(b, (0, -100), (tot, -100), f'off the wall {tot:.0f}', (0, 1.5))
dim(b, (0, 96), (gap_wall, 96), f'{gap_wall}', (0, 1.5)); dim(b, (gap_wall, 96), (x0, 96), f'dish {dish_h}', (0, 1.5))
dim(b, (x0, 96), (x0 + collar_h, 96), f'collar {collar_h}', (0, 1.5)); dim(b, (x0 + collar_h, 96), (tot, 96), f'dome {dome_d / 2:.0f}', (0, 1.5))
for x in (0, gap_wall, x0, x0 + collar_h, tot): b.plot([x, x], [-102, 98], color=DIM, lw=.5, ls=':')
dim(b, (tot + 22, -dish_d / 2), (tot + 22, dish_d / 2), f'{dish_d}', (3, 0), ha='left', va='center')
note(b, (gap_wall + 3 + spk_d, 55), (118, 80), f'speaker {spk_l} x {spk_w} x {spk_d},\nsound out through slots under the rim')
note(b, (x0 + 22, -20), (118, -40), f'Pi Zero 2 ({pi_l} x {pi_w} x 5.2)\n+ microphone board ({phat_h} high)')
note(b, (x0 + collar_h + 30, 8), (118, 30), f'camera, {cam_d} deep, behind the dome')
note(b, (gap_wall + dish_h - 10, -(dish_d / 2 - 20)), (118, -78), 'motion sensor, 25 deep')
note(b, (4, dish_d / 2 - 7), (30, 108), 'back light: LEDs facing the wall')
b.set_xlim(-20, 215); b.set_ylim(-115, 118); b.set_aspect('equal'); b.axis('off')
fig.suptitle('Nagwag main unit, layout 0.2: sizes in millimetres. Dashed boxes are the bought parts at their real sizes.', fontsize=13, y=.97)
fig.text(.5, .03, 'Read at a source: board, camera, microphone board, sensor and speaker sizes. Ours, still free to change: dish 164, collar 26, ring of light, dome 110 (waits for the maker). Not yet read: hole positions of the camera and the microphone board.', ha='center', fontsize=9, color='#444')
plt.savefig('layout.png', bbox_inches='tight')
