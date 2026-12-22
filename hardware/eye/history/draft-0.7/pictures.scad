// The pipe's pictures, from the same STLs the checks read: a cut-away, an exploded view, the gear path and the printed pieces laid out.
// Renders only: none of them proves a fit.
pic="cut"; pan=0; tilt=0;
S="stl/"; B="b7/";
CUT=false; XR=(pic=="cut");    // the cut-away is drawn as an X-ray: the front shell, the cap and the collar see-through
module st(n,c,a=1) if(len(c)==4) color(c) import(str(S,n,".stl"),convexity=8); else if(CUT) intersection(){ color(c,a) import(str(S,n,".stl"),convexity=8); translate([-200,-200,-400]) cube([200.01,400,900]); } else color(c,a) import(str(S,n,".stl"),convexity=8);
module bb(i,c,a=1) if(CUT) intersection(){ color(c,a) import(str(B,i,".stl"),convexity=8); rotate([-90,0,0]) translate([-200,-200,-400]) cube([200.01,400,900]); } else color(c,a) import(str(B,i,".stl"),convexity=8);
GREY=[.86,.87,.88]; DARK=[.13,.13,.15];
module ballparts(){ bb(0,DARK); bb(1,DARK); bb(2,"silver"); bb(3,"gainsboro"); bb(4,"limegreen"); bb(5,"lightcyan",.6); bb(6,"burlywood"); bb(7,"royalblue"); bb(8,"khaki"); bb(9,"dimgray");
  bb(12,"goldenrod"); bb(13,"mediumseagreen"); bb(16,"khaki"); bb(17,"dimgray"); bb(18,"darkcyan");
  st("joint_board_m","darkcyan"); st("joint_carrier","sandybrown"); st("lens_sleeve","dimgray"); st("ksd_screws","silver"); st("plug_strip","tan"); }
module ballframe(p,t) rotate([0,0,-p]) rotate([-t,0,0]) rotate([90,0,0]) children();
FRONT=[["shell_front",XR?[.8,.85,.9,.22]:GREY],["radar_holder","cornflowerblue"],["radar_m",[.1,.2,.45]],["pir_holder","mediumpurple"],["pir_m","white"],["speaker_holder","darkkhaki"],["speaker_m","gray"],["mesh",[.6,.6,.62]]];
BACK=[["shell_back",GREY],["light_tray","sandybrown"],["light_m","darkcyan"],["power_tray","plum"],["power_m","teal"],["pi_bracket","darkseagreen"],["pi_stack_m","forestgreen"],["mute_holder","salmon"],["mute_m","crimson"],["jack_m","black"],["gland",DARK],["mic_seals",[.25,.25,.25]]];
TURN=[["pan_plate","cadetblue"],["servo_pan","royalblue"],["pinion","orange"]];
PAN=[["hood",GREY],["hub_gear","orange"],["felt",[.3,.3,.3]],["pin_r",[.7,.71,.73]],["pin_l",[.7,.71,.73]],["cap_r",GREY],["cap_l",GREY]];
TOP=[["cap",XR?[.8,.85,.9,.22]:GREY],["collar_front",XR?[.1,.1,.1,.3]:DARK],["collar_back",DARK]];
module group(g,off=[0,0,0]) for(q=g) translate(off) st(q[0],q[1]);
module whole(p,t){ group(FRONT); group(BACK); group(TURN); group(TOP); rotate([0,0,-p]) group(PAN); ballframe(p,t) ballparts(); }
module keep(lo,hi) intersection(){ children(); translate(lo) cube(hi-lo); }

// the cut-away: everything with x > 0 taken off, looked at from the right
if(pic=="cut"){ for(q=FRONT) if(q[0]!="shell_front") st(q[0],q[1]); group(BACK); group(TURN); st("collar_back",DARK); rotate([0,0,-pan]) group(PAN); ballframe(pan,tilt) ballparts();
  color("black") for(t=[["radar, 12.4 behind a 3.9 flat",[0,-75,150]],["PIR",[0,-80,100]],["speaker",[0,-70,215]],["Pi, sensors' board and microphones",[0,72,152]],["light board",[0,72,232]],["power board",[0,-75,272]],["plate, turning motor and gears",[0,72,98]],["turning end",[0,72,40]],["back collar and wall arm",[0,100,290]]])
    translate([t[1][1]<0?-50:50,t[1][1],t[1][2]]) rotate([90,0,33]) linear_extrude(0.1) text(t[0],size=6.5,halign=t[1][1]<0?"right":"left",valign="center"); }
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
  color("black") translate([0,0,130]){ translate([-75,72]) text("from above, the front at the bottom; faint: the hub gear at 35 each way",size=4); translate([-10,-50]) text("motor's pinion, 18 teeth, module 1.25",size=4); translate([-75,-62]) text("hub gear, 36 teeth: 2 to 1, shafts 33.75 apart",size=4);
    translate([-75,64]) text("two stop posts: the tab meets them at 40.25 each way",size=4); translate([-75,-72]) text("SER0047: 180 travel = +-45 here; the driver must hold it to +-35",size=4); } }
// the printed pieces laid out on 220 squares (each square is one bed), with their estimated hours (no slicer: see the hand-back)
BOX=[["shell_front",0.0,-30.3,76.0],["shell_back",0.0,31.0,76.0],["cap",0.0,0.0,272.0],["pan_plate",0.0,16.1,80.0],["radar_holder",0.0,-33.7,121.8],["pir_holder",0.0,-39.9,85.0],
 ["speaker_holder",0.0,-44.1,177.4],["light_tray",0.0,27.9,184.0],["power_tray",0.0,-1.1,188.0],["pi_bracket",0.0,16.5,124.3],["mute_holder",0.0,57.8,219.0],["gland",-26.6,55.8,247.5],
 ["collar_front",0.0,-33.5,268.0],["collar_back",0.0,46.0,234.0],["hood",0.0,0.0,-19.0],["pin_r",56.3,0.0,-15.0],["pin_l",-56.0,0.0,-15.0],["cap_r",65.0,0.0,-19.5],["cap_l",-65.0,0.0,-19.5],
 ["hub_gear",0.0,0.0,103.1],["pinion",23.9,23.9,108.1],["cap_plug",0.0,0.0,299.0],["joint_carrier",11.0,22.1,-14.4],["lens_sleeve",31.0,0.0,10.6],["plug_strip",-10.7,1.2,-12.0]];
function bx(n)=BOX[search([n],BOX)[0]];
module onbed(n,c) { b=bx(n); translate([-b[1],-b[2],-b[3]]) st(n,c); }
LAY=[["shell_front","front shell"],["shell_back","back shell"],["hood","turning end"],["cap","cap"],["collar_back","collar and wall arm"],["pan_plate","turning plate"],
     ["collar_front","collar front"],["speaker_holder","speaker holder"],["light_tray","light tray"],["power_tray","power tray"],["pi_bracket","Pi bracket"],["radar_holder","radar holder"]];
SMALL=[["hub_gear","hub gear"],["pinion","pinion"],["pin_r","right pin"],["pin_l","left pin"],["cap_r","right cap"],["cap_l","left cap"],["pir_holder","PIR holder"],["mute_holder","mute plate"],
       ["gland","split plug"],["cap_plug","cap plug"],["joint_carrier","joint carrier"],["lens_sleeve","lens sleeve"],["plug_strip","plug band"]];
HRS=[["shell_front","6.1"],["shell_back","6.6"],["cap","3.7"],["pan_plate","1.7"],["radar_holder","0.5"],["pir_holder","0.2"],["speaker_holder","0.7"],["light_tray","0.7"],["power_tray","0.6"],["pi_bracket","0.5"],["mute_holder","0.2"],["gland","0.2"],["collar_front","0.8"],["collar_back","2.1"],["hood","7.1"],["pin_r","0.3"],["pin_l","0.3"],["cap_r","0.4"],["cap_l","0.4"],["hub_gear","0.5"],["pinion","0.3"],["cap_plug","0.1"],["joint_carrier","0.2"],["lens_sleeve","0.2"],["plug_strip","0.1"]];     // filled from the checker's table
function hrs(n)=HRS[search([n],HRS)[0]][1];
if(pic=="plate"){ for(i=[0:len(LAY)-1]) translate([(i%4)*250,-floor(i/4)*265,0]){ color([.93,.93,.93]) translate([-110,-110,-1]) cube([220,220,1]);
    color("black") translate([-108,-128,0]) text(str(LAY[i][1],", ",hrs(LAY[i][0])," h"),size=10);
    if(LAY[i][0]=="cap") translate([0,0,32]) rotate([180,0,0]) onbed("cap",GREY); else onbed(LAY[i][0],GREY); }
  for(i=[0:len(SMALL)-1]) translate([(i%7)*145-110,-3*265-40-floor(i/7)*95,0]){ color("black") translate([-35,-45,0]) text(str(SMALL[i][1],", ",hrs(SMALL[i][0])," h"),size=8); onbed(SMALL[i][0],GREY); } }
