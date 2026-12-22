// Nagwag Eye, bench: the holder for one bare DFRobot SER0047 motor, with an angle scale and a pointer on its shaft.
// DRAFT 0.2, 22 December 2026: draft 0.1's shape, with the reviewer's rules for the horn and the screws, and more checks. Nothing here has been printed, and no size was measured on a real motor.
// The motor is screwed by its two ears to the back of a plate that leans back; its shaft comes out at the front, where
// the scale is. A foot runs back under the motor and is clamped to the table. Two printed parts: the holder and the pointer.
// Axes, the motor's own frame, the same as the probe clip's: the shaft is on z, z 0 is the case's base, x runs along the
// case away from the shaft, +y is the side the clip sits on, which is up here. All sizes in mm.
// MEASURE marks a size no maker's drawing gives; "ours" marks a size we choose; every other size names its source.
use <../motor-probe-clip/motor-probe-clip.scad>        // read only: the clip, its ties, the probe, its lead and the motor's wires, to check against
part="view";                // "holder", "pointer", "sample": as they lie on the bed. "face": the paper scale. "view", "back": pictures. "chk_...": the checks at the end

/* ================= the motor: DFRobot's own drawing, in its SER0047 data sheet, page 2 ================= */
SV=[22.9,12.2]; SV_X0=-6.05; SV_TOP=28.5; SHAFT_H=4;        // the case, its shaft end, the top of its boss over the base, the shaft over that
EAR_Z=18.3; EAR_T=2.7; EAR_L=33.4; EAR_H=[-8.6,19.4];       // the ears' underside, thickness, span, and their holes from the shaft
CASE_TOP=25.7;              // the case beside the boss: about 4.3 to 4.7 over the ears, off the photo and the drawing's lines. MEASURE

/* ================= the horn: no drawing gives it. MEASURE all of these, set them here and run export.sh before printing the pointer ================= */
HORN_TOP=34;                // the arm's front face over the case's base, with the horn pushed home: 21 (EAR_Z and EAR_T) plus what stands in front of the ears
HORN_W=5;                   // the arm's width 9 from the shaft; the V in the pointer takes 3 to 6.5
HORN_T=2;                   // the arm's thickness
HORN_R=15;                  // the longer arm, from the shaft to its tip: 11 to 15. Longer runs into the blade, shorter leaves the ties nothing to hold
HUB_D=8.4;                  // room round the raised ring and the screw's head in the horn's middle

/* ================= the holder, ours ================= */
PT=5;                       // the plate's thickness: its back on the ears, its front the scale
G=0.3;                      // room round the case in the plate, each side, as the housing's turning plate has
EAR_PILOT=1.8;              // the hole each ear screw cuts its thread in, printed upright: between the housing's 1.7 and 1.95, since the screw isn't known. MEASURE, on the sample
LEAN=25;                    // how far the plate leans back
C0=28;                      // the shaft's height over the table, at z 0
RO=52;                      // the scale's outer edge
W=104;                      // the holder's width
FOOT=[82,5];                // how far the foot runs back, and its thickness
WEB=4;                      // the two side webs
SCREW=4.5; SCREW_B=70; SCREW_X=30;      // two holes for 4 mm wood screws, for a board in place of a clamp
TIE_X=-32; TIE_B=[38,50];   // two slots for a cable tie that holds the wires and the lead to the foot
/* the scale */
R1=34; R2=40; RN=46; NUM=6.5;           // the lines' inner and outer ends, the numbers' middle and height. FAA's rule of 1 in 200: 6.5 reads from 1.3 m
LABELS=[0,20,35,50,70,90]; REACH=35;    // the head's reach, and both bare motors' mark on this bench. 70 is for later: the turning motor's shaft at that reach, once it drives through its 2 to 1 gears
CUT=0.6;                    // the marks' depth
RP=24;                      // the paper scale's inner edge, outside the case's corner and the ear screws

/* ================= the pointer, ours ================= */
GAP=3;                      // its underside over the scale
TIP=38; TAIL=13; BW=11;     // its reach, its tail, its bar's width
VW=3.5; VD=2.2;             // the V: half its mouth, and its depth, cut flat there
TIEP=9; TIEW=3;             // where the two ties go, each side of the shaft, and their notch
EAR_SCREW=8;                // the longest ear screw allowed, under its head: 8 ends 0.3 in front of the plate, 10 ends 2.3 in front, where a low pointer meets it

/* ================= worked out ================= */
ZB=EAR_Z+EAR_T; ZF=ZB+PT; S=sin(LEAN); C=cos(LEAN);
B0=-(-(ZF*S+C0)/C)*S+ZF*C;  // so that b, below, is 0 at the plate's front lower edge
function yz(b,h)=[(b-B0)*S+(h-C0)*C, -(b-B0)*C+(h-C0)*S];   // b back along the table, h up from it, to the motor's y and z
UB=HORN_TOP-(VW-HORN_W/2);  // the pointer's underside over the horn
PTOP=UB+VD+2;               // its flat top, which lies on the bed
module sidecut(x0,x1) multmatrix([[0,0,1,x0],[1,0,0,0],[0,1,0,0],[0,0,0,1]]) linear_extrude(x1-x0) children();     // a shape in y and z, from x0 to x1
module table_frame() multmatrix([[1,0,0,0],[0,S,C,-B0*S-C0*C],[0,-C,S,B0*C-C0*S],[0,0,0,1]]) children();            // x, b, h to the motor's frame

module marks() offset(delta=0.01) offset(delta=-0.01) marks0();      // grown and shrunk by 0.01, so no two marks meet at a single point, which OpenSCAD cannot cut
module marks0() {           // drawn as seen from the front, 0 straight up
  for(a=[-90:5:90]) rotate(-a) { big=(a%10==0); rr=(abs(a)==REACH||abs(a)==2*REACH||a==0);
    translate([-(rr?0.8:0.5),rr?R1-3:big?R1:R1+2.5]) square([rr?1.6:1.0,R2-(rr?R1-3:big?R1:R1+2.5)]); }
  for(a=LABELS,s=[-1,1]) if(a>0||s>0) translate([RN*sin(s*a),RN*cos(a)]) text(str(a),size=NUM,halign="center",valign="center",font="Liberation Sans:style=Bold");
  difference(){ circle(r=R1-3,$fn=120); circle(r=R1-4.2,$fn=120); polygon([[0,0],each [for(a=[REACH:5:360-REACH]) 80*[sin(a),cos(a)]]]); } }     // the band across the reach
module face_shape() { circle(r=RO,$fn=160); }
module holder_plate() difference(){
  translate([0,0,ZB]) linear_extrude(PT) union(){ intersection(){ face_shape(); translate([-80,0]) square([160,80]); } translate([-W/2,-60]) square([W,60.01]); }
  translate([SV_X0-G,-SV[1]/2-G,0]) cube([SV[0]+2*G,SV[1]+2*G,60]);                             // the case goes through
  for(x=EAR_H) translate([x,0,ZB-1]) cylinder(d=EAR_PILOT,h=PT+2,$fn=24);                        // the ear screws, from the back
  translate([0,0,ZF-CUT]) linear_extrude(CUT+1) marks(); }
module holder() difference(){
  union(){ holder_plate();
    for(s=[-1,1]) translate([s*(W/2-WEB/2)-WEB/2,0,0]) sidecut(0,WEB) polygon([yz(1,1),[4,ZB+1],[4,ZB],yz(60,FOOT[1]+3),yz(60,1)]);
    table_frame() translate([-W/2,0,0]) cube([W,FOOT[0],FOOT[1]]); }
  table_frame() translate([-100,-50,-50]) cube([200,250,50]);                                      // everything under the table's top
  translate([-100,-100,ZF]) cube(200);                                                             // and everything in front of the plate
  table_frame() for(s=[-1,1]) translate([s*SCREW_X,SCREW_B,-1]) cylinder(d=SCREW,h=20,$fn=30);
  table_frame() for(b=TIE_B) translate([TIE_X-1.9,b-1.1,-1]) cube([3.8,2.2,20]); }
// the paper scale: the same marks, so it can be turned until its 0 is under the pointer when the motor is at its middle
module ring2() difference(){ intersection(){ face_shape(); rotate(0) translate([-80,-12]) square([160,100]); } circle(r=RP,$fn=120); }
module paper() { marks(); difference(){ ring2(); offset(delta=-0.15) ring2(); } }

module pointer() difference(){
  union(){ translate([-BW/2,-TAIL,UB]) cube([BW,TAIL+HORN_R+1,PTOP-UB]); translate([0,0,UB]) cylinder(d=HUB_D+6,h=PTOP-UB,$fn=48);
    hull(){ translate([-1.6,HORN_R+2,ZF+GAP]) cube([3.2,4,PTOP-ZF-GAP]); translate([-0.6,TIP-0.5,ZF+GAP]) cube([1.2,0.5,PTOP-ZF-GAP]); }
    hull(){ translate([-BW/2,HORN_R,UB]) cube([BW,1,PTOP-UB]); translate([-1.6,HORN_R+5,UB]) cube([3.2,1,PTOP-UB]); } }
  translate([0,HORN_R+0.5,UB]) rotate([90,0,0]) linear_extrude(HORN_R+TAIL+2) polygon([[-VW,-0.01],[-(VW-VD),VD],[VW-VD,VD],[VW,-0.01]]);
  translate([0,0,UB-1]) cylinder(d=HUB_D,h=30,$fn=48);                                             // the horn's ring and its screw, reached from the front
  for(s=[-1,1]) translate([0,s*TIEP,0]) { translate([-20,-TIEW/2,PTOP-1.2]) cube([40,TIEW,5]); for(k=[-1,1]) translate([k*(BW/2+4.4)-5,-TIEW/2,UB-1]) cube([10,TIEW,20]); } }

/* ================= the bought parts, to look at and to check against ================= */
CAN=[11.4,7.2,4,17];         // the metal can inside: its middle from the shaft, its width, its bottom and top, as in the clip. Drawn first, so it shows through the clear case
module servo(shaft=true) {
  color("silver") translate([CAN[0],0,CAN[2]]) cylinder(d=CAN[1],h=CAN[3]-CAN[2],$fn=40);
  color("royalblue",0.6) { translate([SV_X0,-SV[1]/2,0]) cube([SV[0],SV[1],CASE_TOP]); translate([0,0,20]) cylinder(d=SV[1],h=SV_TOP-20,$fn=60); translate([0,-3,20]) cube([11.1,6,SV_TOP-20]); }
  color("royalblue",0.6) difference(){ translate([SV_X0+SV[0]/2-EAR_L/2,-SV[1]/2,EAR_Z]) cube([EAR_L,SV[1],EAR_T]); for(x=EAR_H) translate([x,0,0]) cylinder(d=2,h=40,$fn=20); }
  if(shaft) color("gold") translate([0,0,SV_TOP]) cylinder(d=4.8,h=SHAFT_H,$fn=30); }
ARM=HORN_R;                 // the real arm, for the check of one longer than the pointer was drawn for
HB=max(HORN_TOP-4.5,SV_TOP+0.4);         // the back of the horn's hub: 4.5 long, assumed, and never inside the motor's boss
module horn() color("dimgray") { translate([0,0,HB]) cylinder(d=7,h=HORN_TOP-HB,$fn=40); translate([-HORN_W/2,-ARM+2,HORN_TOP-HORN_T]) cube([HORN_W,2*ARM-2,HORN_T]); }
module pointer_ties() color("white") for(s=[-1,1]) translate([-BW/2+0.6-1.1,s*TIEP-1.25,HORN_TOP-HORN_T-1.1]) difference(){ cube([BW-1.2+2.2,2.5,PTOP-1.2-HORN_TOP+HORN_T+2.2]); translate([1.1,-1,1.1]) cube([BW-1.2,5,PTOP-1.2-HORN_TOP+HORN_T]); }
module tie_heads() color("white") for(s=[-1,1]) translate([-2.5,s*TIEP-2.5,PTOP-1.2]) cube([5,5,5]);
module ear_screws() color("silver") for(x=EAR_H) translate([x,0,EAR_Z]) { translate([0,0,-1.6]) cylinder(d=4.6,h=1.6,$fn=30); cylinder(d=EAR_PILOT-0.1,h=EAR_SCREW,$fn=20); }
module spinning() { pointer(); horn(); pointer_ties(); tie_heads(); }
module sweep() rotate_extrude($fn=90) scale([1.002,1]) {                                                // the whole circle the turning parts pass through, all heights they reach
  translate([0,HB-0.1+DROP]) square([3.7,HORN_TOP-HORN_T-HB+0.1]);                                                // the horn's hub stays on the shaft when DROP lowers the rest
  translate([0,HORN_TOP-HORN_T-1.1]) square([sqrt(pow(max(HORN_R+1,TAIL),2)+pow(BW/2,2)),PTOP+4-(HORN_TOP-HORN_T-1.1)]); translate([HORN_R+1,ZF+GAP-0.05]) square([sqrt(TIP*TIP+1)-HORN_R-1,PTOP-ZF-GAP+0.1]); }
module with_clip() { color("darkorange") clip(); sensor(); lead(); ties(); lead_tie(); wires(); color("white") for(z=TIE_Z) translate([2,-SV[1]/2-5,z-2.25]) cube([5,5,4.5]); }     // the last are its two ties' heads
TIE_Z=[5.25,14.75];         // the middle of the clip's two ties, over the base: ZP less and plus the middle of TS, in the clip's source
PAIR_X=[-3,13.8];           // two 100 x 2.5 ties joined in place of one long one: both heads on the label's side, one near each end of the case, so the longer strap has the least to reach
module pair_heads() color("white") for(z=TIE_Z,x=PAIR_X) translate([x-2.5,-SV[1]/2-5,z-2.25]) cube([5,5,4.5]);
module head_behind() rotate_extrude($fn=90) translate([TIEP-2.5,HORN_TOP-HORN_T-1.1-5]) square([5,5]);          // a pointer tie's head left behind the horn, turned all the way round
DRV=[5,75,20];               // the ear screws' driver: its shaft's width and length, and its handle's width. 75 long is the least the page asks for
module driver() color("silver") for(x=EAR_H) translate([x,0,EAR_Z-1.7]) { translate([0,0,-DRV[1]]) cylinder(d=DRV[0],h=DRV[1],$fn=20); translate([0,0,-DRV[1]-100]) cylinder(d=DRV[2],h=100,$fn=30); }   // straight in from the back, the holder in the hand
CLAMP_B=60.1;               // where the clear foot starts, for the clamp
module clamp_room() table_frame() translate([-W/2,CLAMP_B,FOOT[1]+0.1]) cube([W,60,35]);                    // 22 of clear foot at the back, and 35 up, for a clamp's screw and pad
module slab() table_frame() translate([-150,-150,-20]) cube([300,400,19.99]);

if(part=="holder") translate([0,0,ZF]) rotate([180,0,0]) holder();                                 // its scale on the bed
if(part=="pointer") translate([0,0,PTOP]) rotate([180,0,0]) pointer();                              // its flat top on the bed
if(part=="sample") translate([0,0,ZF]) rotate([180,0,0]) intersection(){ holder_plate(); translate([-14,-11,ZB-1]) cube([39,22,PT+2]); }     // the middle of the plate alone, to try the motor and its screws in
if(part=="face") paper();
if(part=="stand" || part=="view" || part=="back") table_inverse() { color("lightsteelblue") holder(); servo(); ear_screws(); color("crimson") pointer(); horn(); pointer_ties(); tie_heads(); with_clip();
  color("white") translate([0,0,ZF]) linear_extrude(0.1) difference(){ ring2(); marks(); } color("black") translate([0,0,ZF]) linear_extrude(0.12) intersection(){ marks(); ring2(); } }
module table_inverse() multmatrix([[1,0,0,0],[0,S,-C,B0],[0,C,S,C0],[0,0,0,1]]) children();         // the motor's frame to the table's: x, back, up

/* each check exports what two things share: nothing means they are clear. DROP lowers the pointer, for a horn that sits lower than HORN_TOP */
DROP=0; SHIFT=0; HANG=1.95; HSTEP=0.8;
if(part=="chk_motor") intersection(){ holder(); translate([0,0,-0.01]) servo(); }
if(part=="chk_seat") intersection(){ holder(); translate([0,0,0.05]) servo(); }                       // the ears pressed 0.05 on must share something
if(part=="chk_clip") intersection(){ holder(); with_clip(); }
if(part=="chk_clip_path") intersection(){ union(){ holder(); translate([0,0,-0.01]) servo(); } translate([0,SHIFT,0]) clip(); }
if(part=="chk_motor_path") intersection(){ holder(); translate([0,0,-SHIFT-0.01]) servo(); }
if(part=="chk_driver") intersection(){ union(){ holder(); servo(); } driver(); }
if(part=="chk_sweep") intersection(){ union(){ holder(); servo(false); ear_screws(); with_clip(); slab(); } translate([0,0,-DROP]) sweep(); }
if(part=="chk_inside") difference(){ spinning(); sweep(); }                                          // nothing that turns is outside the swept space
if(part=="chk_pair") intersection(){ translate([0,-0.01,0]) pair_heads(); union(){ holder(); servo(); ear_screws(); clip(); sensor(); pad(); lead(); lead_tie(); wires(); table_frame() translate([-W/2,0,FOOT[1]]) cube([W,FOOT[0],3]); } }     // the joined ties' four heads, with 3 to spare over the foot
if(part=="chk_head_behind") intersection(){ servo(); head_behind(); }                                // must share something: why both heads go in front
if(part=="chk_horn") intersection(){ pointer(); translate([0,0,-0.02]) horn(); }
if(part=="chk_horn_seat") intersection(){ pointer(); translate([0,0,0.05]) horn(); }                  // pressed 0.05 into the V it must share something
if(part=="chk_table") intersection(){ slab(); union(){ holder(); servo(); with_clip(); } }
if(part=="chk_clamp") intersection(){ clamp_room(); union(){ holder(); servo(); with_clip(); } }
module slice(h) projection(cut=true) translate([0,0,-h]) children();
module hang(top) for(h=[0.313:HSTEP:top-HSTEP-0.05]) translate([0,0,h]) linear_extrude(0.1) difference(){ slice(h+HSTEP) children(); offset(delta=HANG) slice(h) children(); }     // what prints over nothing, as in the clip's check
if(part=="chk_hang") hang(ZF-yz(FOOT[0],0)[1]) translate([0,0,ZF]) rotate([180,0,0]) holder();
if(part=="chk_hang_pointer") hang(PTOP-ZF-GAP) translate([0,0,PTOP]) rotate([180,0,0]) pointer();
echo(plate=[W,RO-yz(0,0)[0]], shaft_front=(ZF*S+C0), pointer_top=PTOP, underside=UB, blade_bottom=ZF+GAP, lowest_tip=-TIP*C+(ZF+GAP)*S+C0, motor_base=-SV[1]/2*C-2*S+C0, foot_clear=FOOT[0]-60, print_height=ZF-yz(FOOT[0],0)[1]);
