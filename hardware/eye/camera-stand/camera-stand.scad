// A stand for the ball's front half with the camera in it, standing still on a table: no motor, no pins, no screws. Draft 0.1, 27 December 2026. Nothing here has been printed.
// The half lies in four rails cut to its round outside, two inside and two outside. It is heavier in front, so it wants to nod forward and its bottom edge wants to go back: the loose stop is there for that.
// The stop's two arms reach up behind the half's back edge, so a push from the front doesn't nod it back either. The stop's fork also holds one of the half's three closing posts, so the half stands level. A lip in front keeps the ribbon from pushing it out.
// Sizes in mm, in the ball's own frame, as ball/eye6-draft.scad has it: x right as seen from the front, y up, z forward, 0 in the ball's middle. up() stands it on the table.
part="view"; TURN=0;                      // TURN 180: the half the other way up, for a camera whose picture is upside down
MOVE=[0,0,0]; NOD=0; ROLL=0;              // for the checks: the half moved, nodded (plus is face down) or rolled
$fn=96;
R=56; F=32;                               // the ball and its flat face
HB=66;                                    // the ball's middle over the table
G=0.4;                                    // room round the half in the rails, more than the printer's assumed 0.15 on both pieces
RX=12; RW=10; ZB=-17;                     // each inner rail from x 12 to 22, and back to z -17, short of the ball's metal at -18.4
OX=30; OW=7; OF=24;                       // each outer rail, from x 30 to 37 and forward to z 24. The half only lifts out over them when it leans asin(37/56), about 41 degrees; over the inner ones alone it was 23
LG=0.5; LT=3; LY=-34;                     // the lip: its room, its thickness and its top, well under both windows, whose recesses end at y -12.3
BT=4; BX=45; BF=60; BB=50;                // the foot: its thickness, half its width, and how far it goes forward and back. Wide, so a knock doesn't tip it
SG=0.4; ST=4; SS=0.2;                     // the stop: behind the half's back edge, its thickness, and its room in the slot
SY=6.4-HB; TY=BT+0.2-HB; TX=RX-0.25;      // the slot's floor, and the tongue between the rails that keeps the stop in its place sideways
SW=57; STOP=-38; FW=6.8;                  // half its width, its top between the arms, 2 under the closing post at (33,-33), and the forks' width
AX=41; AT=-8;                             // the arms, from x 41 to 57 and up to y -8: clear of that post, whose side is at 36, and of the ribbon at 39
FORK=[[-22,-43.5],[0,-48.5]];             // the post it holds with the drain hole down, and the one with the half the other way up. The posts are 6 across and stand 5 out of the half's back
E="../"; HALF=str(E,"no-insert/ball_front-no-insert.stl"); CARR=str(E,"no-insert/ball_camera_carrier-no-insert.stl"); COVER=str(E,"b7/cam_cover.stl");
use <../ball/eye3-draft.scad>                  // cam_ribbon(), the end of the camera's ribbon and the room it needs to bend
module up() translate([0,0,HB]) rotate([90,0,0]) children();
module rails() difference(){
  union(){ for(s=[-1,1]) translate([s>0?RX:-RX-RW,-HB+0.01,ZB]) cube([RW,LY+HB,F+LG+LT-ZB]);
  for(s=[-1,1]) translate([s>0?OX:-OX-OW,-HB+0.01,ZB]) cube([OW,LY+HB,OF-ZB]); }
  intersection(){ sphere(R+G,$fn=180); translate([-90,-90,-90]) cube([180,180,90+F+LG]); }
  translate([-60,SY,-SG-ST-SS]) cube([120,60,ST+2*SS]); }
module stand() { up() rails(); linear_extrude(BT) offset(8) translate([-BX+8,-BF+8]) square([2*BX-16,BF+BB-16]); }
module stop_b() translate([0,0,-SG-ST]) linear_extrude(ST) difference(){
  union(){ translate([-SW,SY+0.2]) square([2*SW,STOP-SY-0.2]); for(s=[-1,1]) translate([s>0?AX:-SW,SY+0.2]) square([SW-AX,AT-SY-0.2]); translate([-TX,TY]) square([2*TX,20]); }
  for(q=FORK){ translate([q[0]-FW/2,q[1]]) square([FW,60]); translate([q[0],q[1]-0.4]) circle(d=FW); } }
module stop() translate([0,0,SG+ST]) stop_b();                                       // flat on the bed
// ---- what stands in it ----
module put() up() translate(MOVE) rotate([NOD,0,ROLL+TURN]) children();
module half() put() import(HALF,convexity=10);
module ball() up() { import(HALF,convexity=10); import(str(E,"no-insert/ball_back-no-insert.stl"),convexity=10); import(str(E,"b7/2.stl"),convexity=10); }
module cam_at() translate([-31,0,14.4]) children();                                  // the camera's own frame, 0 at the carrier's back, as eye6-draft.scad places it
module camera(){ color("forestgreen") translate([-12.5,-14.4,2.4]) cube([25,23.862,1.12]); color([.15,.15,.17]){ translate([-5.4,-5.4,3.5]) cube([10.8,10.8,3.875]); translate([0,0,3.5]) cylinder(d=5.75,h=6.98); }
  color("ivory") translate([-9.8,3.75,-0.35]) cube([19.61,5.71,2.75]); }            // Raspberry Pi's drawing RP-008153-DS-1
RIB=[[16.76,-25],[15.5,-36],[11,-47],[3,-57],[-9,-67],[-24,-77],[-40,-88],[-52,-100],[-59,-113],[-62,-128]];           // the ribbon's way on from where cam_ribbon ends to the table, y and z in the ball's frame, only as an example
RIB2=[[16.76,-25],[21,-36],[31,-46],[44,-54],[55,-64],[61,-77],[65,-95]];                                              // the same with the half the other way up, where down is the half's own up
module ribbon(P=TURN==180?RIB2:RIB) color("white"){ cam_at() cam_ribbon(); translate([-39,16.56,-25]) cube([16,0.4,28]); for(i=[0:len(P)-2]) hull() for(q=[P[i],P[i+1]]) translate([-39,q[0],q[1]]) rotate([0,90,0]) cylinder(d=0.4,h=16,$fn=8); }
module sees() cam_at() translate([0,0,10.4]) hull(){ cube([5.75,5.75,0.1],center=true); translate([0,0,300]) cube([600*tan(33)+5.75,600*tan(20.5)+5.75,0.1],center=true); }      // 66 by 41 degrees
if(part=="stand") stand(); if(part=="stop") stop();
// ---- the checks: each exports what two things share, and clear means nothing ----
module both(){ stand(); up() stop_b(); }
if(part=="chk_half") intersection(){ both(); half(); }
if(part=="chk_outer") intersection(){ stand(); half(); up() for(s=[-1,1]) translate([s>0?OX-0.5:-OX-OW-0.5,-70,-30]) cube([OW+1,50,70]); }      // the outer rails alone
if(part=="chk_nostop") intersection(){ stand(); half(); }
if(part=="chk_ball") intersection(){ stand(); ball(); }
if(part=="chk_stop") intersection(){ stand(); up() stop_b(); }
if(part=="chk_sees") intersection(){ union(){ both(); half(); } put() sees(); }
if(part=="chk_window") intersection(){ both(); put() for(x=[-31,31]) translate([x,0,F-3]) cylinder(d=26,h=120); }
if(part=="chk_drain") intersection(){ both(); up() translate([0,-R+4,14]) rotate([90,0,0]) cylinder(d=6,h=9); }        // a drop's way out, 5 below the ball
if(part=="chk_ribbon") intersection(){ both(); put() ribbon(); }
if(part=="bad_ball") intersection(){ both(); ball(); }                                // the stop left in with the whole ball
// ---- the pictures ----
module scene(){ color([.55,.62,.72]) stand(); color([.93,.62,.2]) up() stop_b(); color([.23,.24,.28]) half();
  put(){ cam_at(){ camera(); color([.82,.84,.86]) import(CARR); color([.55,.75,.6]) translate([0,0,-2.1]) import(COVER); } ribbon(); } }
if(part=="view") scene();
if(part=="print") { color([.55,.62,.72]) stand(); color([.93,.62,.2]) translate([0,-62,0]) stop(); }
