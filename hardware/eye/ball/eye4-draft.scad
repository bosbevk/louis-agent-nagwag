// Nagwag Eye, the chosen design, DRAFT 0.4, 2026-12-21: one ordinary 3 W light in an 80 mm ball, the light bar an add-on for later.
// A proposal; nothing here is released for printing. The shared sensors, stands and motor come from the two files below.
include <eye3-draft.scad>
v2=true; hs=false; W=150; R=40; zB=-51; dw=98; c3=-14; l3=17; z3=16; pad=5.4; tube=24; item=0; pan=0; tilt=0; bar=false;
bs=[[15.3,28.8],[-15.3,28.8],[10.1,-31]];                          // three screws that close the ball from behind
fs=[[-26,15],[-14,-25],[22,20],[22,-20]];                           // four screws hold plate and frame in the back half
H=112; pPIR=[-45,plate+10,89.5]; pRAD=[61.4,plate+12.4+3.2,78]; pHAT=[16.1,plate+14.2,85.6]; pDR=[0,Dp-wall-6,84]; sb_e=[[-40.7,-0.3],[40.7,-0.3]]; hx=pHAT[0]-hat_w/2+hat_x; hz=pHAT[2]+hat_h/2-hat_y; heat=false; zp=-11.83;            // zp: the plate's front face

module in_ball_motor() multmatrix([[0,0,-1,-4.5],[-1,0,0,0],[0,1,0,0],[0,0,0,1]]) children();
module poles() { rotate([0,-90,0]) translate([0,0,R-8]) cylinder(d=26,h=20); rotate([0,90,0]) translate([0,0,R-8]) cylinder(d=22.6,h=20); }
module collars() intersection(){ sphere(R-0.6,$fn=80); union(){ rotate([0,-90,0]) translate([0,0,R-6]) cylinder(d=31,h=10); rotate([0,90,0]) translate([0,0,R-7]) cylinder(d=27,h=10); } }
module b_front() color(BL) difference(){ union(){ shell(0,50); intersection(){ collars(); cylinder(r=60,h=60); }
    intersection(){ sphere(R-0.3,$fn=100); union(){ translate([l3,0,pad+3.6]) cylinder(d=tube+3,h=40); translate([c3,0,wc-1.6]) cylinder(d=win+9,h=30); translate([c3,0,z3-0.5]) ears(cam_e) cylinder(d=7.4,h=30); for(q=bs) translate([q[0],q[1],0]) cylinder(d=8,h=9); } } }
  poles(); translate([c3,0,z3-1]) cylinder(d=win-3,h=50); translate([c3,0,wc]) cylinder(d=win+0.6,h=2.1); translate([c3,0,wc+win_t]) cylinder(d1=win+0.6,d2=win+4.6,h=9); translate([c3,0,wc+win_t+8.9]) cylinder(d=win+4.6,h=20);
  translate([l3,0,0]) cylinder(d=tube,h=wl); translate([l3,0,wl-1]) cylinder(d=win-2,h=40); translate([l3,0,wl]) cylinder(d=win+0.6,h=30);
  translate([c3,0,z3-0.6]) ears(cam_e) cylinder(d=ins_d,h=4.7); for(q=bs) translate([q[0],q[1],-0.1]) cylinder(d=ins_d,h=4.7); }
module b_back() color(BL) difference(){ union(){ shell(-50,0); intersection(){ collars(); translate([0,0,-60]) cylinder(r=60,h=60); }
    intersection(){ sphere(R-0.6,$fn=80); union(){ for(q=bs) translate([q[0],q[1],-50]) cylinder(d=9.5,h=50); for(q=fs) translate([q[0],q[1],-60]) cylinder(d=7,h=60+zp-6.34); } } }
  poles(); for(q=bs){ translate([q[0],q[1],-60]) cylinder(d=2.9,h=70); translate([q[0],q[1],-60]) cylinder(d=6.5,h=51); } for(q=fs) translate([q[0],q[1],zp-6.34-4.6]) cylinder(d=ins_d,h=5); translate([0,-R-1,-5]) rotate([-90,0,0]) cylinder(d=3,h=8); }
module strip(){ translate([10,-12.5,pad]) cube([19.5,25,3.17]); translate([10,-12.5,zp-1]) cube([3.17,25,pad-zp+3]); }
module metal() color("silver") difference(){ union(){ strip(); translate([0,0,zp-6.34]) intersection(){ cylinder(r=31.5,h=6.34); translate([-31.5,-25.4,0]) cube([63,50.8,7]); } } // two layers of 50 x 3 flat bar
  for(q=bs) translate([q[0],q[1],-60]) cylinder(d=10.5,h=60); for(q=fs) translate([q[0],q[1],-60]) cylinder(d=2.9,h=60); }
module frame() color("cadetblue") difference(){ union(){ intersection(){ translate([0,0,-10.2]) cylinder(r=31.5,h=1.8); translate([-31.5,-27,-20]) cube([63,54,20]); } for(q=fs) translate([q[0],q[1],zp]) cylinder(d=7,h=-8.4-zp); translate([-2.6,-30.5,-10.2]) cube([4.6,52,14.4]); }
  translate([8.5,-17,-20]) cube([18,34,40]); for(q=bs) translate([q[0],q[1],-60]) cylinder(d=10.5,h=70); for(q=fs) translate([q[0],q[1],-60]) cylinder(d=2.9,h=90); in_ball_motor() ears(m_e) translate([0,0,-6.5]) cylinder(d=ins_d,h=5); }
module b_light(){ translate([l3,0,pad+3.2]) led_mock(); color("firebrick") translate([13.3,-15,-10.6]) cube([ksd[2],ksd[0],ksd[1]]); color("dimgray") translate([6.9,25,1]) rotate([90,0,0]) cylinder(d=6,h=50); }
module air_probe() translate([3.4,1.2,0]){ color("black") translate([c3-2.4,-28.6,z3-3]) cube([4.7,3.8,4.7]); color("darkgreen") difference(){ translate([c3-4.4,-29.8,z3-5.6]) cube([8.8,8.9,5.4]); translate([c3-2.6,-28.8,z3-3.2]) cube([5.1,4.2,9]); } }
module b_cam(){ translate([c3,0,z3-3.5]){ color("forestgreen") translate([-cam_w/2,-cam_low,2.4]) cube([cam_w,cam_h,1.1]); color("dimgray"){ translate([-5.4,-5.4,3.5]) cube([10.8,10.8,cam_body]); translate([0,0,3.5]) cylinder(d=5.75,h=cam_tip); } color("ivory") translate([-9.8,-cam_low+18.15,-0.4]) cube([19.6,5.7,2.75]);
    color("limegreen") cam3_carrier(); color("darkgreen") translate([0,0,-2.1]) cam_cover(); } air_probe(); }

module fork3() color("slategray") difference(){ d=R-44; union(){ translate([0,0,-zB-7.4]) cylinder(r=29,h=4,$fn=90); translate([0,0,-zB-4]) cylinder(d=22.4,h=3.6); translate([0,0,-zB-15.2]) cylinder(r=25.5,h=8,$fn=90);
    for(s=[-1,1]) translate([s>0?14:-50.8-d,-11,-zB-15.2]) cube([36.8+d,22,4.9]);
    for(s=[-1,1]) hull(){ translate([s*(48.3+d),0,0]) rotate([0,90,0]) cylinder(d=s>0?30:28,h=5,center=true); translate([s*(48.3+d),0,-zB-12.75]) cube([5,22,4.9],center=true); }
    rotate([0,-90,0]) translate([0,0,R-6]) cylinder(d=25,h=9); rotate([0,90,0]) translate([0,0,R-5.5]) cylinder(d=22,h=9); }
  difference(){ sphere(r=R+1,$fn=80); rotate([0,90,0]) cylinder(d=25.2,h=200,center=true); }
  rotate([0,90,0]) cylinder(d=18,h=80); rotate([0,-90,0]) cylinder(d=3,h=80); rotate([0,-90,0]) translate([0,0,R-7]) cylinder(d=20.6,h=3.1); rotate([0,-90,0]) translate([0,0,R-7]) cylinder(d=7.4,h=5);
  translate([0,0,-zB-3.1]) cylinder(d=20.6,h=4); translate([0,0,-zB-5]) cylinder(d=7.4,h=4); translate([0,0,-zB-20]) cylinder(d=3,h=30); translate([0,0,-zB-20]) cylinder(d=7,h=9);
  translate([0,0,-zB-20]) rotate([0,0,55]) rotate_extrude(angle=70) translate([14,0]) square([9.5,30]); }
module arm_cover() color("steelblue") difference(){ x=R+6.9; hull(){ rotate([0,90,0]) translate([0,0,x]) cylinder(d=28,h=7.6); translate([x,-11,-zB-15.2]) cube([7.6,22,4.8]); } hull(){ rotate([0,90,0]) translate([0,0,x-1]) cylinder(d=24,h=6.7); translate([x-1,-9,-zB-14]) cube([6.7,18,2.4]); } }

module sb_carrier() color("turquoise") difference(){ union(){ translate([-37,-27,0]) cube([74,54,5.4]); ears(sb_e) cylinder(d=7,h=3); translate([-40.7,-3.8,0]) cube([81.4,7,3]); translate([-20,-27,-3]) cube([40,6,4]); } translate([-35.3,-25.3,4]) cube([70.6,50.6,9]); translate([-32,-19,2]) cube([64,41,9]); ear_holes(sb_e); }   // the foot rests on the speaker's back
module heat_hole() translate([hx,0,hz]) rotate([-90,0,0]) { translate([0,0,-1]) cylinder(d1=26,d2=17,h=5); translate([0,0,3]) cylinder(d=17,h=3); translate([0,0,-1]) cylinder(d=30,h=2.2); }
module heat_cap() color("lightslategray") translate([hx,0,hz]) rotate([-90,0,0]) { cylinder(d=29.6,h=1.1); translate([0,0,1]) difference(){ cylinder(d1=22.5,d2=16.6,h=3); translate([0,0,1.2]) cylinder(d=13,h=3);} }
module hat_unit() at(pHAT){ hat_mock(); color("mediumseagreen") hat_carrier(); }
/* ---- the small boards on the lid, and the body ready for the bar ---- */
cv_e=[[0,-20],[0,20]]; ad_e=[[0,-21.5],[0,21.5]]; pCV=[-51,Dp-wall-6,32]; pAD=[51,Dp-wall-6,32];
module small(w,h,e) color("plum") difference(){ union(){ translate([-w/2-2.1,-h/2-2.1,0]) cube([w+4.2,h+4.2,4]); ears(e) cylinder(d=7,h=3); translate([-3.5,e[0][1],0]) cube([7,2*e[1][1],3]); } translate([-w/2-0.3,-h/2-0.3,1.5]) cube([w+0.6,h+0.6,9]); translate([-w/2+2,-h/2+2,-1]) cube([w-4,h-4,9]); ear_holes(e); }
module cv_unit(){ small(15,25,cv_e); color("firebrick") translate([-7.5,-12.5,1.6]) cube([15,25,6.3]); }
module ad_unit(){ small(18,28,ad_e); color("purple") translate([-9,-14,1.6]) cube([18,28,4]); }
module lid4(){ lid(); color("steelblue") for(q=[[pCV,cv_e],[pAD,ad_e]]) translate([q[0][0],q[0][1]+6,q[0][2]]) fwd() posts(q[1],6); }
tp=[[-52,16],[52,16],[-52,74],[52,74]];
module body3() difference(){ union(){ color("lightsteelblue") difference(){
      translate([0,0,H/2]) fwd() translate([0,0,-Dp+wall]) linear_extrude(Dp-wall) rrect(W,H,rc);
      translate([0,0,H/2]) fwd() translate([0,0,-Dp-1]) linear_extrude(Dp+1-plate) rrect(W-2*wall,H-2*wall,rc-wall);
      at([pPIR[0],plate+9,pPIR[2]]) cylinder(d=pir_d+0.8,h=40); heat_hole();
      for(z=[17:9:44]) translate([-40,2,z]) rotate([35,0,0]) translate([0,-9,-1.5]) cube([80,18,3]);
      translate([-32,yB-10,-1]) cube([53,34,8]); translate([-W/2-1,58,17]) cube([8,24,28]); }
    color("steelblue"){ at(pPIR) postsf(pir_e,pPIR[1]-plate,3); at(pRAD) postsf(rad_e,pRAD[1]-plate,3); at(pHAT) postsf(hat_e,pHAT[1]-plate,3); at(pSP) postsf(sp_e,pSP[1]-plate,3); on_back(pSB) translate([0,0,-27.5]) posts(sb_e,27.5);
      for(x=[-W/2+pin,W/2-pin],z=[pin,H-pin]) translate([x,plate-0.5,z]) rotate([-90,0,0]) posts([[0,0]],Dp-wall-plate+0.5);
      for(q=ps) translate([q[0],yB+q[1],0.2]) cylinder(d=7.4,h=4.7); for(q=tp) translate([q[0],q[1],H-6.6]) cylinder(d=7.4,h=6.5); translate([0,60,H-1]) cylinder(d=11,h=3); } }
  for(q=ps) translate([q[0],yB+q[1],-0.1]) cylinder(d=ins_d,h=4.6); for(q=tp) translate([q[0],q[1],H-4.7]) cylinder(d=ins_d,h=5); translate([0,60,H-6]) cylinder(d=6.5,h=20); for(x=[-W/2+18,W/2-18]) translate([x,Dp-10,-1]) cylinder(d=2.5,h=8); }
module blank() color("lightslategray") translate([0,45,H]) difference(){ linear_extrude(4) rrect(120,72,8); translate([0,15,-1]) cylinder(d=11.8,h=3.4); for(q=tp) translate([q[0],q[1]-45,-1]) cylinder(d=2.9,h=9); difference(){ translate([0,0,-1]) linear_extrude(1.8) rrect(115,67,6); translate([0,0,-2]) linear_extrude(9) rrect(111,63,5); } }
module bar_unit() translate([0,0,H+Lh/2+0.4]) { difference(){ union(){ light_base(); light_cap(); } translate([0,60,-Lh/2-1]) cylinder(d=11.8,h=3.4); } lights_all(); light_window(); }
module fixed(){ at(pPIR){pir_mock(); color("mediumpurple")pir_carrier();} at(pRAD){rad_mock(); color("cornflowerblue")rad_carrier();} at(pSP){sp_mock(); color("darkkhaki")sp_carrier();} on_back(pSB){ sb_mock(); sb_carrier(); } if(heat) hat_unit(); clamp(0); clamp(1); translate([0,yB,0]) pan_unit(); }
module on_lid(){ at(pPI){pi_mock(); color("darkseagreen")pi_carrier();} at(pDR){ drv_mock(); color("sandybrown") drv_carrier(); } at(pCV) cv_unit(); at(pAD) ad_unit(); }

module p4(i){ if(i==0) b_front(); if(i==1) b_back(); if(i==2) metal(); if(i==3) b_light(); if(i==4) b_cam(); if(i==5) b_win(); if(i==6) in_ball_motor() cradle(); if(i==7) in_ball_motor() motor(); if(i==8) probe_clip(); if(i==9) frame();
  if(i==10) fork3(); if(i==11) arm_cover(); if(i==20) body3(); if(i==21) lid4(); if(i==22) translate([0,yB,0]) pan_plate(); if(i==23) translate([0,yB,0]) keeper(); if(i==24) translate([0,yB,0]) pan_map() cradle(); if(i==25) translate([0,yB,0]) pan_map() motor();
  if(i==26) at(pPIR){pir_mock();pir_carrier();} if(i==27) at(pRAD){rad_mock();rad_carrier();} if(i==28) at(pSP){sp_mock();sp_carrier();} if(i==29) at(pPI){pi_mock();pi_carrier();} if(i==30) at(pDR){drv_mock();drv_carrier();} if(i==31) at(pCV) cv_unit(); if(i==34) at(pAD) ad_unit();
  if(i==32) {clamp(0);clamp(1);} if(i==33) on_back(pSB) { sb_carrier(); translate([-35,-25,4]) cube([70,50,16.6]); } if(i==35) blank(); if(i==48) hat_unit(); if(i==49) heat_cap(); if(i==62) hat_carrier(); if(i==63) stand(hat_e,14,74,62,34); if(i==64) at(pHAT) hat_carrier(); if(i==65) light_base(); if(i==66) light_cap(); if(i==67) bar_board(); if(i==36) bar_unit();
  if(i==37) frame_stand(); if(i==38) { translate([0,0,0]) stand(cv_e,8,36,58,30); } if(i==39) stand(ad_e,8,38,60,31); if(i==40) stand(m_e,8,60,56,34); if(i==41) stand(sb_e,8,92,68,30); if(i==42) stand(drv_e,8,116,56,30);
  if(i==43) stand(cam_e,14,46,60,32); if(i==44) stand(pir_e,14,60,56,32); if(i==45) stand(rad_e,14,40,60,32); if(i==46) stand(pi_e,8,84,68,36); if(i==47) stand(sp_e,8,124,64,34);
  if(i==50) cradle(); if(i==51) cam3_carrier(); if(i==52) cam_cover(); if(i==53) air_probe(); if(i==54) small(15,25,cv_e); if(i==55) small(18,28,ad_e); if(i==56) sb_carrier(); if(i==57) drv_carrier(); if(i==58) pir_carrier(); if(i==59) rad_carrier(); if(i==60) sp_carrier(); if(i==61) pi_carrier(); }
module frame_stand() color("slategray"){ translate([-40,-6,0]) cube([80,46,4]); translate([-40,0,0]) cube([80,4,24]); translate([0,0.5,44]) fwd() posts(fs,14.5); translate([-34,0,20]) cube([68,4,52]); }   // plate, frame, LED, switch, probe and tilt motor stand here together
if(part=="p4") p4(item);
/* ---- pictures, from the exported solids ---- */
module Y(i,c=BL) color(c) import(str("stl4/",i,".stl"),convexity=10);
module ball4(){ Y(0); Y(1); b_win(); translate([c3,0,z3+3.4]) color("black") cylinder(d=6,h=0.1); Y(3,"gainsboro"); Y(4,"limegreen"); }
module turn4(t=0){ Y(10,"slategray"); Y(11,"steelblue"); rotate([-t,0,0]) fwd() ball4(); }
module body4(b=false){ Y(20,"lightsteelblue"); Y(21,"lightslategray"); Y(26,"white"); Y(22,"cadetblue"); Y(23,"slategray"); Y(28,"dimgray"); if(heat) hat_unit(); else Y(49,"lightslategray"); if(b) translate([0,0,H+Lh/2+0.4]){ Y(65,"lightsteelblue"); Y(66,"lightsteelblue"); lights_all(); light_window(); } else Y(35,"lightslategray"); }
module eye4(p=0,t=0,b=false){ body4(b); translate([0,yB,zB]) rotate([0,0,-p]) turn4(t); }
HB=H+Lh+0.4;
if(part=="front4"){ eye4(0,0,bar); h=bar?HB:H+4; dim([-W/2,-40,zB-R-18],[W/2,-40,zB-R-18],str(W),8,[0,0,-8]); dim([W/2+13,-40,zB-R],[W/2+13,-40,h],str(round(h-zB+R)),8,[14,0,0]); dim([-R,-40,zB-R-5],[R,-40,zB-R-5],str(2*R),7,[0,0,-6]); }
if(part=="angle4") eye4(pan,tilt,bar);
if(part=="inside4"){ Y(20,"lightsteelblue"); fixed(); hat_unit(); translate([-195,0,0]) translate([0,Dp,0]) rotate([0,0,180]) translate([0,-Dp,0]) { on_lid(); Y(21,"lightslategray"); } }
if(part=="bench4"){ x=[0,75,140,232,362,470,540,605,690]; 
  translate([x[0],0,0]) on_stand(cam_e,14,46,60,32) translate([-c3,0,3.5-z3]) b_cam(); translate([x[1],0,0]) on_stand(pir_e,14,60,56,32){ pir_mock(); color("mediumpurple")pir_carrier(); }
  translate([x[2],0,0]) on_stand(rad_e,14,40,60,32){ rad_mock(); color("cornflowerblue")rad_carrier(); } translate([x[3],0,0]) on_stand(pi_e,8,84,68,36){ pi_mock(); color("darkseagreen")pi_carrier(); }
  translate([x[4],0,0]) on_stand(sp_e,8,124,64,34){ sp_mock(); color("darkkhaki")sp_carrier(); } translate([x[5],0,0]) on_stand(m_e,8,60,56,34) translate([0,0,1.7]) motor_unit();
  translate([x[6],0,0]) on_stand(cv_e,8,36,58,30) cv_unit(); translate([x[7],0,0]) on_stand(ad_e,8,38,60,31) ad_unit();
  translate([x[8],0,0]) { frame_stand(); translate([0,-14,44]) fwd() translate([0,0,-zp+6.34]) { metal(); b_light(); probe_clip(); frame(); } }
  translate([80,0,-110]) on_stand(sb_e,8,92,68,30){ sb_mock(); sb_carrier(); } translate([232,0,-110]) on_stand(drv_e,8,116,56,30){ drv_mock(); color("sandybrown") drv_carrier(); } translate([372,0,-110]) on_stand(hat_e,14,74,62,34){ hat_mock(); color("mediumseagreen") hat_carrier(); } }
