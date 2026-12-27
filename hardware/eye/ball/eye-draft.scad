// Nagwag Eye, clean-sheet DRAFT 0.2, 2026-12-21. A proposal to look at. Nothing here is released for printing.
// Axes: x right as seen from the front, y back, z up. y = 0 is the body's front face, z = 0 the body's underside.
// Three pieces: the light bar on top, open to the air behind; the closed body; the closed ball head hanging under it.
// All sizes mm. MEASURE marks a size that no maker's drawing gives.
part = "front";  // front, angle, turned, cut, exploded, bench, or any printed piece's name
$fn = 56;
view = [90,0,0];   // the camera angle, given on the command line so labels face it

/* ---- read from makers' drawings, 2026-12-21 ---- */
cam_w=25; cam_h=23.862; cam_low=14.4; cam_tip=6.98; cam_body=4.86;   // RP-008153-DS-1, RP-009992-DS-1 and the STEP model
hat_w=65; hat_h=30.5; hat_x=14.53; hat_y=11.38;                      // Waveshare drawing; holes 58 x 23.5
hat_lens=9;                                                          // lens above the board: MEASURE
pi_w=65; pi_h=30;                                                    // RP-008358-DS-1; holes 58 x 23
rad_w=22; rad_h=16;                                                  // Hi-Link manual v1.00
srv=[22.9,12.2,32.5];                                                // DFRobot SER0047 sheet; ear holes: MEASURE
/* ---- shop listings only: MEASURE every one ---- */
pir_w=32; pir_h=24; pir_d=23; spk_w=100; spk_h=45; spk_t=21; lens_d=22; lens_h=14.5; star_d=20; sink=[40,40,11]; ksd=[30,15.8,11.9];
/* ---- ours ---- */
v2=false;  // false: version 1, the light bar on top; true: version 2, two lights on the turning head
W=v2?132:150; H=100; Dp=84; wall=3; plate=4; rc=12; pin=9;
hs=!v2;   // true: with the heat sensor; false: the smaller ball without it
R=hs?44:36; shell=2; yB=38; zB=-(R+9); cam_x=hs?6:0; hat_lx=-19; hat_ly=1.5; zcam=hs?25:20; zhat=16; win=24; win_t=2;
Lh=58; facet=40; a1=17; a2=51; bar_h=50; led_up=8; bar_t=3; y0=56.4;
ins_d=3.2; clear=0.3;                                                // insert hole: prove on a sample first
inserts=true;                                                         // false: the version with no brass inserts (housing draft 0.12), whose screws cut their own thread, as pipe.scad's own() does
own_u=2.45; own_s=2.2; own_l=0.3;                                     // its M2.5 pilots, upright and sideways as they print, and the lead-in at each mouth: MEASURE
module own(d,h) { translate([0,0,-0.1]) cylinder(d=d,h=h+0.1,$fn=32); translate([0,0,-0.1]) cylinder(d1=d+2*own_l+0.2,d2=d,h=own_l+0.1,$fn=32); }     // from z 0, the mouth, up

module fwd() rotate([90,0,0]) children();       // local x,y with local z toward the scene
module rrect(w,h,r) offset(r) offset(-r) square([w,h],center=true);
module bx(a,b) translate(a) cube(b-a);

/* ---- THE SHARED INTERFACE: ears on every carrier; the same posts in the housing AND on the bench stand ---- */
module ears(p) for(q=p) translate([q[0],q[1],0]) children();
module ear_holes(p) ears(p) translate([0,0,-10]) cylinder(d=2.9,h=30);
module posts(p,h) ears(p) difference(){ cylinder(d=7.4,h=h); translate([0,0,h-4.6]) cylinder(d=ins_d,h=5); }

cam_e=[[-12.5,15.5],[12.5,15.5]];
module cam_mock(){ color("black") translate([16.2,-12,1.9]) cube([4.7,4.7,3.8]); color("forestgreen") translate([-cam_w/2,-cam_low,2.4]) cube([cam_w,cam_h,1.1]);
  color("dimgray"){ translate([-5.4,-5.4,3.5]) cube([10.8,10.8,cam_body]); translate([0,0,3.5]) cylinder(d=5.75,h=cam_tip); }
  color("ivory") translate([-9.8,-cam_low+18.15,-0.4]) cube([19.6,5.7,2.75]); }
module cam_carrier(){ difference(){
    union(){ translate([14.5,-9,0]) cube([8,9,6]); translate([-14.7,-16.6,0]) cube([29.4,28.26,4.7]); ears(cam_e) cylinder(d=7,h=3); for(s=[-1,1]) translate([s*9,-18.5,0]) cylinder(d=6.5,h=4.7); }
    translate([-cam_w/2-clear,-cam_low-clear,-0.1]) cube([cam_w+2*clear,cam_h+2*clear,3.6]);
    translate([-6.7,-14.4,3]) cube([13.4,21,3]);  translate([16,-10,1.5]) cube([5.1,8,4.6]); ear_holes(cam_e); for(s=[-1,1]) translate([s*9,-18.5,-0.1]) cylinder(d=ins_d,h=4.2); } }
module cam_cover(){ difference(){ union(){ translate([-14.7,-21,0]) cube([29.4,24,2]); for(sx=[-1,1],y=[-12.4,0.1]) translate([sx*10.5,y,0]) cylinder(d=4.2,h=4.4); }
    translate([-6,-11,-1]) cube([12,9,5]); for(s=[-1,1]) translate([s*9,-18.5,-1]) cylinder(d=2.9,h=5); } }

hat_e=[[-18,19.4],[-15,-19.5]];   // both clear of the camera's ribbon, which leaves upward behind the camera                      // local origin: the board's centre
module hat_mock(){ color("royalblue") translate([-hat_w/2,-hat_h/2,3]) cube([hat_w,hat_h,1.6]); 
  color("black") translate([-hat_w/2+hat_x,hat_h/2-hat_y,4.6]){ translate([-6.5,-6.5,0]) cube([13,13,5]); cylinder(d=10,h=hat_lens);} }
module hat_carrier(){ difference(){ union(){ intersection(){ translate([-31,-15,0]) cube([62,30,2]); cylinder(r=35,h=3);} ears(hat_e) cylinder(d=7,h=3); for(q=hat_e) hull(){ translate([q[0],q[1],0]) cylinder(d=7,h=2); translate([q[0],q[1]*0.6,0]) cylinder(d=7,h=2); }
      for(sx=[-1,1],sy=[-1,1]) translate([sx*29,sy*11.75,0]) cylinder(d=5,h=3);} translate([-24,-8,-1]) cube([48,16,5]); ear_holes(hat_e); for(sx=[-1,1],sy=[-1,1]) translate([sx*29,sy*11.75,-1]) cylinder(d=2.2,h=5);} }

pir_e=[[-22.6,0],[22.6,0]];
module pir_mock(){ color("mediumseagreen") translate([-pir_w/2,-pir_h/2,2]) cube([pir_w,pir_h,1.6]);
  color("white"){ translate([0,0,3.6]) cylinder(d=pir_d,h=5); translate([0,0,8.6]) scale([1,1,0.85]) sphere(d=pir_d);} color("dimgray") translate([-13,-9,-8]) cube([26,18,10]); }
module pir_carrier(){ difference(){ union(){ translate([-18.3,-14.3,0]) cube([36.6,28.6,6]); ears(pir_e) cylinder(d=7,h=3); translate([-22.6,-3.5,0]) cube([45.2,7,3]);}
    translate([-pir_w/2-clear,-pir_h/2-clear,-0.1]) cube([pir_w+2*clear,pir_h+2*clear,4]); translate([0,0,-1]) cylinder(d=pir_d+0.8,h=10); ear_holes(pir_e);} }

rad_e=[[0,-17.6],[0,17.6]];
module rad_mock(){ color("royalblue") translate([-rad_h/2,-rad_w/2,2]) cube([rad_h,rad_w,1.2]); color("gold") translate([-5,-8,3.2]) cube([10,7,0.3]); }
module rad_carrier(){ difference(){ union(){ translate([-10.3,-13.3,0]) cube([20.6,26.6,3.6]); ears(rad_e) cylinder(d=7,h=3); translate([-3.5,-17.6,0]) cube([7,35.2,3]);}
    translate([-rad_h/2-clear,-rad_w/2-clear,2]) cube([rad_h+2*clear,rad_w+2*clear,3]); translate([-6.5,-9.5,-0.1]) cube([13,19,5]); ear_holes(rad_e);} }

pi_e=[[-29,-22],[29,-22],[-29,22],[29,22]];
module pi_mock(){ color("forestgreen") translate([-pi_w/2,-pi_h/2,8]) cube([pi_w,pi_h,1.4]); color("dimgray") translate([-9,-6,9.4]) cube([15,15,1.4]); color("silver") translate([-8,-5,10.8]) cube([14,14,6]);
  color("black") translate([-25.4,8.9,9.4]) cube([50.8,5.1,8.5]); color("seagreen") translate([-pi_w/2,-pi_h/2,17.9]) cube([pi_w,pi_h,1.4]); }
module pi_carrier(){ difference(){ union(){ translate([-35,-17,0]) cube([70,34,2.4]); for(q=pi_e) hull(){ translate([q[0],q[1],0]) cylinder(d=7,h=2.4); translate([q[0],q[1]*0.6,0]) cylinder(d=7,h=2.4);}
      for(sx=[-1,1],sy=[-1,1]) translate([sx*29,sy*11.5,0]) cylinder(d=6,h=8);}
    for(sx=[-1,1],sy=[-1,1]) translate([sx*29,sy*11.5,3]) cylinder(d=ins_d,h=5.1); ear_holes(pi_e); translate([-20,-9,-0.1]) cube([40,18,3]);} }

sp_e=[[-55.5,0],[55.5,0]];
module sp_mock(){ color("gray") translate([-spk_w/2,-spk_h/2,2]) cube([spk_w,spk_h,spk_t]); color("dimgray") translate([-22,0,spk_t+2]) cylinder(d=38,h=0.4); color("dimgray") translate([26,0,spk_t+2]) cylinder(d=26,h=0.4); }
module sp_carrier(){ difference(){ union(){ translate([-52.3,-24.8,0]) cube([104.6,49.6,2]); for(s=[-1,1]) translate([-52.3,s*23.8-1,0]) cube([104.6,2,8]); ears(sp_e) cylinder(d=7,h=3); translate([-55.5,-3.5,0]) cube([111,7,2]);} 
    for(x=[-30,0,30]) translate([x-12,-17,-0.1]) cube([24,34,3]); ear_holes(sp_e);} }

sv_e=[[-20,0],[20,0]];                    // the servo's cradle, and the printed dummy that fills it until the motors come
module servo_mock() color("dimgray") { translate([-srv[0]/2,-srv[1]/2,0]) cube([srv[0],srv[1],28]); translate([-5.5,0,0]) cylinder(d=6,h=srv[2]); translate([-16,-srv[1]/2,18]) cube([32,srv[1],2]); }
module sv_carrier(){ difference(){ union(){ translate([-13.5,-8.2,0]) cube([27,16.4,17.8]); ears(sv_e) cylinder(d=7,h=3); translate([-20,-3.5,0]) cube([40,7,3]);} 
    translate([-srv[0]/2-clear,-srv[1]/2-clear,2]) cube([srv[0]+2*clear,srv[1]+2*clear,20]); translate([-8,-3,-1]) cube([16,6,5]); ear_holes(sv_e);} }

/* ---- the light bar: one bent flat bar, two bends each side; beams cross, so the finned side opens out behind ---- */
function mid()=[facet/2*cos(a1), y0-facet/2*sin(a1)];
function out()=[facet*cos(a1)+facet/2*cos(a2), y0-facet*sin(a1)-facet/2*sin(a2)];
module leds() for(s=[-1,1],k=[0,1]){ c=(k==0)?mid():out(); a=(k==0)?a1:a2; translate([s*c[0],c[1],0]) rotate([0,0,-s*a]) fwd() translate([0,led_up,0]) children(); }
module bar() color("silver") for(s=[-1,1],k=[0,1]){ c=(k==0)?mid():out(); a=(k==0)?a1:a2; translate([s*c[0],c[1],0]) rotate([0,0,-s*a]) translate([-facet/2,0,-bar_h/2]) cube([facet,bar_t,bar_h]); }
module led_mock(){ color("whitesmoke") cylinder(d=star_d,h=1.6,$fn=6); color("dimgray") translate([0,0,1.6]) difference(){ cylinder(d=lens_d,h=lens_h); translate([0,0,9]) cylinder(d1=8,d2=20,h=6);} color("lemonchiffon") translate([0,0,9]) cylinder(d1=8,d2=19.8,h=5.2); }
module sink_mock() color("gainsboro") translate([-20,-20-led_up,-bar_t-11]){ translate([0,0,9]) cube([40,40,2]); for(i=[0:9]) translate([i*4.25,0,0]) cube([1.4,40,9.2]); }
module light_window() color("lightcyan",0.45) translate([-67,7,-23]) cube([134,2,46]);
module lights_all(){ bar(); leds(){ led_mock(); sink_mock(); } color("firebrick") translate([mid()[0],mid()[1],0]) rotate([0,0,-a1]) translate([-ksd[0]/2,-ksd[2],-bar_h/2+0.4]) cube([ksd[0],ksd[2],ksd[1]]); }
module light_shell(){ color("lightsteelblue") difference(){
    fwd() translate([0,0,-Dp]) linear_extrude(Dp) rrect(W,Lh,8);
    hull(){ translate([-66,-1,-22]) cube([132,8,44]); translate([-68,6.6,-24]) cube([136,2.6,48]); }                       // the front opening and the window's seat
    translate([0,0,-bar_h/2-0.3]) linear_extrude(bar_h+0.6) polygon([[-66,9],[66,9],[out()[0]+20*cos(a2)+2.6,out()[1]-20*sin(a2)+2],[41.5,y0-7.2],[0,y0+3.6],[-41.5,y0-7.2],[-out()[0]-20*cos(a2)-2.6,out()[1]-20*sin(a2)+2]]);
    translate([0,0,-bar_h/2+3]) linear_extrude(bar_h-6+0.01) polygon([[0,y0+2],[40,y0-11],[60,12.4],[W,12.4],[W,Dp+1],[-W,Dp+1],[-W,12.4],[-60,12.4],[-40,y0-11]]);   // open back and sides: outside air on the fins
    translate([0,60,-Lh/2-1]) cylinder(d=6,h=8); for(x=[-52,52],y=[16,74]) translate([x,y,-Lh/2-1]) cylinder(d=3.4,h=8); for(q=cap_e) translate([q[0],q[1],25.3-4.6]) cylinder(d=ins_d,h=4.7); }
  color("steelblue") for(q=[cap_e[2],cap_e[3]]) translate([q[0],q[1],-25.5]) difference(){ cylinder(d=8,h=50.8); translate([0,0,46.2]) cylinder(d=ins_d,h=5); } }
cap_e=[[-69.3,8],[69.3,8],[-30,78],[30,78]];
module light_base() color("lightsteelblue") intersection(){ light_shell(); translate([-200,-50,-60]) cube([400,300,85.3]); }
module light_cap() color("lightsteelblue") difference(){ intersection(){ light_shell(); translate([-200,-50,25.3]) cube([400,300,60]); } for(q=cap_e) translate([q[0],q[1],20]) cylinder(d=2.9,h=20); }                                                                      // wires to the body, sealed

/* ---- the body ---- */
pPIR=[v2?-33:-38,plate+10,77]; pRAD=[40,plate+12.4+3.2,75]; pSP=[0,plate+24,30]; /* 1 mm of foam between speaker and front plate */ pPI=[0,Dp-wall-6,31.5]; pDR=[0,Dp-wall-6,78];
module at(p) translate(p) fwd() children();
module body(){ color("lightsteelblue") difference(){
    translate([0,0,H/2]) fwd() translate([0,0,-Dp+wall]) linear_extrude(Dp-wall) rrect(W,H,rc);
    translate([0,0,H/2]) fwd() translate([0,0,-Dp-1]) linear_extrude(Dp+1-plate) rrect(W-2*wall,H-2*wall,rc-wall);
    at([pPIR[0],plate+9,pPIR[2]]) cylinder(d=pir_d+0.8,h=40);
    for(z=[17:9:44]) translate([-40,2,z]) rotate([35,0,0]) translate([0,-9,-1.5]) cube([80,18,3]);
    for(x=[-30,30]) translate([x,Dp-14,-1]) cylinder(d=2.5,h=8);
    translate([0,yB,-1]) cylinder(d=9,h=8); translate([0,yB,-1]) rotate([0,0,50]) rotate_extrude(angle=80) translate([16,0]) square([8,8]);   // pan shaft, and the cables' slot
    translate([60,Dp-22,-1]) cylinder(d=12.7,h=8); if(!v2) translate([0,60,H-5]) cylinder(d=6,h=8); if(!v2) for(x=[-52,52],y=[16,74]) translate([x,y,H-5]) cylinder(d=3.4,h=8); }
  color("steelblue"){ at([pPIR[0],pPIR[1],pPIR[2]]) translate([0,0,0]) mirror([0,0,0]) postsf(pir_e,pPIR[1]-plate,3); at(pRAD) postsf(rad_e,pRAD[1]-plate,3); at(pSP) postsf(sp_e,pSP[1]-plate,3);
    for(x=[-W/2+pin,W/2-pin],z=[pin,H-pin]) translate([x,plate-0.5,z]) rotate([-90,0,0]) posts([[0,0]],Dp-wall-plate+0.5);
    translate([5.5,yB,wall-0.1]) posts(sv_e,3.1); } }
// posts that grow back from the front plate and meet the carrier's FRONT; the insert opens to the back
module postsf(p,h,t) ears(p) translate([0,0,t]) difference(){ cylinder(d=7.4,h=h-t); translate([0,0,-0.1]) cylinder(d=ins_d,h=4.7); }
module lid(){ color("lightslategray") difference(){ translate([0,0,H/2]) fwd() translate([0,0,-Dp]) linear_extrude(wall) rrect(W,H,rc);
    for(x=[-W/2+pin,W/2-pin],z=[pin,H-pin]) translate([x,Dp-wall-1,z]) rotate([-90,0,0]) cylinder(d=2.9,h=9);}
  color("steelblue") translate([pPI[0],pPI[1]+6,pPI[2]]) fwd() posts(pi_e,6);
  color("steelblue") translate([pDR[0],pDR[1]+6,pDR[2]]) fwd() posts(drv_e,6); }
dw=v2?98:119; drv_e=[[-dw/2-3.5,-5],[dw/2+3.5,-5]];
module drv_mock(){ color("darkorange") translate([-dw/2,-15.5,3]) cube([dw,31,1.6]); color("peru") translate([-45,-10,4.6]) cube([31.8,20.3,12.2]); color("black") translate([5,-5,4.6]) cube([20,7,5]); color("steelblue") translate([dw/2-17,-11,4.6]) cube([10,10,10]); }
module drv_carrier(){ difference(){ union(){ translate([-dw/2-1.8,-17.3,0]) cube([dw+3.6,34.6,3]); difference(){ translate([-dw/2-1.8,-17.3,0]) cube([dw+3.6,34.6,5.4]); translate([-dw/2-0.3,-15.8,1]) cube([dw+0.6,31.6,8]);} ears(drv_e) cylinder(d=7,h=3); } for(x=[-1:1]) translate([x*dw/4-dw/10,-12,-1]) cube([dw/5,24,6]); ear_holes(drv_e);} }
module drv_unit() at(pDR){ drv_mock(); color("sandybrown") drv_carrier(); }
module light_stand() color("slategray") difference(){ translate([-68,4,-8]) cube([136,60,8]); translate([0,0,-4]) linear_extrude(5) for(s=[-1,1],k=[0,1]){ c=(k==0)?mid():out(); a=(k==0)?a1:a2; translate([s*c[0],c[1]]) rotate(-s*a) translate([-20.4,-0.3]) square([40.8,bar_t+0.6]); } translate([-40,-1,-9]) cube([80,28,12]); }
module boards(){ color("firebrick") { if(v2) bx([33,30.5,4],[48,55.5,10.3]); else bx([34,35,4],[59,50,10.3]); }; }
module inside(){ at(pPIR){pir_mock(); color("mediumpurple")pir_carrier();} at(pRAD){rad_mock(); color("cornflowerblue")rad_carrier();} at(pSP){sp_mock(); color("darkkhaki")sp_carrier();}
  boards(); translate([0,yB,wall+3]) pan_servo(); }
module pi_unit(){ pi_only(); drv_unit(); }
module pi_only() at(pPI){pi_mock(); color("darkseagreen")pi_carrier();}
module pan_servo(){ translate([5.5,0,32.5+0]) rotate([180,0,0]) translate([0,0,2]) servo_mock(); color("burlywood") translate([5.5,0,0]) sv_carrier(); }

/* ---- the ball head ---- */
module cable_slot() for(a=[-10:4:66]) rotate([-a,0,0]) translate([-10,R-8,-3]) cube([20,16,6]);
module openings(){  translate([cam_x,0,zcam]) cylinder(d=win-3.6,h=50); translate([cam_x,0,sqrt(R*R-pow(win/2+cam_x,2))-win_t]) cylinder(d=win+0.6,h=30);
  if(hs) translate([hat_lx,hat_ly,zhat+hat_lens+4]) hull(){ translate([0,0,-1]) cylinder(d=11,h=1); translate([-13,-13,14]) cube([24,23,20]); } }
module ball_front(){ color([0.2,0.2,0.23]) difference(){ sphere(R,$fn=110); difference(){ sphere(R-shell,$fn=90); translate([cam_x,0,sqrt(R*R-pow(win/2+cam_x,2))-win_t-1.6]) cylinder(d=win+5,h=30); if(hs) translate([hat_lx-12.5,hat_ly-12.5,zhat+hat_lens+3.5]) cube([25,25,30]); }
     translate([0,0,-R-1]) cylinder(r=R+2,h=R+1); openings(); cable_slot(); rotate([0,-90,0]) cylinder(d=6.4,h=60); rotate([0,90,0]) cylinder(d=9,h=60); }
  color("steelblue") intersection(){ sphere(R-0.5); union(){ translate([cam_x,0,zcam-3.5+3]) ears(cam_e) difference(){ cylinder(d=7.4,h=20); translate([0,0,-0.1]) cylinder(d=ins_d,h=4.7);} if(hs) translate([hat_lx-(-hat_w/2+hat_x),hat_ly-(hat_h/2-hat_y),zhat]) ears(hat_e) difference(){ cylinder(d=7.4,h=30); translate([0,0,-0.1]) cylinder(d=ins_d,h=4.7);} } } }
module ball_back(){ color([0.2,0.2,0.23]) difference(){ sphere(R,$fn=110); sphere(R-shell,$fn=90); cylinder(r=R+2,h=R+1); cable_slot(); translate([0,-R-1,-5]) rotate([-90,0,0]) cylinder(d=3,h=8); rotate([0,-90,0]) cylinder(d=6.4,h=60); rotate([0,90,0]) cylinder(d=9,h=60);} }
module ball_window() color("lightcyan",0.6) translate([cam_x,0,sqrt(R*R-pow(win/2+cam_x,2))-win_t]) cylinder(d=win,h=win_t);
module tilt_servo() translate([hs?9.4:-1.5,0,0]) rotate([0,90,0]) rotate([0,0,90]) translate([5.5,0,0]) { servo_mock(); color("burlywood") sv_carrier(); }
module ball_inside(){ translate([cam_x,0,zcam-3.5]){ cam_mock(); color("limegreen")cam_carrier(); color("darkgreen") translate([0,0,-2.1]) cam_cover(); } if(hs) translate([hat_lx-(-hat_w/2+hat_x),hat_ly-(hat_h/2-hat_y),zhat-3]){ hat_mock(); color("tomato")hat_carrier(); } tilt_servo(); }
module fork(){ color("slategray"){ difference(){ translate([0,0,-zB-7.5]) cylinder(d=58,h=6); translate([0,0,-zB-9]) cylinder(d=6,h=20); translate([0,0,-zB-9]) rotate([0,0,50]) rotate_extrude(angle=80) translate([16,0]) square([8,12]); }
   for(s=[-1,1]) difference(){ hull(){ translate([s*(R+4.3),0,0]) rotate([0,90,0]) cylinder(d=26,h=5,center=true); translate([s*(R+4.3),0,-zB-4.5]) cube([5,22,6],center=true); } if(s<0) translate([-60,0,0]) rotate([0,90,0]) cylinder(d=6,h=30); }
   translate([0,0,-zB-4.5]) cube([2*R+13.6,22,6],center=true); } }
/* ---- version 2: the fork's two arms are aluminium, and each carries one light: arm, heatsink and radiator in one ---- */
ax=R+2.5; lx=R+4;                                   // inner face of an arm; the light's centre
module arm(s) color("silver") { difference(){ translate([s>0?ax:-ax-3,-24,-25]) cube([3,38,-zB+23.5]); rotate([0,90,0]) cylinder(d=4.2,h=200,center=true); }
  difference(){ translate([s*lx,-24,0]) rotate([0,0,s*16]) translate([-13,-3,-14]) cube([26,3,28]); translate([s>0?ax+3:-ax-33,-60,-30]) cube([30,60,60]); } }
module arm_led(s) translate([s*lx,-24,0]) rotate([0,0,s*16]) fwd() translate([0,0,3]) children();
module pod(s){ color("slategray") arm_led(s) difference(){ cylinder(d=26,h=21.5); translate([0,0,-1]) cylinder(d=22.8,h=19); translate([0,0,17.9]) cylinder(d=24.4,h=2.3); translate([0,0,-1]) cylinder(d=22,h=30); } color("lightcyan",0.6) arm_led(s) translate([0,0,18]) cylinder(d=24,h=2); }
module arm_bits(s){ arm_led(s) led_mock(); color("gainsboro") translate([s*(ax+3),-5,0]) rotate([90,0,s*90]) translate([-20,-20,0]){ cube([40,40,2]); for(i=[0:9]) translate([i*4.25,0,1.8]) cube([1.4,40,9.2]); } }
module ksd_mock() color("firebrick") translate([ax-ksd[2],-15,26]) cube([ksd[2],ksd[0],ksd[1]]);
module fork2() color("slategray") difference(){ union(){ translate([0,0,-zB-7.5]) cylinder(d=58,h=6); translate([0,0,-zB-4.5]) cube([2*ax-0.4,22,6],center=true); } translate([0,0,-zB-9]) cylinder(d=6,h=20); translate([0,0,-zB-9]) rotate([0,0,50]) rotate_extrude(angle=80) translate([16,0]) square([8,12]);
  for(s=[-1,1],y=[-7,7]) translate([s*(ax-4),y,-zB-4.5]) rotate([0,90,0]) cylinder(d=ins_d,h=10,center=true); }
module lamps() for(s=[-1,1]){ arm(s); pod(s); arm_bits(s); }
module head2(pan=0,tilt=0) translate([0,yB,zB]) rotate([0,0,-pan]) { fork2(); lamps(); ksd_mock(); rotate([-tilt,0,0]) fwd(){ solid("ball_front",BK); solid("ball_back",BK); ball_window(); ball_inside(); } }
module head(pan=0,tilt=0) if(v2) head2(pan,tilt); else translate([0,yB,zB]) rotate([0,0,-pan]) { fork(); rotate([-tilt,0,0]) fwd(){ solid("ball_front",BK); solid("ball_back",BK); ball_window(); ball_inside(); } }
module lightbar(){ translate([0,0,H+Lh/2+0.4]){ light_base(); light_cap(); lights_all(); light_window(); } }
// heavy pieces, drawn from their own exported solids: the preview drops them in crowded views
module solid(n,c="lightsteelblue") color(c) import(str("stl/",n,n[0]=="l"?"":n[1]=="o"?(v2?"_v2":""):hs?"":"_s",".stl"),convexity=10);
BK=[0.2,0.2,0.23];
module whole(pan=0,tilt=0){ if(!v2) translate([0,0,H+Lh/2+0.4]){ solid("light_base"); solid("light_cap"); lights_all(); light_window(); } solid("body"); inside(); pi_unit(); lid(); head(pan,tilt); }

/* ---- the bench stand: the same posts, on a foot ---- */
module stand(p,h,w,up,zc){ color("slategray"){ translate([-w/2,0,0]) cube([w,4,up]); translate([-w/2,-26,0]) cube([w,58,4]); for(s=[-1,1]) translate([s*(w/2-1.5)-1.5,0,0]) hull(){ cube([3,4,up*0.7]); cube([3,30,4]); } }
  color("steelblue") translate([0,0.5,zc]) fwd() posts(p,h+0.5); }
module on_stand(p,h,w,up,zc){ stand(p,h,w,up,zc); translate([0,-h,zc]) fwd() children(); }

/* ---- labels ---- */
module lab(p,q,t,s=5){ color("black"){ hull(){ translate(p) sphere(0.5,$fn=8); translate(q) sphere(0.5,$fn=8);} } color("black") translate(q) rotate(view) translate([1.5,-s/2,0]) linear_extrude(0.2) text(t,size=s); }
module labl(p,q,t,s=5){ color("black"){ hull(){ translate(p) sphere(0.5,$fn=8); translate(q) sphere(0.5,$fn=8);} } color("black") translate(q) rotate(view) translate([-1.5,-s/2,0]) linear_extrude(0.2) text(t,size=s,halign="right"); }
module dim(a,b,t,s=6,off=[0,0,0]){ color("crimson"){ hull(){ translate(a) sphere(0.5,$fn=8); translate(b) sphere(0.5,$fn=8);} for(p=[a,b]) translate(p) sphere(1.3,$fn=10); translate((a+b)/2+off) rotate(view) linear_extrude(0.2) text(t,size=s,halign="center",valign="center"); } }
module half(c=0) intersection(){ children(); translate([-300+c,-150,-300]) cube([300,400,700]); }

/* ---- single printed pieces, laid flat enough to weigh; cam_carrier and cam_cover answer in eye6-draft.scad alone, with the carrier in use ---- */
if(part=="body") body(); if(part=="lid") lid(); if(part=="light_base") light_base(); if(part=="light_cap") light_cap(); if(part=="drv_carrier") drv_carrier(); if(part=="st_drv") stand(drv_e,8,136,56,30); if(part=="st_light") light_stand(); if(part=="ball_front") ball_front(); if(part=="ball_back") ball_back(); if(part=="fork") fork();
if(part=="hat_carrier") hat_carrier(); if(part=="pir_carrier") pir_carrier(); if(part=="rad_carrier") rad_carrier(); if(part=="pi_carrier") pi_carrier(); if(part=="sp_carrier") sp_carrier(); if(part=="sv_carrier") sv_carrier();
if(part=="sv_dummy") servo_mock(); if(part=="st_cam") stand(cam_e,14,46,60,32); if(part=="st_pir") stand(pir_e,14,60,56,32); if(part=="st_rad") stand(rad_e,14,40,60,32); if(part=="st_hat") stand(hat_e,14,74,62,34); if(part=="st_pi") stand(pi_e,8,84,68,36); if(part=="st_sp") stand(sp_e,8,124,64,34); if(part=="st_sv") stand(sv_e,8,50,56,34);

/* ---- pictures ---- */
HT=v2?H:H+Lh+0.4;
if(part=="front2"){ whole(); dim([-W/2,-30,zB-R-20],[W/2,-30,zB-R-20],str(W),7,[0,0,-8]); dim([W/2+13,-30,zB-R],[W/2+13,-30,HT],str(round(HT-zB+R)),7,[13,0,0]); dim([-R,-30,zB-R-6],[R,-30,zB-R-6],str(2*R),6,[0,0,-6]); }
if(part=="cut2"){ half(3){ solid("body"); inside(); pi_unit(); lid(); head(); } translate([0,yB,zB]) { arm(-1); pod(-1); }
  labl([3,3,78],[3,-32,88],"PIR and radar sit either side"); labl([3,14,30],[3,-32,40],"speaker, 1 mm of foam in front"); labl([3,2,20],[3,-32,18],"louvres slope down and out"); lab([3,70,84],[3,100,98],"light driver board"); lab([3,64,36],[3,100,52],"Pi Zero 2 W + mic board"); lab([3,82,18],[3,100,28],"back lid"); lab([3,40,22],[3,100,8],"pan motor (or its dummy)");
  lab([3,yB+20,-3],[3,100,-10],"cable slots, under the body"); labl([3,yB-R+4,zB],[3,-32,zB+12],"clear window, dia 24"); labl([3,yB-24,zB-2],[3,-32,zB-24],"Camera Module 3"); lab([3,yB+R-1,zB-5],[3,100,zB-8],str("closed ball, dia ",2*R)); labl([-40,yB-38,zB-9],[3,-32,zB-6],"light, one each side"); lab([-40,yB+8,zB+22],[3,100,zB+12],"aluminium arm, in outside air");
  dim([3,0,zB-R-12],[3,84,zB-R-12],"84",7,[0,0,-8]); }
if(part=="exploded2"){ zb=-115; solid("body"); translate([0,130,0]) inside(); translate([0,250,0]) pi_unit(); translate([0,330,0]) lid();
  translate([0,yB,zb+12]) fork2(); translate([-75,yB-30,zb]) { arm(-1); translate([-20,-75,0]) pod(-1); translate([-10,-32,0]) arm_bits(-1); } translate([75,yB,zb]) { arm(1); translate([20,-75,0]) pod(1); translate([10,-32,0]) arm_bits(1); }
  translate([0,yB-190,zb]) fwd() ball_window(); translate([0,yB-125,zb]) fwd() solid("ball_front",BK); translate([0,yB+110,zb]) fwd() ball_inside(); translate([0,yB+200,zb]) fwd() solid("ball_back",BK);
  tag([-60,0,45],-70,10,"body"); tag([-33,125,90],20,45,"PIR"); tag([40,140,90],22,45,"radar"); tag([20,150,20],22,-50,"speaker"); tag([46,175,8],70,-20,"motor supply"); tag([0,310,95],0,45,"light driver board"); tag([0,320,20],0,-50,"Pi + mic board"); tag([0,412,95],20,40,"back lid");
  tag([75+ax+3,yB+5,zb-22],30,-45,"aluminium arm (2)"); tag([-95-lx,yB-140,zb+10],-25,45,"light pod (2)"); tag([95+lx,yB-100,zb-12],-5,-60,"light pod"); tag([85+lx,yB-62,zb-10],22,-78,"white LED and lens"); tag([0,yB-20,zb+zB*0-zB+6],45,42,"fork"); tag([0,yB-228,zb-10],-10,-40,"clear window"); tag([0,yB-150,zb-30],-12,-45,"ball front"); tag([0,yB+88,zb-14],0,-60,"camera"); tag([33,yB+110,zb+4],45,-50,"tilt motor"); tag([0,yB+230,zb-20],20,-55,"ball back"); }
module lamp_stand() color("slategray") { translate([-34,-34,0]) cube([68,68,4]); difference(){ translate([-12,-11,0]) cube([12,22,96]); for(y=[-7,7]) translate([-8,y,90]) rotate([0,90,0]) cylinder(d=ins_d,h=20); } }
if(part=="bench3"){ rows([0,150],["one light on its bench stand","the same light on the turning head"],-60,-2); translate([0,0,2]) { lamp_stand(); translate([-ax,0,90+zB+4.5]) { arm(1); pod(1); arm_bits(1); ksd_mock(); } } translate([150,0,96+zB]) { fork2(); lamps(); ksd_mock(); fwd(){ solid("ball_front",BK); solid("ball_back",BK); ball_window(); } } }
if(part=="body_v2") body(); if(part=="fork2") fork2(); if(part=="pod") pod(1); if(part=="lamp_stand") lamp_stand();
if(part=="small"){ whole(); dim([-75,-8,-106],[75,-8,-106],"150",7,[0,0,-8]); dim([90,-8,zB-R],[90,-8,158],str(158-zB+R),7,[13,0,0]); dim([-R,-8,zB-R-6],[R,-8,zB-R-6],str(2*R),6,[0,0,-6]); }
if(part=="front"){ whole(); dim([-75,-8,-120],[75,-8,-120],"150",7,[0,0,-8]); dim([88,-8,-97],[88,-8,158],"255",7,[12,0,0]); dim([-44,-8,-101],[44,-8,-101],"88",6,[0,0,-5.5]); }
if(part=="angle") whole(); if(part=="turned") whole(30,-15);
if(part=="cut"){ half(3){ translate([0,0,H+Lh/2+0.4]){ solid("light_base"); solid("light_cap"); lights_all(); light_window(); } solid("body"); inside(); pi_unit(); lid(); head(); }
  labl([3,8,144],[3,-22,150],"clear light window"); labl([3,40,136],[3,-22,130],"white LEDs (4), 45 deg lenses"); lab([3,62,134],[3,100,146],"heatsinks in outside air"); lab([3,53,108],[3,100,122],"bent aluminium bar");
  labl([3,3,78],[3,-22,84],"PIR and radar sit either side"); labl([3,14,30],[3,-22,40],"speaker"); lab([3,70,84],[3,100,98],"light driver board"); lab([3,64,36],[3,100,52],"Pi Zero 2 W + mic board"); lab([3,82,18],[3,100,28],"back lid"); lab([3,40,22],[3,100,8],"pan motor (or its dummy)");
  labl([3,yB-40,zB],[3,-22,zB+6],"clear window, dia 24"); labl([3,yB-31,zB-2],[3,-22,zB-12],"Camera Module 3"); lab([3,yB-10,zB+9],[3,100,zB+20],"heat sensor board"); lab([3,yB+42,zB+4],[3,100,zB-2],"closed ball, dia 88"); lab([3,yB+4,zB+48],[3,100,zB+38],"fork"); 
  dim([3,0,-112],[3,84,-112],"84",7,[0,0,-8]); }
function rt()=[cos(view[2]),sin(view[2]),0]; function upv()=[-sin(view[2])*cos(view[0]),cos(view[2])*cos(view[0]),sin(view[0])];
function scr(p,dx,dy)=p+dx*rt()+dy*upv();
module tag(p,dx,dy,t,s=8.5){ q=scr(p,dx,dy); color("black"){ hull(){ translate(p) sphere(0.8,$fn=8); translate(q) sphere(0.8,$fn=8);} translate(q) rotate(view) translate([0,dy>0?2.5:-s-2.5,0]) linear_extrude(0.2) text(t,size=s,halign="center"); } }
if(part=="exploded"){ zl=215; zb=-115;
  translate([0,0,zl]){ solid("light_base"); translate([0,0,55]) solid("light_cap"); translate([0,-95,0]) light_window(); translate([0,130,0]) lights_all(); }
  solid("body"); translate([0,130,0]) inside(); translate([0,250,0]) pi_unit(); translate([0,330,0]) lid();
  translate([0,yB,zb]) fork(); translate([0,yB-150,zb]) fwd() ball_window(); translate([0,yB-85,zb]) fwd() solid("ball_front",BK); translate([0,yB+95,zb]) fwd() ball_inside(); translate([0,yB+200,zb]) fwd() solid("ball_back",BK);
  tag([0,40,zl+84],0,45,"light bar cap"); tag([0,-88,zl+20],-10,45,"clear light window"); tag([0,185,zl+20],45,60,"4 white LEDs on a bent bar, 4 heatsinks behind");
  tag([-72,0,zl-27],-25,-42,"light bar base"); tag([-70,0,45],-70,10,"body"); tag([-38,125,90],38,42,"PIR"); tag([40,140,90],22,45,"radar"); tag([20,150,20],12,-50,"speaker"); tag([46,175,8],70,-30,"motor supply"); 
  tag([0,310,95],0,45,"light driver board"); tag([0,320,20],0,-50,"Pi + mic board"); tag([0,412,95],20,40,"back lid"); tag([-48,yB,zb+10],-0,-95,"fork"); tag([0,yB-190,zb-10],-10,-40,"clear window"); tag([0,yB-115,zb-30],15,-45,"ball front");
  tag([10,yB+72,zb-14],0,-60,"camera"); tag([25,yB+80,zb-10],62,-78,"heat sensor board"); tag([40,yB+95,zb+4],70,-45,"tilt motor"); tag([0,yB+235,zb-20],20,-55,"ball back"); }
// a cut-out of the REAL housing round one part, turned so its inside faces you
module crop(c,sx,sz,d=44) rotate([0,0,180]) translate([-c[0],-d,-c[2]]) { intersection(){ solid("body"); translate([c[0]-sx/2,-1,c[2]-sz/2]) cube([sx,d,sz]); } children(); }
module crop_lid(c,sx,sz) translate([-c[0],-Dp,-c[2]]) { intersection(){ lid(); translate([c[0]-sx/2,Dp-30,c[2]-sz/2]) cube([sx,40,sz]); } children(); }
module crop_ball(c,sx,sy) rotate([0,0,180]) translate([-c[0],R,-c[1]]) fwd() { intersection(){ solid("ball_front",BK); translate([c[0]-sx/2,c[1]-sy/2,0]) cube([sx,sy,60]); } children(); }
module cam_unit(){ cam_mock(); color("limegreen")cam_carrier(); color("darkgreen") translate([0,0,-2.1]) cam_cover(); }
module rows(xs,names,x0,zf){ for(i=[0:len(xs)-1]) color("black") translate(scr([xs[i],0,0],0,72)) rotate(view) linear_extrude(0.2) text(names[i],size=8,halign="center");
  color("black"){ translate(scr([x0,0,0],0,30)) rotate(view) linear_extrude(0.2) text("bench stand",size=8,halign="right"); translate(scr([x0,0,zf],0,0)) rotate(view) linear_extrude(0.2) text("in the housing",size=8,halign="right"); translate(scr([x0,0,zf],0,-12)) rotate(view) linear_extrude(0.2) text("(seen from inside)",size=6,halign="right"); } }
if(part=="bench1"){ xs=[0,82,160,248]; zf=-78; rows(xs,["camera","PIR","radar","heat sensor (option)"],-40,zf);
  translate([xs[0],0,0]) on_stand(cam_e,14,46,60,32) cam_unit();
  translate([xs[1],0,0]) on_stand(pir_e,14,60,56,32){ pir_mock(); color("mediumpurple")pir_carrier(); }
  translate([xs[2],0,0]) on_stand(rad_e,14,40,60,32){ rad_mock(); color("cornflowerblue")rad_carrier(); }
  translate([xs[3],0,0]) on_stand(hat_e,14,74,62,34){ hat_mock(); color("tomato")hat_carrier(); }
  translate([xs[0],0,zf]) crop_ball([cam_x,0],60,56) translate([cam_x,0,zcam-3.5]) cam_unit();
  translate([xs[1],0,zf]) crop(pPIR,60,38) at(pPIR){pir_mock(); color("mediumpurple")pir_carrier();}
  translate([xs[2],0,zf]) crop(pRAD,40,43.4) at(pRAD){rad_mock(); color("cornflowerblue")rad_carrier();}
  translate([xs[3],0,zf]) crop_ball([0,0],80,60) translate([hat_lx-(-hat_w/2+hat_x),hat_ly-(hat_h/2-hat_y),zhat-3]){ hat_mock(); color("tomato")hat_carrier(); } }
if(part=="bench2"){ xs=[0,120,230,340,490]; zf=-78; rows(xs,["Pi + mic board","speaker","motor or dummy","light driver board","white LED bar"],-52,zf);
  translate([xs[0],0,0]) on_stand(pi_e,8,84,68,36){ pi_mock(); color("darkseagreen")pi_carrier(); }
  translate([xs[1],0,0]) on_stand(sp_e,8,124,64,34){ sp_mock(); color("darkkhaki")sp_carrier(); }
  translate([xs[2],0,0]) on_stand(sv_e,8,50,56,34){ translate([0,0,2]) servo_mock(); color("burlywood")sv_carrier(); }
  translate([xs[3],0,0]) on_stand(drv_e,8,136,56,30){ drv_mock(); color("sandybrown") drv_carrier(); }
  translate([xs[4],-40,29]) { lights_all(); translate([0,0,-21]) light_stand(); }
  translate([xs[0],0,zf]) crop_lid(pPI,84,56) pi_only();
  translate([xs[1],0,zf]) crop(pSP,124,52) at(pSP){sp_mock(); color("darkkhaki")sp_carrier();}
  translate([xs[2],14,zf-14]) { intersection(){ translate([0,-yB,0]) solid("body"); translate([-26,-20,-1]) cube([52,40,30]); } translate([0,0,wall+3]) pan_servo(); }
  translate([xs[3],0,zf]) crop_lid(pDR,136,40) drv_unit();
  translate([xs[4],-40,zf]) { solid("light_base"); lights_all(); } }
/* ---- overlap check: does solid a cut into solid b? ---- */
A=-1; B=-1;
module it(n){ if(n<4) translate([0,0,H+Lh/2+0.4]){ if(n==0) light_base(); if(n==1) light_cap(); if(n==2) lights_all(); if(n==3) light_window(); } if(n==4) body(); if(n==5) at(pPIR){pir_mock();pir_carrier();} if(n==6) at(pRAD){rad_mock();rad_carrier();} if(n==7) at(pSP){sp_mock();sp_carrier();}
  if(n==8) translate([0,yB,wall+3]) pan_servo(); if(n==9) boards(); if(n==10) pi_only(); if(n==11) drv_unit(); if(n==12) lid(); 
  if(n==20) ball_front(); if(n==21) ball_back(); if(n==22) ball_window(); if(n==23) translate([cam_x,0,zcam-3.5]) cam_unit(); if(n==24) translate([hat_lx-(-hat_w/2+hat_x),hat_ly-(hat_h/2-hat_y),zhat-3]){hat_mock();hat_carrier();} if(n==25) tilt_servo(); if(n==26) rotate([-90,0,0]) { if(v2) fork2(); else fork(); } if(n==27) rotate([-90,0,0]) { lamps(); } if(n==28) rotate([-90,0,0]) ksd_mock(); if(n==29) body(); }
if(part=="hit") intersection(){ it(A); it(B); }
if(part=="one") it(A);
