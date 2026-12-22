// Nagwag Eye, bench: the clip that holds a DS18B20 temperature probe against the case of a DFRobot SER0047 motor.
// DRAFT 0.2, 22 December 2026. A proposal: nothing here has been printed, and no size was measured on a real motor.
// One clip for each motor. It is held on by two cable ties that go right round the motor's case; no glue, no solder.
// Axes, the motor's own frame: the shaft is on z, z 0 is the case's base, x runs along the case away from the shaft, and
// +y is the broad side WITHOUT the label, where the metal can shows through the plastic. All sizes in mm.
// MEASURE marks a size no maker's drawing gives; "ours" marks a size we choose; every other size names its source.
part="view";                // "print": the clip as it lies on the bed. "view": on the motor. "chk_...": the checks at the end
probe="steel";              // "steel": the steel-tipped probe, the one picked. "bare": a bare DS18B20 in its TO-92 case, kept as a choice and not exported

/* ================= the probe: change these to the one that was bought ================= */
PROBE_D=6;                  // across. PiShop's page, read 22 December 2026, the electronics engineer's pick that day. MEASURE
PROBE_L=30;                 // long, the same page. MEASURE. The tail and the tie on the lead move with it, so a 35 long probe needs only this number
PROBE_CHIP=4;               // the sensor's middle from the closed tip: no source gives it, assumed. MEASURE by warming the tip
BARE_D=4.8;                 // the round back's width: 4.44 to 5.21 on TI's TO-92 drawing LP0003A (4215214/C), JEDEC TO-226 AA; Analog's own didn't load
BARE_T=3.7;                 // flat face to round back: 3.17 to 4.19, the same drawing
BARE_L=4.8;                 // the body's length: 4.32 to 5.34, the same drawing
LEAD_D=(probe=="steel")?4:3;    // the steel probe's cable, 4 (PiShop's page); the bare one's three insulated wires, about 3 bundled (MEASURE)
PAD=1.0;                    // the thermal pad before it is squeezed, 1 thick (the electronics engineer's pick, 22 December 2026)
PADS=[20,6];                // the strip cut from it, along the case and up it: ours. Narrower than the groove, so the walls of the clip never rest on it

/* ================= the motor: DFRobot's own drawing, in its SER0047 data sheet, page 2 (the product page as of 2-17-20) ================= */
SV=[22.9,12.2,28.5];        // the case, and its top over the base
SV_X0=-6.05;                // the case's shaft end: (33.4 - 22.9)/2 = 5.25 of ear each end, and 8.6 to the hole; taken as in pipe.scad. MEASURE
EAR_Z=18.3; EAR_T=2.7; EAR_L=33.4; EAR_H=[-8.6,19.4];     // the ears' underside, thickness, span, and their holes from the shaft
SHAFT_H=4;                  // the shaft over the case
CAN_X=11.4; CAN_D=7.2; CAN_Z=[4,17];     // the metal can inside, scaled off DFRobot's photo SER0047_Dim_02.jpg against 22.9: about 0.5 either way. MEASURE
WIRE_Z=2.5; WIRE=[5.2,1.4]; // the four wires leave the shaft end near the base (the same photo and drawing). MEASURE

/* ================= the clip, ours ================= */
GX=0.4;                     // room at each end of the case, before the printer's error of 0.15 (pipe.scad's PE)
AIR=1.2;                    // more than the pad itself, so even a pad squeezed to nothing leaves 0.2 and the clip's face never takes the ties' pull from the probe
FG=PAD+AIR;                 // the clip's face, off the case
ZP=10;                      // the probe's height: within 0.5 of the can's middle, the lower tie over the wires and the upper one under the ear screws' heads
HH=7.4;                     // half the clip's height: z 2.6 to 17.4, so 0.9 stays free under the ears
CK=3.0; CKD=3.0;            // the end cheeks: thickness, and how far they reach past the case's face
CKS=4.2;                    // the cheek at the shaft's end is thicker, since the groove and the two tie windows cut into it: 3.0 is left behind each tie
BACK=2.8;                   // behind the groove
TS=[3.3,6.2]; TD=1.2;       // the two tie slots, from the middle of the probe: outside its 3 mm half width, so a tie passes over and under the steel, never through it. 2.9 wide, for 2.5 wide ties only; their depth
TIE=[2.5,1.1]; TOFF=0;      // a tie: its width, and its thickness (about 1.1, MEASURE); how far it is pushed outward in its slot, for the checks
TWIN=1.4;                   // how far past the end of the clip each window in the tail goes: with TD, 2.6 for a strap about 1.1 thick
LIP=1.8; LIPG=0.2; LIPL=2.5;    // the lip under the case's base: thickness, room as drawn, reach. The clip is pushed up until the lip touches, so any gap seen there later is a slide
FN=[-0.3,1.1];              // the lift notch in the cheek, off the case's face: the face shows inside it from a pad not squeezed to a pad squeezed flat, and outside it once the clip lifts 0.3

/* ================= worked out ================= */
YF=SV[1]/2; X0=SV_X0; X1=SV_X0+SV[0];
D=(probe=="steel")?PROBE_D:BARE_D;
MID=PAD+((probe=="steel")?D/2:BARE_T-BARE_D/2);           // the round part's middle, off the case
AP=MID+D/2*sqrt(2);         // the 90 degree V's point
FL=MID+D/2+0.4;             // the V is cut flat here, 0.4 behind the probe's back, so the probe bears on two lines
BK=FL+BACK;                 // the clip's back, off the case
GW=D/2+0.4;                 // half the groove's width at its mouth
TIP=CAN_X+((probe=="steel")?PROBE_CHIP:BARE_L/2);         // the probe's tip stops here, so the sensor sits over the can's middle
XA=X0-GX-CKS; XB=X1+GX+CK;   // the clip's ends, without its tail
TW=FL-1.8;                  // the tail's side walls stop here, so the lead stands proud and its tie grips it
MARK=TIP-((probe=="steel")?PROBE_L:30);     // the end of the steel tube when the tip is home; for a bare one, where tape on its wires lines up
LT=[MARK-6.8,MARK-3.0]; TONGUE=MARK-10.4;    // the tie on the lead, along x, and the end of the tail

module xz(d0,d1) translate([0,YF+d1,0]) rotate([90,0,0]) linear_extrude(d1-d0) children();      // a shape drawn in x and z, from d0 to d1 off the case
module plan(z0,z1) translate([0,0,z0]) linear_extrude(z1-z0) children();                        // a shape drawn in x and y
module outline() polygon([[XA,-30],[XA,YF+BK-2.5],[XA+2.5,YF+BK],[XB-2.5,YF+BK],[XB,YF+BK-2.5],[XB,-30]]);
module slot(k) { z0=(k>0)?ZP+TS[0]:ZP-TS[1]; plan(z0,z0+TS[1]-TS[0]) difference(){ offset(delta=TWIN) outline(); offset(delta=-TD) outline(); } }
module groove(x0,x1) multmatrix([[0,0,1,x0],[0,1,0,YF],[-1,0,0,ZP],[0,0,0,1]]) linear_extrude(x1-x0)
  polygon([[-GW,-10],[-GW,AP-GW],[-(AP-FL),FL],[AP-FL,FL],[GW,AP-GW],[GW,-10]]);

module clip() difference(){
  union(){
    intersection(){ plan(ZP-HH,ZP+HH) outline(); xz(FG,BK) translate([XA,0]) square([XB-XA,40]); }                                  // the body
    xz(-CKD,FG+1) translate([XA,ZP-HH]) square([CKS,2*HH]);                                                                         // the cheek at the shaft's end
    xz(-CKD,FG+1) translate([XB-CK,ZP-HH]) square([CK,2*HH]);                                                                       // the cheek at the can's end
    intersection(){ plan(-20,40) outline(); xz(-CKD,BK) { translate([XB-CK,-LIPG-LIP]) square([CK,ZP-HH+LIP+LIPG+1]); translate([X1-LIPL,-LIPG-LIP]) square([XB-X1+LIPL,LIP]); } }   // its foot, and the lip under the base, both down to the bed
    xz(TW,BK) translate([TONGUE,ZP-HH]) square([XA+3-TONGUE,2*HH]);                                                                 // the tail
  }
  groove(TONGUE-1,TIP);
  slot(1); slot(-1);                                                                                                               // the two ties; each passes through the tail's root in its own window
  translate([XA-1,YF+FN[0],ZP-HH-1]) cube([CKS+2,FN[1]-FN[0],1.7]);                                                                 // the lift notch, in the lower edge of the cheek at the shaft's end
  translate([TIP-5,YF-1,ZP-HH-1]) cube([5,MID+1,2*HH+2]);                                                                          // the sight gap: the tip and its stop, seen from above and from below
  translate([TIP-1,YF+MID,ZP]) rotate([0,90,0]) cylinder(d=3,h=XB-TIP+2,$fn=32);                                                   // the peep hole: a toothpick from the end touches the tip
  translate([LT[0],YF+BK-TD,ZP-HH-1]) cube([LT[1]-LT[0],TD+1,2*HH+2]);                                                             // the lead's tie, across the tail's back
  for(k=[-1,1]) translate([LT[0],YF,ZP+k*HH-TD]) cube([LT[1]-LT[0],BK+1,2*TD]);                                                    // and up its two sides
  for(k=[-1,1]) translate([MARK-0.5,YF+TW-1,ZP+k*HH-2]) cube([1,2,4]);                                                             // the mark: the steel tube ends here when it is home
}

/* ================= the bought parts, to look at and to check against ================= */
module motor(){              // the can is drawn first, so it shows through the clear case
  color("silver") translate([CAN_X,0,CAN_Z[0]]) cylinder(d=CAN_D,h=CAN_Z[1]-CAN_Z[0],$fn=40);
  color("royalblue",0.55) { translate([X0,-YF,0]) cube(SV-[0,0,5.0]); translate([0,0,20]) cylinder(d=SV[1],h=SV[2]-20,$fn=60); }     // the case, its round boss 5 high (scaled off the drawing)
  color("royalblue",0.55) difference(){ translate([X0+SV[0]/2-EAR_L/2,-YF,EAR_Z]) cube([EAR_L,SV[1],EAR_T]); for(x=EAR_H) translate([x,0,0]) cylinder(d=2,h=40,$fn=20); }
  color("gold") translate([0,0,SV[2]]) cylinder(d=4.8,h=SHAFT_H,$fn=30);
}
module horn() color("dimgray") translate([0,0,SV[2]+1]) cylinder(r=20,h=6,$fn=60);        // the longest arm's whole turn: 20 is assumed, MEASURE
module wires() color("firebrick") translate([X0-14,-WIRE[0]/2,WIRE_Z-WIRE[1]/2]) cube([14,WIRE[0],WIRE[1]]);
module ear_screws() color("silver") for(x=EAR_H) translate([x,0,EAR_Z-1.6]) cylinder(d=4.6,h=1.6,$fn=30);   // a screw head under each ear, 1.6 high: assumed, MEASURE
module pad() color("deepskyblue") translate([X0+SV[0]/2-PADS[0]/2,YF,ZP-PADS[1]/2]) cube([PADS[0],PAD,PADS[1]]);
module lead() color([.15,.15,.15]) translate([(probe=="steel")?MARK:TIP-BARE_L,YF+AP-LEAD_D/2*sqrt(2),ZP]) rotate([0,-90,0]) cylinder(d=LEAD_D,h=(probe=="steel")?26:40,$fn=30);
module sensor() if(probe=="steel") color("gainsboro") translate([MARK,YF+MID,ZP]) rotate([0,90,0]) cylinder(d=PROBE_D,h=PROBE_L,$fn=60);
  else color("black") intersection(){ translate([TIP-BARE_L,YF+MID,ZP]) rotate([0,90,0]) cylinder(d=BARE_D,h=BARE_L,$fn=60); translate([-50,YF+PAD,-50]) cube([100,20,100]); }
module tie_path() hull() { intersection(){ offset(delta=-TD) outline(); translate([-50,YF-CKD]) square([100,40]); } translate([X0,-YF]) square([SV[0],SV[1]]); }
module tie_z(k) plan(ZP+k*((TS[0]+TS[1])/2+TOFF)-TIE[0]/2,ZP+k*((TS[0]+TS[1])/2+TOFF)+TIE[0]/2) children();
module ties(gap=0) color("white") for(k=[-1,1]) tie_z(k) difference(){ offset(r=TIE[1]) tie_path(); offset(delta=gap) tie_path(); }     // each whole loop, as pulled tight
module tie_heads() color("white") for(k=[-1,1]) translate([2,-YF-5,ZP+k*((TS[0]+TS[1])/2+TOFF)-2.25]) cube([5,5,4.5]);                // about 5 x 5 x 4.5, on the label's side: assumed, MEASURE
module lead_tie() color("white") translate([(LT[0]+LT[1])/2-1.25,YF,ZP]) rotate([90,0,90]) linear_extrude(2.5) difference(){ offset(r=1.1) lt2(); lt2(); }
module lt2() hull(){ translate([TW,-HH+TD]) square([BK-TD-TW,2*(HH-TD)]); translate([AP-LEAD_D/2*sqrt(2),0]) circle(d=LEAD_D,$fn=30); }

module on_motor(explode=0) { motor(); wires(); translate([0,explode*0.45,0]) pad(); translate([0,explode,0]) { sensor(); lead(); } translate([0,explode*2,0]) color("darkorange") clip(); }

if(part=="print") translate([0,0,YF+BK]) rotate([-90,0,0]) clip();              // its back on the bed
if(part=="view") { on_motor(); ties(); tie_heads(); lead_tie(); }
if(part=="explode") on_motor(17);
if(part=="cut") intersection(){ union(){ on_motor(); ties(); } translate([-60,-60,-10]) cube([60+CAN_X,120,80]); }                     // cut through the can's middle
/* each check exports what two things share: nothing means they are clear. "chk_bad" must share something, so the check is seen to fail */
SHIFT=0;                    // for chk_path: how far off the case the clip is, on its way in
if(part=="chk_motor") intersection(){ clip(); motor(); }
if(part=="chk_wires") intersection(){ union(){ clip(); ties(); lead_tie(); } wires(); }
if(part=="chk_horn") intersection(){ union(){ clip(); ties(); lead_tie(); } horn(); }
if(part=="chk_ears") intersection(){ union(){ clip(); ties(); tie_heads(); } ear_screws(); }
if(part=="chk_ties") intersection(){ union(){ ties(0.02); tie_heads(); } union(){ sensor(); pad(); lead(); lead_tie(); wires(); ear_screws(); horn(); clip(); translate([0,0.01,0]) motor(); } }     // each tie's whole loop against everything already in place
if(part=="chk_lead_tie") intersection(){ lead_tie(); union(){ sensor(); pad(); ties(); wires(); motor(); } }
if(part=="chk_flat") intersection(){ translate([0,-PAD,0]) clip(); motor(); }                                                       // the pad squeezed to nothing: the clip still does not touch the case
if(part=="chk_lip_stop") intersection(){ translate([0,0,LIPG+0.05]) clip(); motor(); }                                             // pushed up, the lip meets the base, so this must share something
if(part=="chk_probe") intersection(){ clip(); translate([-0.01,-0.02,0]) sensor(); }                                            // moved off its two contact lines by 0.02
if(part=="chk_touch") intersection(){ clip(); translate([-0.01,0.05,0]) sensor(); }                                                    // pressed 0.05 into the groove it must share something: the probe bears on it
if(part=="chk_lead") intersection(){ clip(); translate([0,-0.02,0]) lead(); }
if(part=="chk_path") intersection(){ translate([0,SHIFT,0]) clip(); motor(); }
if(part=="chk_bad") intersection(){ translate([0,-FG-0.1,0]) clip(); motor(); }
// what hangs over nothing as it prints: each slice, pulled in by the layer below it and by HANG. The 3.8 wide tie grooves on the bed are bridges, so HANG is a little over half of that
HANG=1.95; module slice(h) projection(cut=true) translate([0,0,-h]) translate([0,0,YF+BK]) rotate([-90,0,0]) clip();
if(part=="chk_hang") for(h=[0.313:0.4:BK+CKD-0.45]) translate([0,0,h]) linear_extrude(0.1) difference(){ slice(h+0.4); offset(delta=HANG) slice(h); }
if(part=="tie_path") tie_path();
echo(probe=probe, x=[TONGUE,XB], z=[-LIPG-LIP,ZP+HH], off_case=[-CKD,BK], tip=TIP, mark=MARK, middle=MID, face=FG, floor=FL, back_at_slot=(BK-TD)-(AP-TS[0]), groove=2*GW);
