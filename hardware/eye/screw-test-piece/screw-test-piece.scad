// Nagwag Eye, bench: a small test piece that shows whether steel screws hold in a thread they cut themselves in ASA.
// DRAFT 0.1. A proposal: nothing here has been printed. Every hole copies one of the housing's, in the version without
// brass inserts, and prints the same way round as the real one: its pilot, lead-in, depth and the thinnest plastic round it.
// Axes: the piece as it lies on the bed, z up. Rows run back from the front: A, B, C, E, D. Columns run from the left:
// "-" the pilot 0.1 narrower, "0" as the housing draws it, "+" 0.1 wider. All sizes in mm.
// "real" marks a size read off the housing's no-insert exports, draft 0.15; "ours" marks a size we choose.
part="view";                // "piece", "strip": each as it lies on the bed. "view", "under", "use": the pictures. "chk_...": the checks at the end

WORDS=true;                 // the engraved letters. The checks leave them out: they only take plastic away, and they make each check slow
STEP=[-0.1,0,0.1];          // the three columns, ours. The slicer lays lines 0.42 wide in layers of 0.2, so less than 0.1 can't be told apart by hand
X=[11,21,31];               // the columns' middles
LEAD=0.3; LEAD2=0.2;        // the 45 degree lead-in at each mouth, M2.5 and M2, real; not counted as thread
U=2.45; S=2.2; U2=1.95;     // the housing's pilots: M2.5 upright, M2.5 sideways, M2 upright (pipe.scad's M25U, M25P and PIRM2)
BASE=2; TOP=7;              // the base's thickness, and the top of the posts in rows B and C, ours

// row A, the shell's seam, sideways: four screws opened at every service. The hole lies along the bed, as the shell stands up to print
A_H=4.6; A_BACK=1.4; A_L=1.94; A_R=2.42; A_Z=5; A_TOP=10;      // depth, plastic behind, left, right: real. Height ours: the real boss is 14 tall
// row B, the camera carrier into the ball's front half, mouth up
B_D=7.4; B_H=5.8; B_Y=11;                                      // post, depth: real
// row C, the three posts that close the ball, mouth up: the thinnest plastic round an upright M2.5
C_D=6; C_H=5.6; C_Y=20;                                        // post, depth: real
// row E, the PIR board into its holder, M2, mouth on the bed, right through: the thinnest plastic round any M2
E_W=3.7; E_L=6.4; E_H=4.6; E_IN=1.9; E_Y=28.2;                 // boss, its height, the hole from its thin side: real
// row D, the camera cover into the carrier, mouth on the bed
D_D=6.5; D_H=4.1; D_T=4.7; D_Y=36;                             // boss, depth, thickness: real

// the strip: what a screw clamps. Its steps are a whole number of 0.2 layers, and never let a screw bite deeper than in the Eye
HOLE25=2.9; HOLE2=2.4;      // the housing's own clearance holes for M2.5 and M2
ST=[["E",1.6,HOLE2],["C",1.6,HOLE25],["AD",2.2,HOLE25],["B",3.0,HOLE25]];      // the rows it serves, thickness, hole
ST_L=[9,9,11,9]; ST_W=8; ST_X=3.2;                             // each step's length, the strip's width, the hole from the step's left end: ours
function stx(i)=i==0?0:stx(i-1)+ST_L[i-1];

// the screws, PiShop's slotted cheese heads: M2.5 head 4.5 x 1.6 and M2 3.8 x 1.3, the largest in DIN 84's table. chk_tip takes each 0.24 too long: an assumed allowance, no source read gives it
function scr(r)= r=="B"?8:6;
function clamp(r)= r=="E"||r=="C"?1.6:r=="B"?3:2.2;
module screw(r,over=0,thin=0){ d=r=="E"?2:2.5; hd=r=="E"?3.8:4.5; hh=r=="E"?1.3:1.6;     // on the mouth at the origin, going down -z
  translate([0,0,clamp(r)]){ translate([0,0,-scr(r)-over]) cylinder(d=thin?1:d,h=scr(r)+over,$fn=32); cylinder(d=hd,h=hh,$fn=40); } }
module driver(r) translate([0,0,clamp(r)+1.2]) cylinder(d=5.5,h=60,$fn=32);      // a 3 mm blade with 1.25 round it

// where each hole's mouth is, turned so that the screw goes in along local -z
module at(r,i) if(r=="A") translate([X[i],0,A_Z]) rotate([90,0,0]) children();
  else if(r=="B") translate([X[i],B_Y,TOP]) children(); else if(r=="C") translate([X[i],C_Y,TOP]) children();
  else translate([X[i],r=="E"?E_Y:D_Y,0]) rotate([180,0,0]) children();
module own(d,h,l) { translate([0,0,-h]) cylinder(d=d,h=h+0.01,$fn=32); translate([0,0,-l]) cylinder(d1=d,d2=d+2*l+0.02,h=l+0.01,$fn=32); }
module hole(r,i) at(r,i) if(r=="A") own(S+STEP[i],A_H,LEAD); else if(r=="B") own(U+STEP[i],B_H,LEAD); else if(r=="C") own(U+STEP[i],C_H,LEAD);
  else if(r=="D") own(U+STEP[i],D_H,LEAD); else own(U2+STEP[i],E_H+1,LEAD2);
module word(t,s,h) if(WORDS) translate([0,0,-h]) linear_extrude(h+0.01) text(t,size=s,font="Liberation Sans:style=Bold",halign="center",valign="center");
COL=["-","0","+"]; ROWS=["A","B","C","D","E"];

module piece() difference(){
  union(){
    difference(){ cube([35.5,D_Y,BASE]); translate([6.8,E_Y-E_IN-1.6,-1]) cube([28.4-1.6,1.6,BASE+2]); }      // the slot leaves row E's thin side free, as the holder's opening does
    for(i=[0:2]){
      translate([X[i]-S/2-A_L,0,0]) cube([A_L+S+A_R,A_H+A_BACK,A_TOP]);
      translate([X[i],B_Y,0]) cylinder(d=B_D,h=TOP,$fn=64);
      translate([X[i],C_Y,0]) cylinder(d=C_D,h=TOP,$fn=64);
      translate([X[i]-E_L/2,E_Y-E_IN,0]) cube([E_L,E_W,E_H]);
      translate([X[i],D_Y,0]) cylinder(d=D_D,h=D_T,$fn=64); } }
  for(r=ROWS,i=[0:2]) hole(r,i);
  for(i=[0:2]) translate([X[i]+(A_R-A_L)/2,(A_H+A_BACK)/2,A_TOP]) word(COL[i],4.4,0.6);                        // the columns, on top of row A
  for(q=[["A",3.8],["B",B_Y],["C",C_Y]]) translate([3.4,q[1],BASE]) word(q[0],5,0.6);
  // read from below, where rows E and D are
  for(q=[["E",E_Y-1.2],["D",D_Y-3]]) translate([3.4,q[1],0]) rotate([180,0,0]) word(q[0],4.4,0.4);
  for(i=[0:2]) translate([X[i],16,0]) rotate([180,0,0]) word(COL[i],6,0.4); }

module strip() difference(){
  union() for(i=[0:3]) translate([stx(i),-ST_W/2,0]) cube([ST_L[i]+(i<3?0.01:0),ST_W,ST[i][1]]);
  for(i=[0:3]){ translate([stx(i)+ST_X,0,-1]) cylinder(d=ST[i][2],h=6,$fn=32); translate([stx(i)+ST_X+2.4+(ST_L[i]-ST_X-2.4)/2,0,ST[i][1]]) rotate(90) word(ST[i][0],i==2?3.3:4.2,0.4); } }
function step(r)= r=="E"?0:r=="C"?1:r=="B"?3:2;
module strip_on(r,i,turn=0) at(r,i) rotate(turn) translate([-stx(step(r))-ST_X,0,0]) strip();

if(part=="piece") piece();
if(part=="strip") strip();
if(part=="view"){ color("dimgray") piece(); translate([0,-16,0]) color("steelblue") strip(); }
if(part=="under") rotate([180,0,0]) color("dimgray") piece();
if(part=="use"){ color("dimgray") piece(); color("steelblue"){ strip_on("B",1); } color("silver") at("B",1) screw("B"); color("silver") at("A",1) screw("A"); color("silver") at("C",1) translate([0,0,4]) screw("C"); }

/* ---- the checks. "chk_x": what is drawn must be empty; "bad_x": it must not be ---- */
R="B"; I=1; TURN=0;         // set from outside: the row, the column, and the strip turned end for end
if(part=="chk_tip") intersection(){ piece(); at(R,I) translate([0,0,-0.01]) screw(R,0.24,1); }                     // the longest screw's tip stays in its hole
if(part=="chk_head") intersection(){ union(){ piece(); strip_on(R,I,TURN); } at(R,I) { translate([0,0,0.01]) difference(){ screw(R); translate([0,0,-50]) cylinder(d=9,h=50+clamp(R)); } driver(R); } }
if(part=="chk_strip") intersection(){ piece(); at(R,I) translate([0,0,0.01]) rotate(TURN) translate([-stx(step(R))-ST_X,0,0]) strip(); }
if(part=="chk_screws") for(r=ROWS,q=ROWS,i=[0:2],j=[0:2]) if(r<q||(r==q&&i<j)) intersection(){ at(r,i) screw(r); at(q,j) screw(q); }        // all fifteen in at once
if(part=="bad_tip") intersection(){ piece(); at("D",1) translate([0,0,-clamp("D")+0.01]) screw("D",0,1); }              // with no strip under its head, a x 6 runs into the end of row D's hole
if(part=="bad_screws") intersection(){ at("C",1) screw("C"); at("C",1) translate([3,0,0]) screw("C"); }            // two heads 3 apart do meet
