// Not used: the Eye has no infrared light. Kept as a reference; buy and build nothing here.
// This carrier held a 940 nm emitter of the dropped infrared ring: print none.
// Nagwag Eye 940 nm desk carrier v0.5. Front on bed, +X out along
// the pocket wire slot. Omit both star clamps and backing plates.
part = "carrier"; // [carrier, fit]

// From nagwag-eye-proto.scad v0.5.1, in mm.
pocket_side = 20.6;
window_d = 17;
pocket_deep = 3.8; // face_t - led_floor
disc_distance = 3; // led_floor - recess_t

// Check on the printed face and the actual emitters before making four.
carrier_fit = 0.10; // per side, excluding ribs
rib_proud = 0.25;
led_hole_d = 4.9; // One central bore. Try 5.0 on a second sample if tight.
led_h = 8.6; // assumed from seating face of flange to tip
flange_d = 6; // assumed maximum
arrow_x = 5.5;
disc_gap = 0.4;
rear_clearance = 0.4;
seat_l = 16;
seat_w = 8;
chamfer = 1;

carrier_side = pocket_side - 2*carrier_fit;
base_t = pocket_deep - rear_clearance;
carrier_t = led_h - (disc_distance - disc_gap);
$fn = 64;

module carrier() {
    edge = carrier_side/2;
    assert(carrier_t >= base_t + 1 && carrier_t <= 7, "Check seat height and wiring clearance");
    assert(2.5 < window_d/2);
    assert(led_hole_d < flange_d && flange_d <= min(6, seat_w, seat_l));
    assert(carrier_fit > 0 && carrier_fit < rib_proud && rib_proud < chamfer);
    difference() {
        union() {
            translate([-edge, -edge, 0]) cube([carrier_side, carrier_side, base_t]);
            // Two ribs per side, away from the radial wire slot.
            for (a = [0:90:270], y = [-6, 6])
                rotate([0, 0, a]) translate([edge - 0.75 + rib_proud, y, 0])
                    cylinder(r = 0.75, h = base_t);
            // Full flange support. Grip the long sides for removal.
            translate([-seat_l/2, -seat_w/2, base_t - 0.1])
                cube([seat_l, seat_w, carrier_t - base_t + 0.1]);
        }
        for (a = [0:90:270]) rotate([0, 0, a]) {
            // Keep x <= edge - chamfer + z. Extend cutter past every
            // rib tip throughout the lead-in so no detached fins remain.
            translate([edge - chamfer, 0, 0]) rotate([0, 45, 0])
                translate([0, -carrier_side, -carrier_side])
                    cube([carrier_side, 2*carrier_side, 2*carrier_side]);
            translate([edge, edge, -0.1]) rotate([0, 0, 45])
                translate([-chamfer/sqrt(2), -2, 0]) cube([4, 4, base_t + 0.2]);
        }
        translate([0, 0, -0.1])
            cylinder(d = led_hole_d, h = carrier_t + 0.2);
        // Recessed arrow outside the flange points radially outward (+X).
        translate([arrow_x, 0, carrier_t - 0.6]) cylinder(d = 2.4, h = 0.7, $fn = 3);
    }
}

assert(part == "carrier" || part == "fit");
// The full-height sample is identical and can become the first carrier.
carrier();
