// Not used: the Eye has no infrared light. Kept as a reference; buy and build nothing here.
// The first housing's shape is a reference too: no size or shape of the new housing follows from it.
// Nagwag Eye prototype casing, version 0.5.1, 2026-12-18
// v0.5.1: NoIR Wide holder relief, PCB datum and open optical path.
// Reprint fit and ring together. See drawings/drawings.md before use.
// v0.5.0 (Louis's card pick, 2026-12-17): the face prints as two pieces.
// Seven prints in a row died where the recess floor crossed the support
// field, so the recess's outer rim is now its own ring (part "rim"),
// glued on with CA (never acetone near the acrylic disc, it crazes it).
// part "face" exports the recess-floor-up slice, whole front flat on
// the bed, no supports; part "facewhole" keeps the one-piece design for
// the drawings, the assembly and the probes. rimtest is now an arc of
// the rim ring. The glued pair reproduces the old geometry exactly.
// v0.4.7 (fifth outside review, 2026-12-16): the backing-plate reserve
// drops to 2 mm, since a 3 mm plate at the 45-degree pockets reaches
// z 10.8 and hits the plug's rear lip and the PIR board (both from
// z 10) by 0.8; the four plates are now drawn in the assembly when
// star_backing_t > 0 and probed against every neighbour; the Pi
// heatsink mock is the real PiShop part, 14 x 14 x 7.
// v0.4.6 (fourth outside review and Louis's cooling pick, 2026-12-16):
// the three bottom vent cutters run 7 deep instead of wall+2, because the
// wall curves away from the chord and the outer two slots only broke
// through by 0.19 mm; the fit piece reaches y -55 so the lower PIR
// pilot at -52.5 is proved on the coupon, not only the dome hole; and
// the passive-cooling reserves go in: star_backing_t (clamp_reach now
// derives from the stack, reprint the bars when plates arrive), a
// 15 x 15 x 6 Pi heatsink mocked under the pHAT, and the lid already a
// bolt-off part, so a fan lid is a later variant on the same screws.
// First prototype fanless (his pick): mics, dust and one more failure
// point speak against a fan before temperatures are measured.
// v0.4.5 (third outside review, 2026-12-16, both model findings proven):
// the fit piece's box grows to y -51..52 so the thermal bay (to +50.2 with
// its gap) and the PIR hole (to -49.7) are complete openings, not cropped
// notches, and the coupon really proves the plug and the dome; and the
// lid's zip-tie slot pairs move to x -5 and 21.8, centred on the buck
// (x -16..9) and the LDD driver (x 12..34.6), where the old pairs at -20
// and 8 crossed empty space and the buck's edge.
// v0.4.4 (second outside review, 2026-12-16, all four findings proven):
// 1. The 50-degree star's lens dome (4.2 total, 2.6 proud of the 1.6 board)
//    reached 0.6 into the disc: the pocket floor is now derived, led_floor,
//    so the dome clears the disc's rear by 0.4; clamp_reach follows, 3.3.
// 2. The ring's buried seat roof bridged 25.4 mm flat, which no printer
//    bridges cleanly (Hubs: spans over ~5 sag): the seat is deleted. The
//    ring is 1 mm shorter, glues flat on the recess floor, and centres in
//    the disc's own lens hole (the disc goes in dry first, as the jig);
//    pupil_r grows to 1.2 spare so the off-centre worst case still clears
//    the 120-degree diagonal. The fit piece's underside is now one plane.
// 3. The mic holes at -24 and 204 bored into the 337.5 and 202.5 bosses
//    and never reached the cavity: moved to 0 and 180, mid-gap.
// 4. The write-up's star-orientation wording is corrected beside this file.
// Bench, same day: the printed ring also bound in its seat (25 in 25.4 was
// a snug 0.2 a side where a glued joint wants a loose 0.3 to 0.4, and
// printed holes come out undersized); the seat's deletion resolves it.
// v0.4.3 (Louis's pick, 2026-12-16): the four tangential clamp bars become
// two vertical bars, one a side, each on three screws: a shared middle
// boss and two end tabs, all clear of the bay, the radar recess and the
// PIR hole, which the old bosses clipped. The feet press each star's bare
// strip through its two 2 mm holes (data sheet drawing), so each star is
// turned at assembly with its holes under the bar. The PIR board stands
// upright for the same reason: flat, its corner sat under the lower feet.
// The fit piece grows to carry the whole right bar for the bench.
// v0.4.2: led_ring_r 26 -> 31 (Louis's pick, 2026-12-16): at 26 the 225 and
// 315-degree LED pockets removed the material under the camera's two lower
// bosses; 31 clears them with margin and leaves room for v0.4.3's clamps.
// v0.4.1 (outside print review, 2026-12-16): the lid's screw holes are cut
// at the mirrored angles so they land on the body's rear pilots after the
// lid's 180-degree mounting flip; clamp_reach 3.0 -> 4.3 so the clamp feet
// press the LED star instead of stopping 1.2 above it; the camera-boss /
// LED-pocket overlap is fixed by v0.4.2's led_ring_r.
// v0.4: the proud collar vignetted the Wide camera to ~54 of its 120
// degrees and its bosses missed the lens's true position (6.15 off the hole
// pattern, per the drawing): collar deleted, flush 62-degree lens ring in
// the disc hole, bosses moved onto the lens axis.
// v0.3.2: the plug shrinks 0.25 a side with a lead-in chamfer (bench: it bound).
// v0.3.1: the fit piece is cut from the recess floor up and dropped onto
// the bed, so it prints flat with no supports (the proud rim floated it);
// the disc-gap check moves to rimtest, the rim flipped onto the face's back.
//
// A bench prototype: camera + 850 nm LED ring + baffle collar, a bay held
// open for a thermal camera bought next month, a PIR dome hole, and the
// Pi Zero 2 W, buck and LED driver on the back lid.
//
// v0.3, design B (Louis's pick, 2026-12-14): a 3 mm disc of IR-transmitting
// black acrylic sits in a recess over the whole face and hides the LEDs.
// The lens collar passes through the disc and its front flange covers the
// disc's cut edge (light trapped in a sheet leaves at its cut edges). The
// PIR dome and the thermal bay stay open through disc cut-outs; the radar
// now reads through the disc itself (test with actual acrylic).
// The disc is laser-cut from part="dxf"; part="disc" prints an ASA dummy
// to prove the sandwich before any acrylic is ordered.
// v0.3 readings still open: no SA shop confirmed for IR-black acrylic
// (Stixo asked); Perspex 962's 850 nm transmission unconfirmed; the
// ReSpeaker 2-Mics pHAT's drawing not found (wiki gives no sizes), its
// holes taken as the Pi's 58 x 23 pattern; the 8 ohm speaker's size waits
// on Louis's caliper; mics hearing through the two body-wall holes is a
// bench test.
//
// Sizes read at source (date 2026-12-14 unless said):
// - Camera Module 3 Wide board "around 25 x 24 x 12.4 mm":
//   https://www.raspberrypi.com/documentation/accessories/camera.html
// - Camera mounting holes 21 x 12.5 mm, M2, lens centre 6.15 mm off the
//   pattern's centre: confirmed on the Camera Module 3 product brief drawing
//   at pip.raspberrypi.com, read 2026-12-16. Check on the fit piece.
// - PowerStar LED board 20 x 20 mm, M3 screws, lens height 3.1 to 4.2 mm,
//   Unpowered fit only. Before power, fit the ILS metal heatsink and
//   thermal interface. Verify stable case temperature under controlled test.
//   https://docs.rs-online.com/0fea/0900766b8171bf15.pdf (family sheet)
// - Pi Zero 2 W 65 x 30 mm, holes 58 x 23 mm, M2.5: a READING carried from
//   the earlier Nagwag housing (product brief). Proved on the fit piece.
// - Buck converter 25 x 15 x 6.3 mm:
//   https://www.pishop.co.za/store/5v-25a-buck-converter-65-27vdc-input
// - Mean Well LDD-300L 22.6 x 9.9 x 8.9 mm:
//   https://docs.rs-online.com/49ea/A700000011943457.pdf
// - PIR HC-SR501 dome about 23 mm, board about 32 x 24 mm with two holes
//   about 29 mm apart: READINGS from the earlier housing and common module
//   boards, no maker drawing read. Proved on the fit piece.
// - LD2410C radar board about 22 x 16 mm: a READING, no maker drawing read.
//   Its recess is generous and the board is held by foam or a dab of glue,
//   so the exact size does not bind. mmWave is expected to see through the
//   1.6 mm window; proved on the bench.
// - Thermal camera: NOT BOUGHT YET, coming next month. The pick at PiShop:
//   Waveshare MLX90640 32x24, 55 x 35 degree FOV, board 28 x 16 mm, 2.0 mm
//   holes (spacing not given), I2C, R1,499.90 inc VAT, read 2026-12-14:
//   https://www.pishop.co.za/store/mlx90640-ir-array-thermal-imaging-camera-3224-pixels-55-fov
//   The 26 x 20 bay clears its 55-degree cone through the 8 mm face; the
//   board sits behind the opening on a bezel reprinted from plug() when it
//   arrives. Thermal IR does not pass plastic, so its opening stays open.
// - The dome: left out for now (Louis, 2026-12-14): a clear dome cannot be
//   printed, so no seat is cut for one no page has sized. When one is
//   bought, a bezel ring can take the face's four screw bosses, or a small
//   lens-only dome can seat on the flat ring around the collar (about
//   20 to 28 mm across); the IR stays outside any dome, as built here.
// - Printer: Flashforge Adventurer 5M Pro, build volume "220 x 220 x 220 mm",
//   enclosed, bed to 100 C, nozzle to 280 C, read 2026-12-14:
//   https://www.flashforge.com/products/adventurer-5m-pro-3d-printer
//
// Pieces (set `part`): fit, face, body, lid, collar, plug, clamp, disc
// (the ASA dummy of the acrylic), dxf (the 2D cutting outline), and two
// drawings that are not printed: assembly, exploded.

/* [What to draw] */
part = "fit"; // [fit, camera_check, rimtest, face, body, lid, ring, plug, clamp, disc, dxf, assembly, exploded]

/* [Read at source] */
// Camera board width and height (docs page)
cam_board_w = 25;
cam_board_h = 23.862;
cam_lens_from_bottom = 14.4;
// Camera mounting hole spacing (reading, see header)
cam_hole_dx = 21;
cam_hole_dy = 12.5;
// LED star board edge (datasheet)
star_w = 20;
// LED star board with lens, tallest (datasheet)
star_t = 4.2;
// Pi Zero 2 W board and hole pattern (reading, see header)
pi_w = 65;
pi_h = 30;
pi_hole_dx = 58;
pi_hole_dy = 23;
// PIR dome diameter (reading, see header)
pir_dome_d = 23;
// PIR board and the spacing of its two mounting holes (reading, see header)
pir_board_w = 32;
pir_board_h = 24;
pir_hole_dx = 29;
// Radar board (reading, see header)
radar_w = 22;
radar_h = 16;

/* [Fits: change these after the fit print] */
// Gap added around a board dropped into a pocket
pocket_gap = 0.3;
// Gap added to a hole a dome or collar passes through
hole_gap = 0.4;
// Gap for the thermal bay's friction plug, per side
plug_gap = 0.2;
// Taken off the plug itself, per side, after the bench of 2026-12-15: the
// printed plug bound in the bay, so only the plug changes, never the face.
plug_shrink = 0.25;
// Gap for the lid's lip inside the body, per side
lid_gap = 0.3;

// Aluminium backing plate behind each star, a cooling reserve (Louis's
// pick, 2026-12-16): 0 or 2 for dry fit only. Neither qualifies cooling.
// Never 3: the plug's rear lip and the PIR board both start at z 10, a
// 3 mm plate reaches 10.8 and hits both by 0.8 (fifth outside review);
// 2 ends at 9.8 and clears them by 0.2. The plate sits between the
// star's rear and the clamp feet, so only the clamp reach follows it;
// reprint the clamp bars when it changes.
star_backing_t = 0;
// How far the clamp bar's feet reach into the pocket to press the stack.
// Boss top sits at 11, the stack's rear at led_floor + 1.6 board (a
// reading) + any backing, and 0.1 is the press. At 0 backing this is the
// 3.3 of v0.4.4 (4.3 before the deeper floor; 3.0 left a 1.2 gap).
// Check 3 proves the press on the bench.
// (clamp_reach is derived just under led_floor, which it needs.)
// Pilot hole for an M3 self-tapping screw
m3_pilot_d = 2.5;
// Pilot hole for an M2.5 self-tapping screw (Pi)
m25_pilot_d = 2.05;
// Pilot hole for an M2 self-tapping screw (camera)
m2_pilot_d = 1.7;
// Clearance hole for an M3 machine screw
m3_clear_d = 3.4;

/* [Ours] */
// Outside diameter of the face and body
shell_d = 120;
// Face plate thickness (10 so the LED pockets keep a web under the disc recess)
face_t = 10;
// The acrylic disc: diameter, sheet thickness (confirm with the quote)
disc_d = 116;
disc_t = 3;
// Gap around the disc in its recess, per side
disc_gap = 0.3;
// Recess depth: the disc sits just under flush
recess_t = disc_t + 0.2;
// Clearance hole in the disc for an M3 face screw (laser-cut, loose so the
// acrylic is never stressed; snug black button heads sit on the disc)
disc_screw_d = 3.6;
// Mic holes in the body wall, one near each end of the pHAT (bench test).
// 0 and 180 sit mid-gap between the bosses at 22.5 + k*45: the old -24 and
// 204 bored into the 337.5 and 202.5 bosses and stopped inside them,
// never opening into the cavity (second outside review, 2026-12-16).
mic_hole_d = 2.5;
mic_hole_angles = [0, 180];
// Body depth behind the face
body_depth = 50;
// Wall thickness of body and lid
wall = 2.4;
// Radius the LED ring sits on. 26 put the 225 and 315-degree pockets under
// the camera's lower bosses; 31 clears the boss by 2 mm and its fillet foot
// by 1 mm, and moves the beams' centres 0.11 degrees at 2 m, which changes
// nothing a camera sees (Louis's pick, 2026-12-16).
led_ring_r = 31;
// The clamp bars (v0.4.3, Louis's pick 2026-12-16): one vertical bar each
// side runs over both of its pockets, on three screws: a shared middle
// boss and two end tabs. Its feet press each star on the bare strip that
// runs through the star's two 2 mm holes (data sheet drawing, page 4), so
// each star is turned at assembly with its holes under the bar's feet.
// The strip crosses the bar at 45 degrees, so the feet sit on short arms.
// Where a bar stands: over its two pocket centres
clamp_bar_x = led_ring_r/sqrt(2);
// Half the bar's length, and its width and thickness
clamp_bar_half = 43;
clamp_bar_w = 4;
clamp_bar_t = 3;
// A bar's end screws sit on tabs, this far outward, this far up the bar
clamp_tab_out = 6;
clamp_tab_y = 41;
// Feet press this far from a star's centre along its bare hole strip:
// past the hole's edge at 5.3, short of the board's edge at 9.5
clamp_foot_r = 6.8;
// NoIR Wide. Board RP-008151-DS-1 p4, sensor RP-009994-DS-1.
// Keep the mounting hole pattern independent of the PCB outline.
cam_lens_offset = 6.15;
lens_barrel_d = 6.95;
holder_w = 10.8;
holder_h = 4.07;
sensor_h = 7.08; // infinity, 7.15 at 10 cm
tip_z = 3.7; // assembly estimate, verify both focus positions
relief_w = 13.4;
relief_depth = 3.8;
guide_d = 9.6;
exit_d = 11;
ring_od = 25;
ring_throat_d = 12;
view_half_deg = 62;
// Conservative straight rays for sizing only. Aperture and decentre
// need checking against the installed camera at full sensor coverage.
apex_depth = 1.53;
axial_allowance = 0.2;
radial_allowance = 0.9 + 0.2;
function ray_radius(z) = max(0, tip_z + apex_depth + axial_allowance - z)
    * tan(61.5) + radial_allowance;
// The pocket floor, derived from what must clear: the recess floor (3.2),
// the 50-degree lens dome standing star_t - 1.6 = 2.6 proud of the board
// (datasheet: 50-degree part is the 4.2 tall one), and 0.4 clearance to
// the disc's rear face. At the old 5.2 the dome reached 0.6 into the disc
// (second outside review, 2026-12-16).
led_floor = recess_t + (star_t - 1.6) + 0.4;
clamp_reach = 11 - (led_floor + 1.6 + star_backing_t) + 0.1;
// The lens window (Louis, 2026-12-16): a clear laser-cut acrylic disc that
// closes the cone against dust, insects and rain. It sits in a rebate at
// the ring's front, 0.2 under flush, glued at its edge. Cut it with the
// same order as the black disc, from clear sheet. The bench runs open
// until the acrylic exists; the empty rebate costs nothing.
window_d = 22;
window_t = 2;
// LED window at the rear of its cone
led_window_d = 17;
// Thermal bay opening width and height, centred at bay_y
bay_w = 26;
bay_h = 20;
bay_y = 40;
// PIR dome hole centre
pir_y = -38;
// Radar recess centre on the x axis, and the thin window left before it
radar_x = 40;
radar_window_t = 1.6;
// Cable hole in the body wall, bottom rear
cable_d = 8.5;
// Camera standoff height behind the face
cam_standoff = 2;
// Pi standoff height on the lid
pi_standoff = 6;
// The Pi Zero 2's processor package height on the board. A PLACEHOLDER
// for the drawing only, not a read fact: Louis measures the real stack
// (processor top to the pHAT's underside) before a heatsink is bought.
pi_soc_h = 1.4;
// Chamfer on edges that touch the bed
bed_chamfer = 0.8;

$fn = 96;

led_angles = [45, 135, 225, 315];
face_screw_r = shell_d/2 - 6;
// Eight bosses in the body; the face screws into every other one, the lid
// into the four between, so neither hole meets a bare wall or the bay.
boss_angles = [22.5, 67.5, 112.5, 157.5, 202.5, 247.5, 292.5, 337.5];
face_screw_angles = [22.5, 112.5, 202.5, 292.5];
lid_screw_angles = [67.5, 157.5, 247.5, 337.5];

// ---------- helpers ----------

// A cylinder with a 45-degree chamfer at z=0, for edges on the bed.
module bed_cylinder(d, h) {
    union() {
        cylinder(d1 = d - 2*bed_chamfer, d2 = d, h = bed_chamfer);
        translate([0, 0, bed_chamfer]) cylinder(d = d, h = h - bed_chamfer);
    }
}

// A small pin with a fillet cone at its base (rule: pin under 5 mm).
module filleted_boss(d, h) {
    union() {
        cylinder(d = d, h = h);
        cylinder(d1 = d + 2, d2 = d, h = 1);
    }
}

// ---------- the face ----------
// Prints front-face down: pockets open upward, window cones at 45 degrees.

module led_pocket() {
    p = star_w + 2*pocket_gap;
    // The board drops in from the rear, lens toward the front, onto the
    // derived floor (led_floor), which keeps the dome clear of the disc.
    translate([-p/2, -p/2, led_floor]) cube([p, p, face_t - led_floor + 0.1]);
    // Window cone to the front at 45 degrees, so it prints without support.
    translate([0, 0, -0.1])
        cylinder(d1 = led_window_d + 2*led_floor, d2 = led_window_d, h = led_floor + 0.2);
    // Radial wire slot through the outward edge.
    translate([p/2 - 8, -2, led_floor]) cube([10, 4, face_t - led_floor + 0.1]);
}

module face() {
    difference() {
        union() {
            bed_cylinder(shell_d, face_t);
            // Camera standoff bosses on the rear, M2 pilots. The hole pattern's
            // centre sits cam_lens_offset below the lens, which stays on the
            // face's axis (the drawing: the lens is off the hole pattern).
            for (sx = [-1, 1], sy = [-1, 1])
                translate([sx*cam_hole_dx/2, -cam_lens_offset + sy*cam_hole_dy/2, face_t])
                    filleted_boss(5, cam_standoff);
            // Clamp-bar bosses (v0.4.3): per side one shared middle boss
            // between the two pockets and two tab bosses past their outer
            // corners, all on solid face, clear of the bay, the radar
            // recess and the PIR hole (the old tangential pairs clipped
            // all three; investigator, 2026-12-16).
            for (sx = [-1, 1]) {
                translate([sx*clamp_bar_x, 0, face_t]) filleted_boss(7, 1);
                for (sy = [-1, 1])
                    translate([sx*(clamp_bar_x + clamp_tab_out), sy*clamp_tab_y, face_t])
                        filleted_boss(7, 1);
            }
        }
        // Recess in the front for the acrylic disc (design B).
        translate([0, 0, -0.1]) cylinder(d = disc_d + 2*disc_gap, h = recess_t + 0.1);
        // The guide never locates the barrel by force. Its front flares
        // at 45 degrees, then opens into the ring without a straight lip.
        translate([0, 0, recess_t - 0.1]) {
            cylinder(d = guide_d, h = face_t - recess_t + 0.2);
            cylinder(d1 = exit_d + 0.2, d2 = guide_d, h = (exit_d - guide_d)/2 + 0.1);
        }
        translate([-relief_w/2, -relief_w/2, face_t - relief_depth])
            cube([relief_w, relief_w, relief_depth + 0.1]);
        // Camera screw pilots, blind: they stop short of the front face.
        for (sx = [-1, 1], sy = [-1, 1])
            translate([sx*cam_hole_dx/2, -cam_lens_offset + sy*cam_hole_dy/2, face_t + cam_standoff - 6])
                cylinder(d = m2_pilot_d, h = 6.1);
        // The four LED pockets.
        for (a = led_angles) rotate([0, 0, a]) translate([led_ring_r, 0, 0]) led_pocket();
        // Clamp pilots, blind, under the three bosses of each bar. 6 deep
        // from the boss top (z11 down to z5): an M3 x 8 leaves 5 mm past the
        // 3 mm bar, and a 5 mm pilot bottomed the screw out with no
        // clearance (sixth outside review, 2026-12-16). 1 mm spare now.
        for (sx = [-1, 1]) {
            translate([sx*clamp_bar_x, 0, face_t - 5]) cylinder(d = m3_pilot_d, h = 6.1);
            for (sy = [-1, 1])
                translate([sx*(clamp_bar_x + clamp_tab_out), sy*clamp_tab_y, face_t - 5])
                    cylinder(d = m3_pilot_d, h = 6.1);
        }
        // Thermal bay opening, blanked by the plug until the module is bought.
        translate([-bay_w/2 - plug_gap, bay_y - bay_h/2 - plug_gap, -0.1])
            cube([bay_w + 2*plug_gap, bay_h + 2*plug_gap, face_t + 0.2]);
        // PIR dome hole, its board flat against the rear on two M2 pilots.
        // The board stands upright (v0.4.3): lying flat its corner sat
        // under the clamp bars' lower feet, so its pilots run vertically.
        translate([0, pir_y, -0.1]) cylinder(d = pir_dome_d + hole_gap, h = face_t + 0.2);
        for (sy = [-1, 1])
            translate([0, pir_y + sy*pir_hole_dx/2, face_t - 5]) cylinder(d = m2_pilot_d, h = 5.1);
        // Radar opening: a through cavity from the recess floor out the
        // rear, closed at the front only by the acrylic disc, which is the
        // radar's window (v0.3). It starts 0.1 below the recess floor so
        // the opening shows in a render instead of z-fighting the floor
        // (seventh outside review, 2026-12-16).
        translate([radar_x - (radar_w + 0.6)/2, -(radar_h + 0.6)/2, recess_t - 0.1])
            cube([radar_w + 0.6, radar_h + 0.6, face_t]);
        // Face-to-body screw clearance holes.
        for (a = face_screw_angles) rotate([0, 0, a])
            translate([face_screw_r, 0, -0.1]) cylinder(d = m3_clear_d, h = face_t + 0.2);
    }
}

// ---------- the flush lens ring ----------
// Dry-align the ring. Remove all acrylic before gluing it to the floor.
// Print narrow end down. The cone widens to the window rebate.
module lens_ring() {
    rh = recess_t - 0.2;
    cone_h = rh - window_t - 0.2;
    difference() {
        cylinder(d = ring_od, h = rh);
        translate([0, 0, -0.1])
            cylinder(r1 = ring_throat_d/2 - 0.1*tan(view_half_deg),
                     r2 = ring_throat_d/2 + (cone_h + 0.1)*tan(view_half_deg), h = cone_h + 0.2);
        // Rebate at the front for the clear window, 0.2 deeper than the
        // sheet so the glass sits just under flush, out of scratch reach.
        translate([0, 0, cone_h])
            cylinder(d = window_d + 2*hole_gap, h = window_t + 0.3);
    }
}

// ---------- the acrylic disc ----------
// The 2D outline the laser cutter follows (part="dxf"), and an ASA dummy
// (part="disc") printed to prove every hole before acrylic is ordered.

module disc2d() {
    difference() {
        circle(d = disc_d);
        // The lens ring fills this hole, its wall facing the cut edge
        // across the 0.4 gap (the edge shows through that gap).
        circle(d = ring_od + 2*hole_gap);
        // PIR dome hole.
        translate([0, pir_y]) circle(d = pir_dome_d + hole_gap);
        // Thermal bay cut-out; the plug passes through until the module comes.
        translate([-bay_w/2 - plug_gap, bay_y - bay_h/2 - plug_gap])
            square([bay_w + 2*plug_gap, bay_h + 2*plug_gap]);
        // Four face-screw holes, loose, so the acrylic is never stressed.
        for (a = face_screw_angles) rotate([0, 0, a])
            translate([face_screw_r, 0]) circle(d = disc_screw_d);
    }
}

module disc_dummy() { linear_extrude(disc_t) disc2d(); }

// ---------- the thermal bay plug ----------

module plug() {
    pw = bay_w - 2*plug_shrink; ph = bay_h - 2*plug_shrink;
    ch = 0.8; // lead-in chamfer on the entering edge, also the bed-squish relief
    union() {
        hull() {
            translate([-pw/2 + ch, -ph/2 + ch, 0]) cube([pw - 2*ch, ph - 2*ch, 0.01]);
            translate([-pw/2, -ph/2, ch]) cube([pw, ph, 0.01]);
        }
        translate([-pw/2, -ph/2, ch]) cube([pw, ph, face_t - ch]);
        // Rear lip so it pushes in from behind and sits flush at the front.
        translate([-pw/2 - 2, -ph/2 - 2, face_t]) cube([pw + 4, ph + 4, 2]);
    }
}

// ---------- an LED clamp bar ----------
// One vertical bar covers both pockets of its side on three screws
// (v0.4.3). Drawn as the right bar; the left is the same part turned 180
// degrees, so one STL prints twice. Local origin is the shared middle
// boss; the pockets sit at (0, +-clamp_bar_x) along the bar.

module clamp() {
    foot = clamp_foot_r/sqrt(2);
    difference() {
        union() {
            // The bar, printed flat.
            translate([-clamp_bar_w/2, -clamp_bar_half, 0])
                cube([clamp_bar_w, 2*clamp_bar_half, clamp_bar_t]);
            // End tabs carry the outer screws beside the pockets' corners.
            for (sy = [-1, 1]) hull() {
                translate([0, sy*clamp_tab_y, 0]) cylinder(d = clamp_bar_w, h = clamp_bar_t);
                translate([clamp_tab_out, sy*clamp_tab_y, 0]) cylinder(d = 8, h = clamp_bar_t);
            }
            // Four feet on short arms. A star's bare strip crosses the bar
            // at 45 degrees, so each foot steps sideways off the bar to
            // land on it, and the foot itself turns 45 degrees to lie
            // along the strip: square to the bar its corner grazed the
            // star's lens by 0.03 (the probe of 2026-12-16 caught it).
            for (sy = [-1, 1], sf = [-1, 1]) {
                hull() {
                    translate([-clamp_bar_w/2, sy*clamp_bar_x + sf*foot - 2, 0])
                        cube([clamp_bar_w, 4, clamp_bar_t]);
                    translate([-sy*sf*foot, sy*clamp_bar_x + sf*foot, 0])
                        rotate([0, 0, 45]) translate([-2, -2, 0]) cube([4, 4, clamp_bar_t]);
                }
                translate([-sy*sf*foot, sy*clamp_bar_x + sf*foot, -clamp_reach])
                    rotate([0, 0, 45]) translate([-2, -2, 0]) cube([4, 4, clamp_reach + 0.1]);
            }
        }
        translate([0, 0, -0.1]) cylinder(d = m3_clear_d, h = clamp_bar_t + 0.2);
        for (sy = [-1, 1])
            translate([clamp_tab_out, sy*clamp_tab_y, -0.1])
                cylinder(d = m3_clear_d, h = clamp_bar_t + 0.2);
    }
}

// ---------- the body ----------
// A plain tube with bosses for the face and the lid, a cable hole and
// bottom vents that double as drains. Prints standing on its front rim.

module body() {
    difference() {
        union() {
            bed_cylinder(shell_d, body_depth);
            // Bosses running the depth: face screws use four, lid screws the other four.
            for (a = boss_angles) rotate([0, 0, a])
                translate([face_screw_r, 0, 0]) cylinder(d = 9, h = body_depth);
        }
        difference() {
            translate([0, 0, -0.1]) cylinder(d = shell_d - 2*wall, h = body_depth + 0.2);
            for (a = boss_angles) rotate([0, 0, a])
                translate([face_screw_r, 0, -0.1]) cylinder(d = 9, h = body_depth + 0.3);
        }
        // Face screw pilots, front end.
        for (a = face_screw_angles) rotate([0, 0, a])
            translate([face_screw_r, 0, -0.1]) cylinder(d = m3_pilot_d, h = 14);
        // Lid screw pilots, rear end.
        for (a = lid_screw_angles) rotate([0, 0, a])
            translate([face_screw_r, 0, body_depth - 14]) cylinder(d = m3_pilot_d, h = 14.1);
        // Cable hole, bottom rear, teardrop printed on its side.
        translate([0, 0, body_depth - 12]) rotate([90, 0, 0]) union() {
            cylinder(d = cable_d, h = shell_d);
            rotate([0, 0, 45]) translate([0, 0, 0]) cube([cable_d/2, cable_d/2, shell_d]);
        }
        // Bottom vent slots, which also drain the lowest point. The wall
        // curves away from the chord, so at x +-12 the cavity only starts
        // at y -56.3: the cutter runs 7 deep (to y -54) so every slot
        // breaks through whole (third outside review, 2026-12-16; the old
        // wall+2 cutter left the outer two slots 0.19 mm open).
        for (dx = [-12, 0, 12])
            translate([dx - 1.5, -shell_d/2 - 1, 8]) cube([3, 7, 12]);
        // Mic holes through the wall, one near each end of the pHAT on the
        // lid. Whether speech reaches the mics well enough is a bench test.
        for (a = mic_hole_angles) rotate([0, 0, a])
            translate([shell_d/2 - wall - 1, 0, body_depth - 10])
                rotate([0, 90, 0]) cylinder(d = mic_hole_d, h = wall + 2);
    }
}

// ---------- the lid ----------
// Carries the Pi on four standoffs and tie-down slots for buck and driver.

module lid() {
    difference() {
        union() {
            bed_cylinder(shell_d, 3);
            // Lip that enters the body.
            translate([0, 0, 3]) difference() {
                cylinder(d = shell_d - 2*wall - 2*lid_gap, h = 4);
                translate([0, 0, -0.1]) cylinder(d = shell_d - 2*wall - 2*lid_gap - 2*wall, h = 4.2);
                // Lip cut-outs that clear the body's bosses.
                for (a = boss_angles) rotate([0, 0, a])
                    translate([face_screw_r, 0, -0.1]) cylinder(d = 11, h = 4.3);
            }
            // Pi standoffs, M2.5 pilots.
            for (sx = [-1, 1], sy = [-1, 1])
                translate([sx*pi_hole_dx/2, sy*pi_hole_dy/2 + 14, 3])
                    filleted_boss(6, pi_standoff);
        }
        for (sx = [-1, 1], sy = [-1, 1])
            translate([sx*pi_hole_dx/2, sy*pi_hole_dy/2 + 14, 2])
                cylinder(d = m25_pilot_d, h = pi_standoff + 1.2);
        // Lid screw clearance holes into the body's rear pilots. The lid
        // mounts flipped (rotate([180,0,0]) in the assembly), which mirrors
        // every angle a to -a, so the holes are cut at -a here to land on
        // the body's pilots at +a (outside review, 2026-12-16).
        for (a = lid_screw_angles) rotate([0, 0, -a])
            translate([face_screw_r, 0, -0.1]) cylinder(d = m3_clear_d, h = 7.2);
        // Zip-tie slots for the buck converter and the LED driver, each
        // pair centred over its board's middle: buck x -16..9, driver
        // x 12..34.6 (third outside review, 2026-12-16).
        for (cx = [-5, 21.8]) for (sy = [-1, 1])
            translate([cx, -24 + sy*11 - 1, -0.1]) cube([3, 2, 3.2]);
    }
}

// ---------- the fit piece ----------
// A slice of the real face: lens bore, camera bosses, one LED pocket and
// its clamp bosses, plus the complete PIR hole and thermal bay.

module fit() {
    union() {
        // A slice of the real face: lens bore, camera bosses, the 45-degree
        // LED pockets with their clamp bosses, the whole thermal bay and
        // the whole PIR hole.
        // Cut from the recess floor up, then dropped onto the bed, so the
        // slice's whole underside is the floor: one flat plane, no rim,
        // no support. The rim floated the slice in the slicer.
        translate([0, 0, -recess_t]) intersection() {
            face();
            // x -17..56, y -55..52 (v0.4.6: down to -55 so the lower PIR
            // pilot at -52.5 is on the coupon too): the slice keeps the whole right
            // clamp bar with its three bosses, both right pockets, the
            // camera bosses, and now the COMPLETE thermal bay (to +50.2
            // with its gap) and the COMPLETE PIR hole (to -49.7), so the
            // coupon proves the plug in a closed rectangle and the dome
            // in a closed circle, not in open-ended notches.
            translate([-17, -55, recess_t]) cube([73, 107, face_t + cam_standoff + 2]);
        }
        // The real PIR hole now falls inside the slice (v0.4.3), so the
        // old stand-in ring at the slice's edge is gone.
    }
}

// The disc recess's rim, cut from the real face and flipped onto the
// face's flat back, so it prints without support. The disc-gap check,
// a 3 mm piece against the rim's step, happens on this coupon.
module rimtest() {
    intersection() {
        rim();
        translate([54, -15, -1]) cube([10, 30, recess_t + 2]);
    }
}

// The rim ring: the face's own z 0..recess_t slice (only the outer band
// is solid there), so it carries the band's bed chamfer and nothing
// else. It prints front down and glues onto the flat face with CA.
module rim() {
    intersection() {
        face();
        translate([-shell_d/2 - 1, -shell_d/2 - 1, 0])
            cube([shell_d + 2, shell_d + 2, recess_t]);
    }
}

// The face as it prints (v0.5.0): everything above the recess floor,
// dropped onto the bed. The whole front is one plane, so no supports.
// Its front edge has no chamfer; elephant-foot compensation stands in.
module face_print() {
    translate([0, 0, -recess_t]) intersection() {
        face();
        translate([-shell_d/2 - 1, -shell_d/2 - 1, recess_t])
            cube([shell_d + 2, shell_d + 2, face_t]);
    }
}

// ---------- the assembly drawings ----------
// Not printed: the casing in grey with every bought part as a coloured
// block, in place (assembly) or pulled apart along the axis (exploded).
// z = 0 is the front of the face; +z runs to the back of the camera.

// The boards drawn as blocks, each at its place in the closed casing.
module mock_boards() {
    // The four LED stars on their pocket floors, lenses in the windows.
    color("gold") for (a = led_angles) rotate([0, 0, a]) translate([led_ring_r, 0, 0]) {
        translate([-star_w/2, -star_w/2, led_floor]) cube([star_w, star_w, 1.6]);
        // The 50-degree dome, 2.6 proud of the board, through the window.
        translate([0, 0, led_floor - (star_t - 1.6)]) cylinder(d = 8, h = star_t - 1.6 + 0.1);
        // The aluminium backing plate behind the board, when reserved.
        if (star_backing_t > 0) color("silver")
            translate([-star_w/2, -star_w/2, led_floor + 1.6])
                cube([star_w, star_w, star_backing_t]);
    }
    // The two clamp bars on their bosses, feet reaching into the pockets.
    // The left bar is the right one turned 180 degrees. Each star is
    // turned at assembly so its two 2 mm holes sit under the bar's feet.
    color("dimgray") translate([clamp_bar_x, 0, face_t + 1]) clamp();
    color("dimgray") translate([-clamp_bar_x, 0, face_t + 1]) rotate([0, 0, 180]) clamp();
    // The camera on its standoffs, board centre below the lens axis, the
    // holder and barrel to the drawing: lens front at z 3.7.
    color("forestgreen") translate([-cam_board_w/2, -cam_lens_from_bottom, face_t + cam_standoff])
        cube([cam_board_w, cam_board_h, 1.12]);
    color("darkslategray") translate([-holder_w/2, -holder_w/2, tip_z + sensor_h - holder_h])
        cube([holder_w, holder_w, holder_h]);
    // Remaining stack to PCB, approximate footprint only.
    translate([-holder_w/2, -holder_w/2, tip_z + sensor_h])
        cube([holder_w, holder_w, face_t + cam_standoff - tip_z - sensor_h]);
    color("darkslategray") translate([0, 0, tip_z]) cylinder(d = lens_barrel_d, h = sensor_h - holder_h);
    // The PIR flat against the rear, dome through its hole, board upright
    // (v0.4.3) so its corners stay clear of the clamp bars' lower feet.
    color("mediumpurple") translate([-pir_board_h/2, pir_y - pir_board_w/2, face_t])
        cube([pir_board_h, pir_board_w, 1.6]);
    color("white") translate([0, pir_y, -1]) cylinder(d = pir_dome_d, h = face_t + 1);
    color("white") translate([0, pir_y, -1]) scale([1, 1, 0.5]) sphere(d = pir_dome_d);
    // The radar in its recess, reading out through the disc (v0.3).
    color("royalblue") translate([radar_x - radar_w/2, -radar_h/2, recess_t + 0.2])
        cube([radar_w, radar_h, 1.6]);
    // On the lid (placed by assembly): drawn there.
}

// The lid's electronics, in the lid's own coordinates.
module mock_lid_boards() {
    // Pi Zero 2 W on its standoffs.
    color("forestgreen") translate([-pi_w/2, 14 - pi_h/2, 3 + pi_standoff]) cube([pi_w, pi_h, 1.4]);
    // Cooling reserve (Louis's pick, 2026-12-16): PiShop's CPU heatsink,
    // 14 x 14 x 7, on TOP OF THE PROCESSOR PACKAGE, not the bare board
    // (seventh outside review). pi_soc_h is a PLACEHOLDER, not a read
    // fact: with it the stack is soc + 7 against the 8.5 header gap,
    // which leaves next to nothing, so measure from the processor's top
    // to the lowest thing under the pHAT before buying the sink.
    color("dimgray") translate([-6, 14 - 6, 3 + pi_standoff + 1.4]) cube([12, 12, pi_soc_h]);
    color("silver") translate([-7, 14 - 7, 3 + pi_standoff + 1.4 + pi_soc_h]) cube([14, 14, 7]);
    color("seagreen") translate([-pi_w/2, 14 - pi_h/2, 3 + pi_standoff + 1.4 + 8.5]) cube([pi_w, pi_h, 1.4]);
    // Buck converter and LED driver between the zip-tie slots.
    color("crimson") translate([-20 + 4, -24 - 7.5, 3]) cube([25, 15, 6.3]);
    color("navy") translate([8 + 4, -24 - 5, 3]) cube([22.6, 9.9, 8.9]);
}

module placed_lid(dz) {
    translate([0, 0, face_t + body_depth + 3 + dz]) rotate([180, 0, 0]) {
        color("lightsteelblue") lid();
        mock_lid_boards();
    }
}

module assembly_at(s) {
    // s spreads the pieces: 0 is assembled, 1 is exploded.
    // The ring explodes past the disc's silhouette so the drawing shows
    // it (seventh review: at -55 the big disc hid it from the camera).
    color([0.1, 0.1, 0.12]) translate([0, 0, -s*100]) ring_placed();
    // The clear camera window in the ring's rebate (seventh review: it
    // was missing from the assembly). It travels with the ring.
    color("lightblue", 0.7) translate([0, 0, 0.4 - s*78]) cylinder(d = window_d, h = window_t);
    // The black-mirror disc in its recess (design B).
    color([0.07, 0.07, 0.09]) translate([0, 0, 0.2 - s*38]) disc_dummy();
    color("lightsteelblue", 0.6) face();
    mock_boards_spread(s);
    color("lightsteelblue", 0.5) translate([0, 0, face_t + s*45]) body();
    placed_lid(s*95);
}

module ring_placed() {
    // Front flush with the disc's front (z 0.2), back on the recess floor.
    translate([0, 0, recess_t]) rotate([0, 180, 0]) lens_ring();
}

module mock_boards_spread(s) {
    translate([0, 0, s*22]) mock_boards();
    // The thermal bay plug, pushed in from behind.
    color("slategray") translate([0, bay_y, s*30]) plug_in_place();
}

module plug_in_place() { plug(); }

// Include polygon faceting at the narrowest planes. The straight ray
// envelope is linear between them. Clear adhesive aperture is 18 mm.
module camera_check() {
    facet = cos(180/$fn);
    for (p = [[recess_t + (exit_d-guide_d)/2, guide_d/2],
              [recess_t, exit_d/2], [recess_t, ring_throat_d/2],
              [0.4+window_t, ring_throat_d/2 + (recess_t-0.4-window_t)*tan(view_half_deg)],
              [0.4+window_t, 9], [0.4, window_d/2-hole_gap],
              [0.2, window_d/2+hole_gap]])
        assert(p[1]*facet > ray_radius(p[0]), str("Optical restriction at z ", p[0]));
    assert(guide_d/2*facet > lens_barrel_d/2 + radial_allowance);
    assert(relief_w/2 > holder_w/2 + radial_allowance);
    assert(face_t - relief_depth < tip_z + sensor_h - holder_h - 0.2 - 0.15);
    // Render the checked coupon and ring side by side.
    fit();
    translate([-33, 0, 0]) lens_ring();
}

module assembly() { assembly_at(0); }
module exploded() { assembly_at(1); }

// For the turntable film: how far apart the pieces are, 0 to 1, set with -D.
anim_s = 0;

if (part == "camera_check") camera_check();
if (part == "fit") fit();
if (part == "rimtest") rimtest();
if (part == "face") face_print();
if (part == "facewhole") face();
if (part == "rim") rim();
if (part == "body") body();
if (part == "lid") lid();
if (part == "ring") lens_ring();
// The plug prints on its broad rear flange, body up: front down would hang
// the 2 mm flange over air at z10 and droop onto the seating surface
// (eighth review). The lead-in chamfer ends up at the top, so the entering
// edge stays crisp, and any elephant foot lands on the flange, which never
// enters the bay.
if (part == "plug") translate([0, 0, face_t + 2]) rotate([180, 0, 0]) plug();
// The clamp prints on its bar's face, feet up, so no support.
if (part == "clamp") translate([0, 0, clamp_bar_t]) rotate([180, 0, 0]) clamp();
if (part == "disc") disc_dummy();
if (part == "dxf") disc2d();
if (part == "assembly") assembly();
if (part == "exploded") exploded();
if (part == "anim") assembly_at(anim_s);
