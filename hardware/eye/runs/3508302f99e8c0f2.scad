// Nagwag Eye, the pipe with a ball, DRAFT 0.16, 27 December 2026. A proposal: nothing here is released for printing.
// 0.16 opens the back shell twice, low and high, each with a screwed-on blank and a mesh cover; moves the body's temperature probe to a clip on the back shell;
// ends the seam's two lips at the collar's groove; and gives the loose leads tie points. The turning plate keeps its old probe clip until the motor's own probe is drawn.
// 0.15 closes the hole left through the front shell above the flat and takes a 0.3 skin off its seam; in the ball it joins the front's closing posts and the camera carrier's ears.
// 0.14 changes the PIR alone: its board's two holes, and the holder's M2 pilots with them, 28.4 apart instead of 28.
// 0.13 corrects the ball: its two halves in the version with inserts, and in both versions the thermal holder's and the joint carrier's pilots.
// 0.12 adds a second version with no brass inserts, chosen by INSERTS below, and corrects four bench stands' screw holes. The version with inserts keeps every shape it had.
// 0.11 changes the PIR alone: its module at its real size, a holder in front of the board, and shorter posts with no inserts.
// 0.10 answers the mechanical review of 0.9 (P1 to P6, P8, P9, N6b, N8b, N13, N14b); 0.9 answered the review of 0.8;
// each change carries its finding's name in a comment. PIPE_RI is the pipe's inside radius (P8: it was named PI, which hid the circle constant; not PIR, the sensor's prefix).
// Axes: the ball's middle is the origin, x right as seen from the front, y back toward the wall, z up. All sizes mm.
// The ball and everything inside it is draft 0.6's, read from its exported solids in ../../work/b6 (read only).
// MEASURE marks a size no maker's drawing gives; "ours" marks a size we choose; every other size names its source.
part="view"; pan=0; tilt=0; fine=96;
INSERTS=true;               // true: the version with brass inserts, exported to cut/. false: the one without, whose changed pieces go to no-insert/, each named -no-insert (tools/ex.sh)
/* G1: the tolerances. PE is the printer's error we assume on any printed width or diameter, plus or minus, until the
   test prints measure it (MEASURE, S1). Every printed fit below names its gap; the hand-back stacks each one with PE. */
PE=0.15;
G_TURN=0.2;                 // a printed part turning in a printed hole: radial gap (min 0.05 after PE)
G_LAP=0.3;                  // the seam's half lap: radial and end gap (min 0.0 after PE on both lips)
G_SLIP=0.2;                 // a part slid into a printed pocket: gap each side
$fn=fine;
B6="b7/";                                 // draft 0.6's ball, exported again with its aluminium pad 2 mm lower (pad=7.4), so the lens sits under the window's ledge

/* ================= sizes ================= */
R=56;                       // the ball, draft 0.6 (ours)
PR=62; PT=2.4; PIPE_RI=PR-PT;    // the pipe: outside radius, wall, inside radius (ours, the look Louis picked)
YF=53.4; TF=3.9;            // the flat front, 63 wide, 3.9 thick. LD2450 manual V1.00 9.2: a flat cover of even thickness,
                            // best half a wavelength in the plastic, 3.92 mm for a permittivity of 2.5, within 20 per cent
FW=sqrt(PR*PR-YF*YF);       // half the flat's width, 31.5
YFI=-(YF-TF);               // the flat's inside face, y = -49.5
HR=12.4;                    // the radar's aerials to the cover's inside face: 12.4 +-1.2 (manual 9.3)
ZS0=76; ZS1=278;            // the two half shells, 202 tall: they fit the 220 bed standing up
ZFT=262;                    // the flat ends here and leans out at 45 degrees, so by 270.6 the pipe is round again for the collar
ZFI=ZFT-0.5;                // its inside face leans out from 0.5 lower: 2.4 thick there, as the pipe's wall, and round again below the cap's skirt at 272
ZH1=74; ZSK=84;                           // the turning end's top ring, and its skirt up inside the shells' bottom ring
ZC0=268; ZC1=284;           // the wall collar
ZTOP=304;                   // the cap's top
SG=57.4;                    // the ball's room inside the turning end: 1.4 mm round the 112 ball
/* bought parts, each with its source (read 21 and 22 December 2026) */
SV=[22.9,12.2,28.5]; SV_E=[-8.6,19.4]; SV_EZ=18.3; SV_ET=2.7;    // DFRobot SER0047 sheet: case, ear holes 28 apart, 8.6 and 19.4 from the shaft, ears at 18.3, 2.7 thick
LD=[15,44,1.2];             // HLK-LD2450 manual V1.00: 15 x 44; board thickness and its back parts MEASURE
PIRB=[32.34,24.03,1.6]; PIRD=23; PIRH=28.4; PIRHD=2;   // HC-SR501, PiShop's page: 24.03 x 32.34, lens 23, two 2 mm holes, for M2, which the page puts 28 apart; 28.4 is Louis's fit, asked after a PLA print of 0.13 (28.2 first, then 28.4), no caliper reading, MEASURE; board thickness MEASURE
PIRT=24.66;                 // PiShop's page: its height with the lens, read as the dome's top to the end of its longest back part (MEASURE)
PIRL=[24,3.4]; PIRDT=15;    // the lens's square base, 24 across and 3.4 thick, and the dome's top 15 off the board: scaled off the unlabelled side view in the manual PiShop links (Cytron, PIR sensor module, V1.1, 3.1). MEASURE all three
SPK=[100,45,21];            // PiShop's speaker page: 100 x 45 x 21; its fixing holes MEASURE
PIZ=[65,30,1.4]; PIZ_H=[58,23];           // Raspberry Pi Zero 2 W drawing: 65 x 30, holes 58 x 23
SB=[70,56,1.6];             // the sensors' board, ours (electronics engineer): 70 x 56
RSP=[65,30,1.6]; MICX=29.85;              // ReSpeaker 2-Mics pHAT: the Pi's outline, its two microphones near its ends (MEASURE)
LB=[90,74,24.6]; PB=[80,60,21.6];         // the light board and the power board, ours: outline and tallest part, until the electronics engineer draws them
JB=[38,26];                 // the joint board in the ball (the brief): 38 x 26
MUTE=[12.7,11.43,9.5];      // 8011PCB-SH toggle: body; bush 6 across, nut 9.5, lever (Communica's listing; MEASURE)
MUTEB=6.35;                 // G1: the bush may be 1/4-40 (6.35), not 6: its hole is 6.8 so either fits (MEASURE, S7)
JACK=[12,12,36];            // 2.1 mm socket with screw terminals, Communica CCTV-ADPT-MJ077: MEASURE every size
M25IL=4; M25H=2.9; M25C=5.4; INS=3.2;     // brass insert M2.5 x 4, 3.5 across, into a 3.2 hole (S7); clearance 2.9; cheese head 4.5, its seat 5.4 (PiShop)
M25P=2.2;                                 // a pilot hole an M2.5 screw cuts its own thread in (ASA), ours
// the version without inserts: each screw cuts its own thread, in a pilot drawn for the way its hole prints. Bambu Lab's screw-hole guide suggests, for
// an M2.5, 2.45 (PETG HF) to 2.50 (PETG Basic) upright and 2.15 to 2.20 sideways; it has no ASA, whose stiffness is near PETG HF's. MEASURE both
M25U=2.45;                                // upright, its mouth flat to the bed. Sideways is M25P
OWNL=0.3;                                 // a 45 degree lead-in at each mouth; it is not counted as thread
module own(d,h) { translate([0,0,-h]) cylinder(d=d,h=h+0.01,$fn=32); translate([0,0,-OWNL]) cylinder(d1=d,d2=d+2*OWNL+0.02,h=OWNL+0.01,$fn=32); }     // from z 0, the mouth, down
GM=1.25; Z1=18; Z2=36;                    // the turning gears, ours: module 1.25, 18 and 36 teeth, 2 to 1, 20 degree involutes
GBL=0.2;                                  // D7: the backlash cut into the teeth, 0.1 off each tooth at the pitch circle
CD=GM*(Z1+Z2)/2+0.15;                     // D7: 33.9 between the shafts, opened 0.15 for the hub's play (adds 0.11 backlash)
SVA=45;                                   // the turning motor stands back right
SVB=79;                                   // its case's bottom, clear of the shells' bottom ring
ZG0=SVB+SV[2]+0.6;                        // the horn's face, 108.1 (horn thickness MEASURE)
ZT0=ZG0+2.6;                              // both gears' teeth, 6 wide, from here
ZPP=86;                                   // the plate that carries the turning motor and the hub's bearing

/* ================= small tools ================= */
module ring(r1,r2,z0,z1,a=360) translate([0,0,z0]) rotate_extrude(angle=a,$fn=fine*2) translate([r1,0]) square([r2-r1,z1-z0]);
module rotz(a) rotate([0,0,a]) children();
module xcyl(d,x0,x1) translate([x0,0,0]) rotate([0,90,0]) cylinder(d=d,h=x1-x0);
module ycyl(d,y0,y1) translate([0,y1,0]) rotate([90,0,0]) cylinder(d=d,h=y1-y0);
// a post along y, its insert at the end named: at y1 (ins=1) or at y0 (ins=0)
// (without inserts, a pilot h deep: the shells stand up to print, so it lies sideways)
module post_y(y0,y1,ins=1,d=7.4,h=4.6) difference(){ ycyl(d,y0,y1); if(!INSERTS) translate([0,ins==1?y1:y0,0]) rotate([ins==1?-90:90,0,0]) own(M25P,h); else if(ins==1) translate([0,0.01,0]) ycyl(INS,y1-M25IL-0.6,y1); else translate([0,-0.01,0]) ycyl(INS,y0,y0+M25IL+0.6); }
function wall_y(x)=sqrt(PIPE_RI*PIPE_RI-x*x);
// D7: true involute teeth, 20 degree pressure angle, the backlash taken off each tooth at the pitch circle (half each gear)
PIC=3.141592653589793;                    // the circle's own constant: in this file PIPE_RI is the pipe's inside radius
function invo(r,rb)= let(a=acos(rb/r)) tan(a)*180/PIC-a;                // the involute's polar angle at radius r, degrees
function pol(r,a)=[r*cos(a),r*sin(a)];
module gear2d(z,m,bl=GBL){ rp=m*z/2; rb=rp*cos(20); ra=rp+m; rr=rp-1.25*m; r0=max(rb,rr)+0.001;
  psi=(PIC*m/2-bl/2)/(2*rp)*180/PIC+invo(rp,rb);                           // half the tooth's angle on the base circle
  fl=[for(i=[0:12]) let(r=r0+(ra-r0)*i/12) [r,psi-invo(r,rb)]];
  offset(delta=0.001) polygon([for(i=[0:z-1]) let(c=i*360/z) each concat([pol(rr,c-psi)],[for(p=fl) pol(p[0],c-p[1])],[for(j=[12:-1:0]) pol(fl[j][0],c+fl[j][1])],[pol(rr,c+psi),pol(rr,c+180/z)])]); }   // one outline, root to root; the offset lets the 3D kernel close it
module shear_down(k=0.577,y0=0) multmatrix([[1,0,0,0],[0,1,0,0],[0,k,1,-k*y0],[0,0,0,1]]) children();   // a slot that falls 30 degrees toward the outside

/* ================= the shells ================= */
module flat_cut() translate([-80,-80-YF,ZS0-1]) cube([160,80,ZFT-ZS0+1]);
module along_x(w,yz) rotate([90,0,90]) linear_extrude(w,center=true) polygon(yz);      // an outline in y and z, w wide across the front
module flat_blend() along_x(160,[[-YF,ZFT-1],[-YF,ZFT],[-PR-1,ZFT+PR+1-YF],[-PR-1,ZFT-1]]);      // 0.15: the round wall is cut back along the lean; it prints with no support and sheds rain
module shell_wall() difference(){ union(){ difference(){ translate([0,0,ZS0]) cylinder(r=PR,h=ZS1-ZS0,$fn=fine*2); translate([0,0,ZS0-1]) cylinder(r=PIPE_RI,h=ZS1-ZS0+2,$fn=fine*2); } bottom_ring(); } flat_cut(); flat_blend(); }
FT1=1.0;                                  // the felt: a 1 mm self-adhesive acrylic felt (Takealot PLID94925105, "approximately 1mm"), in two layers; MEASURE one layer under the caliper
FTH=2*FT1; FSQ=0.5;                       // N11: two layers, squeezed 0.5 by the bottom ring's lip; the skirt's off-centre travel (0.2 play and 0.15 PE) leaves 0.15 to 0.85
RB=47.8+FTH-FSQ; RBU=47.8+FTH+1;          // the lip's radius (49.3 for 1.0 felt) is set from the measured felt, and the ring above the lip clears it by 1
module bottom_ring() difference(){ translate([0,0,ZS0]) cylinder(r=PIPE_RI+0.1,h=2.4,$fn=fine*2); translate([0,0,ZS0-1]) cylinder(r=RB,h=5,$fn=fine*2); translate([0,0,ZS0+0.6]) cylinder(r=RBU,h=5,$fn=fine*2); }
// 0.15: the panel goes on up behind the lean until it runs into the round wall. It used to stop at ZFT, which left a hole 60 by 8 above it
module flat_panel() intersection(){ along_x(80,[[-YF,ZS0],[YFI,ZS0],[YFI,ZFI],[YFI-10.1,ZFI+10.1],[-YF-9.6,ZFT+9.6],[-YF,ZFT]]); translate([0,0,ZS0]) cylinder(r=PR,h=ZFT+9.6-ZS0,$fn=fine*2); }
module plate_rib() difference(){ ring(PIPE_RI-3,PIPE_RI+0.1,ZPP-2,ZPP+6); ring(PIPE_RI-3.1,PIPE_RI-1.3,ZPP,ZPP+4); translate([-60,-90,ZPP-3]) cube([120,64,12]); }   // the plate's groove; none in front, by the PIR
ZSEAM=[110,250];
// the seam is a half lap: the front's outer lip reaches 3 into the back's side, the back's inner lip 3 into the front's,
// each 1.2 thick. G1: 0.3 between the lips, radial and at their ends, so two lips each off by PE still close (S1)
LAP=3; LT=1.2;
ZLE=ZC0+4; ZLI=ZLE-1.4;                   // 0.16: the outer lip ends where the collar's groove starts, since the groove left it only 0.25 thick; the inner one ends 1.4 lower, so the front's wall is whole again by then. The top 6 is a plain butt joint under the cap's skirt
module lap_out() intersection(){ ring(PIPE_RI+LT+G_LAP/2,PR,ZS0+2.4,ZLE); translate([-100,-0.01,ZS0]) cube([200,LAP,ZS1-ZS0]); }
module lap_in() intersection(){ ring(PIPE_RI,PIPE_RI+LT-G_LAP/2,ZS0+2.4,ZLI); translate([-100,0.01-LAP,ZS0]) cube([200,LAP,ZS1-ZS0]); }
module lap_out_room() intersection(){ ring(PIPE_RI+LT-G_LAP/2,PR+1,ZS0-1,ZLE+G_LAP); translate([-100,-0.1,ZS0-1]) cube([200,LAP+G_LAP,ZS1-ZS0+2]); }
module lap_in_room() intersection(){ union(){ ring(PIPE_RI-1,PIPE_RI+LT+G_LAP/2,ZS0-1,ZLI+G_LAP);
    translate([0,0,ZLI+G_LAP-0.01]) cylinder(r1=PIPE_RI+LT+G_LAP/2,r2=PIPE_RI-0.1,h=LT+G_LAP/2+0.1,$fn=fine*2);     // the room's roof leans 45 degrees, so it prints with nothing under it
    ring(PIPE_RI-1.4,PIPE_RI-0.9,ZPP,ZPP+4); }     // 0.15: the second ring takes away the 0.3 skin left outside the plate's groove
  translate([-100,-LAP-G_LAP,ZS0-1]) cube([200,LAP+G_LAP,ZS1-ZS0+2]); }
module pipe_groove() ring(PR-0.8,PR+1,ZC0+4,ZC0+12);       // the collar's rib runs in it: the pipe can't slide down, but turns
module half(s) translate([-100,s>0?0:-100,0]) cube([200,100,400]);
/* the two openings in the back (0.16), facing the wall: the low one left, clear of the turning motor and both probes, the high one right of the mute switch, so air
   crosses the pipe on its way up. Each is a plain hole with a floor that falls outward; round it, outside, a flat pad stands on the round wall for its cover. The pad's
   undersides lean 45 degrees, and its screw holes end blind, so none is a way in for water. A frame of the cover drops into the pad's recess and holds the insect mesh there.
   Angles from the right as seen from the front, 90 at the wall. [middle's angle, half its width, floor, top, its top corners' cut, half the screws' spacing, their heights, the cover's outline] */
VL=[127.5,14.9,95,121,6,20.5,[97,119],[[-23.6,89.5],[23.6,89.5],[23.6,126.5],[-23.6,126.5]]];
VU=[62,12.7,218,261,6,18.9,[217.5,254],[[-22,212.5],[22,212.5],[22,259.2],[14.5,263],[8,265.2],[0,265.8],[-8,265.2],[-14.5,263],[-22,259.2]]];   // its top is rounded: the wall arm slopes down over it, and this clears it by 1 however the pipe is turned in its collar
VD=62.6; VF=VD-1.4;                       // the pad's face and its recess's floor, from the pipe's axis
VC=2.4; VR=0.9;                           // a cover's plate, and its frame, which leaves 0.15 over a 0.35 mesh
module on_vent(v) rotz(v[0]) children();  // local x out, y along the turn, z up
module along_d(d0,d1) translate([d0,0,0]) rotate([90,0,90]) linear_extrude(d1-d0) children();     // an outline in y and z, from d0 to d1 out
module vent2d(v,o=0) offset(delta=o) polygon([[-v[1],v[2]],[v[1],v[2]],[v[1],v[3]-v[4]],[v[1]-v[4],v[3]],[v[4]-v[1],v[3]],[-v[1],v[3]-v[4]]]);
module vent_pads() for(v=[VL,VU]) on_vent(v) difference(){ hull(){ along_d(VD-0.01,VD) polygon(v[7]); for(k=[-6,6]) translate([0,0,k]) along_d(VD-6.01,VD-6) polygon(v[7]); } translate([0,0,60]) cylinder(r=PIPE_RI+0.5,h=240,$fn=fine*2); }
module vent_cut() for(v=[VL,VU]) on_vent(v){ along_d(48,VF+0.01) vent2d(v); along_d(VF,VD+4) vent2d(v,2);
  translate([0,v[1],0]) rotate([90,0,0]) linear_extrude(2*v[1]) polygon([[57.5,v[2]+0.01],[VF+0.01,v[2]+0.01],[VF+0.01,v[2]-2],[VF,v[2]-2]]);          // the floor falls 28 degrees, down to the recess's own
  for(k=[-1,1],z=v[6]) translate([VD,k*v[5],z]) rotate([0,90,0]) if(INSERTS) translate([0,0,-M25IL-0.6]) cylinder(d=INS,h=M25IL+1,$fn=20); else own(M25P,M25IL+0.6); }
function vslot(v)=v==VL?[4.6,6]:[5,9];     // the mesh cover's slots: how far apart, how many
module vent_cover(v,open) color([.72,.74,.76]) on_vent(v) difference(){
  union(){ along_d(VD,VD+VC) polygon(v[7]); along_d(VD-VR,VD+0.01) difference(){ vent2d(v,1.7); vent2d(v,0.3); } }
  for(k=[-1,1],z=v[6]) translate([VD-1,k*v[5],z]) rotate([0,90,0]) cylinder(d=M25H,h=VC+2,$fn=20);
  for(y=[-10,0,10]) along_d(VD-VR-1,VD+0.8) translate([y-1.5,v[7][0][1]-1]) square([3,v[2]-v[7][0][1]+0.8]);     // three small drains, from the recess's floor down the cover's back
  if(open) for(i=[0:vslot(v)[1]-1]) let(z=v[2]-0.3+i*vslot(v)[0], w=min(v[1]+0.3,v[1]+0.3-(z+3-v[3]+v[4]))) for(k=[0,1]) mirror([0,k,0])         // slots 3 high that fall 45 degrees outward, a rib up their middle
    translate([0,w,0]) rotate([90,0,0]) linear_extrude(w-0.8) polygon([[VD-0.5,z+0.5],[VD+VC+1,z-VC-1],[VD+VC+1,z-VC+2],[VD-0.5,z+3.5]]); }
module vent_mesh() color([.6,.6,.62]) for(v=[VL,VU]) on_vent(v) along_d(VF+0.02,VF+0.37) vent2d(v,1.6);          // stainless mesh, 0.35 thick, cut from the same splatter screen as the speaker's
// C7: a printed plug closes each seam screw's hole from outside, bedded in neutral-cure silicone; 4 off
module seam_plug(s=1,z=110) color("gainsboro") intersection(){ translate([s*55.5,0,z]) ycyl(M25C+0.8-0.1,21,32); cylinder(r=PR,h=400,$fn=fine*2); }
module shell_front() color("gainsboro") difference(){
  union(){ intersection(){ union(){ shell_wall(); plate_rib(); for(s=[-1,1],z=ZSEAM) translate([s*56.5,-3,z]) cube([9,6,14],center=true); } half(-1); } flat_panel(); lap_out(); pir_boss(); for(q=TIE_F) tie_block(q[0],q[1]); intersection(){ front_posts(); cylinder(r=PIPE_RI+1,h=400,$fn=fine*2); } intersection(){ cap_posts(); half(-1); } }
  speaker_slots(); pir_hole(); lap_in_room(); for(s=[-1,1],z=ZSEAM) translate([s*55.5,0,z]) if(INSERTS) ycyl(INS,-M25IL-0.6,0.1); else rotate([-90,0,0]) own(M25P,M25IL+0.6);
  pipe_groove(); }
module shell_back() color("gainsboro") difference(){
  union(){ intersection(){ union(){ shell_wall(); plate_rib(); for(s=[-1,1],z=ZSEAM) translate([s*56.5,3,z]) cube([9,6,14],center=true); } half(1); } lap_in(); intersection(){ back_posts(); cylinder(r=PIPE_RI+1,h=400,$fn=fine*2); } jack_holder(); mute_pegs(); tie_block(TIE_A,TIE_Z); tie_block(TIE_U[0],TIE_U[1]); body_probe_clip(); vent_pads(); intersection(){ cap_posts(); half(1); } }
  lap_out_room();
  for(s=[-1,1],z=ZSEAM) translate([s*55.5,0,z]){ ycyl(M25H,-1,7); ycyl(M25C+0.8,6,60); }             // the seam screws go in from the back, M2.5 x 10 (D5); a plug closes each hole (C7)
  vent_cut();
  mic_holes(); mute_hole(); cable_hole(); pipe_groove(); }

/* ================= the radar, the PIR and the speaker, on the front ================= */
ZR0=124; ZRC=ZR0+LD[1]/2;                 // the radar from 124 to 168
YRA=YFI+HR;                               // its aerials' face, y = -37.1
// C5, N9: the radar leans 1.5 degrees down in its holder, about its aerials' middle. The manual (9.2, 9.3) wants the cover
// parallel to the aerials and 12.4 +-1.2 from them: over the board's 44 mm, 1.5 degrees moves its ends 0.58 nearer and
// farther, 0.93 with the slot's play and PE. A larger lean needs the window to lean with it (a change of look).
RT=1.5;
module on_rd() translate([0,YRA,ZRC]) rotate([RT,0,0]) children();      // local: board's front face at y 0, facing -y; z along its 44
module radar_m() on_rd() translate([-LD[0]/2,0,-LD[1]/2]){ color([.1,.2,.45]) cube([LD[0],LD[2],LD[1]]); color("dimgray") translate([1.5,LD[2],4]) cube([12,1.2,36]); color("ivory") translate([2.5,LD[2],1]) cube([10,4,6]); }   // back parts and plug: MEASURE
// D2: two bevelled plastic lips over the board's ends, 1 mm, hold it toward the window; it slides in from the right, and a
// dab of neutral-cure silicone at the slot's mouth keeps it there. The aerials must clear the lips: the board's plain margin at each end MEASURE (U1).
// C6: a shield behind it, copper tape in the crossbar's 0.6 pocket (the manual, 7.1: "a metal shield or metal back
// plate can be used to shield the radar back flap"); the turning gears move behind and below. Never metal in front.
module radar_holder() color("cornflowerblue") radar_holder_body();   // the board is kept from sliding out by a dab of neutral-cure silicone at the slot's mouth (a bead was drawn first: the open room behind left it nothing to stand on)
module radar_holder_body() difference(){
  union(){ translate([-46,YRA+8.6,ZRC-9]) cube([92,3.2,18]);                                       // the crossbar behind the board's back parts, so the board slides out past it
    on_rd(){ translate([-LD[0]/2-2.2,-1,-LD[1]/2-2.2]) cube([LD[0]+4.4,6.6,LD[1]+4.4]);
      translate([-12,8,-26]) cube([24,1.6,52]); for(s=[-1,1]) translate([s>0?LD[0]/2+0.4:-12,1,-26]) cube([12-LD[0]/2-0.4,8.6,52]); } }
  on_rd(){ translate([-LD[0]/2-G_SLIP,0,-LD[1]/2-G_SLIP]) cube([LD[0]+20,LD[2]+G_SLIP,LD[1]+2*G_SLIP]);     // the board's slot, open to the right
    hull(){ translate([-LD[0]/2+1,0,-LD[1]/2+1]) cube([LD[0]+20,1,LD[1]-2]); translate([-LD[0]/2+1-1.8,-2,-LD[1]/2+1-0.9]) cube([LD[0]+20+1.8,0.99,LD[1]-2+1.8]); }   // the window between the lips, its edges bevelled 60 across and 42 up and down so the lips shade no ray
    translate([-6.5,LD[2]+0.1,-LD[1]/2+0.5]) cube([13+20,6.6,LD[1]-1]);                                 // room for its back parts and plug, open to the right with the slot
    translate([-6,7,-27]) cube([12,4,14]);
    translate([-11.5,9.6-0.01,-25.5]) cube([23,0.61,51]); }                                            // a 0.6 pocket for the shield tape where the crossbar crosses it                                                           // the plug's wires out under the shield
  for(s=[-1,1]) translate([s*42,0,ZRC]) ycyl(M25H,YRA+4,YRA+15); }
module radar_shield() color([.72,.45,.2]) on_rd() translate([-11,9.6,-25]) cube([22,0.1,50]);       // copper tape: three 10 mm strips overlapped to 22 x 50, in the crossbar's 0.6 pocket (the electronics engineer's pick)
module radar_posts() for(s=[-1,1]) translate([s*42,0,ZRC]) post_y(-wall_y(42)-0.5,YRA+8.6,h=5.6);     // without inserts an M2.5 x 8: an x 6 would have 2.5 of thread, under the guide's 3

ZP=100;                                   // the PIR's dome middle
PIRY=6.5;                                 // the board's front face, 6.5 behind the window's inside face
PIRBK=PIRT-PIRDT-PIRB[2];                 // what is left behind the board: 8.06
// the parts on its back, as seen from the front with the pins up, [x, z]: the four capacitors at the corners, 5 across. Read
// by eye off back photos (Rapid 74-1108 v2, Electrokit 41015509, Cytron V1.1), scaled by the 28 between the holes: MEASURE
PIRC=[[-13.3,9.7],[13.5,9.7],[-13,-9.6],[8.7,-9.6]];
PIRPL=[2.54,2.5,14];                      // a one-way crimp housing on each pin: Harwin M20-1060100, 2.74 x 2.50 x 14.00
module pir_m() translate([0,YFI,ZP]){
  color("mediumseagreen") difference(){ translate([-PIRB[0]/2,PIRY,-PIRB[1]/2]) cube([PIRB[0],PIRB[2],PIRB[1]]); for(s=[-1,1]) translate([s*PIRH/2,0,0]) ycyl(PIRHD,PIRY-1,PIRY+4); }
  color("white"){ translate([-PIRL[0]/2,PIRY-PIRL[1],-PIRL[0]/2]) cube([PIRL[0],PIRL[1]+0.01,PIRL[0]]);
    intersection(){ translate([0,PIRY-PIRDT+PIRD/2,0]) sphere(d=PIRD); translate([-20,-20,-20]) cube([40,20+PIRY,40]); } }
  translate([0,PIRY+PIRB[2]-0.01,0]){ color([.15,.15,.17]) for(q=PIRC) translate([q[0],0,q[1]]) ycyl(5,0,PIRBK);
    color("orange") translate([-8.5,0,-12.3]) cube([14.6,PIRBK,6.2]);                                 // the two trim pots, turned from below and from behind: MEASURE
    color([.15,.15,.17]) translate([13.2,0,-12]) cube([2.6,PIRBK,7.7]);                               // the trigger jumper's three pins, on the modules that have them
    color("dimgray") translate([-10,0,-6]) cube([20,2,12]);                                           // the small parts between the holes
    color([.15,.15,.17]) translate([-3.8,0,8.2]) cube([7.6,2.5,2.5]);                                 // the three pins' strip, and a plug on each pin
    color([.25,.25,.27]) translate([-1.5*PIRPL[0],2.49,8.2]) cube([3*PIRPL[0],PIRPL[2],PIRPL[1]]); } }
module pir_hole() translate([0,YFI+4,ZP]) rotate([90,0,0]) cylinder(d=PIRD+0.4+2*PE,h=13);     // G1: 0.2 round the dome after PE
// C7: a ring stands PIRR back from the window round the dome, so a bead of neutral-cure silicone on its inside edge seals the dome
// (cut to remove the PIR). It is 1.5 tall so the lens's square base, which starts 3.1 back, clears it by 1.6
PIRR=1.5;
module pir_boss() translate([0,YFI,ZP]) rotate([-90,0,0]) difference(){ cylinder(r=14.5,h=PIRR); translate([0,0,-1]) cylinder(d=PIRD+0.4+2*PE,h=6); }
// the PIR's holder sits in FRONT of the board, round the lens's square base, and touches the board only at its two screw holes:
// the board's back, with a capacitor at each corner, the pots, the jumper and the pins, is left open. Two M2 x 6 go in from behind
// through the board, each cutting its own thread in a pilot 4.6 deep; two M2.5 x 6 beside the board hold it to the shell's posts,
// in their own thread, so the PIR needs no brass inserts. It prints flat on its back face, the two bosses up, with no supports
PIRX=20.2; PIRE=4.3;                      // the shell's two posts: how far out, and how far back they reach
PIRPP=M25P;                               // their pilot, 2.2. They print sideways (the opening at a right angle to the bed), for which Bambu Lab's guide suggests drawing an M2.5's
                                          // hole 2.15 in PETG HF, 2.20 in PETG Basic and 2.30 in PLA. It has no ASA; ASA's stiffness is near PETG HF's. MEASURE on bench_pir
PIRM2=1.95;                               // the M2's pilot in the holder. It prints upright, where a small hole closes up more: the guide draws it 1.95 in PETG HF, 2.10 in
                                          // PETG Basic. It leaves 0.725 to the boss's inner face, which the lens's base keeps from moving out. MEASURE on the printed holder
PIRCH=[0.2,0.3];                          // a 45 degree lead-in on each pilot, M2 then M2.5: its mouth is wider than the screw even with PE, and it leaves 4.2 and 3.5 of thread
module lead(d,c,y) translate([0,y,0]) rotate([90,0,0]) translate([0,0,-0.01]) cylinder(d1=d+2*c+0.02,d2=d,h=c+0.01);     // from y, the face, toward the window
PIRO=[33,24.8];                           // the opening: 0.33 each side of the board one way and 0.38 the other, so no solder joint at a corner is touched
PIRBO=[12.3,16,6.4];                      // each boss runs from x 12.3, 0.3 outside the lens's base, to x 16, 6.4 tall
PIRF=1.9;                                 // the bosses' front, 0.4 behind the silicone ring: an M2 x 6 ends at 2.1
module pir_holder() color("mediumpurple") translate([0,YFI,ZP]) difference(){
  union(){ translate([0,PIRE,0]) rotate([-90,0,0]) linear_extrude(PIRY-PIRE){ difference(){ union(){ hull() for(s=[-1,1]) translate([s*PIRX,0]) circle(d=7.4); square([PIRO[0]+5.4,PIRO[1]+4.8],center=true); } square(PIRO,center=true); }
      for(s=[-1,1]) translate([s*(PIRBO[0]+17)/2,0]) square([17-PIRBO[0],PIRBO[2]],center=true); }
    for(s=[-1,1]) translate([s*(PIRBO[0]+PIRBO[1])/2,(PIRF+PIRE)/2+0.05,0]) cube([PIRBO[1]-PIRBO[0],PIRE-PIRF+0.1,PIRBO[2]],center=true); }
  for(s=[-1,1]){ translate([s*PIRH/2,0,0]) { ycyl(PIRM2,PIRF-1,PIRY+1); lead(PIRM2,PIRCH[0],PIRY); } translate([s*PIRX,0,0]) ycyl(M25H,PIRE-1,PIRY+1); } }
module pir_posts() for(s=[-1,1]) translate([s*PIRX,YFI,ZP]) difference(){ ycyl(7.4,-0.5,PIRE); ycyl(PIRPP,0,PIRE+0.01); lead(PIRPP,PIRCH[1],PIRE); }   // the pilot ends at the window's inside face, so the window keeps its 3.9

ZK0=186; ZK1=ZK0+SPK[0];                  // the speaker, 186 to 286, facing the front. C6: 6 higher than 0.7, so the radar's corner rays pass under its holder
YK=YFI+2.6;
ZKE=[ZK0+14,ZK1-36];                      // D3: the heights of its holder's four ears
YKE=YK+5.6;                               // D3: the ears' front face; the bosses stand from the window's inside face back to here
module speaker_m() color("gray") translate([-SPK[1]/2,YK,ZK0]) cube([SPK[1],SPK[2],SPK[0]]);
// D3: a frame round the speaker's front with two side walls; four ears on the side walls' back ends screw to bosses
// that stand back from the window, each with its insert at its back end. M2.5 x 6 from the back. The speaker's own holes MEASURE.
module speaker_holder() color("darkkhaki") difference(){
  union(){ translate([-SPK[1]/2-2.6,YK-2.2,ZK0-2.6]) cube([SPK[1]+5.2,2.2,SPK[0]+5.2]); for(s=[-1,1]) translate([s>0?SPK[1]/2+0.2:-SPK[1]/2-2.6,YK-2.2,ZK0-2.6]) cube([2.4,SPK[2]+4.6,SPK[0]+5.2]);
    for(s=[-1,1]) hull(){ translate([s*(SPK[1]/2+0.2)-(s>0?0:0.01),YK+SPK[2]+0.2,ZK0+10]) cube([0.01,2.2,SPK[0]-20]); translate([s*(SPK[1]/2-1),YK+SPK[2]+1.4,ZK0+10]) cube([0.01,1,SPK[0]-20]); }   // D3: the side walls snap over the speaker's back edge, 1 mm
    for(s=[-1,1],z=ZKE) hull(){ translate([s*28.5,YKE,z]) rotate([-90,0,0]) cylinder(d=7.4,h=2.2); translate([s*23.5,YKE,z-3.7]) cube([0.1,2.2,7.4]); } }
  translate([-18,YK-3,ZK0+8]) cube([36,4,SPK[0]-16]); for(s=[-1,1],z=ZKE) translate([s*28.5,YKE-1,z]) rotate([-90,0,0]) cylinder(d=M25H,h=9);
  for(s=[-1,1],z=ZKE) translate([s*28.5,0,z]) ycyl(7.4+2*G_SLIP+0.2,YK-3,YKE-0.01); }   // the side walls clear the shell's posts by 0.3 (they thin to 1.8 there)
module speaker_posts() for(s=[-1,1],z=ZKE) translate([s*28.5,0,z]) post_y(-wall_y(28.5)-0.5,YKE);
module speaker_slots() for(z=[ZK0+12:6:ZFT-6]) translate([0,0,z]) shear_down(0.577,YFI) translate([-20,-YF-1,0]) cube([40,TF+2,2.4]);
module mesh() color([.6,.6,.62]) translate([-24,YFI+0.02,ZK0+6]) cube([48,0.35,ZFT-ZK0-8]);     // stainless steel mesh, 0.35 thick, cut from a splatter screen (G2); never in front of the radar

module front_posts(){ radar_posts(); pir_posts(); speaker_posts(); }
module back_posts(){ light_posts(); power_posts(); pi_posts(); }

/* ================= the boards on the back ================= */
module tray(w,h,a,b,e,sp=5) difference(){ union(){ translate([-w/2-2,-h/2-2,0]) cube([w+4,h+4,2.4]); for(x=[-a/2,a/2],y=[-b/2,b/2]) translate([x,y,0]) cylinder(d=6.6,h=sp,$fn=30);
    for(q=e) hull(){ translate([q[0],q[1],0]) cylinder(d=7.4,h=2.4,$fn=30); translate([sign(q[0])*(w/2-4),q[1],0]) cylinder(d=9,h=2.4,$fn=30); } }
  for(x=[-a/2,a/2],y=[-b/2,b/2]) if(INSERTS) translate([x,y,0.4]) cylinder(d=INS,h=sp,$fn=20); else translate([x,y,sp]) own(M25U,sp+1); for(q=e) translate([q[0],q[1],-1]) cylinder(d=M25H,h=5,$fn=20); translate([-w/2+9,-h/2+9,-1]) cube([w-18,h-18,5]); }
module board_m(w,h,t) { color("darkcyan") translate([-w/2,-h/2,5]) cube([w,h,1.6]); color("dimgray") translate([-w/2+5,-h/2+5,6.6]) cube([w-10,h-10,t-6.6]); }
LBY=28; LBZ=186;                          // the light board: its tray's back at y 30.4, the board from z 186 to 276, its parts facing the front
LB_E=[[-44,22],[44,22],[-44,-28],[44,-28]];
module on_lb() translate([0,LBY+2.4,LBZ+LB[0]/2]) rotate([90,0,0]) children();
module light_tray() color("sandybrown") on_lb() tray(LB[1],LB[0],LB[1]-8,LB[0]-8,LB_E);
module light_m() on_lb() board_m(LB[1],LB[0],LB[2]);
module light_posts() for(q=LB_E) translate([q[0],0,LBZ+LB[0]/2+q[1]]) post_y(LBY+2.4,wall_y(q[0])+0.5,0);

PBY=-1; PBZ=190;                          // the power board: tray's back at y 1.4, the board from z 190 to 270, beside the speaker
PB_E=[[-44,37],[44,37],[-44,-37],[44,-37]];
module on_pb() translate([0,PBY+2.4,PBZ+PB[0]/2]) rotate([90,0,0]) children();
module power_tray() color("plum") on_pb() tray(PB[1],PB[0],PB[1]-8,PB[0]-8,PB_E);
module power_m() on_pb() board_m(PB[1],PB[0],PB[2]);
module power_posts() for(q=PB_E) translate([q[0],0,PBZ+PB[0]/2+q[1]]) post_y(PBY+2.4,wall_y(q[0])+0.5,0);

/* the Pi, the sensors' board and the microphone board, stacked, long side across; the microphones face the wall */
PSY=12; PSZ=152;                          // just over the hub, so the ribbon and the joint wires stay short
module on_ps() translate([0,PSY,PSZ]) rotate([-90,0,0]) children();                   // local z points to the back, local y down
PS_E=[[-40,-24],[40,-24],[-40,24],[40,24]];
// the electronics engineer: the three boards on the Pi's 58 x 23 M2.5 pattern, brass M2.5 x 11 standoffs between them
// (PiShop), so the sensors' board sits 11 over the Pi and the microphone board 11 over that; the body's DS18B20 stands
// on the back shell above them (probe_m), its lead plugged into a 3-way socket on this board's lower edge
SO_H=11;                                  // the standoffs, Pi to sensors' board: 11 if the tall 40-pin socket is 8.5 tall (MEASURE the socket)
SB_Z=10.4+SO_H; RS_Z=SB_Z+1.6+11; MIC_T=RS_Z+1.6+1.1;   // the boards' faces from the bracket, local z
module pi_stack_m() on_ps(){ color("forestgreen") translate([-PIZ[0]/2,-PIZ[1]/2,9]) cube(PIZ); color("black") translate([-25.4,-PIZ[1]/2+1,10.4]) cube([50.8,5,8.5]);
  color("turquoise") translate([-SB[0]/2,-SB[1]/2,SB_Z]) cube(SB); color("black") translate([-25.4,-PIZ[1]/2+1,SB_Z+1.6]) cube([50.8,5,8.5]);
  color([.1,.3,.2]) translate([-RSP[0]/2,-RSP[1]/2,RS_Z]) cube(RSP); color("gold") for(s=[-1,1]) translate([s*MICX-2,-1.5,RS_Z+1.6]) cube([4,3,1.1]); color("ivory") translate([-15,4,RS_Z+1.6]) cube([7,8,6]);
  color("gold") for(x=[-PIZ_H[0]/2,PIZ_H[0]/2],y=[-PIZ_H[1]/2,PIZ_H[1]/2],z0=[10.4,SB_Z+1.6]) translate([x,y,z0]) cylinder(d=5.5,h=11,$fn=6);
  color("white") translate([-22.35-4.95,SB[1]/2-1-5.75,SB_Z+1.6]) cube([9.9,5.75,9.8]);                 // the 3-way XH socket at the lower edge, its plug in from the back (9.8 mated), for the body's DS18B20
  color([.2,.2,.2]) translate([PIZ[0]/2-2,-8,9]) cube([14,11,7]); }                                // the Pi's own USB plug: MEASURE
module pi_bracket() color("darkseagreen") on_ps() difference(){ union(){ translate([-36,-17,0]) cube([72,34,2.4]); for(x=[-PIZ_H[0]/2,PIZ_H[0]/2],y=[-PIZ_H[1]/2,PIZ_H[1]/2]) translate([x,y,0]) cylinder(d=6,h=9,$fn=30);
    for(q=PS_E) hull(){ translate([q[0],q[1],0]) cylinder(d=7.4,h=2.4,$fn=30); translate([q[0]*0.8,q[1]*0.6,0]) cylinder(d=7.4,h=2.4,$fn=30); } }
  for(x=[-PIZ_H[0]/2,PIZ_H[0]/2],y=[-PIZ_H[1]/2,PIZ_H[1]/2]) if(INSERTS) translate([x,y,3]) cylinder(d=INS,h=7,$fn=20); else translate([x,y,9]) own(M25U,6); for(q=PS_E) translate([q[0],q[1],-1]) cylinder(d=M25H,h=5,$fn=20); translate([-22,-10,-1]) cube([44,20,5]); }
module pi_posts() for(q=PS_E) translate([q[0],0,PSZ-q[1]]) post_y(PSY+2.4,wall_y(q[0])+0.5,0);
module mic_holes() for(s=[-1,1]) translate([s*MICX,PSY+MIC_T-1,PSZ]) rotate([-90-25,0,0]) cylinder(d=5,h=30,$fn=24);      // they fall to the outside, so rain runs out
module mic_seals() color([.25,.25,.25]) intersection(){ cylinder(r=PIPE_RI,h=400); for(s=[-1,1]) translate([s*MICX,PSY+MIC_T,PSZ]) rotate([-90,0,0]) difference(){ cylinder(d=9,h=wall_y(MICX)-PSY-MIC_T+0.2,$fn=30); translate([0,0,-1]) cylinder(d=4,h=40,$fn=20); } }   // 3 mm foam, cut round

/* the mute switch, on the back facing the wall: out of a visitor's reach and sight */
ZM=230;
module on_mute() translate([0,PIPE_RI,ZM]) rotate([-90,0,0]) children();                   // local z points out, to the wall
module mute_m() on_mute(){ color("crimson") translate([-MUTE[0]/2,-MUTE[1]/2,-3.6-MUTE[2]]) cube(MUTE); color("silver"){ translate([0,0,-3.6]) cylinder(d=6,h=9); translate([0,0,PT+2.2]) cylinder(d=2.6,h=10); } }
module mute_nut() on_mute() color("silver") translate([0,0,PT+0.4]) cylinder(d=9.5,h=1.8,$fn=6);    // its own nut, outside: it clamps the holder and the wall
module mute_hole() on_mute(){ translate([0,0,-5]) cylinder(d=MUTEB+0.45,h=10); }                       // G1: 6.8 for a bush of 6 or 6.35
module mute_holder() color("salmon") intersection(){ cylinder(r=PIPE_RI,h=400); on_mute() difference(){ translate([-11,-11,-3.6]) cube([22,22,3.6]); translate([0,0,-5]) cylinder(d=MUTEB+0.45,h=10); for(y=[-8.2,8.2]) translate([0,y,-1.5]) cylinder(d=2.7,h=3); } }   // a plate, curved to the wall, between the switch and the wall; the switch's own nut outside clamps both
module mute_pegs() on_mute() for(y=[-8.2,8.2]) translate([0,y,-1.2]) cylinder(d=2.3,h=1.3);   // two pegs on the wall stop the holder turning; the switch's own nut clamps it

/* the 24 V lead comes in through one hole low on the back left, with a split plug; its 2.1 mm plug goes up into the socket */
CA=25; ZCB=256; JX=-25; JZ=180;           // the socket stands upright behind the light board, open at the top; the lead comes in just under the collar
LEAD24=4.0; LEADUSB=3.5;                // the two leads through the gland, placeholders: MEASURE each; its bore is 0.2 under it (the electronics engineer's rule)
// C7 and the electronics engineer: the 24 V lead and the Pi's micro-USB lead come in through one 13 mm hole, its axis
// falling 15 degrees outward so water runs out; the micro-USB plug passes the hole first, then a TPU plug with two bores
// and two slits closes round both leads, bedded in neutral-cure silicone. The leads' sizes MEASURE (4.0 and 3.5 assumed).
// A drip loop: the lead runs down the collar's slot to z 228, below this hole, before it comes up into it.
module on_cable() rotz(CA) translate([0,PIPE_RI,ZCB]) rotate([-105,0,0]) children();
module cable_hole() on_cable() translate([0,0,-5]) cylinder(d=13,h=14);
module gland() color([.15,.15,.17]) on_cable() difference(){ union(){ translate([0,0,-1.5]) cylinder(d=13.2,h=PT+4); translate([0,0,PT+2.5]) cylinder(d=17,h=2); }   // the flange clears the sloping wall
  for(q=[[-3.2,LEAD24-0.2],[3.4,LEADUSB-0.2]]) translate([q[0],0,-3]){ cylinder(d=q[1],h=10,$fn=24); translate([-0.3,-10,0]) cube([0.6,10,10]); } }
module jack_m() color("black") translate([JX-JACK[0]/2,44-JACK[1]/2,JZ]) cube(JACK);
module jack_holder() difference(){ intersection(){ translate([JX-JACK[0]/2-2.4,44-JACK[1]/2-2.4,JZ+10]) cube([JACK[0]+4.8,40,14]); cylinder(r=PIPE_RI+0.5,h=400); }
  translate([JX-JACK[0]/2-0.2,44-JACK[1]/2-0.2,JZ-6]) cube(JACK+[0.4,0.4,30]); }                  // a collar from the back wall; a cable tie round the socket's lower end

/* ================= the turning: plate, motor, gears ================= */
SVP=[CD*cos(SVA),CD*sin(SVA)];
module on_sv() translate([SVP[0],SVP[1],SVB]) rotz(SVA+90) children();               // the motor's own frame: shaft on z, case along x
module ser0047() { color("royalblue"){ translate([-6.05,-SV[1]/2,0]) cube(SV); difference(){ translate([-11.3,-SV[1]/2,SV_EZ]) cube([33.4,SV[1],SV_ET]); for(x=SV_E) translate([x,0,10]) cylinder(d=2,h=20); } }
  color("gold") translate([0,0,SV[2]]) cylinder(d=4.8,h=4); color("white") translate([0,0,SV[2]+0.6]) cylinder(d=20,h=2); }   // the round horn, 20 across: MEASURE
module pinion() color("orange") on_sv() translate([0,0,ZG0-SVB]) difference(){ union(){ cylinder(d=23.6,h=2.6); translate([0,0,2.6]) linear_extrude(6) rotate(180/Z1) gear2d(Z1,GM); }
  translate([0,0,-0.1]) cylinder(d=20.8,h=2.1); translate([0,0,-1]) cylinder(d=6,h=20); for(a=[0,180]) rotz(a) translate([6.5,0,0]) cylinder(d=1.8,h=20); }   // two screws into the horn's holes: MEASURE
// C8: the stops' posts 9 across with a foot, so a stall's 14 N bends them at about 3 MPa, not 10; set so the tab meets them at about 40 degrees
SP_A=61;
HD=26;                                     // D1: the hub, 26 across (0.7: 24), so its wall round the 16 mm cable bore is 5 thick
HF=12;                                     // its two flats, 24 apart, carry the turn
ZHS=ZT0+6+3.4;                             // D1: the gear's two screws, 3.4 above the teeth's top (116.7)
HGA=[-20,200];                             // D1: their angles: both reachable from the front with the front shell off
HSEAT=17.5; HPIL=9.0;                     // N4: the screws' heads sit on 7 mm pads at r 17.5, so an M2.5 x 8 ends at r 9.5, in a pilot that stops at r 9.0, 1.0 outside the 16 mm cable bore
module pan_plate() color("cadetblue") difference(){
  union(){ intersection(){ translate([0,0,ZPP+0.15]) cylinder(r=PIPE_RI-1.4,h=3.7,$fn=fine*2); translate([-80,-26,ZPP-1]) cube([160,120,10]); }
    translate([0,0,80]) cylinder(d=HD+8,h=ZG0-80,$fn=60);                                         // N5: the hub gear rests on this boss: the turning end hangs from it
    for(x=SV_E) on_sv() translate([x,0,ZPP+3.7-SVB]) cylinder(d=6,h=SVB+SV_EZ-ZPP-3.7,$fn=30);
    probe_clip();
    for(s=[-1,1]) rotz(SVA+180+s*SP_A) translate([21,0,ZPP+3.7]){ cylinder(d=9,h=ZG0-0.6-ZPP-3.7,$fn=36); cylinder(d1=14,d2=9,h=3,$fn=36); } }
  translate([0,0,70]) cylinder(d=HD+2*G_TURN,h=60,$fn=72);                                          // G1: the hub's bearing, 0.2 round it
  on_sv() translate([-6.35,-SV[1]/2-0.3,-1]) cube([SV[0]+0.6,SV[1]+0.6,40]);
  for(x=SV_E) on_sv() translate([x,0,ZPP-SVB]) cylinder(d=1.7,h=40); }
// D1: the gear's boss rises 16 above its face, above its teeth, and its two M2.5 x 8 go in radially at z 120.1 through
// the boss into the hub's round wall, cutting their thread 4.5 deep in a 2.2 pilot; a spot face seats each head
// the hub gear sits on the plate's boss (N5); its teeth start 0.6 above the pinion's, so they pass over the pinion's horn plate (23.6 across) with 0.6 between, on a 5.4 face (horn thickness MEASURE)
module hub_gear() color("orange") difference(){ union(){ for(a=HGA) rotz(a) translate([14,0,ZHS]) rotate([0,90,0]) cylinder(d=7,h=HSEAT-14,$fn=30); translate([0,0,ZT0+0.6]) linear_extrude(5.4) gear2d(Z2,GM); translate([0,0,ZG0]) cylinder(d=34,h=16,$fn=72); rotz(SVA+180) translate([18,-3,ZG0-5]) cube([6,6,11]); }
  translate([0,0,ZG0-1]) intersection(){ cylinder(d=HD+2*G_SLIP,h=30,$fn=72); translate([-20,-HF-G_SLIP,0]) cube([40,2*(HF+G_SLIP),30]); }
  for(a=HGA) rotz(a) translate([0,0,ZHS]) rotate([0,90,0]){ cylinder(d=M25H,h=30,$fn=20); translate([0,0,HSEAT]) cylinder(d=6,h=10,$fn=30); } }
module servo_pan() on_sv() ser0047();
// the body's DS18B20 as it stood until 0.16, in the clip the turning plate still has (the electronics engineer's pick, 22 December): on its own 12 x 10 board beside the turning motor,
// in the motor's air. The board stands on edge in a printed clip on the plate, its face across the turn, 47 to 57 out
// from the axis at 50 degrees, just outside the motor's case (r 28 to 40) and the pinion (tip 12.5 round its shaft);
// the sensor faces the motor's side, and a straight XH 3-way header on the other face points along the wall toward the
// back, so its plug's 3 wires run on round the wall to the tie point and up to the sensors' board.
// JST XH sheet (jst-mfg.com eXH.pdf, read 22 December 2026): header 9.9 x 5.75, 7 high; mated with its plug 9.8 high.
PRB_A=50; PRB_R=52; PRB_B=[10,1.6,12];      // its angle, its middle's radius, the board (radial, thick, tall: the 12 x 10 board stood on its 10 side; ours)
PRB_ZB=ZPP+3.85+3.15;                       // the board's lower edge, 3.15 above the plate so it clears the shells' groove ring (z 92 at r 56.6)
module on_prb() translate([PRB_R*cos(PRB_A),PRB_R*sin(PRB_A),ZPP+3.85]) rotz(PRB_A) children();   // local x out, local y along the turn (toward the back), z up
module probe_clip() on_prb() difference(){ union(){ translate([-6,-2.6,-0.2]) cube([10.4,5.2,6.7]); translate([-6.6,-2.6,-0.2]) cube([2.2,5.2,8.9]); translate([-6.6,-2.6,-0.2]) cube([2.2,3.3,3.15+PRB_B[2]-1+0.2]); } translate([-5.4,-1,3.15]) cube([15.4,2,20]); }
// printed with the plate: a slot 2 wide (0.2 each side), open at its outer end, and (P3) a post at the board's inner edge
// whose groove holds that edge, on the plug's side to just under the header (z 8.7) and on the other side to 1 below the board's top, so pulling the plug along the turn can't tip the board out; a dab
// of neutral-cure silicone at the slot's open end keeps it from lifting. Unplug with a finger on the board's top edge
/* 0.16: the body's probe stands above the Pi now, on the back shell, where it reads the pipe's air on its way out. The clip above stays on the turning plate until the
   turning motor's own probe is drawn in its place. The new clip is the same slot and post, grown out of the wall on a 45 degree foot; the wall closes the slot's outer end */
BPA=70; BPZ=186-3.15;                       // its angle, and its frame's foot: the board from z 186 to 198, r 47 to 57
module on_bp() translate([PRB_R*cos(BPA),PRB_R*sin(BPA),BPZ]) rotz(BPA) children();
module body_probe_clip() intersection(){ cylinder(r=PIPE_RI+0.1,h=400,$fn=fine*2); on_bp() difference(){
  union(){ translate([-6.6,-2.6,-0.2]) cube([15,5.2,6.7]); translate([-6.6,-2.6,-0.2]) cube([2.2,5.2,8.9]); translate([-6.6,-2.6,-0.2]) cube([2.2,3.3,3.15+PRB_B[2]-1+0.2]);
    hull(){ translate([-6.6,-2.6,-0.2]) cube([15,5.2,0.1]); translate([7.4,-2.6,-14.2]) cube([1,5.2,0.1]); } }
  translate([-5.4,-1,3.15]) cube([10.7,2,20]); } }
module probe_m() on_bp(){ color("darkgreen") translate([-PRB_B[0]/2,-PRB_B[1]/2,3.15]) cube(PRB_B);
  color("black") translate([-2.3,-0.8-3.6,6.7]) cube([4.6,3.6,4.5]);                                   // DS18B20, TO-92, toward the motor (its legs, MEASURE)
  color("white") translate([-4.95,0.8,3.15+PRB_B[2]-0.3-5.75]) cube([9.9,9.8,5.75]); }               // XH 3-way header with its plug in, 9.8 off the board
// the lead, 3 x 0.22 mm2, an XH plug at each end, drawn 3.5 round: from the probe's plug round the back wall, through the
// tie point, to the 3-way socket on the sensors' board's lower edge; 62 of its 150 mm drawn, the rest a loop at the tie
SKT=[-22.35,PSY+SB_Z+1.6+9.8,PSZ-SB[1]/2+1+5.75/2];   // the sensors' board's socket's plug face (top entry, plugged from the back), middle
function on_bp_pt(p)=[PRB_R*cos(BPA)+p[0]*cos(BPA)-p[1]*sin(BPA),PRB_R*sin(BPA)+p[0]*sin(BPA)+p[1]*cos(BPA),BPZ+p[2]];
TIE_A=88; TIE_Z=109; TIE_U=[78,211]; TIE_F=[[325,112],[325,177],[215,177]];     // the tie points, each its angle and height: the low one, the upper one, and the front shell's three
function wall_pt(a,r,z)=[r*cos(a),r*sin(a),z];
LEADP=[on_bp_pt([0,0.8+9.8+1.8,3.15+PRB_B[2]-0.3-5.75/2]), wall_pt(TIE_A,55.5,178), wall_pt(TIE_A,55.5,126), wall_pt(TIE_A,53,117), wall_pt(TIE_A,53,TIE_Z),
       [52*cos(104),52*sin(104),113], [-20,48.5,120], SKT+[0,1.8,0]];
module lead_m(p,d) for(i=[0:len(p)-2]) hull(){ translate(p[i]) sphere(d=d,$fn=16); translate(p[i+1]) sphere(d=d,$fn=16); }
function lead_l(p,i=0)= i>len(p)-2?0:norm(p[i+1]-p[i])+lead_l(p,i+1);
module probe_lead_m() color([.85,.75,.2]) lead_m(LEADP,3.5);
// 0.16: the two leads through the gland, drawn along the way they are to be laid, as thick as they are assumed. The USB lead goes round the mute switch, through the upper tie,
// over the body's probe, between the power tray's lower post and the Pi's upper one, and down to the Pi's plug at the right
USBP=[wall_pt(112,55,252), wall_pt(106,54,238), wall_pt(105,54,214), wall_pt(96,53,211), wall_pt(TIE_U[0],53,TIE_U[1]), wall_pt(60,55,206), wall_pt(54,56.5,188), wall_pt(42,57,184.5), wall_pt(29,57,179), wall_pt(25.5,57,160), [46.5,24.5,154.5]];
DCP=[wall_pt(118,55,252), wall_pt(118,52,236), [JX,44,JZ+JACK[2]+2.2]];
module usb_lead_m() color([.2,.2,.22]) lead_m(USBP,LEADUSB);
module dc_lead_m() color([.25,.25,.27]) lead_m(DCP,LEAD24);
// the tie point, on the back shell's wall: a block with a tunnel for a 2.5 cable tie round the lead (and its slack loop)
// 0.16: every tie point stands on a 45 degree foot, and there are four more. A loose cable near the bench radar seemed to set it off, so no lead may hang in front of or beside it:
// one beside the upper opening, for the USB lead and a later fan's; and on the front shell one right under the radar for the PIR's lead, and one each side over it for the speaker's
module tie_block(a,z) rotz(a) difference(){ intersection(){ union(){ translate([55,-4,z-4]) cube([6,8,8]); hull(){ translate([55,-4,z-4]) cube([6,8,0.1]); translate([59.5,-4,z-8.5]) cube([1.5,8,0.1]); } } cylinder(r=PIPE_RI+0.1,h=400,$fn=fine*2); }
  translate([56.4,-6,z-1.5]) cube([1.8,12,3]); }

/* ================= the turning end: arms, floor, hub, and the two pins the ball turns on ================= */
AW=19;                                    // the arms' half width at the pins
function w(z)= z<=0 ? AW : AW+47.5*(1-sqrt(max(0,1-pow(min(z/60,1),2))))+max(0,z-57)*4;
module arm_region() rotate([90,0,90]) linear_extrude(200,center=true) union(){ circle(r=AW,$fn=60); polygon(concat([for(z=[0:2:80]) [w(z),z]],[for(z=[80:-2:0]) [-w(z),z]])); }
ZF=61;                                    // the floor's top
ZHT=ZG0+17;                               // the hub's top
ZHW=66;                                   // C7: the cables cross the floor from here up, above the drains' level (64)
module hood_body() difference(){
  union(){ intersection(){ difference(){ translate([0,0,-58]) cylinder(r=PR,h=ZF+58,$fn=fine*2); sphere(SG,$fn=fine*2); } arm_region(); }
    translate([0,0,ZF-1]) rotate_extrude($fn=fine*2) polygon([[46,0],[PR,0],[PR,ZH1-ZF-0.5],[PIPE_RI,ZH1-ZF+1],[46,ZH1-ZF+1]]);   // the top ring, its top falling outward so rain runs off
    ring(46,47.8,ZH1-0.01,ZSK);                                                                  // the skirt inside the shells
    translate([0,0,ZF-1]) cylinder(d=HD,h=ZHT-ZF+1,$fn=72); }                                      // the hub
  translate([0,0,ZF+0.8]) cylinder(d=16,h=100,$fn=48);                                              // the cables' way up the hub; the floor under it stays shut
  translate([0,-7,ZHW]) cube([20,14,9]);                                                            // they come in from the right, above the water's level
  translate([0,0,ZG0-4]) difference(){ cylinder(d=HD+1,h=40,$fn=72); translate([-20,-HF,-1]) cube([40,2*HF,50]); }
  for(a=HGA) rotz(a) translate([0,0,ZHS]) rotate([0,90,0]) translate([0,0,HPIL]) cylinder(d=M25P,h=20,$fn=16);   // D1: the gear's two screws cut their own thread here; N4: the pilot stops at r 9.0, 1.0 short of the cable bore
  // C7: the cables' channel in the right arm now runs inside the top ring and opens into the cup only above z 66,
  // so water on the floor can't follow the cables down to the pin and into the ball
  difference(){ translate([46.5,-8,16]) cube([PR-1.5-46.5,16,ZHW+6-16]); sphere(SG+1.6,$fn=fine); }
  translate([40,-7,ZHW]) cube([7.5,14,6]);
  translate([PR-3,-8,16]) cube([3.1,16,12]);                                                         // and its window into the right cap
  for(a=[45,135,225,315]) rotz(a) hull() for(y=[-2,2]) translate([40,y,ZF+1.5]) rotate([0,90,0]) cylinder(d=3,h=25,$fn=16);   // P9: each a slot 7 wide and 3 tall, so a patch of mesh has more open area before it clogs;   // C7: four drains from the floor out through the ring; N2: each behind a stainless mesh patch (drain_mesh)
  xcyl(22.4,40,80); xcyl(25.4,-80,-40);                                                              // the two pins' holes
  for(s=[-1,1]) hull(){ translate([s>0?FPF:-PR-1,0,0]) rotate([0,90,0]) cylinder(d=30.4,h=PR+1-FPF); for(q=FLS) translate([s>0?FPF:-PR-1,q[0],q[1]]) rotate([0,90,0]) cylinder(d=7.4,h=PR+1-FPF); }   // the flanges' pockets
  for(s=[-1,1],q=FLS) if(INSERTS) translate([s>0?FPF-M25IL-0.2:-PR-1,q[0],q[1]]) rotate([0,90,0]) cylinder(d=INS,h=PR+1-FPF+M25IL+0.2,$fn=20); else translate([s*FPF,q[0],q[1]]) rotate([0,s*90,0]) own(M25P,M25IL+0.2); }   // inserts M2.5 x 4; N6, N6b: each hole ends at x 56.6, 0.2 past the insert, 1.0 short of the ball's room at its inner edge
module hood() color([.88,.89,.9]) hood_body();
module drain_mesh() color([.6,.6,.62]) for(a=[45,135,225,315]) rotz(a) intersection(){ ring(45.6,46,ZF,ZF+4.5); translate([0,-6,0]) cube([60,12,200]); }   // N2, P9: four patches of the speaker's stainless mesh, 12 x 4.5, against the cup's wall over each drain, bedded in silicone round all four edges; water passes through the mesh
FLS=[[-16*sin(40),16*cos(40)],[16*sin(40),16*cos(40)]];   // the flange screws: 16 from the pin's axis, 40 each side of straight up (D6: 2 x M2.5 x 6 each)
FLO=1.5; FPF=PR+FLO-2.7;                // N6: the flanges stand 1.5 out of the arms, inside the side caps' room (which reaches PR+3.6), so their pockets' floors sit at 60.8 and the insert holes stop 1.1 short of the ball's room
module flange(s) hull(){ translate([s>0?PR+FLO-2.5:-PR-FLO,0,0]) rotate([0,90,0]) cylinder(d=30,h=2.5); for(q=FLS) translate([s>0?PR+FLO-2.5:-PR-FLO,q[0],q[1]]) rotate([0,90,0]) cylinder(d=7,h=2.5); }
PB_D=15;                                   // C4: the right pin's bore, 15 (0.7: 12): the ribbon's 22-pin end, about 12 wide, passes flat, then the 21 wires on their bare crimps
module pin_r() color([.7,.71,.73]) difference(){ union(){ xcyl(22,50.5,PR+FLO); flange(1); }
  xcyl(PB_D,40,80); for(q=FLS) translate([PR+FLO-3,q[0],q[1]]) rotate([0,90,0]) cylinder(d=M25H,h=5); }    // the ball's right pole turns on it
module pin_l() color([.7,.71,.73]) difference(){ union(){ xcyl(25,-PR-FLO,-50); flange(-1); }
  xcyl(20.6,-52.1,-48.9); xcyl(7.4,-54,-48.9); xcyl(3.4,-80,-40);
  for(q=FLS) translate([-PR-FLO-1,q[0],q[1]]) rotate([0,90,0]) cylinder(d=M25H,h=5); }               // the nodding motor's horn sits in its recess and is screwed to it (draft 0.6)
module side_cap(s) color([.88,.89,.9]) difference(){ hull(){ translate([s*PR,0,0]) rotate([0,s*90,0]) cylinder(r=19.5,h=6,$fn=60); translate([s*PR,0,34]) rotate([0,s*90,0]) cylinder(r=9,h=1,$fn=40); }
  hull(){ translate([s*(PR-1),0,0]) rotate([0,s*90,0]) cylinder(r=18,h=4.6,$fn=60); translate([s*(PR-1),0,32]) rotate([0,s*90,0]) cylinder(r=7.5,h=1,$fn=40); } }   // it snaps over the pin's flange; in the right one the cables climb
// P1, P2: each layer is cut to the length of the face it sticks to, wrapped and trimmed to butt: the inner one 2 pi x 47.8 = 300.3,
// the outer one 2 pi x (47.8 + one layer) = 306.6 for 1.0 felt. The inner layer's joint is at the front (-y), the outer's at the
// back (+y), drawn as 0.2 cuts so they show; the strip is 3.5 wide (z 75.5 to 79)
FJA=[270,90]; FLEN=[for(k=[0,1]) 2*PIC*(47.8+k*FT1)];
module felt() color([.3,.3,.3]) for(k=[0,1]) difference(){ ring(47.8+k*FT1,47.8+(k+1)*FT1,ZS0-0.5,ZS0+3); rotz(FJA[k]) translate([40,-0.1,ZS0-1]) cube([15,0.2,5]); }   // two layers of 1 mm sticky acrylic felt on the skirt; soft

/* ================= the cap, the collar and the wall plate ================= */
CAPA=[90,215,325];                        // one post in the back shell, two in the front, clear of the speaker and the Pi
module cap() color("gainsboro") difference(){
  union(){ hull(){ ring(PIPE_RI,PR,ZS1,ZTOP-10); translate([0,0,ZTOP-10]) rotate_extrude($fn=fine*2) translate([PR-10,0]) circle(r=10); }
    ring(PIPE_RI-2.6,PIPE_RI-0.2,ZS1-6,ZS1+0.01);
    for(a=CAPA) rotz(a) translate([40,0,ZS1+0.2]) cylinder(d=9.4,h=ZTOP-ZS1-1,$fn=30);                 // a boss down to each post
    for(a=[45,135,225,315]) rotz(a) translate([30,0,ZTOP-10]) cylinder(d=7,h=9,$fn=30);             // and one for each of the later light's inserts
    translate([0,0,ZTOP-8]) difference(){ cylinder(d=18,h=7,$fn=48); translate([0,0,-1]) cylinder(d=14,h=6,$fn=48); } }   // and a ring where its cable comes through
  difference(){ translate([0,0,ZS1-7]) cylinder(r=PIPE_RI-2.6,h=ZTOP-ZS1+7-3); for(a=CAPA) rotz(a) translate([40,0,ZS1]) cylinder(d=9.4,h=40,$fn=30); for(a=[45,135,225,315]) rotz(a) translate([30,0,ZTOP-10]) cylinder(d=7,h=20,$fn=30); translate([0,0,ZTOP-8]) cylinder(d=18,h=20,$fn=48); }
  for(a=CAPA) rotz(a) translate([40,0,ZS1-1]){ cylinder(d=M25H,h=40,$fn=20); translate([0,0,15]) cylinder(d=M25C+0.8,h=40,$fn=30); }   // M2.5 x 20: the head 14 above the post, 4 into its insert
  // C7: no holes for the strong light yet: its four bosses and the ring round the middle mark where they are drilled when it comes

  pipe_groove(); }
module cap_posts() color("gainsboro") for(a=CAPA) rotz(a) translate([40,0,ZS1-12]) difference(){ union(){ cylinder(d=7.4,h=12,$fn=30); translate([0,-3,0]) cube([PIPE_RI-40+0.5,6,5]); hull(){ translate([0,-3,0]) cube([PIPE_RI-40+0.5,6,0.1]); translate([PIPE_RI-41,-3,-12]) cube([1.5,6,0.1]); } }
  if(INSERTS){ translate([0,0,12-M25IL-0.6]) cylinder(d=INS,h=6,$fn=20); translate([0,0,12-M25IL-0.6-3]) cylinder(d=M25H,h=4,$fn=20); } else translate([0,0,12]) own(M25U,M25IL+3.6); }   // D4: 3 more below the insert, so the M2.5 x 20 ends 1.6 short of the bottom
module cap_plug(a=CAPA[0]) color("gainsboro") rotz(a) translate([40,0,ZTOP-5]) cylinder(d=M25C+0.8-0.1,h=5,$fn=30);   // C7: a plug over each cap screw's head, in silicone; 3 off
YW=92;                                    // the wall, 30 behind the pipe
// C1: the collar clamps. Each half stops 0.4 short of the split, so the two M2.5 x 8 close a 0.8 gap each side and the
// band, 0.1 round the pipe when open, grips it 0.15 tight when shut (the rib then sits 0.1 off the groove's bottom).
// Turned to the door and tightened, the pipe can't turn or rock in it. A pad lower down, 88 below the collar's middle,
// rests on the pipe's back through 1 mm felt, so it can't tip toward the wall; six 4 x 30 screws into 6 mm plugs.
G_CL=0.4;
module collar_band(s) intersection(){ union(){ ring(PR+0.1,PR+5,ZC0,ZC1); ring(PR-0.45,PR+0.2,ZC0+4.4,ZC0+11.6); for(k=[-1,1]) translate([k*(PR+7.5),s>0?4:-3,(ZC0+ZC1)/2]) cube([8,s>0?8:6,ZC1-ZC0],center=true); } translate([0,s*G_CL,0]) half(s); }
module collar_front() color([.12,.12,.13]) difference(){ collar_band(-1); for(k=[-1,1]) translate([k*(PR+7.5),0,(ZC0+ZC1)/2]){ ycyl(M25H,-7,1); ycyl(M25C+0.8,-20,-4); } }
// without inserts the clamp holds a steel nut, never a thread in plastic: this joint keeps the Eye on the wall. An M2.5 nut (DIN 934: 5.0 across its
// flats, 1.75 to 2.0 high) slides in from the band's inside face, which the pipe then covers, so nothing shows outside; its flats lie top and bottom, so
// it can't turn. The same M2.5 x 8 ends 0.3 past the nut when shut. The collar prints on its wall face, so the slot's roof bridges 5.3 with the screw's
// hole in it: two 0.2 steps let each layer land on the one before
NTY=2.5; NTW=2.3; NTF=5.3;                // the slot's front, its width along the screw, and across the nut's flats
module nut_trap(k) { ycyl(M25H,-1,M25IL+2.2); hull() for(x=[0,-k*10]) translate([x,NTY,0]) rotate([-90,0,0]) cylinder(d=NTF/cos(30),h=NTW,$fn=6);
  translate([-NTF/2,NTY-0.2,-M25H/2]) cube([NTF,0.3,M25H]); translate([-M25H/2,NTY-0.4,-M25H/2]) cube([M25H,0.5,M25H]); }
ZPAD=[176,198];                           // C1: the lower pad
module collar_back() color([.12,.12,.13]) difference(){ union(){ collar_band(1); hull(){ translate([-17,PR+3,ZC0]) cube([34,1,ZC1-ZC0]); translate([-30,YW-8,ZC0-34]) cube([60,8,ZC1-ZC0+44]); }
    translate([-30,YW-8,150]) cube([60,8,ZC0-34-150+0.01]);                                           // the wall plate runs down to z 150
    difference(){ hull(){ translate([-12,YW-8-0.01,ZPAD[0]-(YW-8-PR-1)]) cube([24,0.01,ZPAD[1]-ZPAD[0]+(YW-8-PR-1)]); translate([-12,PR+1,ZPAD[0]]) cube([24,0.01,ZPAD[1]-ZPAD[0]]); }   // the pad's arm, its underside at 45 degrees
      translate([0,0,100]) cylinder(r=PR+1,h=150,$fn=fine*2); } }
  translate([0,0,ZC0-1]) cylinder(r=PR+0.1,h=ZC1-ZC0+2,$fn=fine*2);
  for(k=[-1,1]) translate([k*(PR+7.5),0,(ZC0+ZC1)/2]) if(INSERTS) ycyl(INS,-1,M25IL+2.2); else nut_trap(k);   // N1: the hole runs to y 6.2 in an ear 8 deep, so a shut clamp leaves the M2.5 x 8 1.4 short of its end
  for(x=[-20,20],z=[ZC0-26,ZC1+6,160]) translate([x,0,z]){ ycyl(4.6,YW-10,YW+1); ycyl(9,PR,YW-4.5); }   // six 4 x 30 screws into 6 mm wall plugs, 4.5 of plastic under each head
  translate([-6,YW-9,ZC0-40]) cube([12,12,ZC1-ZC0+40]); }                                            // a slot for the lead to the wall
module pad_felt() color([.3,.3,.3]) intersection(){ ring(PR,PR+1,ZPAD[0],ZPAD[1]); translate([-12,0,0]) cube([24,100,400]); }   // C1: 1 mm felt on the pad; soft

/* ================= inside the ball: what draft 0.6 left open ================= */
jx=11; jy=29; zj=-9.9; zw=-16.4; jb_e=[[-2.5,12.6],[18,12.6]];
module ball6(){ for(i=[0,1]) color([.13,.13,.15]) import(str(B6,i,".stl"),convexity=6); color("silver") import(str(B6,"2.stl"),convexity=6);
  color("gainsboro") import(str(B6,"3.stl")); color("limegreen") import(str(B6,"4.stl")); color("lightcyan",.6) import(str(B6,"5.stl"));
  color("burlywood") import(str(B6,"6.stl")); color("royalblue") import(str(B6,"7.stl")); color("khaki") import(str(B6,"8.stl")); color("dimgray") import(str(B6,"9.stl"));
  color("goldenrod") import(str(B6,"12.stl")); color("mediumseagreen") import(str(B6,"13.stl")); color("khaki") import(str(B6,"16.stl")); color("dimgray") import(str(B6,"17.stl")); color("darkcyan") import(str(B6,"18.stl"));
  joint_board_m(); joint_carrier(); lens_sleeve(); ksd_screws(); plug_strip(); }
module joint_board_m() translate([jx,jy,zj]){ color("darkcyan") difference(){ translate([-JB[0]/2,-JB[1]/2,0]) cube([JB[0],JB[1],1.6]); for(x=[-16.5,16.5]) translate([x,0,-1]) cylinder(d=2.2,h=4,$fn=16); }
  color("green") for(s=[-1,1]) translate([-15,s*8.5-3.3,1.6]) cube([28,6.6,12]); color("green") translate([-11,-3.5,1.6]) cube([22,7,12]); }   // XH sockets, about 12 tall: MEASURE
// two M2 x 6 through the 1.6 board. Each pilot goes right through the carrier, so the tip, at z -14.3, clears the ball's wall behind it by 0.3 and the head
// clamps first. They print upright: 1.95 as the PIR holder's (Bambu Lab's guide, for PETG HF), with a 0.2 lead-in, leaving 4.2 of thread: MEASURE
JBP=1.95; JBL=0.2;
module joint_carrier() color("sandybrown") difference(){ union(){ translate([jx-19,jy-6,zw+2]) cube([38,12,2]); for(x=[-16.5,16.5]) translate([jx+x,jy,zw+2]) cylinder(d=5.4,h=zj-zw-2,$fn=24);
    for(q=jb_e) hull(){ translate([q[0],q[1],zw+2]) cylinder(d=7,h=2,$fn=24); translate([q[0],jy,zw+2]) cylinder(d=7,h=2,$fn=24); } }
  for(x=[-16.5,16.5]) translate([jx+x,jy,zj]){ translate([0,0,-8]) cylinder(d=JBP,h=9,$fn=32); translate([0,0,-JBL]) cylinder(d1=JBP,d2=JBP+2*JBL+0.02,h=JBL+0.01,$fn=32); }
  for(q=jb_e) translate([q[0],q[1],zw-10]) cylinder(d=2.9,h=20,$fn=16); }
module lens_sleeve() color("dimgray") translate([31,0,7.4+3.2]) difference(){ cylinder(d=23.6,h=15.8,$fn=60); translate([0,0,-1]) cylinder(d=22.3,h=18,$fn=60); }
  // the 45 degree lens (22 across, 14.5 tall, Rabtron's page) sits on the LED; this sleeve, in draft 0.6's 24 mm tube, keeps it centred, and the window's ledge, about 1 mm over the lens (the check), with a 1 mm silicone ring, holds it down: no screw, no glue
module ksd_screws() color("silver") for(y=[-12,12]) translate([35.1,y,-21.2]) cylinder(d=3,h=8,$fn=16);   // the 60 C switch's two M3 x 8 through its bracket, the strip's foot and the first disc, nuts behind: spacing MEASURE (24 assumed)
module plug_strip() color("tan") translate([15.88-29.7-0.1,-6.2,4.5]) difference(){ cube([6.6,28.4,11]); translate([-1,1.2,-1]) cube([6.4,26,13]); translate([4,4,3]) cube([10,20.4,5]); }   // a U, open toward the back shell's rib, which closes it
  // a printed band round the crimped plugs on the thermal board's pins, so a nod can't pull one off: which pins MEASURE

/* ================= G3: the bench holders. Each part's own stand for the bench, before it goes in the housing. The
   screws cut their own thread here, in either version, so a stand needs no inserts: 2.45 where the hole prints upright (the
   three boards' stands) and 2.2 where it prints sideways (the radar's, the PIR's and the ball's). ================= */
module bench_feet(w,h) for(x=[-w/2+6,w/2-6],y=[-h/2+6,h/2-6]) translate([x,y,-6]) cylinder(d=10,h=6,$fn=30);
module bench_board(e) let(w=2*max([for(q=e) abs(q[0])])+16, h=2*max([for(q=e) abs(q[1])])+16) color("lightsteelblue") difference(){ union(){ translate([-w/2,-h/2,0]) cube([w,h,3]); bench_feet(w,h);
    for(q=e) translate([q[0],q[1],0]) cylinder(d=7.4,h=15,$fn=30); }
  for(q=e) translate([q[0],q[1],15]) own(M25U,10); translate([-w/2+14,-h/2+14,-1]) cube([w-28,h-28,5]); }   // the tray screws to it as it does to the shell, 15 off the bench
module bench_board_light() bench_board(LB_E);
module bench_board_power() bench_board(PB_E);
module bench_pi() bench_board(PS_E);
// the radar's stand is the S5 coupon: a 3.9 mm flat of the same ASA, its holder on two posts 21 behind it, as in the shell
module bench_radar() color("lightsteelblue") difference(){ union(){ translate([-50,-30,0]) cube([100,60,TF]); for(s=[-1,1]) translate([s*42,0,TF]) cylinder(d=7.4,h=YRA+8.6-YFI,$fn=30);
    translate([-50,-34,-40]) cube([100,4,80+TF]); }                                              // a foot along its lower edge stands it up
  for(s=[-1,1]) translate([s*42,0,TF+YRA+8.6-YFI]) own(M25P,YRA+8.6-YFI-3); }                    // an M2.5 x 8 here in either version: an x 6 has only 2.8 to bite
module bench_pir() color("lightsteelblue") difference(){ union(){ translate([-35,-25,0]) cube([70,50,TF]); translate([0,0,TF]) cylinder(r=14.5,h=PIRR); for(s=[-1,1]) translate([s*PIRX,0,TF]) cylinder(d=7.4,h=PIRE,$fn=30);
    translate([-35,-29,-30]) cube([70,4,60+TF]); }
  translate([0,0,-1]) cylinder(d=PIRD+0.4+2*PE,h=20); for(s=[-1,1]) translate([s*PIRX,0,TF]){ cylinder(d=PIRPP,h=20); translate([0,0,PIRE]) rotate([90,0,0]) lead(PIRPP,PIRCH[1],0); } }
// the ball's stand: two arms copied from the turning end (the sphere's room, the pins' holes, the flanges' pockets at
// 60.8), 70 above the bench; N7: each flange screw cuts its own thread in a 2.2 pilot through 3.3 mm of plastic, and
// the pilot stops 1.9 short of the ball's room
module bench_yoke() color("lightsteelblue") difference(){ union(){ translate([-PR-6,-35,0]) cube([2*PR+12,70,4]);
    for(s=[-1,1]) translate([s>0?48:-PR-1,-AW,0]) cube([PR+1-48,2*AW,70+AW]); }
  translate([0,0,70]) sphere(SG,$fn=fine*2);
  for(s=[-1,1]) translate([0,0,70]){ xcyl(s>0?22.4:25.4,s>0?40:-80,s>0?80:-40); hull(){ translate([s>0?FPF:-PR-1,0,0]) rotate([0,90,0]) cylinder(d=30.4,h=PR+1-FPF); for(q=FLS) translate([s>0?FPF:-PR-1,q[0],q[1]]) rotate([0,90,0]) cylinder(d=7.4,h=PR+1-FPF); } }
  for(s=[-1,1],q=FLS) translate([s>0?57:-PR-1,q[0],70+q[1]]) rotate([0,90,0]) cylinder(d=M25P,h=PR+1-57,$fn=16);
  }   // the ball, 56 round, hangs 14 clear of the base
// the turning stand: the shells' bottom ring copied (z 76 to 86, the felt's lip 0.6 tall at r 49.3, N8), with a D-shaped
// rim that keys the plate as the shells do, on three legs outside the turning end's reach, 70 up so the ball hangs clear
module bench_turn() color("lightsteelblue") translate([0,0,70]) difference(){
  union(){ ring(RB,PIPE_RI+23,ZS0,ZS0+0.6); ring(RBU,PIPE_RI+23,ZS0+0.6,ZPP+3); for(a=[30,150,270]) rotz(a) translate([PIPE_RI+18,0,-70]) cylinder(d=10,h=ZS0+70+1,$fn=30);
    rotz(TIE_A) translate([58.5,-4,ZPP+2.9]) cube([6,8,TIE_Z+4-ZPP-2.9]);     // P5: the tie point's post, 0.3 outside the plate's rim, as the back shell's block but 3.5 farther out
    translate([0,0,-70]) difference(){ cylinder(r=PIPE_RI+24,h=3,$fn=fine*2); translate([0,0,-1]) cylinder(r=PIPE_RI+12,h=5,$fn=fine*2); } }   // legs 72.6 out at their nearest: the side caps reach 70.7
  rotz(TIE_A) translate([59.9,-6,TIE_Z-1.5]) cube([1.8,12,3]);                                   // the tie's tunnel
  intersection(){ translate([0,0,ZPP]) cylinder(r=PIPE_RI-1.3,h=10,$fn=fine*2); translate([-80,-26.3,ZPP]) cube([160,120,10]); } }

/* ================= G1 and the fastener table: every screw, where its head sits, which way it goes in, its length;
   part="fasteners" echoes them, and the checker follows each one through its hole and back along its driver ================= */
FRONT_SET="shell_front radar_holder radar_m radar_shield pir_holder pir_m speaker_holder speaker_m mesh collar_front";
OWN=INSERTS?"into an insert":"own thread in a 2.2 pilot"; OWNU=INSERTS?"into an insert":"own thread in a 2.45 pilot";
function fasteners()= concat(
  [for(s=[-1,1],z=ZSEAM) ["seam",[s*55.5,6,z],[0,-1,0],10,str("M2.5 x 10",INSERTS?" ":", ",OWN),"seam_plug vent_low_blank"]],
  [for(v=[VL,VU],k=[-1,1],z=v[6]) [v==VL?"low cover":"upper cover",concat(pol(1,v[0])*(VD+VC)+pol(1,v[0]+90)*k*v[5],[z]),concat(-pol(1,v[0]),[0]),6,str("M2.5 x 6",INSERTS?" ":", ",OWN),"ALL_BUT shell_back shell_front mute_nut mute_m"]],
  [for(a=CAPA) ["cap",[40*cos(a),40*sin(a),ZS1+14],[0,0,-1],20,str("M2.5 x 20",INSERTS?" ":", ",OWNU),"cap_plug"]],
  [for(k=[-1,1]) ["collar clamp",[k*(PR+7.5),-4,(ZC0+ZC1)/2],[0,1,0],8,INSERTS?"M2.5 x 8 into an insert":"M2.5 x 8 into a steel nut","",2*G_CL]],
  [for(x=[-20,20],z=[ZC0-26,ZC1+6,160]) ["wall",[x,YW-4.5,z],[0,1,0],30,"4 x 30 into a 6 mm plug","ALL_BUT collar_back"]],
  [for(s=[-1,1],q=FLS) ["pin flange",[s*(PR+FLO),q[0],q[1]],[-s,0,0],6,str("M2.5 x 6",INSERTS?" ":", ",OWN),s>0?"cap_r":"cap_l"]],
  [for(a=HGA) ["hub gear",[HSEAT*cos(a),HSEAT*sin(a),ZHS],[-cos(a),-sin(a),0],8,"M2.5 x 8, own thread in a 2.2 pilot",FRONT_SET]],
  [for(s=[-1,1]) ["radar holder",[s*42,YRA+11.8,ZRC],[0,-1,0],INSERTS?6:8,INSERTS?"M2.5 x 6 into an insert":"M2.5 x 8, own thread in a 2.2 pilot","FRONT_ONLY"]],
  [for(s=[-1,1]) ["PIR holder",[s*PIRX,YFI+PIRY,ZP],[0,-1,0],6,"M2.5 x 6, own thread in a 2.2 pilot","FRONT_ONLY"]],
  [for(s=[-1,1]) ["PIR board",[s*PIRH/2,YFI+PIRY+PIRB[2],ZP],[0,-1,0],6,"M2 x 6, own thread in a 1.95 pilot","FRONT_ONLY"]],
  [for(s=[-1,1],z=ZKE) ["speaker holder",[s*28.5,YKE+2.2,z],[0,-1,0],6,str("M2.5 x 6",INSERTS?" ":", ",OWN),"FRONT_ONLY"]],
  [for(q=LB_E) ["light tray",[q[0],LBY,LBZ+LB[0]/2+q[1]],[0,1,0],6,str("M2.5 x 6",INSERTS?" ":", ",OWN),str(FRONT_SET," power_tray power_m pi_bracket pi_stack_m")]],
  [for(q=PB_E) ["power tray",[q[0],PBY,PBZ+PB[0]/2+q[1]],[0,1,0],6,str("M2.5 x 6",INSERTS?" ":", ",OWN),str(FRONT_SET," pi_bracket pi_stack_m")]],
  [for(q=PS_E) ["Pi bracket",[q[0],PSY,PSZ-q[1]],[0,1,0],6,str("M2.5 x 6",INSERTS?" ":", ",OWN),FRONT_SET]]);
module echo_fasteners() for(f=fasteners()) echo(F=f);

module fixed_printed(){ shell_front(); shell_back(); cap(); pan_plate(); radar_holder(); pir_holder(); speaker_holder(); light_tray(); power_tray(); pi_bracket(); mute_holder(); gland();
  for(s=[-1,1],z=ZSEAM) seam_plug(s,z); for(a=CAPA) cap_plug(a); vent_cover(VL,false); vent_cover(VU,true); }
module fixed_bought(){ radar_m(); radar_shield(); probe_m(); probe_lead_m(); pir_m(); speaker_m(); mesh(); light_m(); power_m(); pi_stack_m(); mute_m(); mute_nut(); jack_m(); mic_seals(); pad_felt(); servo_pan(); pinion(); vent_mesh(); usb_lead_m(); dc_lead_m(); }
module turning(p,t){ rotz(-p){ hood(); pin_r(); pin_l(); side_cap(1); side_cap(-1); hub_gear(); felt(); drain_mesh(); } ballframe(p,t) ball6(); }
module wall_parts(){ collar_front(); collar_back(); }
module whole(p,t){ fixed_printed(); fixed_bought(); turning(p,t); wall_parts(); }

/* ================= what each export or picture asks for ================= */
module piece(n){
  if(n=="shell_front") shell_front(); if(n=="shell_back") shell_back(); if(n=="cap") cap(); if(n=="cap_plug") cap_plug(); if(n=="seam_plug") seam_plug();
  if(n=="pan_plate") pan_plate(); if(n=="radar_holder") radar_holder(); if(n=="pir_holder") pir_holder(); if(n=="speaker_holder") speaker_holder();
  if(n=="light_tray") light_tray(); if(n=="power_tray") power_tray(); if(n=="pi_bracket") pi_bracket(); if(n=="mute_holder") mute_holder(); if(n=="gland") gland();
  if(n=="hood") hood(); if(n=="pin_r") pin_r(); if(n=="pin_l") pin_l(); if(n=="cap_r") side_cap(1); if(n=="cap_l") side_cap(-1); if(n=="hub_gear") hub_gear(); if(n=="pinion") pinion();
  if(n=="collar_front") collar_front(); if(n=="collar_back") collar_back();
  if(n=="joint_carrier") joint_carrier(); if(n=="lens_sleeve") lens_sleeve(); if(n=="plug_strip") plug_strip();
  if(n=="radar_m") radar_m(); if(n=="radar_shield") radar_shield(); if(n=="pir_m") pir_m(); if(n=="speaker_m") speaker_m(); if(n=="light_m") light_m(); if(n=="power_m") power_m(); if(n=="pi_stack_m") pi_stack_m();
  if(n=="mute_m") mute_m(); if(n=="mute_nut") mute_nut(); if(n=="jack_m") jack_m(); if(n=="servo_pan") servo_pan(); if(n=="felt") felt(); if(n=="pad_felt") pad_felt(); if(n=="mic_seals") mic_seals(); if(n=="mesh") mesh();
  if(n=="joint_board_m") joint_board_m(); if(n=="drain_mesh") drain_mesh(); if(n=="probe_m") probe_m(); if(n=="probe_lead_m") probe_lead_m(); if(n=="ksd_screws") ksd_screws();
  if(n=="bench_board_light") bench_board_light(); if(n=="bench_board_power") bench_board_power(); if(n=="bench_pi") bench_pi(); if(n=="bench_radar") bench_radar();
  if(n=="bench_pir") bench_pir(); if(n=="bench_yoke") bench_yoke(); if(n=="bench_turn") bench_turn();
  if(n=="vent_low_blank") vent_cover(VL,false); if(n=="vent_low_mesh") vent_cover(VL,true); if(n=="vent_up_blank") vent_cover(VU,false); if(n=="vent_up_mesh") vent_cover(VU,true);
  if(n=="vent_mesh") vent_mesh(); if(n=="usb_lead_m") usb_lead_m(); if(n=="dc_lead_m") dc_lead_m();
  if(n=="fasteners") { echo_fasteners(); echo(FELT_CUT=FLEN, FELT_JOINTS=FJA); } }
if(part!="view") piece(part);
if(part=="view") whole(pan,tilt);
