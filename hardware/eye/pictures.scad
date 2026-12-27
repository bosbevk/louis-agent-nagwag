// The pipe's pictures, from the same STLs the checks read: a cut-away, an exploded view, the gear path and the printed pieces laid out.
// Renders only: none of them proves a fit.
pic="cut"; pan=0; tilt=0;
S="cut/"; B="b7/";
CUT=false; XR=(pic=="cut");    // the cut-away is drawn as an X-ray: the front shell, the cap and the collar see-through
module st(n,c,a=1) if(len(c)==4) color(c) import(str(S,n,".stl"),convexity=8); else if(CUT) intersection(){ color(c,a) import(str(S,n,".stl"),convexity=8); translate([-200,-200,-400]) cube([200.01,400,900]); } else color(c,a) import(str(S,n,".stl"),convexity=8);
module bb(i,c,a=1) if(CUT) intersection(){ color(c,a) import(str(B,i,".stl"),convexity=8); rotate([-90,0,0]) translate([-200,-200,-400]) cube([200.01,400,900]); } else color(c,a) import(str(B,i,".stl"),convexity=8);
GREY=[.86,.87,.88]; DARK=[.13,.13,.15];
module ballparts(){ bb(0,DARK); bb(1,DARK); bb(2,"silver"); bb(3,"gainsboro"); bb(4,"limegreen"); bb(5,"lightcyan",.6); bb(6,"burlywood"); bb(7,"royalblue"); bb(8,"khaki"); bb(9,"dimgray");
  bb(12,"goldenrod"); bb(13,"mediumseagreen"); bb(16,"khaki"); bb(17,"dimgray"); bb(18,"darkcyan");
  st("joint_board_m","darkcyan"); st("joint_carrier","sandybrown"); st("lens_sleeve","dimgray"); st("ksd_screws","silver"); st("plug_strip","tan"); }
module ballframe(p,t) rotate([0,0,-p]) rotate([-t,0,0]) rotate([90,0,0]) children();
FRONT=[["shell_front",XR?[.8,.85,.9,.22]:GREY],["radar_holder","cornflowerblue"],["radar_m",[.1,.2,.45]],["radar_shield",[.72,.45,.2]],["pir_holder","mediumpurple"],["pir_m","white"],["speaker_holder","darkkhaki"],["speaker_m","gray"],["mesh",[.6,.6,.62]]];
BACK=[["shell_back",GREY],["light_tray","sandybrown"],["light_m","darkcyan"],["power_tray","plum"],["power_m","teal"],["pi_bracket","darkseagreen"],["pi_stack_m","forestgreen"],["mute_holder","salmon"],["mute_m","crimson"],["mute_nut","silver"],["seam_plug",GREY],["jack_m","black"],["gland",DARK],["mic_seals",[.25,.25,.25]]];
TURN=[["pan_plate","cadetblue"],["servo_pan","royalblue"],["pinion","orange"],["probe_m","darkgreen"],["probe_lead_m",[.85,.75,.2]]];
PAN=[["hood",GREY],["hub_gear","orange"],["felt",[.3,.3,.3]],["drain_mesh",[.6,.6,.62]],["pin_r",[.7,.71,.73]],["pin_l",[.7,.71,.73]],["cap_r",GREY],["cap_l",GREY]];
TOP=[["cap",XR?[.8,.85,.9,.22]:GREY],["collar_front",XR?[.1,.1,.1,.3]:DARK],["collar_back",DARK],["pad_felt",[.3,.3,.3]],["cap_plug",GREY]];
module group(g,off=[0,0,0]) for(q=g) translate(off) st(q[0],q[1]);
module whole(p,t){ group(FRONT); group(BACK); group(TURN); group(TOP); rotate([0,0,-p]) group(PAN); ballframe(p,t) ballparts(); }
module keep(lo,hi) intersection(){ children(); translate(lo) cube(hi-lo); }

// the cut-away: everything with x > 0 taken off, looked at from the right
if(pic=="cut"){ for(q=FRONT) if(q[0]!="shell_front") st(q[0],q[1]); group(BACK); group(TURN); st("collar_back",DARK); rotate([0,0,-pan]) group(PAN); ballframe(pan,tilt) ballparts();
  color("black") for(t=[["radar, 12.4 behind a 3.9 flat, leaning 1.5 down",[0,-75,150]],["PIR",[0,-80,100]],["speaker",[0,-70,215]],["Pi, sensors' board and microphones",[0,72,152]],["light board",[0,72,232]],["power board",[0,-75,272]],["plate, turning motor and gears",[0,72,98]],["turning end",[0,72,40]],["back collar and wall arm",[0,100,290]]])
    translate([t[1][1]<0?-50:50,t[1][1],t[1][2]]) rotate([90,0,33]) linear_extrude(0.1) text(t[0],size=6.5,halign=t[1][1]<0?"right":"left",valign="center"); }
// the outside where the flat front ends, seen from the front, the right and a little below, with the collar on or off (COLLAR). Drawn for the
// front-shell-top pictures with --imgsize=1500,1300 --camera=230,-560,120,0,-20,232 --colorscheme=Tomorrow --preview
COLLAR=true;
if(pic=="front"){ group(FRONT); group(BACK); group(TURN); st("cap",GREY); if(COLLAR){ st("collar_front",DARK); st("collar_back",DARK); } group(PAN); ballframe(0,0) ballparts(); }
// the back, seen from behind and a little above, the wall arm off. COVERS names the covers in its two openings, and SHELLS where the two shells come from, so an earlier
// draft's can be drawn from the same place. pipe-back: --imgsize=1300,1900 --camera=-150,900,330,0,0,125 --projection=o --viewall; pipe-ball-back: --imgsize=1500,1200 --camera=-190,520,-70,0,0,15
COVERS=["vent_low_blank","vent_up_mesh"]; SHELLS=S;
if(pic=="back"){ group([for(q=concat(FRONT,BACK)) if(q[0]!="mesh" && q[0]!="shell_front" && q[0]!="shell_back") q]); color(GREY) for(n=["shell_front","shell_back"]) import(str(SHELLS,n,".stl"),convexity=8);
  st("cap",GREY); st("cap_plug",GREY); for(n=COVERS) st(n,[.6,.64,.7]); group(PAN); ballframe(0,0) ballparts(); }
// the four covers, each as it lies on the bed: its outside down, its frame up. --imgsize=1900,800 --camera=95,-230,190,95,0,0
if(pic=="covers") for(q=[["vent_low_blank",127.5,108,0,"low, blank"],["vent_low_mesh",127.5,108,62,"low, for the mesh"],["vent_up_blank",62,240,124,"high, blank"],["vent_up_mesh",62,240,184,"high, for the mesh"]])
  translate([q[3],0,0]){ translate([0,0,65]) rotate([-90,0,0]) rotate([0,0,90-q[1]]) translate([0,0,-q[2]]) st(q[0],[.6,.64,.7]); color("black") translate([0,-40,0]) text(q[4],size=5,halign="center"); }
// the exploded view: each part moved out along its way in
if(pic=="explode"){ group(BACK);
  translate([0,0,70]) st("cap",GREY); translate([0,-70,0]) st("collar_front",DARK); translate([0,60,0]) st("collar_back",DARK);
  for(q=FRONT) translate(q[0]=="shell_front"?[0,-260,0]:[0,-170,0]) st(q[0],q[1]);
  group(TURN,[0,0,-30]); translate([0,0,-30]) group([["hub_gear","orange"]],[0,0,40]);
  translate([0,0,-150]) { group([["hood",GREY],["felt",[.3,.3,.3]]]); translate([60,0,0]) group([["pin_r",[.7,.71,.73]]]); translate([-60,0,0]) group([["pin_l",[.7,.71,.73]]]); translate([95,0,0]) st("cap_r",GREY); translate([-95,0,0]) st("cap_l",GREY); }
  translate([0,0,-300]) ballframe(0,0) ballparts(); }
// the gear path: a slice from 95 to 125 mm, seen from above, with the stops
if(pic=="gears"){ group(TURN); rotate([0,0,-pan]) st("hub_gear","orange"); for(a=[-35,35]) rotate([0,0,-a]) st("hub_gear",[1,.6,0,.25]);
  color(GREY) translate([0,0,80]) difference(){ cylinder(r=62,h=2,$fn=192); translate([0,0,-1]) cylinder(r=59.6,h=4,$fn=192); }
  color("black") translate([0,0,130]){ translate([-75,72]) text("from above, the front at the bottom; faint: the hub gear at 35 each way",size=4); translate([-75,-70]) text("motor's pinion, 18 teeth, module 1.25, 20 degree involutes, 0.2 backlash",size=4); translate([-75,-77]) text("hub gear, 36 teeth: 2 to 1, shafts 33.9 apart (33.75 opened 0.15)",size=4);
    translate([-75,64]) text("two stop posts: the tab meets them at 40.25 each way",size=4); translate([-75,-84]) text("SER0047: 180 travel = +-45 here; the driver must hold it to +-35",size=4); } }
// the printed pieces laid out on 220 squares (draft 0.11) (each square is one bed), with their estimated hours (no slicer: see the hand-back)
BOX=[["shell_front",0.0,-29.5,76.0],["shell_back",0.0,29.5,76.0],["cap",0.0,0.0,272.0],["pan_plate",0.0,15.5,80.0],["radar_holder",0.0,-32.0,120.0],["pir_holder",0.0,-45.3,85.2],["speaker_holder",0.0,-36.3,183.4],["light_tray",0.0,27.9,184.0],["power_tray",0.0,-1.1,188.0],["pi_bracket",0.0,16.5,124.3],["mute_holder",0.0,57.8,219.0],["gland",-27.2,56.8,246.0],["collar_front",0.0,-33.7,268.0],["collar_back",0.0,46.2,150.0],["seam_plug",55.4,26.5,107.0],["cap_plug",0.0,40.0,299.0],["hood",0.0,0.0,-19.0],["pin_r",57.0,0.0,-15.0],["pin_l",-56.8,0.0,-15.0],["cap_r",65.0,0.0,-19.5],["cap_l",-65.0,0.0,-19.5],["hub_gear",0.0,0.0,103.1],["pinion",24.0,24.0,108.1],["joint_carrier",11.0,22.1,-14.4],["lens_sleeve",31.0,0.0,10.6],["plug_strip",-10.6,8.0,4.5],["bench_board_light",0.0,0.0,-6.0],["bench_board_power",0.0,0.0,-6.0],["bench_pi",0.0,0.0,-6.0],["bench_radar",0.0,-2.0,-40.0],["bench_pir",0.0,-2.0,-30.0],["bench_yoke",0.0,0.0,0.0],["bench_turn",0.0,0.0,0.0]];
function bx(n)=BOX[search([n],BOX)[0]];
module onbed(n,c) { b=bx(n); translate([-b[1],-b[2],-b[3]]) st(n,c); }
LAY=[["shell_front","front shell"],["shell_back","back shell"],["hood","turning end"],["cap","cap"],["collar_back","collar and wall arm"],["pan_plate","turning plate"],
     ["collar_front","collar front"],["speaker_holder","speaker holder"],["light_tray","light tray"],["power_tray","power tray"],["pi_bracket","Pi bracket"],["radar_holder","radar holder"]];
SMALL=[["hub_gear","hub gear"],["pinion","pinion"],["pin_r","right pin"],["pin_l","left pin"],["cap_r","right cap"],["cap_l","left cap"],["pir_holder","PIR holder"],["mute_holder","mute plate"],
       ["gland","two-bore gland, TPU"],["seam_plug","seam plug x4"],["cap_plug","cap plug x3"],["joint_carrier","joint carrier"],["lens_sleeve","lens sleeve"],["plug_strip","plug band"]];
HRS=[["shell_front","6.2"],["shell_back","6.6"],["cap","3.7"],["pan_plate","1.8"],["radar_holder","0.6"],["pir_holder","0.2"],["speaker_holder","1.2"],["light_tray","0.7"],["power_tray","0.6"],["pi_bracket","0.5"],["mute_holder","0.2"],["gland","0.2"],["collar_front","0.8"],["collar_back","3.6"],["seam_plug","0.1"],["cap_plug","0.1"],["hood","7.3"],["pin_r","0.3"],["pin_l","0.3"],["cap_r","0.4"],["cap_l","0.4"],["hub_gear","0.6"],["pinion","0.3"],["joint_carrier","0.2"],["lens_sleeve","0.2"],["plug_strip","0.1"],["bench_board_light","0.9"],["bench_board_power","1.0"],["bench_pi","0.9"],["bench_radar","2.5"],["bench_pir","1.4"],["bench_yoke","3.4"],["bench_turn","6.5"]];
function hrs(n)=HRS[search([n],HRS)[0]][1];
if(pic=="plate"){ for(i=[0:len(LAY)-1]) translate([(i%4)*250,-floor(i/4)*265,0]){ color([.93,.93,.93]) translate([-110,-110,-1]) cube([220,220,1]);
    color("black") translate([-108,-128,0]) text(str(LAY[i][1],", ",hrs(LAY[i][0])," h"),size=10);
    if(LAY[i][0]=="cap") translate([0,0,32]) rotate([180,0,0]) onbed("cap",GREY); else onbed(LAY[i][0],GREY); }
  for(i=[0:len(SMALL)-1]) translate([(i%7)*145-110,-3*265-40-floor(i/7)*95,0]){ color("black") translate([-35,-45,0]) text(str(SMALL[i][1],", ",hrs(SMALL[i][0])," h"),size=8); onbed(SMALL[i][0],GREY); } }
// G3: the bench holders, each with the part it holds on the bench, drawn to real size on a 220 grid
BEN=[["bench_board_light","light board's stand, its tray screwed on"],["bench_board_power","power board's stand"],["bench_pi","Pi stack's stand, the bracket's pattern"],
     ["bench_radar","radar's stand: a 3.9 coupon 12.4 in front (S5)"],["bench_pir","PIR's stand, its window and silicone ring"],["bench_yoke","ball's stand: both pins and flanges"],["bench_turn","turning stand: plate, motor, gears, ball"]];
if(pic=="bench"){ for(i=[0:len(BEN)-1]) translate([(i%4)*260,-floor(i/4)*300,0]){ color([.93,.93,.93]) translate([-110,-110,-8]) cube([220,220,1]);
    color("black") translate([-108,-132,0]) text(BEN[i][1],size=9); color("lightsteelblue") import(str(S,BEN[i][0],".stl"),convexity=8);
    n=BEN[i][0];
    if(n=="bench_board_light") translate([0,0,15]) rotate([90,0,0]) color("darkcyan") translate([-37,-0.8,-45]) cube([74,1.6,90]);
    if(n=="bench_radar") color([.1,.2,.45]) translate([-7.5,-22,3.9+12.4]) cube([15,44,1.2]);
    if(n=="bench_pir") multmatrix([[1,0,0,0],[0,0,-1,100],[0,1,0,53.4],[0,0,0,1]]){ st("pir_holder","mediumpurple"); translate([0,0.03,0]) pir_m(); }     // the pots up, away from the foot
    if(n=="bench_yoke") translate([0,0,70]) ballframe(0,0) ballparts();
    if(n=="bench_turn") translate([0,0,70]){ group(TURN); group(PAN); ballframe(0,0) ballparts(); } } }
// the PIR in its holder, from behind: left pulled apart in the order it goes together, right as fitted, both on a piece of the front shell
use <pipe.scad>
module screw_y(d,l,dk,k) color("silver") rotate([90,0,0]){ cylinder(d=d,h=l,$fn=24); translate([0,0,-k]) cylinder(d=dk,h=k,$fn=24); }     // its head's seat at y 0, its tip toward the window
module pir_bit() color([.8,.85,.9]) intersection(){ st("shell_front",[.8,.85,.9]); translate([-30,-60,82]) cube([60,30,36]); }
module pir_set(h,m,s25,s2){ pir_bit(); translate([0,h,0]) st("pir_holder","mediumpurple"); translate([0,m+0.03,0]) pir_m();
  for(s=[-1,1]){ translate([s*20.2,-43+s25,100]) screw_y(2.5,6,4.5,1.6); translate([s*14,-41.4+s2,100]) screw_y(2,6,3.8,1.3); } }
// the order it goes together: a numbered dot beside each part and a list below, on a flat layer that faces the camera pic.sh sets for this picture,
// so x and y here are the picture's own pixels, 1800 by 1100 (a view 109.4 high at the camera's 275, drawn 150 nearer)
module flat_on(x,y) translate([43,-18,93]) rotate([62,0,214]) translate([0,0,150]) scale(125/275*109.4/1100) translate([x-900,550-y,0]) children();
module say(x,y,t,z=30,a="left") flat_on(x,y) color("black") linear_extrude(1) text(t,size=z,halign=a);
module dot(x,y,n) flat_on(x,y){ color("firebrick") cylinder(r=24,h=1,$fn=48); translate([0,0,2]) color("white") linear_extrude(1) text(n,size=28,halign="center",valign="center"); }
DOTS=[[300,312,"1"],[45,548,"2"],[265,760,"2"],[838,478,"3"],[190,430,"4"],[602,600,"4"]];
if(pic=="pir"){ pir_set(0,0,0,0); translate([80,0,0]) pir_set(26,52,66,88);
  say(800,75,"pulled apart",42,"center"); say(1475,215,"as fitted",42,"center");
  LIST=["Board onto the back of the holder, the lens through the frame, the pins up","2 screws M2 x 6 through the board's holes, into the holder's small inner holes","Holder and board onto the shell's two posts, the lens through the hole","2 screws M2.5 x 6 through the holder's outer holes, into the posts"];
  for(i=[0:3]){ dot(330,830+i*66,str(i+1)); say(375,841+i*66,LIST[i]); }
  for(d=DOTS) dot(d[0],d[1],d[2]); }
