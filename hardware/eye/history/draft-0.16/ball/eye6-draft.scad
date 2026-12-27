// Nagwag Eye, DRAFT 0.6, 2026-12-21: a 112 mm ball with a flat face holding camera, thermal sensor and light; the radar and PIR in the body. A proposal; nothing here is released for printing.
// Axes: x right as seen from the front, y back, z up. In the ball: x right, y up, z forward. Numbers below are plain values, because OpenSCAD reads an overriding value in the first file's place.
include <eye5-draft.scad>
R=56; F=32; zB=-67; yB=42; W=150; H=120; Dp=92; heat=false; win=24;                         // R: the ball's radius, F: its flat face
c3=-31; l3=31; wc=30; wl=30; z3=17.9; pad=9.4; tube=24; face=3.4;                           // the two window seats, the camera board's front, the LED pad's back
bs=[[0,48.5],[33,-33],[-22,-43.5]]; sx=24; zw=-16.4;                                          // the three screws that close the ball; the aluminium strip's left face; the printed wall's back face
fin=[[-18.5,2],[-27,2]]; fp=[[-20,0],[20,0]];
module ear_holes3(p,z) for(q=p) translate([q[0],q[1],z-14]) cylinder(d=2.9,h=28);
module disc6(p,z,h,d=7) for(q=p) translate([q[0],q[1],z]) cylinder(d=d,h=h);
/* ---- the thermal sensor: Waveshare's 65 x 30.5 board standing upright, its head on it (Meridian MI0801 sheet v1.0.5, fig. 7) ---- */
tx=4.5; ty=24; ht=19.1; zt=30.01; ux=15.88; uy=38.53;                                       // the lens's middle, the board's front, the lens's tip, the board's right and top edges
hh=[[ux-3.5,uy-3.5],[ux-27,uy-3.5],[ux-3.5,uy-61.5],[ux-27,uy-61.5]]; hb_e=[[-11.5,43.5],[12.5,43.5],[-6,-33.5],[12.5,-33.5]];
module hat6_mock(){ color("royalblue") difference(){ translate([0,0,ht-1.6]) hull() disc6([for(q=hh) [q[0]+(q[0]>tx?0.75:-0.75),q[1]+(q[1]>0?0.75:-0.75)]],0,1.6,5.5); disc6(hh,ht-3,5,2.7); }
  translate([tx,ty,0]){ color("darkgreen") translate([-5.95,-11.275,ht]) cube([11.9,16.475,1.2]); color([.12,.12,.14]){ translate([-6.5,-7.25,ht+1.2]) cube([13,13,3.7]); translate([0,0,ht+4.8]) cylinder(d=10.5,h=2.6); translate([0,0,ht+7.3]) cylinder(d=10,h=3.6); } color("goldenrod") translate([0,0,zt]) cylinder(d=7.6,h=0.05); color("gold") for(s=[-1,1]) translate([s*8.2-1.75,-2.5,ht]) cube([3.5,4,3.4]); }
  color("goldenrod") translate([tx-2.5,-13,ht+0.9]) cube([5,26,0.4]); color("ivory") translate([tx-3.4,-16,ht]) cube([6.8,3.2,1.2]); color("black") translate([-9,-8,ht]) cube([5,5,1]); color("goldenrod") translate([ux-29.7,-18,ht]) cube([5,50,0.8]); color([.2,.2,.2]) translate([ux-29.7,-5,ht-1.6-30]) cube([5.2,26,30]); }   // the last box: ten crimped plugs behind the board, 30 mm deep, the worse of the two cases
module hat6_carrier() color("mediumseagreen") difference(){ union(){ disc6(hh,11.5,6,6.2); for(k=[[0,1],[2,3],[0,2]]) hull(){ disc6([hh[k[0]]],11.5,2.4,6); disc6([hh[k[1]]],11.5,2.4,6); } for(k=[[1,0],[0,1],[3,2],[2,3]]) hull(){ disc6([hh[k[0]]],11.5,2.4,6); disc6([hb_e[k[1]]],11.5,2.4,7); } }
  for(q=hh) translate([q[0],q[1],17.5]) rotate([180,0,0]) own(own_u,5.1); ear_holes3(hb_e,10); }     // the board's four M2.5 x 6 cut 4.1 of thread; a 2.1 pilot, as it was, comes out too tight
module head_blank() color("dimgray") translate([tx,ty,0]) difference(){ union(){ translate([0,0,F-face-1.2]) cylinder(d=16,h=1.2); translate([0,0,F-face-0.2]) cylinder(d=11,h=face); } translate([0,0,F-face-2]) cylinder(d=6,h=3.6); }   // glued from inside with neutral silicone until the sensor comes
/* ---- the air sensor's 12 x 10 board, just under the camera's ---- */
ax=-26.5; ay=-30.6; za=12.2; ab_e=[[-38.6,-27.6]];
module ab_mock(){ color("darkcyan") translate([ax-6,ay-5,za+1.2]) cube([12,10,1.6]); color("black") translate([ax-2.4,ay-2.6,za+2.8]) cube([4.7,3.8,4.7]); }
module ab_holder() color("khaki") difference(){ union(){ translate([ax-7.4,ay-6.4,za]) cube([14.8,12.8,3.4]); hull(){ disc6(ab_e,za,2.8,7); translate([ax-7,ay-3,za]) cube([3,8,2.8]); } } translate([ax-6.15,ay-5.15,za+1.2]) cube([12.3,10.3,4]); translate([ax-4.5,ay-3.6,za-1]) cube([9,7,4]); ear_holes3(ab_e,za); }
/* ---- the ball's joint board, 34 x 26, on the printed wall behind the thermal sensor; its hole spacing is ours to give ---- */
jx=10; jy=29; zj=-9.9; jb_e=[[-2.5,12.6],[18,12.6]];
module bb_mock() translate([jx,jy,zj]){ color("darkcyan") difference(){ translate([-17,-13,0]) cube([34,26,1.6]); for(x=[-14,14]) translate([x,0,-1]) cylinder(d=2.2,h=4); } color("green") for(s=[-1,1]) translate([-15,s*9-3.3,1.6]) cube([30,6.6,14]); color("green") translate([-11,-3.5,1.6]) cube([22,7,14]); }
module bb_carrier() color("sandybrown") difference(){ union(){ translate([jx-17,jy-6,zw+2]) cube([34,12,2]); for(x=[-14,14]) translate([jx+x,jy,zw+2]) cylinder(d=5.4,h=zj-zw-2); for(q=jb_e) hull(){ disc6([q],zw+2,2,7); disc6([[q[0],jy]],zw+2,2,7); } }
  for(x=[-14,14]) translate([jx+x,jy,zw+3]) cylinder(d=1.7,h=8); ear_holes3(jb_e,zw); }
/* ---- the cable comb inside the hollow pivot ---- */
cb_e=[[38.5,26.5]];
module comb() color("khaki") difference(){ union(){ disc6(cb_e,-3,3,7); translate([33.5,13.5,-3]) cube([10,13,3]); translate([33.5,12.6,-3]) cube([10,11.6,11]); } ear_holes3(cb_e,-3); translate([32,18.2,3.6]) rotate([0,90,0]) cylinder(d=8,h=14); translate([32,16.6,3.6]) cube([14,3.2,8]); }
/* ---- the ball ---- */
// The ball closes with the listed M2.5 x 20 in both versions. Its head sits on the first metal disc at z -20.5, so its tip ends at z -0.5. Each front post
// therefore goes on 5 past the joint, 6 across, into a 6.4 bore in the back's post. An insert goes into the post's lower end, z -5 to -1, so the screw runs right
// through it, with 1.4 of post round its hole; without inserts the screw has 4.2 of its own thread there.
spg=5; spd=6;
module in_ball_motor() multmatrix([[0,0,-1,-20.5],[-1,0,0,0],[0,1,0,0],[0,0,0,1]]) children();
module post6(p,z,d=7.4) for(q=p) translate([q[0],q[1],z]) cylinder(d=d,h=60);
module flat() intersection(){ sphere(R,$fn=140); translate([-80,-80,-80]) cube([160,160,80+F]); }
module b6_front() color(BL) difference(){ union(){ intersection(){ shell(0,60); flat(); } intersection(){ flat(); translate([0,0,F-face]) cylinder(r=80,h=10); } intersection(){ collars(); cylinder(r=80,h=F-1); }
    intersection(){ sphere(R-0.3,$fn=100); flat(); union(){ difference(){ translate([l3,0,pad+3.6]) cylinder(d=tube+3,h=40); } translate([c3,0,0]) post6(cam_e,z3-0.5); post6(bs,0,9); post6(hb_e,13.9); post6(ab_e,za+2.8); } }
    disc6(bs,-spg,spg+1,spd); }     // the three closing posts reach down into the back's posts; 0.15: and up into the ball's wall as the others do. They were 9 tall, and two of them touched nothing
  poles(); translate([c3,0,F-5]) cylinder(d=win-2.8,h=14); translate([c3,0,wc]) cylinder(d=win+0.6,h=30); translate([l3,0,0]) cylinder(d=tube,h=F-face); translate([l3,0,wl-3]) cylinder(d=win-2.4,h=40); translate([l3,0,wl]) cylinder(d=win+0.6,h=30);
  translate([tx,ty,20]) cylinder(d=11.4,h=30); translate([tx,ty,zt]) cylinder(d1=11.4,d2=14,h=2.1);            // the thermal lens looks out through a bare hole; a foam ring seals round the lens
  if(inserts){ translate([c3,0,z3-0.6]) ears(cam_e) cylinder(d=ins_d,h=4.7); disc6(bs,-spg-0.1,4.9,ins_d); disc6(bs,-spg,spg+1,2.9);
  for(g=[[hb_e,13.9],[ab_e,za+2.8]]) disc6(g[0],g[1]-0.1,4.7,ins_d); }
  else { translate([c3,0,z3-0.5]) ears(cam_e) own(own_u,5.8); ears(bs) translate([0,0,-spg]) own(own_u,spg+0.6); ears(hb_e) translate([0,0,13.9]) own(own_u,4.6); ears(ab_e) translate([0,0,za+2.8]) own(own_u,5.8); }
  translate([0,-R-1,14]) rotate([-90,0,0]) cylinder(d=3,h=10); }
module b6_back() color(BL) difference(){ union(){ shell(-18.4,0); intersection(){ collars(); translate([0,0,-18.4]) cylinder(r=80,h=18.4); }
    intersection(){ sphere(R-0.6,$fn=80); union(){ translate([0,0,zw]) cylinder(r=80,h=1.8); difference(){ translate([0,0,-18.4]) cylinder(r=80,h=3); translate([0,0,-19]) cylinder(r=R-8,h=6); } disc6(bs,-18.4,18.4,9);
      translate([-18.6,-31,zw+0.2]) cube([4.6,51,-zw-1]); disc6(cb_e,zw+0.2,-3-zw-0.2,7.4); disc6(jb_e,zw+0.2,1.8,7.4); disc6(jb_e,-18.4,3,7.4); } }
    // the rib above ends at z -0.8 and the motor's screws are at z 4.7, so two bosses carry the rib up round them, for an insert or for the screw's own thread
    in_ball_motor() ears(m_e) hull(){ translate([0,0,-6.1]) cylinder(d=7.4,h=4.2); translate([-3.7,-5.7,-6.1]) cube([7.4,5,4.2]); } }
  poles(); translate([sx-1.2,-15.6,-22]) cube([20.6,31.2,20]); disc6(bs,-60,70,2.9);
  if(inserts){ in_ball_motor() ears(m_e) translate([0,0,-6.5]) cylinder(d=ins_d,h=5); disc6(cb_e,-7.6,4.8,ins_d); }
  else { in_ball_motor() ears(m_e) translate([0,0,-1.9]) rotate([180,0,0]) own(own_s,6); ears(cb_e) translate([0,0,-3]) rotate([180,0,0]) own(own_u,5.8); }
  disc6(bs,-spg-0.2,spg+1,spd+0.4); ears(jb_e) translate([0,0,zw+2]) rotate([180,0,0]) own(own_u,6);
  translate([0,-R-1,-9]) rotate([-90,0,0]) cylinder(d=3,h=10); }
module metal6() color("silver") difference(){ union(){ translate([l3-9.75,-12.5,pad]) cube([19.5,25,3.17]); translate([sx,-12.5,-18.45]) cube([3.17,25,pad+19.5]); translate([sx,-12.5,-18.45]) cube([17,25,3.17]);
    intersection(){ sphere(R,$fn=140); for(z=fin) translate([0,0,z[0]-z[1]]) cylinder(r=80,h=z[1]); } disc6(fp,-29,10,8); }
  rotate([0,-90,0]) translate([0,0,R-9]) cylinder(d=28,h=20); rotate([0,90,0]) translate([0,0,R-9]) cylinder(d=28,h=20); disc6(bs,-60,60,2.9); disc6(bs,-60,39.4,9); }
module b6_light(){ translate([l3,0,pad+3.2]) led_mock(); color("firebrick") translate([27.3,-15,-15.28]) cube([ksd[1]-0.2,ksd[0],ksd[2]]); }   // the 60 C switch lies on the strip's foot, straight on the first disc
module probe6() color("dimgray") translate([sx-3.4,15,2]) rotate([90,0,0]) cylinder(d=6,h=30);
module probe_clip6() color("khaki") difference(){ translate([sx-7.6,-9,-2.2]) cube([7.6,18,8.4]); translate([sx-3.4,30,2]) rotate([90,0,0]) cylinder(d=6.3,h=60); translate([sx-3.6,-30,-1.2]) cube([5,60,6.4]); }
module b6_cam() translate([c3,0,z3-3.5]){ color("forestgreen") translate([-cam_w/2,-cam_low,2.4]) cube([cam_w,cam_h,1.1]); color("dimgray"){ translate([-5.4,-5.4,3.5]) cube([10.8,10.8,cam_body]); translate([0,0,3.5]) cylinder(d=5.75,h=cam_tip); } color("ivory") translate([-9.8,-cam_low+18.15,-0.4]) cube([19.6,5.7,2.75]); color("limegreen") cam3_carrier(); color("darkgreen") translate([0,0,-2.1]) cam_cover(); }
module b_win() color("lightcyan",0.6){ translate([c3,0,wc]) cylinder(d=win,h=win_t); translate([l3,0,wl]) cylinder(d=win,h=win_t); }
/* ---- the turning motor: Waveshare SC15, 40 x 20 x 40.5, shaft down; a pocket and a strap hold it, so no hole in its case has to match ---- */
ps=[[-38,-27],[38,-27],[-38,27],[38,27]]; st_e=[[-34.5,0],[15,-6]];
module sc15(){ color([.15,.15,.18]) translate([-30,-10,0.1]) cube([40,20,40.4]); color([.15,.15,.18]) translate([0,0,-1.6]) cylinder(d=15,h=2); color("silver") translate([0,0,-3]) cylinder(d=20,h=1.4); color("ivory") translate([-16,10,8]) cube([10,1,5]); }
module slot6(a,b,z,h) translate([0,0,z]) rotate([0,0,a]) rotate_extrude(angle=b-a) translate([14,0]) square([9.5,h]);
module pan_plate() color("cadetblue") difference(){ union(){ translate([-43,-31,-3]) cube([86,62,3]); translate([-32.3,-12.3,-0.1]) cube([44.6,24.6,8]); disc6(st_e,-0.1,40.4,7.4); for(q=st_e) translate([q[0]<0?q[0]:q[0]-6,q[1]-1.5,-0.1]) cube([6,3,20]); }
  translate([-30.2,-10.2,0]) cube([40.4,20.4,60]); translate([0,0,-4]) cylinder(d=23.4,h=8); slot6(3,137,-4,20); for(q=ps) translate([q[0],q[1],-4]) cylinder(d=2.9,h=8); for(q=ks) translate([q[0],q[1],-4]) cylinder(d=2.1,h=8); disc6(st_e,35.8,5,ins_d); translate([-17,9,6]) cube([12,5,9]); }
module strap() color("burlywood") difference(){ union(){ hull() disc6(st_e,40.6,4,7.4); translate([-31,-9,40.6]) cube([42,18,4]); } ear_holes3(st_e,40); translate([-24,-5,39]) cube([28,10,9]); }
module fork6() difference(){ fork3b(); slot6b(); }
module slot6b() translate([0,0,-zB]) slot6(38,102,-20,30);
module fork3b() color("slategray") difference(){ d=R-44; union(){ translate([0,0,-zB-7.4]) cylinder(r=29,h=4,$fn=90); translate([0,0,-zB-4]) cylinder(d=22.4,h=3.6); translate([0,0,-zB-15.2]) cylinder(r=25.5,h=8,$fn=90);
    for(s=[-1,1]) translate([s>0?14:-50.8-d,-11,-zB-15.2]) cube([36.8+d,22,4.9]);
    for(s=[-1,1]) hull(){ translate([s*(48.3+d),0,0]) rotate([0,90,0]) cylinder(d=s>0?30:28,h=5,center=true); translate([s*(48.3+d),0,-zB-12.75]) cube([5,22,4.9],center=true); }
    rotate([0,-90,0]) translate([0,0,R-6]) cylinder(d=25,h=9); rotate([0,90,0]) translate([0,0,R-5.5]) cylinder(d=22,h=9); }
  difference(){ sphere(r=R+1,$fn=80); rotate([0,90,0]) cylinder(d=25.2,h=200,center=true); }
  rotate([0,90,0]) cylinder(d=18,h=80); rotate([0,-90,0]) cylinder(d=3,h=80); rotate([0,-90,0]) translate([0,0,R-7]) cylinder(d=20.6,h=3.1); rotate([0,-90,0]) translate([0,0,R-7]) cylinder(d=7.4,h=5);
  translate([0,0,-zB-3.1]) cylinder(d=20.6,h=4); translate([0,0,-zB-5]) cylinder(d=7.4,h=4); translate([0,0,-zB-20]) cylinder(d=3,h=30); translate([0,0,-zB-20]) cylinder(d=7,h=9); }
module b6(i){ if(i==0) b6_front(); if(i==1) b6_back(); if(i==2) metal6(); if(i==3) b6_light(); if(i==4) b6_cam(); if(i==5) b_win(); if(i==6) in_ball_motor() cradle(); if(i==7) in_ball_motor() motor(); if(i==8) probe_clip6(); if(i==9) probe6();
  if(i==12) hat6_mock(); if(i==13) hat6_carrier(); if(i==14) bb_mock(); if(i==15) bb_carrier(); if(i==16) comb(); if(i==17) head_blank(); if(i==19) translate([c3,0,z3-3.5]){ cam_ribbon(); cam_latch(); } if(i==18){ ab_mock(); ab_holder(); } if(i==10) fork6(); if(i==11) arm_cover();
  if(i==22) translate([0,yB,0]) pan_plate(); if(i==23) translate([0,yB,0]) keeper(); if(i==24) translate([0,yB,0]) strap(); if(i==25) translate([0,yB,0]) sc15(); }
if(part=="cam_carrier") cam3_carrier(); if(part=="cam_cover") cam_cover(); if(part=="air_holder") ab_holder();                    // the printed holders on their own: items 4 and 18 draw them round their boards
/* ================= the body: 150 x 120 x 92. Front wall: PIR, radar, speaker. Middle: power board, turning motor. Lid: light board, Pi with sensors' board and microphones ================= */
pPIR=[-45,14,91]; pTK=[20,20,84.3]; pSP=[0,28.3,29]; pLB=[-26,86,60]; pPB=[-20,31,80]; tk_e=[[-28.4,0],[28.4,0]]; lb_e=[[0,-50.6],[0,50.6]];
pb6_e=[[47.5,-20],[37,29.5],[-57,-18],[-57,28]]; tp=[[-52,16],[52,16],[-52,74],[52,74]];
module on_tk() at(pTK) rotate([0,0,90]) children();                                         // the radar stands upright: its two receiving aerials sit side by side, so it tells left from right
module rad_board(){ color([.1,.2,.45]) translate([-22,-7.5,2.4]) cube([44,15,1.2]); color("gold"){ for(y=[-3.5,3],x=[7.5,15]) translate([x-1.6,y-2,3.6]) cube([4,3.2,0.05]); for(x=[-8,-16]) translate([x-2,-5,3.6]) cube([4,3.2,0.05]); } color("dimgray") translate([-11,-6,1.2]) cube([31,12,1.2]); color("ivory") translate([-21.5,-4.7,-1.4]) cube([6,9.4,3.8]); }
module rad_hold() color("cornflowerblue") difference(){ union(){ translate([-24.1,-9.6,0]) cube([48.2,19.2,3.6]); translate([-28.4,-3.5,0]) cube([56.8,7,3]); disc6(tk_e,0,3); } translate([-22.3,-7.8,2.4]) cube([44.6,15.6,3]); translate([-22.3,-6,-1]) cube([41,12,5]); ear_holes(tk_e); for(x=[-18,18],s=[-1,1]) translate([x-1.5,s*8.7-0.5,-1]) cube([3,1,9]); }
module tray6(w,h,a,b,e,lip=0.6) difference(){ union(){ translate([-w/2-lip,-h/2-lip,0]) cube([w+2*lip,h+2*lip,2.4]); bosses(a,b) cylinder(d=6.6,h=5); for(q=e) hull(){ translate([q[0],q[1],0]) cylinder(d=7,h=3); translate([abs(q[0])>w/2?sign(q[0])*(w/2-4):q[0], abs(q[1])>h/2?sign(q[1])*(h/2-4):q[1],0]) cylinder(d=9,h=2.4); } } bosses(a,b) translate([0,0,0.4]) cylinder(d=ins_d,h=5); ear_holes(e); translate([-w/2+9,-h/2+9,-1]) cube([w-18,h-18,5]); }
module pb_board(){ color("darkcyan") difference(){ translate([-40,-30,5]) cube([80,60,1.6]); bosses(72,52) cylinder(d=3.2,h=20); } color("dimgray") translate([-30,-10,6.6]) cube([52,21,14]); color("gold") translate([15,3,20.6]) cylinder(d=2.4,h=1); color("green") for(s=[-1,1]) translate([-30,s*24-4,6.6]) cube([60,8,10]); }   // the converter's setting screw faces the lid
module pb6() on_back(pPB){ pb_board(); color("plum") tray6(80,60,72,52,pb6_e); }
module lb6() at(pLB){ color("sandybrown") tray6(74,90,66,82,lb_e); lb_board(); }
module lb_board(){ color("darkcyan") difference(){ translate([-37,-45,5]) cube([74,90,1.6]); bosses(66,82) cylinder(d=3.2,h=20); } color("dimgray") translate([-25,-34,6.6]) cube([50,68,18]); color("green") for(s=[-1,1]) translate([s*33-4,-34,6.6]) cube([8,68,10]); }
/* the Pi, the sensors' board and the microphone board plug into one another; local z runs to the side wall */
xs=33; zs=60; sk_e=[[-24,-22],[-24,22]];
module on_side() translate([xs,72.5,zs]) rotate([0,90,0]) rotate([0,0,90]) children();      // local x to the back, y up, z to the wall
module pi_st(){ color("forestgreen") translate([-15,-32.5,7]) cube([30,65,1.4]); color("dimgray") translate([-4,-10,8.4]) cube([14,14,1.4]); color("silver") translate([-15.8,-28,8.4]) cube([4,8,2.8]); color("ivory") translate([-10,-33,8.4]) cube([20,5,1.4]); color("black") translate([9,-25.5,8.4]) cube([5,51,8.5]); }
module usb_plug() color([.2,.2,.2]) translate([-33,-27.5,7.4]) cube([17,11,7]);
module sb_st(){ color("turquoise") translate([-40.5,-35,17.9]) cube([56,70,1.6]); color("green") translate([-38,-30,19.5]) cube([20,60,7.5]); color("black") translate([9,-25.5,19.5]) cube([5,51,8.5]); }
module mic_st(){ color([.1,.3,.2]) translate([-15,-32.5,28]) cube([30,65,1.6]); color("gold") for(s=[-1,1]) translate([6.4-2,s*29.85-1.5,29.6]) cube([4,3,1.1]); color("ivory") translate([-15,-12,29.6]) cube([7,20,6]); }
module st_hold() color("darkseagreen") difference(){ union(){ translate([-15,-33,0]) cube([29.1,66,2.4]); for(x=[-11.5,11.5],y=[-29,29]) translate([x,y,0]) cylinder(d=6,h=7); translate([11.5,-26,-19]) cube([2.6,52,21]); for(y=[-22,22]) translate([11.5,y-6,-19.5]) cube([2.6,12,20]); }
  for(x=[-11.5,11.5],y=[-29,29]) translate([x,y,2.4]) cylinder(d=2.1,h=6); translate([-9,-24,-1]) cube([18,48,5]); for(y=[-22,22]) translate([0,y,-13]) rotate([0,90,0]) cylinder(d=2.9,h=40); }
module st6() on_side(){ pi_st(); usb_plug(); sb_st(); mic_st(); st_hold(); }
/* the mute switch stands on the body's floor, its lever and nut outside */
module mute_mock(){ color("darkcyan") translate([-10,-10,11.6]) cube([20,20,1.6]); color("crimson") translate([-6.35,-5.72,0.1]) cube([12.7,11.43,9.5]); color("silver"){ translate([0,0,-9]) cylinder(d=6,h=9.1); translate([0,0,-4.8]) cylinder(d=9.5,h=1.8,$fn=6); translate([0,0,-18]) cylinder(d=2.6,h=10); } }
module mute_hold() color("salmon") difference(){ union(){ translate([-11.6,-11.6,0]) cube([23.2,23.2,14.4]); for(y=[-9.3,9.3]) translate([0,y,-1.8]) cylinder(d=2.8,h=3); } translate([-10.2,-10.2,11.5]) cube([20.4,20.4,9]); translate([-6.6,-6,-1]) cube([13.2,12,20]); translate([-20,-4,5]) cube([40,8,20]); }   // two pegs stop it turning; the switch's own nut clamps it
module on_mu() translate([W/2-3,18,74]) rotate([0,-90,0]) children();
module mute6() on_mu(){ mute_mock(); mute_hold(); }
fr6=[for(q=pb6_e) [pPB[0]-q[0],pPB[2]+q[1]]]; mz=[30.15,89.85]; my=78.9;
module body6() difference(){ union(){ color("lightsteelblue") difference(){
      translate([0,0,H/2]) fwd() translate([0,0,-Dp+wall]) linear_extrude(Dp-wall) rrect(W,H,rc);
      translate([0,0,H/2]) fwd() translate([0,0,-Dp-1]) linear_extrude(Dp+1-plate) rrect(W-2*wall,H-2*wall,rc-wall);
      at([pPIR[0],plate+9,pPIR[2]]) cylinder(d=pir_d+0.8,h=40);
      for(z=[17:9:44]) translate([-40,2,z]) rotate([35,0,0]) translate([0,-9,-1.5]) cube([80,18,3]);
      translate([-40,yB-13,-1]) cube([66,38,8]); translate([-W/2-1,58,17]) cube([8,40,28]); }
    color("steelblue"){ at(pPIR) postsf(pir_e,pPIR[1]-plate,3); translate(pTK) fwd() rotate([0,0,90]) postsf(tk_e,pTK[1]-plate,3); at(pSP) postsf(sp_e,pSP[1]-plate,3);
      for(q=fr6) translate([q[0],plate-0.5,q[1]]) rotate([-90,0,0]) posts([[0,0]],31-plate+0.5);
      for(x=[-W/2+pin,W/2-pin],z=[pin,H-pin]) translate([x,plate-0.5,z]) rotate([-90,0,0]) posts([[0,0]],Dp-wall-plate+0.5);
      for(q=ps) translate([q[0],yB+q[1],0.2]) cylinder(d=7.4,h=3.9); for(q=tp) translate([q[0],q[1],H-6.6]) cylinder(d=7.4,h=6.5); translate([0,60,H-1]) cylinder(d=11,h=3);
      for(z=mz) translate([W/2-0.5,my,z]) rotate([0,-90,0]) cylinder(d=11,h=6); } }
  for(z=mz) translate([W/2-2,my,z]){ rotate([0,-90,0]) cylinder(d=6,h=20); rotate([0,-90-(-30),0]) translate([0,0,-1.5]) cylinder(d=6,h=0.1); rotate([0,120,0]) translate([0,0,-1]) cylinder(d=6,h=14); }                    // each microphone's 6 mm hole slopes down and out, so rain runs away
  on_mu(){ translate([0,0,-9]) cylinder(d=6.5,h=12); for(y=[-9.3,9.3]) translate([0,y,-2]) cylinder(d=3.1,h=5); }
  for(q=fr6) translate([q[0],26.5,q[1]]) rotate([-90,0,0]) cylinder(d=ins_d,h=6); for(q=ps) translate([q[0],yB+q[1],-0.1]) cylinder(d=ins_d,h=4.6); for(q=tp) translate([q[0],q[1],H-4.7]) cylinder(d=ins_d,h=5); translate([0,60,H-6]) cylinder(d=6.5,h=20); for(x=[-W/2+18,W/2-18]) translate([x,8,-1]) cylinder(d=3,h=8); }
module lid6() difference(){ union(){ color("lightslategray") translate([0,0,H/2]) fwd() translate([0,0,-Dp]) linear_extrude(wall) rrect(W,H,rc); color("steelblue"){ translate([pLB[0],Dp-wall,pLB[2]]) fwd() ears(lb_e) cylinder(d=7.4,h=3); for(y=[-22,22]) translate([xs-13,Dp-wall-2.2,zs+y]) rotate([-90,0,0]) cylinder(d=7.4,h=3); } }
  for(x=[-64,64],z=[30,90]) translate([x,Dp-wall-1,z]) rotate([-90,0,0]) cylinder(d=4.3,h=9);
  translate([pLB[0],Dp-1.4,pLB[2]]) fwd() ears(lb_e) cylinder(d=ins_d,h=9); for(y=[-22,22]) translate([xs-13,Dp-7,zs+y]) rotate([-90,0,0]) cylinder(d=ins_d,h=5.6);
  for(x=[-W/2+pin,W/2-pin],z=[pin,H-pin]) translate([x,Dp-wall-1,z]) rotate([-90,0,0]) cylinder(d=2.9,h=9); }
module b6b(i){ if(i==20) body6(); if(i==21) lid6(); if(i==26) at(pPIR){pir_mock();pir_carrier();} if(i==27) on_tk(){rad_board();rad_hold();} if(i==28) at(pSP){sp_mock();sp_carrier();} if(i==29) st6(); if(i==30) lb6(); if(i==31) pb6(); if(i==32){clamp(0);clamp(1);} if(i==34) mute6(); if(i==35) blank(); if(i==37) mount(); }
if(part=="p6"){ b6(item); b6b(item); }          // one line for both, so no name answers twice: tools/ex.sh refuses a name that does
/* ================= pictures, from the exported solids ================= */
module Y(i,c=BL) color(c) import(str("../work/b6/",i,".stl"),convexity=10);
later=true;                                                                                 // the thermal sensor comes last; its place and holder are there from the start
module ball6(){ Y(0); Y(1); Y(2,"silver"); b_win(); translate([c3,0,z3+3.4]) color("black") cylinder(d=6,h=0.1); Y(3,"gainsboro"); Y(4,"limegreen"); Y(12,"goldenrod"); color("black") translate([tx,ty,zt+0.05]) cylinder(d=8,h=0.1); }
module turn6(t=0){ Y(10,"slategray"); Y(11,"steelblue"); rotate([-t,0,0]) fwd() ball6(); }
module out6(p=0,t=0){ Y(20,"lightsteelblue"); Y(21,"lightslategray"); at(pPIR) pir_mock(); Y(22,"cadetblue"); Y(23,"slategray"); at(pSP) sp_mock(); Y(32,"slategray"); Y(35,"lightslategray"); Y(34,"crimson"); translate([0,yB,zB]) rotate([0,0,-p]) turn6(t); }
module hung6(p=0,t=0) translate([0,-reach,0]) rotate([0,0,toward]) rotate([dip,0,0]) translate([0,-Dp,-60]) { out6(p,t); mount(); }
if(part=="front6"){ out6(); dim([-W/2,-40,zB-R-18],[W/2,-40,zB-R-18],str(W),8,[0,0,-8]); dim([W/2+20,-40,zB-R],[W/2+20,-40,H+4],str(H+4-zB+R),8,[16,0,0]); dim([-R,-40,zB-R-5],[R,-40,zB-R-5],str(2*R),7,[0,0,-6]); }
if(part=="face6") translate([0,yB,zB]) turn6(0);
if(part=="ext6") out6(pan,tilt);
if(part=="hung6"){ hung6(pan,tilt); color("wheat") translate([-190,0,-260]) cube([380,12,430]); }
if(part=="body6"){ Y(20,"lightsteelblue"); at(pPIR){pir_mock(); color("mediumpurple")pir_carrier();} on_tk(){rad_board();rad_hold();} at(pSP){sp_mock(); color("darkkhaki")sp_carrier();} mute6(); Y(32,"khaki"); translate([0,yB,0]){ pan_plate(); sc15(); strap(); }
  translate([-185,0,0]){ pb6(); translate([0,0,-75]) translate([0,0,0]) {} } translate([-390,0,0]) translate([0,Dp,0]) rotate([0,0,180]) translate([0,-Dp,0]) { lb6(); st6(); Y(21,"lightslategray"); } }

if(part=="A6") fwd(){ Y(0,[.3,.3,.34]); Y(4,"limegreen"); hat6_mock(); hat6_carrier(); ab_mock(); ab_holder(); Y(3,"gainsboro"); }
if(part=="B6") fwd(){ Y(1,[.3,.3,.34]); Y(2,"silver"); b6_light(); in_ball_motor() motor_unit(); probe6(); probe_clip6(); bb_mock(); bb_carrier(); comb(); }
if(part=="C6"){ Y(20,"lightsteelblue"); at(pPIR){pir_mock(); color("mediumpurple")pir_carrier();} on_tk(){rad_board();rad_hold();} at(pSP){sp_mock(); color("darkkhaki")sp_carrier();} mute6(); Y(32,"khaki"); translate([0,yB,0]){ Y2(22,"cadetblue"); sc15(); strap(); } }
module Y2(i,c) translate([0,-yB,0]) Y(i,c);
if(part=="D6") pb6();
if(part=="E6"){ lb6(); st6(); Y(21,"lightslategray"); }
/* ================= the bench: every holder on its own stand, with the same screws as in the housing ================= */
function sh(p,d)=[for(q=p) [q[0]+d[0],q[1]+d[1]]];
sidee=[[-22,0],[22,0]];
module side_flat() rotate([0,0,90]) rotate([0,-90,0]) children();
module back_stand() color("slategray"){ translate([-45,-52,0]) cube([90,92,4]); translate([0,0.5,60]) fwd() posts(bs,30); difference(){ translate([-40,0,0]) cube([80,4,112]); } }
module bench6(n){
  if(n==0) on_stand(cam_e,14,46,60,32) translate([-c3,0,3.5-z3]) b6_cam();
  if(n==1) on_stand(sh(hb_e,[0,-5]),34,50,100,52) translate([0,-5,-11.5]){ hat6_mock(); hat6_carrier(); }
  if(n==2) on_stand([[0,0]],10,30,40,26) translate([-ab_e[0][0],-ab_e[0][1],-za]){ ab_mock(); ab_holder(); }
  if(n==3) on_stand(sh(jb_e,[-jx,-14]),8,44,60,26) translate([-jx,-14,-zw-2]){ bb_mock(); bb_carrier(); }
  if(n==4){ back_stand(); translate([0,-29.5,60]) fwd() translate([0,0,20.5]) { metal6(); b6_light(); probe6(); probe_clip6(); in_ball_motor() motor_unit(); color([.3,.3,.34]) import("../work/b6/1.stl",convexity=10); } }
  if(n==5) on_stand(pir_e,14,60,56,32){ pir_mock(); color("mediumpurple")pir_carrier(); }
  if(n==6) on_stand(sh([for(q=tk_e)[q[1],q[0]]],[0,0]),14,30,70,38) rotate([0,0,90]){ rad_board(); rad_hold(); }
  if(n==7) on_stand(sp_e,8,124,64,34){ sp_mock(); color("darkkhaki")sp_carrier(); }
  if(n==8) on_stand(pb6_e,8,122,76,42){ pb_board(); color("plum") tray6(80,60,72,52,pb6_e); }
  if(n==9) on_stand(lb_e,8,92,118,60){ color("sandybrown") tray6(74,90,66,82,lb_e); lb_board(); }
  if(n==10) on_stand([[-22,0],[22,0]],8,70,40,22) translate([0,0,14.1]) rotate([90,0,90]) translate([0,13,0]) rotate([0,0,0]) { }
  if(n==11){ for(x=[-38,38],y=[-27,27]) color("slategray") translate([x,y,0]) cylinder(d=8,h=22); color("slategray") translate([-46,-34,0]) cube([92,68,4]); translate([0,0,25]){ pan_plate(); sc15(); strap(); } }
  if(n==12){ color("slategray"){ translate([-22,-16,0]) cube([44,44,4]); difference(){ translate([-22,0,0]) cube([44,3,46]); translate([0,-1,26]) rotate([-90,0,0]) cylinder(d=6.5,h=9); for(z=[-9.3,9.3]) translate([0,-1,26+z]) rotate([-90,0,0]) cylinder(d=3.1,h=9); } } translate([0,3,26]) rotate([-90,0,0]){ mute_mock(); mute_hold(); } }
  if(n==13){ color("slategray"){ translate([-45,-20,0]) cube([90,75,4]); for(x=[-22,22]) translate([x-6,24,0]) cube([12,5,42]); } translate([0,24,22]) rotate([0,0,0]) translate([0,0,0]) mirror([0,1,0]) translate([0,0,0]) rotate([0,0,90]) translate([-14.1,0,13]) { pi_st(); sb_st(); mic_st(); st_hold(); } }
  if(n==14){ color("slategray") difference(){ translate([-20,-16,0]) cube([40,44,4]); } color("slategray") translate([-20,0,0]) cube([40,4,44]); translate([0,0,24]) rotate([0,0,90]) translate([W/2-3.2,-73.5,-31]){ Y(32,"khaki"); } } }
if(part=="bench6"){ X=[0,75,140,200,300,410,470,570,720,860]; for(n=[0:7]) translate([X[n],0,150]) bench6(n); XX=[20,150,0,265,375,470,0]; k=[8,9,11,13,12,14]; X2=[30,170,290,410,510,590]; for(i=[0:5]) translate([X2[i],0,0]) bench6(k[i]); }
