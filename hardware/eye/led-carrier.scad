// Nagwag Eye: 5 mm LED carrier, v0.4, 2026-12-18.
// A stopgap insert that stands in for an OSLON star in one LED pocket,
// holding two of Louis's 5 mm IR LEDs aimed down the window cone, until
// the real stars arrive (his pick, 2026-12-18: two per socket, eight in
// all). Held by crush ribs in the pocket, no clamp bars; the clamp bars
// are never fitted over carriers (their seats sit below the carrier's
// rear face). The pocket's own wire slot goes unused: the legs leave
// over the carrier's rear, through the rear groove, into the body.
//
// Sizes come from nagwag-eye-proto.scad v0.5.0 (star_w 20, pocket_gap 0.3,
// led_window_d 17, dome room in front of the board plane = 2.6 before the
// 0.4 disc clearance). LED kit page (PiShop, read 2026-12-18): Vf 1.2-1.4V,
// 100 mA, 5 emitters + 5 receivers per 10-pack. The one value Louis must
// confirm with a caliper: his LED's height, flange underside to dome tip
// (led_h below; 8.6 is the typical figure for a 5 mm LED, not a read fact).

// What is drawn
part = "carrier"; // [carrier, fit]

/* [Read at source] */
// Pocket side in the face: star_w + 2*pocket_gap (proto v0.5.0)
pocket_side = 20.6;
// LED window at the rear of the cone (proto: led_window_d)
window_d = 17;

/* [Fits] */
// Clearance per side against the pocket for the flat body (the ribs grip)
carrier_fit = 0.2;
// Crush ribs: how far each rib stands proud of the body's side
rib_proud = 0.25;
// Hole for the 5 mm LED body; the fit coupon proves 4.9 against 5.0
led_hole_d = 4.9;

/* [Ours] */
// Louis measures: his LED, flange underside to dome tip
led_h = 8.6;
// Dome may stand this far past the front face (2.6 = the star dome's room)
dome_room = 2.6;
// The two LED centres sit on this half pitch from the middle
led_half_pitch = 4;
// Legs-and-wires groove on the rear face
groove_w = 3;
groove_deep = 1.2;
// Front edge and vertical corner chamfer leg
chamfer = 1.0;
// Past the pocket mouth (the face's rear plane) the body narrows to this
// cylinder: the PIR board and the thermal plug's rear lip both start at
// that plane, and a full-width corner would reach into them. Every point
// of a 19 cylinder stays within 9.5 of centre; the nearest board edge,
// the PIR's, sits 10.0 away from a pocket's centre in the v0.5.0 face.
rear_d = 19;

carrier_side = pocket_side - carrier_fit;
// The flange seats on the rear face, so the thickness fixes the protrusion.
carrier_t = led_h - dome_room;
// The pocket is only this deep (face_t 10 - led_floor 6.2); the ribs stop there.
pocket_deep = 3.8;

$fn = 64;

// One rib: a round ridge up a side, its centre sunk into the wall so it
// stands proud by exactly rib_proud, crushed on the way in. It starts
// above the front chamfer, whose cut would otherwise leave loose fins of
// rib at the bed.
module rib(h) {
    translate([-(0.75 - rib_proud), 0, chamfer]) cylinder(d = 1.5, h = h - chamfer);
}

// The block with its ribs, before the cuts. The square stops at the
// pocket mouth; what stands past the face's rear plane is the rear_d
// cylinder, so no corner reaches the PIR board or the plug's lip.
module body(t, ribbed = true) {
    translate([-carrier_side/2, -carrier_side/2, 0])
        cube([carrier_side, carrier_side, min(t, pocket_deep)]);
    if (t > pocket_deep)
        translate([0, 0, pocket_deep - 0.1]) cylinder(d = rear_d, h = t - pocket_deep + 0.1);
    // Three crush ribs per side, over the depth the pocket touches.
    if (ribbed)
        for (a = [0, 90, 180, 270]) rotate([0, 0, a])
            for (y = [-6, 0, 6])
                translate([carrier_side/2, y, 0]) rib(min(t, pocket_deep));
}

// The cuts shared by the carrier and the fit coupon.
module cuts(t) {
    // Front edge chamfer so it enters the pocket without shaving.
    for (a = [0, 90, 180, 270]) rotate([0, 0, a])
        translate([carrier_side/2 + rib_proud, 0, 0]) rotate([0, 45, 0])
            translate([-chamfer*0.71, -carrier_side/2 - 2, -chamfer*1.42])
                cube([chamfer*1.42, carrier_side + 4, chamfer*1.42]);
    // Vertical corner chamfers: the printed pocket's corners are rounded,
    // so the carrier's corners give way first.
    for (ax = [-1, 1], ay = [-1, 1])
        translate([ax*carrier_side/2, ay*carrier_side/2, -0.1])
            rotate([0, 0, 45]) translate([-chamfer*0.71, -chamfer*0.71, 0])
                cube([chamfer*1.42, chamfer*1.42, t + 0.2]);
}

// One carrier: front face on the bed, two LED holes straight through,
// a straight groove on the rear for the bent legs (the legs lie along it,
// nothing keys them), a polarity notch, a corner nick to pull it out.
module carrier() {
    difference() {
        body(carrier_t);
        // The two LED holes, both inside the 17 mm window circle.
        for (sx = [-1, 1])
            translate([sx*led_half_pitch, 0, -0.1])
                cylinder(d = led_hole_d, h = carrier_t + 0.2);
        // Rear groove along the hole line for the legs and the two wires.
        translate([-carrier_side/2 - 1, -groove_w/2, carrier_t - groove_deep])
            cube([carrier_side + 2, groove_w, groove_deep + 0.1]);
        // Polarity notch on the rear, beside the +x hole: the long leg
        // (anode) of BOTH LEDs points toward it. It sits inside rear_d.
        translate([6.8, 3.2, carrier_t - 0.6])
            cylinder(d = 1.8, h = 0.7, $fn = 3);
        // Pull nick, a bite out of the rear cylinder's edge.
        translate([rear_d/2 * 0.707, rear_d/2 * 0.707, carrier_t - 2])
            cylinder(d = 4, h = 2.1);
        cuts(carrier_t);
    }
}

// Fit coupon: a 3 mm slice of the same ribbed outline, minutes to print.
// It proves the rib fit in the pocket and holds one 4.9 and one 5.0 hole
// to pick the LED grip.
module fit() {
    difference() {
        body(3);
        translate([-led_half_pitch, 0, -0.1]) cylinder(d = 4.9, h = 3.2);
        translate([led_half_pitch, 0, -0.1]) cylinder(d = 5.0, h = 3.2);
        cuts(3);
    }
}

if (part == "carrier") carrier();
if (part == "fit") fit();
