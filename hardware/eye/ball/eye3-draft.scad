// Nagwag Eye, version 3, DRAFT 0.3, 2026-12-21: one strong light inside the ball. A proposal; nothing here is released for printing.
// The sensors' carriers, the stands and the labels come from eye-draft.scad; the later values here replace that file's.
include <eye-draft.scad>
v2=true; hs=false; W=132; R=44; zB=-55; cam_x=0; dw=98;
item=0; pan=0; tilt=0; BL=[0.2,0.2,0.23];
c3=-14; l3=18; z3=21; pad=10; tube=24;                     // camera's x, light's x, board's front, LED pad's back face, room for a lens to dia 24
zm=-13;                                                    // front face of the metal back
wc=sqrt(R*R-pow(12.3-c3,2))-win_t; wl=sqrt(R*R-pow(12.3+l3,2))-win_t;

/* ---- the motor, from DFRobot's own drawing: origin on the shaft, base at z = 0 ---- */
module motor(){ color("royalblue"){ translate([-6.05,-6.1,0]) cube([22.9,12.2,28.5]); difference(){ translate([-11.3,-6.1,18.3]) cube([33.4,12.2,2.7]); for(x=[-8.6,19.4]) translate([x,0,10]) cylinder(d=2,h=20); } }
  color("gold") translate([0,0,28.5]) cylinder(d=4.8,h=4); color("white") translate([0,0,28.9]) cylinder(d=20,h=2); color("white") translate([0,0,28.9]) cylinder(d=7,h=4); }   // the round horn: MEASURE
m_e=[[-15.4,4.7],[26.2,4.7]];
module cradle() color("burlywood") difference(){ union(){ translate([-11.35,-8.2,-1.7]) cube([33.5,16.4,19.9]); translate([0,0,-1.7]) ears(m_e) cylinder(d=7,h=inserts?3:3.6);     // without inserts the ears are 0.6 thicker, so an M2.5 x 8 bites 4.2 in the ball's rib and stops 0.6 short of the part behind it
    translate([-15.4,1.2,-1.7]) cube([41.6,7,3]); }
  translate([-6.35,-6.4,-0.2]) cube([23.5,12.8,30]); for(x=[-8.6,19.4]) translate([x,0,8]) cylinder(d=1.6,h=20); ear_holes(m_e); for(x=[-12,15]) translate([x,-3.5,-0.2]) cube([8,7,7]); translate([0,-10,2]) cube([10,20,9]); }
module motor_unit(){ motor(); cradle(); }

/* ---- inside the ball: x right, y up, z forward ---- */
module in_ball_motor() multmatrix([[0,0,-1,-8.5],[-1,0,0,0],[0,1,0,0],[0,0,0,1]]) children();
module poles() { rotate([0,-90,0]) translate([0,0,36]) cylinder(d=26,h=20); rotate([0,90,0]) translate([0,0,36]) cylinder(d=22.6,h=20); }
module collars() intersection(){ sphere(R-0.6,$fn=80); union(){ rotate([0,-90,0]) translate([0,0,38]) cylinder(d=31,h=10); rotate([0,90,0]) translate([0,0,37]) cylinder(d=27,h=10); } }
module shell(z0,z1) intersection(){ difference(){ sphere(R,$fn=100); sphere(R-shell,$fn=80); } translate([0,0,z0]) cylinder(r=R+2,h=z1-z0); }
bs=[for(a=[62,118,288]) [36.6*cos(a),36.6*sin(a)]];        // three long screws that close the ball from behind
module b_front() color(BL) difference(){ union(){ shell(0,50); intersection(){ collars(); translate([0,0,0]) cylinder(r=60,h=60); }
    intersection(){ sphere(R-0.6,$fn=80); union(){ translate([l3,0,pad+3.6]) cylinder(d=tube+3,h=40); translate([c3,0,wc-1.6]) cylinder(d=win+5,h=30); translate([c3,0,z3-0.5]) ears(cam_e) cylinder(d=7.4,h=30); for(q=bs) translate([q[0],q[1],0]) cylinder(d=7,h=9); } } }
  poles(); translate([c3,0,z3-1]) cylinder(d=win-3,h=50); translate([c3,0,wc]) cylinder(d=win+0.6,h=30); translate([c3,0,wc+win_t]) cylinder(d1=win+0.6,d2=win+12,h=9);
  translate([l3,0,0]) cylinder(d=tube,h=wl); translate([l3,0,wl-1]) cylinder(d=win-2,h=40); translate([l3,0,wl]) cylinder(d=win+0.6,h=30);
  translate([c3,0,z3-0.6]) ears(cam_e) cylinder(d=ins_d,h=4.7); for(q=bs) translate([q[0],q[1],-0.1]) cylinder(d=ins_d,h=4.7); }
module b_back() difference(){ union(){ color(BL) shell(zm,0); color(BL) intersection(){ collars(); translate([0,0,zm]) cylinder(r=60,h=-zm); }
    color(BL) intersection(){ sphere(R-0.6,$fn=80); for(q=bs) translate([q[0],q[1],zm]) cylinder(d=7,h=-zm); }
    color("slategray") intersection(){ sphere(R-shell-0.4,$fn=80); translate([-6.6,-60,zm+2]) cube([4.6,120,-zm+7]); } color("slategray") intersection(){ sphere(R-0.6,$fn=80); translate([-6.6,-60,zm+2]) cube([4.6,120,-zm-2.3]); }                       // the rib that carries the tilt motor
    color("slategray") intersection(){ sphere(R-0.6,$fn=80); difference(){ translate([-60,-60,zm+2.2]) cube([120,120,1.8]); translate([8,-16,zm]) cube([22,32,20]); } } }  // plastic wall, air gap behind it, then the metal
  poles(); for(q=bs) translate([q[0],q[1],-30]) cylinder(d=2.9,h=60); in_ball_motor() ears(m_e) translate([0,0,-6.5]) cylinder(d=ins_d,h=5); translate([0,-R-1,-4]) rotate([-90,0,0]) cylinder(d=3,h=8); }
module disc(z,t) intersection(){ sphere(R,$fn=100); translate([0,0,z-t]) cylinder(r=60,h=t); }
module metal() color("silver") difference(){ union(){ translate([10,-12.5,pad]) cube([19.5,25,3.17]); translate([10,-12.5,zm]) cube([3.17,25,pad-zm+3]); translate([10,-12.5,zm]) cube([18,25,3.17]);
    disc(zm,3); for(i=[1:3]) disc(zm-3-i*8.34+2,2); translate([0,0,-R+3]) cylinder(d=16,h=R-3+zm-1); }
  for(q=bs) translate([q[0],q[1],-60]) cylinder(d=3.1,h=59.9+zm-3); for(q=bs) translate([q[0],q[1],-60]) cylinder(d=3.1,h=60); for(q=bs) translate([q[0],q[1],-60]) cylinder(d=6.5,h=60+zm-3.1); }
module b_light(){ translate([l3,0,pad+3.2]) led_mock(); color("firebrick") translate([13.3,-15,-9.6]) cube([ksd[2],ksd[0],ksd[1]]); color("dimgray") translate([6.9,25,1]) rotate([90,0,0]) cylinder(d=6,h=50); }
module probe_clip() color("khaki") difference(){ translate([2.6,-10,-3.2]) cube([7.3,20,8.4]); translate([6.9,30,1]) rotate([90,0,0]) cylinder(d=6.3,h=60); translate([6.6,-30,-2.2]) cube([5,60,6.4]); }
module air_probe(){ color("black") translate([c3-2.4,-28.6,z3-3]) cube([4.7,3.8,4.7]); color("darkgreen") difference(){ translate([c3-4.4,-29.8,z3-5.6]) cube([8.8,8.9,5.4]); translate([c3-2.6,-28.8,z3-3.2]) cube([5.1,4.2,9]); } }
module b_cam(){ translate([c3,0,z3-3.5]){ color("forestgreen") translate([-cam_w/2,-cam_low,2.4]) cube([cam_w,cam_h,1.1]); color("dimgray"){ translate([-5.4,-5.4,3.5]) cube([10.8,10.8,cam_body]); translate([0,0,3.5]) cylinder(d=5.75,h=cam_tip); } color("ivory") translate([-9.8,-cam_low+18.15,-0.4]) cube([19.6,5.7,2.75]);
    color("limegreen") cam3_carrier(); color("darkgreen") translate([0,0,-2.1]) cam_cover(); } air_probe(); }
// the ears reach back into the body (0.15 of the pipe): round alone they stood 0.34 clear of it; their foot is 4 wide, so it stays clear of the thermal board's corner
// 0.16: the ribbon leaves the camera over the board's top edge, so the carrier's top wall has a notch for it, 20.4 wide for the socket's 19.61, from the back up to the board; the 2.3 in front stays whole. It ends at y 11.9: from there on the ears' rounded feet come in under x 10.2.
// cam_latch is the room kept for the socket's closed latch, as wide as the socket and 2 past the board's edge: how far a real one stands out isn't given, MEASURE.
// cam_ribbon is the room its end needs, in the carrier's own frame: Raspberry Pi's drawing RP-008145-DS-1 gives 16 wide and a stiff end 6.3 long, 0.5 more or less, whose bare strip is 5.0. The strip is taken
// to be 4.5 into the socket, so the stiff end stands up to 2.3 past the board's edge. The slot's height over the board isn't given, MEASURE, so the end is drawn 1.6 thick, over everywhere it can be. Then it bends
// back on a radius of 5, the one Axon tests flat cable on; ten times the ribbon's 0.14, a common least, would be 1.4. Its way through the closed ball to the right pin isn't drawn
RIBR=5; RIBE=9.462+2.3;
module cam_ribbon() color("ivory") { translate([-8,9.47,0.4]) cube([16,RIBE-9.47,1.6]);
  translate([0,RIBE,1.2-RIBR]) rotate([90,0,90]) translate([0,0,-8]) intersection(){ difference(){ cylinder(r=RIBR+0.15,h=16); translate([0,0,-1]) cylinder(r=RIBR-0.15,h=18); } translate([0,0,-1]) cube([9,9,18]); }
  translate([-8,RIBE+RIBR-0.15,-12]) cube([16,0.3,12.01+1.2-RIBR]); }
module cam_latch() color("ivory") translate([-9.805,9.47,-0.35]) cube([19.61,2,2.65]);
module cam3_carrier() difference(){ union(){ translate([-14.7,-16.6,0]) cube([29.4,28.26,4.7]); ears(cam_e) hull(){ cylinder(d=7,h=3); translate([-2,-5,0]) cube([4,1,3]); } for(s=[-1,1]) translate([s*9,-18.5,0]) cylinder(d=6.5,h=4.7); }
    translate([-cam_w/2-clear,-cam_low-clear,-0.1]) cube([cam_w+2*clear,cam_h+2*clear,3.6]); translate([-6.7,-14.4,3]) cube([13.4,21,3]); translate([-10.2,9,-0.1]) cube([20.4,2.9,2.5]); ear_holes(cam_e); for(s=[-1,1]) if(inserts) translate([s*9,-18.5,-0.1]) cylinder(d=ins_d,h=4.2); else translate([s*9,-18.5,0]) own(own_u,6); }
module b_win() color("lightcyan",0.6){ translate([c3,0,wc]) cylinder(d=win,h=win_t); translate([l3,0,wl]) cylinder(d=win,h=win_t); }
module ball_all(){ b_front(); b_back(); metal(); b_light(); probe_clip(); b_cam(); b_win(); in_ball_motor() motor_unit(); }
module ball_pic(){ color(BL) import("stl/b_front.stl",convexity=10); color(BL) import("stl/b_back.stl",convexity=10); metal(); b_win(); b_light(); b_cam(); in_ball_motor() motor_unit(); }

/* ---- the fork: turns left and right, hangs on the keeper ring; origin at the ball's centre, z up, y back ---- */
module fork3() color("slategray") difference(){ union(){ translate([0,0,-zB-7.4]) cylinder(r=29,h=4,$fn=90); translate([0,0,-zB-4]) cylinder(d=22.4,h=3.6); translate([0,0,-zB-8.4]) cylinder(r=25.5,h=2,$fn=90);
    for(s=[-1,1]) difference(){ translate([s>0?14:-50.8,-11,-zB-15.2]) cube([36.8,22,7]); translate([0,0,-zB-10.2]) difference(){ cylinder(r=60,h=1.9); translate([0,0,-1]) cylinder(r=25.4,h=4); } }
    for(s=[-1,1]) hull(){ translate([s*48.3,0,0]) rotate([0,90,0]) cylinder(d=s>0?30:28,h=5,center=true); translate([s*48.3,0,-zB-12.7]) cube([5,22,5],center=true); }
    rotate([0,-90,0]) translate([0,0,38]) cylinder(d=25,h=9); rotate([0,90,0]) translate([0,0,38.5]) cylinder(d=22,h=9); }
  difference(){ sphere(r=45,$fn=80); rotate([0,90,0]) cylinder(d=25.2,h=200,center=true); }
  rotate([0,90,0]) cylinder(d=18,h=80); rotate([0,-90,0]) cylinder(d=3,h=80); rotate([0,-90,0]) translate([0,0,37]) cylinder(d=20.6,h=3.1); rotate([0,-90,0]) translate([0,0,37]) cylinder(d=7.4,h=5);
  translate([0,0,-zB-3.1]) cylinder(d=20.6,h=4); translate([0,0,-zB-5]) cylinder(d=7.4,h=4); translate([0,0,-zB-20]) cylinder(d=3,h=30);
  translate([0,0,-zB-9]) rotate([0,0,55]) rotate_extrude(angle=70) translate([14,0]) square([9.5,20]); }
module arm_cover() color("steelblue") difference(){ hull(){ rotate([0,90,0]) translate([0,0,50.9]) cylinder(d=28,h=7.6); translate([50.9,-11,-zB-15.2]) cube([7.6,22,4]); } hull(){ rotate([0,90,0]) translate([0,0,50]) cylinder(d=24,h=6.7); translate([50,-9,-zB-12]) cube([6.7,18,8]); } }
module turning(t=0){ fork3(); arm_cover(); rotate([-t,0,0]) fwd() ball_pic(); }

/* ---- the pan unit: motor, plate and keeper ring; comes out of the body from below as one piece ---- */
ps=[[-38,-25],[38,-25],[-38,25],[38,25]]; ks=[for(a=[24,156,204,336]) [33.2*cos(a),33.2*sin(a)]];
module pan_map() multmatrix([[-1,0,0,0],[0,1,0,0],[0,0,-1,28.5],[0,0,0,1]]) children();
module pan_plate() color("cadetblue") difference(){ union(){ translate([-43,-30,-3]) cube([86,60,3]); pan_map() ears(m_e) translate([0,0,1.35]) cylinder(d=7.4,h=27.6); }
  translate([0,0,-4]) cylinder(d=23.4,h=8); translate([0,0,-4]) rotate([0,0,55]) rotate_extrude(angle=70) translate([14,0]) square([9.5,20]); for(q=ps) translate([q[0],q[1],-4]) cylinder(d=2.9,h=8); for(q=ks) translate([q[0],q[1],-4]) cylinder(d=2.1,h=8); pan_map() ears(m_e) translate([0,0,1.3]) cylinder(d=ins_d,h=4.7); }
module keeper() color("goldenrod") for(s=[0,180]) rotate([0,0,s]) difference(){ translate([0,0,-9.6]) cylinder(r=36.6,h=6.6,$fn=90); translate([0,0,-7.6]) cylinder(r=29.4,h=9,$fn=90); translate([0,0,-10]) cylinder(r=26.6,h=9,$fn=90); translate([-60,-60,-20]) cube([120,60.15,40]); for(q=ks) translate([q[0],q[1],-12]) cylinder(d=2.9,h=12); }
module pan_unit(){ pan_plate(); keeper(); pan_map() motor_unit(); }

/* ---- the power tray on the right wall: the 5 V converter and the ADS1115 ---- */
pTR=[W/2-wall-6,54,38]; tr_e=[[-20.6,0],[20.6,0]];
module on_wall() translate(pTR) rotate([0,-90,0]) rotate([0,0,90]) children();        // local z points into the body
module tray_mock(){ color("firebrick") translate([-12.5,1.8,1.6]) cube([25,15,6.3]); color("purple") translate([-14,-18.2,1.6]) cube([28,18,4]); }
module tray() color("plum") difference(){ union(){ translate([-16.4,-20.6,0]) cube([32.8,39.8,4]); ears(tr_e) cylinder(d=7,h=3); translate([-20.6,-3.5,0]) cube([41.2,7,3]); } translate([-12.8,1.5,1.5]) cube([25.6,15.6,9]); translate([-14.3,-18.5,1.5]) cube([28.6,18.6,9]); ear_holes(tr_e); for(y=[-14,5]) translate([-9,y,-1]) cube([18,9,9]); }

/* ---- the sensors' board: 70 x 50 x 15 ASSUMED until the electronics engineer settles it; plugs face the open back ---- */
pSB=[-15,plate+27,59]; sb_e=[[-40.7,-0.3],[40.7,-0.3],[-25,30.3]];          // local x runs right to left, seen from behind
module on_back(p) translate(p) rotate([-90,0,0]) rotate([0,0,180]) children(); // local z points to the back
module sb_mock(){ color("darkcyan") translate([-35,-25,4]) cube([70,50,1.6]); color("black") for(x=[-30:12:20]) translate([x,-22,5.6]) cube([8,6,9]); color("teal") translate([-20,0,5.6]) cube([20,8,4]); %translate([-35,-25,5.6]) cube([70,50,15]); }
module sb_carrier() color("turquoise") difference(){ union(){ translate([-37,-27,0]) cube([74,54,5.4]); ears(sb_e) cylinder(d=7,h=3); translate([-40.7,-3.8,0]) cube([81.4,7,3]); translate([-28.5,20,0]) cube([7,10.3,3]); } translate([-35.3,-25.3,4]) cube([70.6,50.6,9]); translate([-32,-22,2]) cube([64,44,9]); ear_holes(sb_e); }
/* ---- the body ---- */
pPIR=[-33,plate+10,77]; pRAD=[40,plate+12.4+3.2,75]; pSP=[0,plate+24,30]; pPI=[0,Dp-wall-6,31.5]; pDR=[0,Dp-wall-6,78]; drv_e=[[-dw/2-3.5,-5],[dw/2+3.5,-5]]; pin=9;
module sockets() for(z=[24,38]) translate([-W/2-1,66,z]) rotate([0,90,0]) cylinder(d=6,h=wall+2);
module body3() difference(){ union(){ color("lightsteelblue") difference(){
      translate([0,0,H/2]) fwd() translate([0,0,-Dp+wall]) linear_extrude(Dp-wall) rrect(W,H,rc);
      translate([0,0,H/2]) fwd() translate([0,0,-Dp-1]) linear_extrude(Dp+1-plate) rrect(W-2*wall,H-2*wall,rc-wall);
      at([pPIR[0],plate+9,pPIR[2]]) cylinder(d=pir_d+0.8,h=40);
      for(z=[17:9:44]) translate([-40,2,z]) rotate([35,0,0]) translate([0,-9,-1.5]) cube([80,18,3]);
      translate([-32,yB-10,-1]) cube([53,34,8]); translate([-W/2-1,58,17]) cube([8,24,28]); }
    color("steelblue"){ at(pPIR) postsf(pir_e,pPIR[1]-plate,3); at(pRAD) postsf(rad_e,pRAD[1]-plate,3); at(pSP) postsf(sp_e,pSP[1]-plate,3);
      for(x=[-W/2+pin,W/2-pin],z=[pin,H-pin]) translate([x,plate-0.5,z]) rotate([-90,0,0]) posts([[0,0]],Dp-wall-plate+0.5);
      for(q=ps) translate([q[0],yB+q[1],0.2]) cylinder(d=7.4,h=4.7); on_wall() translate([0,0,-6]) posts(tr_e,6); on_back(pSB) translate([0,0,-27.5]) posts(sb_e,27.5); } }
  for(q=ps) translate([q[0],yB+q[1],-0.1]) cylinder(d=ins_d,h=4.6); for(x=[-W/2+18,W/2-18]) translate([x,Dp-10,-1]) cylinder(d=2.5,h=8); }
module clamp(k) color("khaki") difference(){ translate([-W/2,58.2,17.2]) cube([3+3,Dp-wall-58.4,27.6]); sockets_wide(); translate([-W/2-1,k==0?66:50,10]) cube([10,k==0?30:16,40]); }   // two halves that grip both power cables: MEASURE the cables
module sockets_wide() for(z=[24,38]) translate([-W/2-1,66,z]) rotate([0,90,0]) cylinder(d=4.4,h=20);
module fixed(){ at(pPIR){pir_mock(); color("mediumpurple")pir_carrier();} at(pRAD){rad_mock(); color("cornflowerblue")rad_carrier();} at(pSP){sp_mock(); color("darkkhaki")sp_carrier();} on_wall(){ tray_mock(); tray(); } on_back(pSB){ sb_mock(); sb_carrier(); } clamp(0); clamp(1); translate([0,yB,0]) pan_unit(); }
module on_lid(){ at(pPI){pi_mock(); color("darkseagreen")pi_carrier();} at(pDR){ drv_mock(); color("sandybrown") drv_carrier(); } }
module bodyp() color("lightsteelblue") import("stl/body3.stl",convexity=10);
module head3(p=0,t=0) translate([0,yB,zB]) rotate([0,0,-p]) turning(t);
module eye3(p=0,t=0){ bodyp(); fixed(); on_lid(); lid(); head3(p,t); }

/* ---- pieces for the overlap check: 0-9 in the ball, 10-19 turning, 20-39 fixed ---- */
if(part=="piece"){ if(item==0) b_front(); if(item==1) b_back(); if(item==2) metal(); if(item==3) b_light(); if(item==4) b_cam(); if(item==5) b_win(); if(item==6) in_ball_motor() cradle(); if(item==7) in_ball_motor() motor(); if(item==8) probe_clip();
  if(item==10) fork3(); if(item==11) arm_cover();
  if(item==20) body3(); if(item==21) lid(); if(item==22) translate([0,yB,0]) pan_plate(); if(item==23) translate([0,yB,0]) keeper(); if(item==24) translate([0,yB,0]) pan_map() cradle(); if(item==25) translate([0,yB,0]) pan_map() motor();
  if(item==26) at(pPIR){pir_mock();pir_carrier();} if(item==27) at(pRAD){rad_mock();rad_carrier();} if(item==28) at(pSP){sp_mock();sp_carrier();} if(item==29) at(pPI){pi_mock();pi_carrier();} if(item==30) at(pDR){drv_mock();drv_carrier();} if(item==31) on_wall(){tray_mock();tray();} if(item==32) {clamp(0);clamp(1);} if(item==33) on_back(pSB) { sb_carrier(); translate([-35,-25,4]) cube([70,50,16.6]); } }
if(part=="pose") eye3(pan,tilt);
module X(i,c=BL) color(c) import(str("stl3/",i,".stl"),convexity=10);
module ballx(){ X(0); X(1); X(2,"silver"); X(4,"limegreen"); X(6,"burlywood"); X(7,"royalblue"); X(8,"khaki"); b_light(); b_win(); }
module turnx(t=0){ X(10,"slategray"); X(11,"steelblue"); rotate([-t,0,0]) fwd() ballx(); }
module fixx(){ X(20,"lightsteelblue"); fixed(); on_lid(); lid(); }
module eyex(p=0,t=0){ fixx(); translate([0,yB,zB]) rotate([0,0,-p]) turnx(t); }
if(part=="front3"){ eyex(); dim([-W/2,-40,zB-R-20],[W/2,-40,zB-R-20],str(W),7,[0,0,-8]); dim([W/2+13,-40,zB-R],[W/2+13,-40,H],str(H-zB+R),7,[13,0,0]); dim([-R,-40,zB-R-6],[R,-40,zB-R-6],str(2*R),6,[0,0,-6]); }
if(part=="angle3") eyex(pan,tilt);
if(part=="cut3"){ intersection(){ fwd() ballx(); translate([-100,-100,-200]) cube([200,200,200]); }
  labl([c3,-34,0],[-54,-50,1],"camera's clear window",3.4); labl([c3,-24,0],[-54,-40,1],"Camera Module 3 in its holder",3.4); labl([-30,-1,0],[-54,-14,1],"tilt motor",3.4); labl([-14,7.4,0],[-54,-4,1],"tilt motor's cradle",3.4); labl([-25,10.2,0],[-54,16,1],"plastic wall, then an air gap",3.4); labl([-36,14.5,0],[-54,26,1],"metal back, disc 1 of 4",3.4);
  lab([l3,-31,0],[54,-50,1],"the light's own clear window",3.4); lab([4.9,-26,0],[54,-40,1],"black wall between light and lens",3.4); lab([l3+4,-20,0],[54,-30,1],"lens, 45 degrees",3.4); lab([l3,-13.8,0],[54,-20,1],"one strong white LED",3.4); lab([28,-11.5,0],[54,-10,1],"aluminium pad and strip",3.4); lab([20,-2,0],[54,0,1],"60 C switch",3.4); lab([7,-1,0],[54,10,1],"plate's temperature probe",3.4); lab([22,33,0],[54,36,1],"fins that follow the ball's shape",3.4);
  dim([-R,52,1],[R,52,1],str("ball ",2*R),4,[0,5,0]); color("black") translate([0,-60,1]) linear_extrude(0.2) text("FRONT",size=5,halign="center"); }
if(part=="motors"){ intersection(){ union(){ X(20,"lightsteelblue"); X(22,"cadetblue"); X(23,"goldenrod"); X(24,"burlywood"); X(25,"royalblue"); translate([0,yB,zB]) turnx(); } translate([-200,yB,-200]) cube([400,200,400]); }
  labl([-14,yB,16],[-76,yB-1,30],"pan motor"); labl([-21.5,yB,24],[-76,yB-1,42],"its cradle"); labl([-40,yB,-1.5],[-76,yB-1,6],"pan plate, out from below"); labl([-34,yB,-8],[-76,yB-1,-8],"keeper ring carries the weight"); labl([-47,yB,-46],[-76,yB-1,-34],"fork"); labl([-40,yB,-55],[-76,yB-1,-62],"round horn in the fork's hub"); labl([-22,yB,-50],[-76,yB-1,-78],"tilt motor");
  lab([0,yB,-1],[76,yB-1,12],"horn in the fork's boss"); lab([42,yB,-63],[76,yB-1,-44],"hollow pivot, cables pass here"); lab([56,yB,-40],[76,yB-1,-28],"cable cover"); lab([8,yB,-88],[76,yB-1,-86],"ball"); }
if(part=="motors_side"){ intersection(){ union(){ X(20,"lightsteelblue"); X(28,"darkkhaki"); X(29,"darkseagreen"); X(30,"sandybrown"); X(21,"lightslategray"); X(22,"cadetblue"); X(23,"goldenrod"); X(24,"burlywood"); X(25,"royalblue"); translate([0,yB,zB]) turnx(); } translate([-400,-200,-200]) cube([388,400,400]); }
  labl([-12,yB+3,15],[-12,-22,30],"pan motor"); labl([-12,20,44],[-12,-22,48],"speaker"); labl([-12,yB-34,-8],[-12,-22,-6],"keeper ring"); labl([-12,yB-30,zB],[-12,-22,zB+6],"camera"); labl([-12,yB+3,zB-6],[-12,-22,zB-16],"tilt motor, seen from its base"); lab([-12,yB+30,zB+8],[-12,100,zB+10],"metal back"); lab([-12,60,32],[-12,100,40],"Pi + mic board"); lab([-12,72,80],[-12,100,80],"light driver board"); }
if(part=="inside"){ X(20,"lightsteelblue"); fixed(); translate([-175,0,0]) { translate([0,Dp,0]) rotate([0,0,180]) translate([0,-Dp,0]) { on_lid(); lid(); } }
  tag([-50,24,90],40,22,"PIR",6); tag([40,22,92],22,30,"radar",6); tag([-45,28,30],38,-52,"speaker",6); tag([60,54,58],-52,26,"power tray: 5 V supply, angle reader",6); tag([-62,70,18],22,-44,"cable clamp",6); tag([-15,46,84],-2,36,"sensors' board (size assumed)",6); tag([0,yB+8,20],0,-50,"pan motor's cradle",6);
  tag([-175,40,92],0,30,"light driver board and current sensor",6); tag([-175,40,14],0,-40,"Pi + mic board",6); tag([-115,80,50],0,-76,"back lid, its inside",6); }
module light_stand3() color("slategray"){ translate([-22,-40,0]) cube([50,62,4]); translate([-3,8,0]) cube([32,4,50]); }
if(part=="bench_row"){ xs=[0,75,145,225,350,470,560,640]; nm=["camera + air probe","PIR","radar","Pi + mic board","speaker","motor (two)","power tray","light: LED, strip, switch, probe"]; 
  for(i=[0:7]) color("black") translate(scr([xs[i]+(i==7?12:0),0,0],0,(i%2==0)?76:88)) rotate(view) linear_extrude(0.2) text(nm[i],size=6.5,halign="center");
  translate([xs[0],0,0]) on_stand(cam_e,14,46,60,32) translate([-c3,0,3.5-z3]) b_cam();
  translate([xs[1],0,0]) on_stand(pir_e,14,60,56,32){ pir_mock(); color("mediumpurple")pir_carrier(); }
  translate([xs[2],0,0]) on_stand(rad_e,14,40,60,32){ rad_mock(); color("cornflowerblue")rad_carrier(); }
  translate([xs[3],0,0]) on_stand(pi_e,8,84,68,36){ pi_mock(); color("darkseagreen")pi_carrier(); }
  translate([xs[4],0,0]) on_stand(sp_e,8,124,64,34){ sp_mock(); color("darkkhaki")sp_carrier(); }
  translate([xs[5],0,0]) on_stand(m_e,8,60,56,34) translate([0,0,1.7]) motor_unit();
  translate([xs[6],0,0]) on_stand(tr_e,8,54,60,34){ tray_mock(); tray(); }
  translate([xs[7]-6,0,32]) { fwd() intersection(){ union(){ metal(); b_light(); probe_clip(); } translate([3,-40,zm]) cube([40,80,60]); } translate([0,5,-32]) light_stand3(); }
  translate([xs[4]-160,0,-88]) on_stand(sb_e,8,92,68,30){ sb_mock(); sb_carrier(); } color("black") translate(scr([xs[4]-160,0,-88],0,78)) rotate(view) linear_extrude(0.2) text("sensors' board (size assumed)",size=6.5,halign="center");
  translate([xs[4]-10,0,-88]) on_stand(drv_e,8,116,56,30){ drv_mock(); color("sandybrown") drv_carrier(); } color("black") translate(scr([xs[4]-10,0,-88],0,68)) rotate(view) linear_extrude(0.2) text("light driver board + current sensor",size=6.5,halign="center"); }
if(part=="st_sb") stand(sb_e,8,92,68,30); if(part=="sbc") sb_carrier(); if(part=="st_motor") stand(m_e,8,60,56,34); if(part=="st_tray") stand(tr_e,8,54,60,34); if(part=="st_drv3") stand(drv_e,8,116,56,30); if(part=="st_light3") light_stand3(); if(part=="tray3") tray(); if(part=="cradle3") cradle(); if(part=="cam3c") cam3_carrier(); if(part=="airclip") air_probe(); if(part=="clamp3"){ clamp(0); clamp(1);} if(part=="drvc3") drv_carrier(); if(part=="lid3") lid();
