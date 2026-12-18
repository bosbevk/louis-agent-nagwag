"""Render the standalone 940 nm harness. Run with uv run --with matplotlib==3.11.2 ir-940.py."""
from pathlib import Path

import matplotlib as mpl
import matplotlib.pyplot as plt
from matplotlib.patches import Circle, Polygon, Rectangle

mpl.rcParams.update({"svg.hashsalt": "nagwag-eye", "pdf.fonttype": 42})
fig = plt.figure(figsize=(297 / 25.4, 210 / 25.4))
ax = fig.add_axes((0, 0, 1, 1), xlim=(0, 297), ylim=(210, 0))
ax.axis("off")
ink, accent, muted = "#142638", "#006761", "#486682"


def label(x, y, text, size=9, colour=ink, align="center", bold=False):
    ax.text(x, y, text, color=colour, fontsize=size, ha=align, va="center",
            weight="bold" if bold else "normal")


def wire(x1, y1, x2, y2, colour=ink):
    ax.plot([x1, x2], [y1, y2], lw=1.35, c=colour, zorder=1)


def terminal(x, y):
    ax.add_patch(Circle((x, y), 1.15, fc="white", ec=ink, lw=1.3, zorder=3))


def resistor(y, number):
    ax.add_patch(Rectangle((73, y - 2.5), 14, 5, ec=ink, fc="white", lw=1.4, zorder=2))
    label(80, y - 7, f"R{number}", 10, bold=True)
    label(80, y + 8, "330 Ω  ±5%  0.5 W")


def emitter(x, y, name):
    ax.add_patch(Polygon([(x-3, y-3.5), (x-3, y+3.5), (x+3, y)], color=ink))
    wire(x+3, y-3.5, x+3, y+3.5)
    for dx in (-2, 1.5):
        ax.annotate("", xy=(x+dx+4, y-8), xytext=(x+dx, y-3.5),
                    arrowprops=dict(arrowstyle="-|>", color=accent, lw=1.2,
                                    shrinkA=0, shrinkB=0, mutation_scale=9))
    label(x-6, y-3.5, "A", 8)
    label(x+6, y-3.5, "K", 8)
    label(x, y+7, name, 8.5)


def pocket(x, y, title, outer, inner):
    ax.add_patch(Rectangle((x-31, y-17), 62, 29, fill=False, ec=muted, ls="--"))
    label(x, y-13, title, 9.5, accent, bold=True)
    emitter(x-15, y, outer + " outer")
    emitter(x+15, y, inner + " inner")


label(12, 12, "Nagwag Eye   /   940 nm emitter harness", 17, ink, "left", True)
label(285, 12, "E-01     •     REV A     /     2026-12-18", 10, muted, "right")
for y in (21, 124, 177):
    wire(12, y, 285, y, accent)
label(12, 28, "01    Standalone 12 V ring", 13, accent, "left", True)
label(285, 28, "Pocket positions viewed from behind with the PIR below the lens", 9, ink, "right")

for y, number, row, first in [(52, 1, "Upper", 1), (88, 2, "Lower", 5)]:
    wire(51, y, 272, y)
    resistor(y, number)
    pocket(148, y, f"P{2*number-1}   /   {row} left", f"D{first}", f"D{first+1}")
    pocket(226, y, f"P{2*number}   /   {row} right", f"D{first+2}", f"D{first+3}")
wire(18, 52, 51, 52)
wire(51, 52, 51, 88)
wire(272, 52, 272, 110)
wire(272, 110, 18, 110)
for x, y in [(51, 52), (272, 88)]:
    ax.add_patch(Circle((x, y), 1.1, color=ink))
for y, name in [(52, "J1 centre   +12 V"), (110, "J1 sleeve   0 V")]:
    terminal(18, y)
    label(18, y-5, name, 9, ink, "left", True)
label(12, 118, "Verify adapter polarity and emitter ratings first. Stop above 25 mA per branch or any lower part limit. Leave the buck and LDD disconnected.", 9, ink, "left")

label(12, 132, "02    Isolated 5 V pocket test", 13, accent, "left", True)
label(285, 132, "Disconnect J1 and remove one pocket from the ring before testing.", 9.5, ink, "right", True)
wire(18, 157, 272, 157)
for x, text, align in [(18, "Bench +5 V", "left"), (272, "Bench 0 V", "right")]:
    terminal(x, 157)
    label(x, 151, text, 10, ink, align, True)
label(18, 165, "10 mA limit", 9, muted, "left")
resistor(157, 3)
pocket(148, 157, "One detached pocket", "First", "Second")
label(12, 185, "A    Anode, towards slot       K    Cathode, bar end       •    Joined wires       ○    Supply terminal       Dashed frame    One removable carrier", 9, ink, "left", True)
label(12, 193, "Insulate the joint from outer K to inner A. Use one supply at a time. Remove R3 after the bench test. Keep the integrated assembly unpowered.", 9, ink, "left")
label(12, 201, "Bench evaluation only    /    Check the assembly guide for test conditions and stop limits. Avoid direct viewing of infrared emitters.", 9, muted, "left")
for extension, field in [(".pdf", "CreationDate"), (".svg", "Date")]:
    fig.savefig(Path(__file__).with_suffix(extension), metadata={field: None})
