// Nagwag Rev I — single 20 W spotlight + 164 mm camera disc
// Concept geometry in millimetres. Not a manufacturing-ready model.
$fn = 72;
part = "all";

// Utility geometry
module torus_z(R=65, r=2.0) {
  rotate_extrude($fn=120) translate([R,0,0]) circle(r=r,$fn=18);
}
module rounded_box(sz=[20,20,10], rad=2) {
  minkowski() {
    cube([max(0.1,sz[0]-2*rad),max(0.1,sz[1]-2*rad),max(0.1,sz[2]-2*rad)],center=true);
    sphere(r=rad,$fn=16);
  }
}
module rod_between(a,b,r=4) {
  hull() {
    translate(a) sphere(r=r,$fn=20);
    translate(b) sphere(r=r,$fn=20);
  }
}
module ring_cyl(d1=20,d2=15,h=2) {
  difference() { cylinder(d=d1,h=h); translate([0,0,-0.1]) cylinder(d=d2,h=h+0.2); }
}

// Main wall disc: fixed audio and sensor housing.
module main_shell() {
  color([0.075,0.09,0.12]) {
    // rear wall plate
    translate([0,0,-8]) cylinder(d=148,h=5);
    // slightly bevelled disc body
    hull() {
      translate([0,0,-2]) cylinder(d=155,h=3);
      translate([0,0,2]) cylinder(d=164,h=20);
      translate([0,0,22]) cylinder(d=158,h=4);
    }
    // dark front face panel
    translate([0,0,25]) cylinder(d=151,h=1.8);
    // subtle outer machined rim
    translate([0,0,24.5]) ring_cyl(164,158,2.4);
    // wall spacer bosses
    for (a=[45:90:315])
      translate([64*cos(a),64*sin(a),-12]) cylinder(d=9,h=12);
  }
}
module main_halo() {
  color([0.53,0.38,1.0]) {
    translate([0,0,28]) torus_z(66,2.3);
    // 16 discrete pixels around the full halo, all showing the same state colour
    for (a=[0:22.5:337.5])
      translate([66*cos(a),66*sin(a),28]) sphere(r=1.4,$fn=12);
  }
}
module main_eye() {
  color([0.20,0.25,0.33]) {
    translate([0,0,27]) cylinder(d=61,h=7);
    translate([0,0,32]) ring_cyl(54,43,5);
    translate([0,0,34]) cylinder(d=45,h=11);
  }
  // Camera lens barrel and glass
  color([0.05,0.08,0.13]) translate([0,0,43]) cylinder(d=37,h=5);
  color([0.09,0.18,0.34]) translate([0,0,47]) cylinder(d=31,h=1.8);
  color([0.45,0.62,0.90]) translate([-6,7,49]) scale([1.1,0.55,0.18]) sphere(r=5,$fn=20);
  // Thermal array window integrated into the same moving eye pod — calibrated offset
  color([0.04,0.06,0.10]) translate([0,25,43]) rounded_box([18,10,2],2);
  color([0.14,0.27,0.32]) translate([0,25,44.2]) rounded_box([13,6,1],1);
}
module main_audio_and_sensors() {
  // Twin acoustic ports — clearly visible left and right of camera
  for (x=[-49,49]) {
    color([0.40,0.46,0.55]) translate([x,9,27]) ring_cyl(11,5,1.5);
    color([0.015,0.025,0.04]) translate([x,9,28.1]) cylinder(d=5.1,h=0.7);
    color([0.30,0.22,0.54]) translate([x,9,29]) sphere(r=1.1,$fn=12);
  }
  // Speaker/alarm grille: recessed rounded slot and perforations
  color([0.02,0.03,0.05]) translate([0,-48,26.7]) rounded_box([46,19,1.6],4);
  color([0.24,0.29,0.36]) {
    for (x=[-17:5.5:17]) for (y=[-54:5.5:-42])
      translate([x,y,27.7]) cylinder(d=1.5,h=0.7,$fn=12);
  }
  // PIR lens lower-left
  color([0.22,0.26,0.31]) translate([-51,-38,27]) cylinder(d=22,h=3);
  color([0.88,0.86,0.78]) translate([-51,-38,29.5]) scale([1,1,0.38]) sphere(r=9,$fn=36);
  // Six 940 nm emitters, positioned around the eye
  for (a=[30:60:330]) {
    color([0.30,0.035,0.05]) translate([51*cos(a),51*sin(a),27.5]) cylinder(d=8,h=2.3);
    color([0.82,0.15,0.18]) translate([51*cos(a),51*sin(a),29.5]) sphere(r=3.0,$fn=20);
  }
  // Downward/forward sonar probe below the disc rim
  color([0.30,0.36,0.45]) translate([0,-78,15]) rotate([48,0,0]) cylinder(d=22,h=18);
  color([0.045,0.07,0.11]) translate([0,-84,27]) rotate([48,0,0]) cylinder(d=15,h=2);
  color([0.56,0.62,0.70]) for (x=[-1,1]) translate([x*6,-86,29]) sphere(r=2.2,$fn=16);
}
module main_unit() { main_shell(); main_halo(); main_eye(); main_audio_and_sensors(); }

// Single 20 W spotlight assembly. Its exact optic and heatsink remain to be selected.
module spotlight_mount() {
  color([0.09,0.12,0.17]) {
    // independent wall plate above the camera disc
    translate([0,137,-7]) rounded_box([112,64,7],4);
    // pan drive housing and swivel bearing
    translate([0,122,5]) rounded_box([52,42,28],5);
    translate([0,143,13]) rotate([90,0,0]) cylinder(d=26,h=15,center=true);
    translate([0,153,23]) cylinder(d=42,h=10);
  }
  // Wide two-axis U yoke; side arms support the larger single-emitter pod
  color([0.24,0.29,0.37]) {
    rod_between([-65,125,8],[-65,174,61],7);
    rod_between([65,125,8],[65,174,61],7);
    rod_between([-65,125,8],[65,125,8],6);
    rod_between([-65,174,61],[65,174,61],6);
  }
  // tilt pivot shafts and outer bearing caps
  color([0.60,0.66,0.74]) {
    translate([-55,174,66]) rotate([0,90,0]) cylinder(d=16,h=17,center=true);
    translate([55,174,66]) rotate([0,90,0]) cylinder(d=16,h=17,center=true);
  }
  color([0.13,0.17,0.23]) {
    translate([-65,174,66]) rotate([0,90,0]) cylinder(d=23,h=4,center=true);
    translate([65,174,66]) rotate([0,90,0]) cylinder(d=23,h=4,center=true);
  }
  // Protected cable loop between fixed base and moving head
  color([0.035,0.045,0.06]) {
    rod_between([48,139,19],[56,151,31],2.4);
    rod_between([56,151,31],[61,166,46],2.4);
    rod_between([61,166,46],[53,178,57],2.4);
  }
}
module spotlight_body() {
  // Main cylindrical barrel, mounted on tilt pivots. Front is +Z.
  color([0.075,0.095,0.13]) translate([0,174,25]) cylinder(d=98,h=80);
  // Rear cap shoulder and front bezel
  color([0.29,0.34,0.42]) translate([0,174,23]) cylinder(d=103,h=8);
  color([0.30,0.36,0.45]) translate([0,174,99]) cylinder(d=106,h=7);
  color([0.06,0.08,0.12]) translate([0,174,105]) ring_cyl(106,74,5);
  // Single perimeter state ring around the optical face
  color([0.52,0.38,1.0]) translate([0,174,111]) torus_z(50,1.8);
  for (a=[0:22.5:337.5])
    color([0.65,0.54,1.0]) translate([50*cos(a),174+50*sin(a),111]) sphere(r=1.5,$fn=12);
}
module spotlight_heatsink() {
  // 12 radial aluminium fins, physically attached to rear thermal plate
  color([0.52,0.57,0.64]) {
    translate([0,174,22]) cylinder(d=80,h=5);
    for (a=[0:30:330])
      rotate([0,0,a]) translate([48,174,9]) cube([13,4,28],center=true);
  }
}
module spotlight_optics() {
  // Reflector/optic placeholder: do not assume the old 44 mm optic fits the 20 W COB.
  color([0.58,0.65,0.74]) translate([0,174,104]) cylinder(d1=72,d2=62,h=16);
  color([0.08,0.14,0.25]) translate([0,174,119]) cylinder(d=62,h=2.2);
  color([0.86,0.75,0.48]) translate([0,174,88]) cube([16,16,2],center=true);
  color([0.96,0.78,0.39]) translate([0,174,89.3]) cube([10,10,1],center=true);
}
module spotlight_unit() { spotlight_mount(); spotlight_body(); spotlight_heatsink(); spotlight_optics(); }

if (part == "all") { main_unit(); spotlight_unit(); }
else if (part == "main") main_unit();
else if (part == "spotlight") spotlight_unit();
else if (part == "main_shell") main_shell();
else if (part == "main_halo") main_halo();
else if (part == "main_eye") main_eye();
else if (part == "main_audio") main_audio_and_sensors();
else if (part == "spot_mount") spotlight_mount();
else if (part == "spot_body") spotlight_body();
else if (part == "spot_sink") spotlight_heatsink();
else if (part == "spot_optics") spotlight_optics();
