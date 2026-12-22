// Nagwag Eye, the chosen design with every board, DRAFT 0.5, 2026-12-21. A proposal; nothing here is released for printing.
// The body holds three layers: sensors and speaker on the front wall, two boards on a middle frame, the light board and the Pi on the back lid.
include <eye4-draft.scad>
H=120; Dp=92; W=150; heat=false;
pPIR=[-45,14,91]; pRAD=[61.4,19.6,80]; pHAT=[16.1,18.2,93.6]; pSP=[0,28,30]; pTK=[0,20,66.5]; pLB=[-30,86,60]; pPI=[33.6,86,60]; pUA=[35,86,105]; ua_e=[[-24.6,0],[24.6,0]]; pPB=[-34.5,33.4,73.5]; pSB=[34,33.4,66];
hat_e=[[-18,19.4],[28,-19.5]]; tk_e=[[-28.4,0],[28.4,0]]; lb_e=[[0,-50.6],[0,50.6]]; pb_e=[[30.6,1.5],[-30.6,32.5]]; sb_e=[[0,-30.6],[0,30.6]]; fr=[[-68.3,36.5],[68.3,36.5],[-68.3,104],[68.3,104]]; tp=[[-52,16],[52,16],[-52,74],[52,74]];
module bosses(a,b) for(x=[-a/2,a/2],y=[-b/2,b/2]) translate([x,y,0]) children();
module tray(w,h,a,b,e) difference(){ union(){ translate([-w/2-2.1,-h/2-2.1,0]) cube([w+4.2,h+4.2,2.4]); bosses(a,b) cylinder(d=6.6,h=5); for(q=e) hull(){ translate([q[0],q[1],0]) cylinder(d=7,h=3); translate([abs(q[0])>w/2?sign(q[0])*(w/2-2):q[0], abs(q[1])>h/2?sign(q[1])*(h/2-2):q[1],0]) cylinder(d=7,h=2.4); } } bosses(a,b) translate([0,0,0.4]) cylinder(d=ins_d,h=5); ear_holes(e); translate([-w/2+9,-h/2+9,-1]) cube([w-18,h-18,5]); }
module board(w,h,a,b,top) { color("darkcyan") difference(){ translate([-w/2,-h/2,5]) cube([w,h,1.6]); bosses(a,b) cylinder(d=3.2,h=20); } color("dimgray") difference(){ translate([-w/2+6,-h/2+9,6.6]) cube([w-12,h-18,top]); translate([-w/2+16,-h/2+14,12]) cube([w-32,h-28,top]); } color("green") for(s=[-1,1]) translate([-w/2+9,s*(h/2-5)-4,6.6]) cube([w-18,8,10]); }
module lb_unit() at(pLB){ color("sandybrown") tray(70,90,62,82,lb_e); board(70,90,62,82,20); }
module pb_unit() on_back(pPB){ color("plum") tray(50,80,42,72,pb_e); board(50,80,42,72,18); }
module sbd_unit() on_back(pSB){ color("turquoise") tray(70,50,62,42,sb_e); board(70,50,62,42,15); }
module pi4_unit() at(pPI) rotate([0,0,90]) { pi_mock(); color("darkseagreen") pi_carrier(); }
module tk_mock(){ color("silver") difference(){ translate([-24,-9.5,-1]) cube([48,19,1]); translate([10,-5.5,-2]) cube([11,11,4]); } color("royalblue") translate([-22,-7.5,2]) cube([44,15,1.6]); color("goldenrod") translate([-20,-6,3.6]) cube([26,12,0.05]); color("black") translate([12,-4,-2]) cube([6,8,4]); }
module tk_carrier() color("cornflowerblue") difference(){ union(){ translate([-24.1,-9.6,0]) cube([48.2,19.2,3.6]); ears(tk_e) cylinder(d=7,h=3); translate([-28.4,-3.5,0]) cube([56.8,7,3]); } translate([-22.3,-7.8,2]) cube([44.6,15.6,3]); translate([-20,-6,-1]) cube([40,12,5]); ear_holes(tk_e); }
module tk_unit() at(pTK){ tk_mock(); tk_carrier(); }
module ua_carrier() color("plum") difference(){ union(){ translate([-23.1,-9.6,0]) cube([46.2,19.2,4]); ears(ua_e) cylinder(d=7,h=3); translate([-24.6,-3.5,0]) cube([49.2,7,3]); } translate([-21.3,-7.8,1.5]) cube([42.6,15.6,5]); translate([-17,-5.5,-1]) cube([34,11,5]); ear_holes(ua_e); }
module ua_mock() color("firebrick") translate([-21,-7.5,1.6]) cube([42,15,8]);   // the tracking radar's USB adapter: SIZE ASSUMED
module ua_unit() at(pUA){ ua_mock(); ua_carrier(); }
module upright(e,w,up,zc) difference(){ stand(e,14,w,up,zc); translate([0,-16,-1]) cylinder(d=3.4,h=9); }
module rail() color("slategray") difference(){ translate([-90,-28,0]) cube([270,62,5]); translate([-60,-17.7,-1]) cube([220,3.4,9]); translate([-62,-19.2,-1]) cube([224,6.4,3.6]); for(x=[0,50,100,150]) translate([x-0.5,26,4]) cube([1,8,3]); }   // both radars slide here; marks at 5, 10 and 15 cm between their middles
module mid_frame() color("lightsteelblue") difference(){ union(){ translate([-71.4,31,32.6]) cube([142.8,2.4,77]); for(p=[[pPB,pb_e],[pSB,sb_e]]) on_back(p[0]) translate([0,0,-5]) ears(p[1]) cylinder(d=7.4,h=5); }
  for(p=[[pPB,pb_e],[pSB,sb_e]]) on_back(p[0]) translate([0,0,-4.5]) ears(p[1]) cylinder(d=ins_d,h=5); for(q=fr) translate([q[0],30,q[1]]) rotate([-90,0,0]) cylinder(d=2.9,h=9);
  for(x=[-W/2+pin,W/2-pin]) translate([x,30,H-pin]) rotate([-90,0,0]) cylinder(d=9,h=9); translate([-54,30,45]) cube([39,9,52]); translate([9,30,52]) cube([50,9,28]); for(x=[-73,63.6]) translate([x,30,44]) cube([9.4,9,20]); translate([-20,30,29]) cube([40,9,6]); }
module lid5() difference(){ union(){ color("lightslategray") translate([0,0,H/2]) fwd() translate([0,0,-Dp]) linear_extrude(wall) rrect(W,H,rc); color("steelblue"){ translate([pLB[0],Dp-wall,pLB[2]]) fwd() ears(lb_e) cylinder(d=7.4,h=3); translate([pPI[0],Dp-wall,pPI[2]]) fwd() rotate([0,0,90]) ears(pi_e) cylinder(d=7.4,h=3); } }
  for(x=[-64,64],z=[30,90]) translate([x,Dp-wall-1,z]) rotate([-90,0,0]) cylinder(d=4.3,h=9);
  translate([pLB[0],Dp-1.4,pLB[2]]) fwd() ears(lb_e) cylinder(d=ins_d,h=9); translate([pPI[0],Dp-1.4,pPI[2]]) fwd() rotate([0,0,90]) ears(pi_e) cylinder(d=ins_d,h=9);
  for(x=[-W/2+pin,W/2-pin],z=[pin,H-pin]) translate([x,Dp-wall-1,z]) rotate([-90,0,0]) cylinder(d=2.9,h=9); }
module body3() difference(){ union(){ color("lightsteelblue") difference(){
      translate([0,0,H/2]) fwd() translate([0,0,-Dp+wall]) linear_extrude(Dp-wall) rrect(W,H,rc);
      translate([0,0,H/2]) fwd() translate([0,0,-Dp-1]) linear_extrude(Dp+1-plate) rrect(W-2*wall,H-2*wall,rc-wall);
      at([pPIR[0],plate+9,pPIR[2]]) cylinder(d=pir_d+0.8,h=40); heat_hole();
      for(z=[17:9:44]) translate([-40,2,z]) rotate([35,0,0]) translate([0,-9,-1.5]) cube([80,18,3]);
      translate([-32,yB-10,-1]) cube([53,34,8]); translate([-W/2-1,58,17]) cube([8,40,28]); }
    color("steelblue"){ at(pPIR) postsf(pir_e,pPIR[1]-plate,3); at(pHAT) postsf(hat_e,pHAT[1]-plate,3); at(pTK) postsf(tk_e,pTK[1]-plate,3); at(pSP) postsf(sp_e,pSP[1]-plate,3);
      for(q=fr) translate([q[0],plate-0.5,q[1]]) rotate([-90,0,0]) posts([[0,0]],31-plate+0.5);
      for(x=[-W/2+pin,W/2-pin],z=[pin,H-pin]) translate([x,plate-0.5,z]) rotate([-90,0,0]) posts([[0,0]],Dp-wall-plate+0.5);
      for(q=ps) translate([q[0],yB+q[1],0.2]) cylinder(d=7.4,h=4.7); for(q=tp) translate([q[0],q[1],H-6.6]) cylinder(d=7.4,h=6.5); translate([0,60,H-1]) cylinder(d=11,h=3); } }
  for(q=fr) translate([q[0],26.5,q[1]]) rotate([-90,0,0]) cylinder(d=ins_d,h=6); for(q=ps) translate([q[0],yB+q[1],-0.1]) cylinder(d=ins_d,h=4.6); for(q=tp) translate([q[0],q[1],H-4.7]) cylinder(d=ins_d,h=5); translate([0,60,H-6]) cylinder(d=6.5,h=20); for(x=[-W/2+18,W/2-18]) translate([x,8,-1]) cylinder(d=3,h=8); }
module front_layer(){ at(pPIR){pir_mock(); color("mediumpurple")pir_carrier();} at(pSP){sp_mock(); color("darkkhaki")sp_carrier();} tk_unit(); hat_unit(); }
module fixed(){ front_layer(); clamp(0); clamp(1); translate([0,yB,0]) pan_unit(); }
module p5(i){ if(i==20) body3(); if(i==21) lid5(); if(i==26) at(pPIR){pir_mock();pir_carrier();} if(i==27) at(pRAD){rad_mock();rad_carrier();} if(i==28) at(pSP){sp_mock();sp_carrier();} if(i==29) pi4_unit(); if(i==30) lb_unit(); if(i==31) pb_unit(); if(i==32){clamp(0);clamp(1);} if(i==33) sbd_unit(); if(i==34) tk_unit(); if(i==35) blank(); if(i==36) mid_frame(); if(i==48) hat_unit(); if(i==49) heat_cap();
  if(i==56) tray(70,50,62,42,sb_e); if(i==57) tray(70,90,62,82,lb_e); if(i==54) tray(50,80,42,72,pb_e); if(i==55) tk_carrier(); if(i==62) hat_carrier(); if(i==63) stand(hat_e,14,86,62,34); if(i==41) stand(sb_e,8,92,78,40); if(i==42) stand(lb_e,8,92,118,60); if(i==38) stand(pb_e,8,82,98,48); if(i==39) stand(tk_e,14,66,48,26); if(i==45) stand(rad_e,14,40,60,32); if(i==68) ua_unit(); if(i==69) ua_carrier(); if(i==70) rail(); if(i==71) stand(ua_e,8,60,48,26); if(i==72) mid_frame(); if(i==65) light_base(); if(i==66) light_cap(); }
if(part=="p5") p5(item);
/* ---- the metal back: three aluminium discs in outside air, cut to the ball's shape; the printed wall in front of them closes the ball ---- */
fin=[[-12,3],[-22,2],[-31,2]]; fp=[[-15,0],[15,0]];
module b_back() color(BL) difference(){ union(){ shell(-11.9,0); intersection(){ collars(); translate([0,0,-11.9]) cylinder(r=60,h=11.9); }
    intersection(){ sphere(R-0.6,$fn=80); union(){ translate([0,0,-10.2]) cylinder(r=60,h=1.8); difference(){ translate([0,0,-11.9]) cylinder(r=60,h=3); translate([0,0,-13]) cylinder(r=34.6,h=6); } for(q=bs) translate([q[0],q[1],-11.9]) cylinder(d=9,h=11.9); translate([-2.6,-60,-10]) cube([4.6,120,9.7]); } } intersection(){ sphere(R-shell-0.4,$fn=80); translate([-2.6,-60,-10]) cube([4.6,120,14.2]); } }
  poles(); translate([8.5,-16,-20]) cube([21.8,32,16]); translate([9,-16,-5]) cube([1,32,3]); for(q=bs) translate([q[0],q[1],-60]) cylinder(d=2.9,h=70); in_ball_motor() ears(m_e) translate([0,0,-6.5]) cylinder(d=ins_d,h=5); translate([0,-R-1,-5]) rotate([-90,0,0]) cylinder(d=3,h=8); }
module metal() color("silver") difference(){ union(){ translate([10,-12.5,pad]) cube([19.5,25,3.17]); translate([10,-12.5,-11.95]) cube([3.17,25,pad+13]); translate([10,-12.5,-11.95]) cube([18,25,3.17]);
    intersection(){ sphere(R,$fn=120); for(z=fin) translate([0,0,z[0]-z[1]]) cylinder(r=60,h=z[1]); } for(q=fp) translate([q[0],q[1],-33]) cylinder(d=8,h=20); }
  rotate([0,-90,0]) translate([0,0,R-9]) cylinder(d=28,h=20); rotate([0,90,0]) translate([0,0,R-9]) cylinder(d=28,h=20); for(q=bs){ translate([q[0],q[1],-60]) cylinder(d=2.9,h=60); translate([q[0],q[1],-60]) cylinder(d=9,h=44.9); } }
module frame(){}
module b_light(){ translate([l3,0,pad+3.2]) led_mock(); color("firebrick") translate([13.3,-15,-8.6]) cube([ksd[1],ksd[0],ksd[2]]); color("dimgray") translate([6.9,25,1]) rotate([90,0,0]) cylinder(d=6,h=50); }
module frame_stand() color("slategray"){ translate([-40,-46,0]) cube([80,86,4]); translate([0,0.5,46]) fwd() posts(bs,38); difference(){ translate([-34,0,0]) cube([68,4,84]); } }   // the whole back half stands here: metal, light, switch, probe and motor
if(part=="p4b") p4(item);
/* ---- the wall mount: the body looks 15 degrees down and turns 45 degrees toward the door. toward=-45 for a door on the other side ---- */
dip=15; toward=45; reach=95;
module on_wall_frame() translate([0,Dp,60]) rotate([-dip,0,0]) rotate([0,0,-toward]) translate([0,reach,0]) children();   // local y = 0 is the wall's face
module mount() color("dimgray") difference(){ union(){ translate([-71,Dp,20]) cube([142,5,80]); on_wall_frame() translate([-60,-6,-75]) cube([120,6,150]);
    for(s=[-1,1]) hull(){ translate([s*30-4,Dp,25]) cube([8,5,70]); on_wall_frame() translate([s*30-4,-6,-45]) cube([8,6,90]); } }
  for(x=[-64,64],z=[30,90]) translate([x,Dp-1,z]) rotate([-90,0,0]) cylinder(d=4.3,h=9); on_wall_frame() for(x=[-48,48],z=[-63,63]) translate([x,-20,z]) rotate([-90,0,0]) cylinder(d=5.5,h=40); on_wall_frame() translate([0,-20,0]) rotate([-90,0,0]) cylinder(d=16,h=40); }
if(part=="mount") mount();
module hung(p=0,t=0) translate([0,-reach,0]) rotate([0,0,toward]) rotate([dip,0,0]) translate([0,-Dp,-60]) { body4(false); mount(); translate([0,yB,zB]) rotate([0,0,-p]) turn4(t); }
if(part=="hung"){ hung(pan,tilt); color("wheat") translate([-170,0,-230]) cube([340,12,400]); }

module ball4(){ Y(0); Y(1); Y(2,"silver"); b_win(); translate([c3,0,z3+3.4]) color("black") cylinder(d=6,h=0.1); Y(3,"gainsboro"); Y(4,"limegreen"); }
module body4(b=false){ Y(20,"lightsteelblue"); Y(21,"lightslategray"); at(pPIR) pir_mock(); Y(22,"cadetblue"); Y(23,"slategray"); at(pSP) sp_mock(); if(heat) hat_unit(); else Y(49,"lightslategray"); Y(32,"slategray"); if(b) top_light(); else Y(35,"lightslategray"); }
if(part=="inside5"){ Y(20,"lightsteelblue"); fixed(); translate([-180,0,0]){ Y(36,"lightsteelblue"); pb_unit(); sbd_unit(); } translate([-360,0,0]) translate([0,Dp,0]) rotate([0,0,180]) translate([0,-Dp,0]) { lb_unit(); pi4_unit(); Y(21,"lightslategray"); } }
if(part=="bench5"){ x=[0,68,142,212,300,416,520,610]; 
  translate([x[0],0,0]) on_stand(cam_e,14,46,60,32) translate([-c3,0,3.5-z3]) b_cam(); translate([x[1],0,0]) on_stand(pir_e,14,60,56,32){ pir_mock(); color("mediumpurple")pir_carrier(); }
  translate([x[2],0,0]) on_stand(tk_e,14,66,48,26){ tk_mock(); tk_carrier(); } translate([x[3],0,0]) on_stand(rad_e,14,40,60,32){ rad_mock(); color("royalblue")rad_carrier(); }
  translate([x[4],0,0]) on_stand(pi_e,8,84,68,36){ pi_mock(); color("darkseagreen")pi_carrier(); } translate([x[5],0,0]) on_stand(sp_e,8,124,64,34){ sp_mock(); color("darkkhaki")sp_carrier(); }
  translate([x[6],0,0]) on_stand(m_e,8,60,56,34) translate([0,0,1.7]) motor_unit(); translate([x[7],0,0]) { frame_stand(); translate([0,-37.5,46]) fwd() translate([0,0,15]) { metal(); b_light(); probe_clip(); b_back(); in_ball_motor() motor_unit(); } }
  translate([40,0,-150]) on_stand(lb_e,8,92,118,60){ color("sandybrown") tray(70,90,62,82,lb_e); board(70,90,62,82,20); } translate([170,0,-150]) on_stand(pb_e,8,82,98,48){ color("plum") tray(50,80,42,72,pb_e); board(50,80,42,72,18); }
  translate([300,0,-150]) on_stand(sb_e,8,92,78,40){ color("turquoise") tray(70,50,62,42,sb_e); board(70,50,62,42,15); } translate([430,0,-150]) on_stand(hat_e,14,86,62,34){ hat_mock(); color("mediumseagreen") hat_carrier(); } }

/* ---- the top light: a SKETCH of its size only. One 10 W LED behind a 44 mm lens, its own 90 x 70 board inside; its cooling is not designed ---- */
module top_light() translate([0,0,H+Lh/2+0.4]){ color("lightsteelblue") difference(){ fwd() translate([0,0,-Dp]) linear_extrude(Dp) rrect(W,Lh,8); translate([0,-1,0]) rotate([-90,0,0]) cylinder(d=50,h=30); } color("gainsboro") translate([0,8,0]) rotate([-90,0,0]) cylinder(d=44,h=4); color("lemonchiffon") translate([0,7,0]) rotate([-90,0,0]) cylinder(d=26,h=2); }
