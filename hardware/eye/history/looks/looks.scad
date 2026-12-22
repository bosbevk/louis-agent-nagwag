// Nagwag Eye, a LOOK STUDY, 2026-12-21: three housings round draft 0.6's insides. Outsides only; nothing here is released for printing.
// Axes as in draft 0.6: x right seen from the front, y back, z up, mm. The ball's middle is the origin of each look.
// look: pipe, bar, disc, draft, all. pic: wall (three-quarter) or front (with sizes).
look="pipe"; pic="wall"; pan=0; tilt=-8; toward=0; fine=200;
GREY=[.86,.87,.89]; BLK=[.10,.10,.115]; FACE=[.035,.035,.045]; DARK=[.03,.03,.035]; WALL=[.93,.92,.90]; INK=[.20,.22,.26];
function arc(cx,cy,r,a0,a1,n=24)=[for(i=[0:n]) let(a=a0+(a1-a0)*i/n) [cx+r*cos(a),cy+r*sin(a)]];
module front() rotate([90,0,0]) children();                       // a turned shape's axis points to the viewer
module puck(r,y0,y1,rf,rb) front() rotate_extrude($fn=fine) polygon(concat([[0,-y1]],arc(r-rb,-y1+rb,rb,-90,0),arc(r-rf,-y0-rf,rf,0,90),[[0,-y0]]));

/* ---- light on gloss: pale patches laid on a surface, as a soft box would show in the paint ---- */
module patch(R,az,el,w,h,c) color(c) { n=14; pts=[for(j=[0:n],i=[0:n]) let(u=(i/n-.5)*2,v=(j/n-.5)*2,k=1-.10*u*u*v*v,a=az+u*w/2*k,e=el+v*h/2*k) R*[sin(a)*cos(e),-cos(a)*cos(e),sin(e)]];
  polyhedron(pts,[for(j=[0:n-1],i=[0:n-1]) [j*(n+1)+i,(j+1)*(n+1)+i,(j+1)*(n+1)+i+1,j*(n+1)+i+1]]); }
module streak(R,az,w,z0,z1,c) color(c) { n=16; pts=[for(j=[0:1],i=[0:n]) let(a=az+(i/n-.5)*w) [R*sin(a),-R*cos(a),j?z1:z0]]; polyhedron(pts,[for(i=[0:n-1]) [i,n+1+i,n+2+i,i+1]]); }
module gleam(az) { for(i=[0:5]) patch(56.10+.05*i,az,38,34-3.2*i,26-2.6*i,[1,1,1,.075]); for(i=[0:3]) patch(56.10+.05*i,az+78,8,12-2*i,44-5*i,[1,1,1,.05]); }

/* ---- the ball, 112 mm, with one dark face: camera, light, and the thermal sensor in its bare hole ---- */
module ball() rotate([0,0,pan]) rotate([-tilt,0,0]) front() {
  e=3; a=acos((32-e)/(56-e));
  color(BLK) rotate_extrude($fn=fine) polygon(concat([[0,-18.4],[sqrt(56*56-18.4*18.4),-18.4]],[for(i=[0:60]) let(t=-asin(18.4/56)+(90-a+asin(18.4/56))*i/60) 56*[cos(t),sin(t)]],arc((56-e)*sin(a),32-e,e,90-a,90,12),[[0,32]]));
  color([.02,.02,.025]) translate([0,0,-.2]) cylinder(r=56.03,h=.4,$fn=fine);
  color(FACE) translate([0,0,31.9]) cylinder(r=44.3,h=.22,$fn=fine);
  color([.75,.76,.78]) for(z=[-20.5,-29]) translate([0,0,z]) cylinder(r=sqrt(56*56-z*z)-.3,h=2,$fn=fine);
  for(x=[-31,31]) translate([x,0,32.05]) { color([.16,.17,.19]) difference(){ cylinder(r=12.2,h=.15,$fn=120); translate([0,0,-1]) cylinder(r=11.75,h=3,$fn=120); } color(x<0?[.05,.055,.07]:[.13,.13,.135]) cylinder(r=11.7,h=.1,$fn=120); }
  translate([-31,0,32.15]) { color([.02,.02,.03]) cylinder(r=5,h=.08,$fn=80); color([.10,.13,.24]) cylinder(r=2.9,h=.14,$fn=80); color([.6,.68,.85]) translate([-1,1.1,0]) cylinder(r=.6,h=.2,$fn=30); }
  translate([31,0,32.15]) { color([.40,.40,.38]) cylinder(r=9.6,h=.08,$fn=100); color([.52,.52,.49]) cylinder(r=6.4,h=.12,$fn=100); color([.72,.70,.55]) cylinder(r=2.2,h=.16,$fn=60); }
  translate([4.5,24,32.1]) { color([.0,.0,.0]) cylinder(r=6.6,h=.1,$fn=80); color([.24,.20,.13]) cylinder(r=3.8,h=.16,$fn=80); }
}
module pir(p) translate(p) front() { color([.10,.10,.11]) rotate_extrude($fn=100) translate([12.2,0]) circle(r=.9,$fn=24); color([.97,.97,.95]) scale([1,1,.82]) sphere(r=11.6,$fn=100); }

/* ================= 1. the pipe: 124 round, 360 high ================= */
PT=304; PZ=75.5; CZ=278;
module side_profile() union(){ circle(r=15,$fn=120); polygon(concat([[-15,0]],[for(i=[0:40]) let(t=i/40,w=15+47.2*(1-sqrt(1-t*t))) [-w,60*t]],[[-62.5,74],[62.5,74]],[for(i=[40:-1:0]) let(t=i/40,w=15+47.2*(1-sqrt(1-t*t))) [w,60*t]])); }
module pipe_end() rotate([0,0,pan]) color(GREY) render(convexity=10) intersection(){ difference(){ rotate_extrude($fn=fine) polygon([[0,-20],[61.4,-20],[62,-19.4],[62,73],[61.2,73.8],[0,73.8]]); sphere(r=57.4,$fn=140); translate([0,0,58.5]) cylinder(r=57,h=30,$fn=140); } rotate([90,0,90]) linear_extrude(200,center=true) side_profile(); }
module pipe() {
  color(GREY) render(convexity=10) difference(){ rotate_extrude($fn=fine) polygon(concat([[52,PZ],[61.2,PZ],[62,PZ+.8]],arc(44,PT-18,18,0,90,40),[[0,PT],[0,PT-4],[52,PT-20]])); for(k=[0:11]) translate([0,0,96+7*k]) rotate([90,0,0]) hull() for(s=[-1,1]) translate([s*20,0,50]) cylinder(r=1.25,h=30,$fn=24); }
  color(DARK) { translate([0,0,PZ]) cylinder(r=56.8,h=PT-PZ-30,$fn=140); translate([0,0,90]) cylinder(r=60.4,h=92,$fn=fine); translate([0,0,72]) cylinder(r=59.5,h=5,$fn=fine); }
  pipe_end(); pir([0,-61.3,206]); ball(); }
module saddle() { color(BLK) { translate([0,0,CZ]) rotate_extrude($fn=fine) polygon(concat([[61,-8]],arc(63.5,-5,3,-90,0,10),arc(63.5,5,3,0,90,10),[[61,8]])); translate([0,55,CZ]) rotate([-90,0,0]) cylinder(r=17,h=50,$fn=120); translate([0,97,CZ]) rotate([-90,0,0]) rotate_extrude($fn=fine) polygon(concat([[0,5]],[for(i=[0:16]) let(a=90*i/16) [17+10*(1-cos(a)),-5+10*sin(a)-5]],arc(42,-1,4,90,0,10),[[46,5]])); } }

/* ================= 2. the bar: 440 long, 64 high, 88 deep; the hub 139 round ================= */
module stad(r,y0,y1,rf,rb) hull() for(s=[-1,1]) translate([s*188,0,0]) puck(r,y0,y1,rf,rb);
module hub() color(BLK) front() rotate_extrude($fn=fine) polygon(concat([for(i=[0:40]) let(a=-90+90*i/40) 63*[cos(a),sin(a)]],arc(66,11,3,180,90,14),arc(65.5,10,4,90,0,14),[[69.5,-70],[61.5,-78],[0,-78]]));
module band() rotate([0,0,pan]) color(BLK) render(convexity=10) intersection(){ difference(){ sphere(r=60.6,$fn=120); sphere(r=57.4,$fn=120); } union(){ rotate([0,90,0]) cylinder(r=14.5,h=140,center=true,$fn=100); translate([-70,0,-10.5]) cube([140,70,21]); } }
include <new-shapes.scad>
module bar() {
  color(GREY) { wing(-1); wing(1); } slots();
  color(BLK) stad(30.8,68.5,78,1,4); color(DARK) stad(29,60,72,1,1); hub(); band(); pir([190,-9.6,0]); ball(); }

/* ================= 3. the ball in front of a round body: 216 round, 94 deep ================= */
module disc() {
  round_front();
  color(BLK) front() rotate_extrude($fn=fine) polygon(concat([for(i=[0:40]) let(a=-90+90*i/40) 63*[cos(a),sin(a)]],arc(65.1,12.2,2.1,180,0,20),[[67.2,-60],[0,-66]]));
  color(DARK) translate([0,0,10]) puck(103,30,42,1,1); color(BLK) translate([0,0,10]) puck(108,37,80,1.2,11);
  band(); pir([0,-13.6,-79]); ball(); }

/* ================= draft 0.6, from its own exported solids, read only ================= */
D="<scratchpad>/agents/mechanical-engineer/work/b6/";
module Y(i,c) color(c) import(str(D,i,".stl"),convexity=10);
module draft() translate([0,-42,67]) { LB=[.69,.77,.87]; SG=[.44,.50,.56]; for(i=[20]) Y(i,LB); for(i=[21,35]) Y(i,[.47,.53,.6]); for(i=[22]) Y(i,[.37,.62,.63]); for(i=[23,32]) Y(i,SG); Y(34,[.8,.1,.2]); pir([-45,.4,91]);
  translate([0,42,-67]) { Y(10,SG); Y(11,[.27,.51,.71]); front() { Y(0,[.2,.2,.23]); Y(1,[.2,.2,.23]); Y(2,[.75,.75,.75]); color([.7,.8,.8]) for(x=[-31,31]) translate([x,0,30]) cylinder(r=12,h=2,$fn=60); } } }

/* ================= the wall, and a soft shadow on it made of thin clear layers ================= */
module wall(y) color(WALL) translate([-2500,y,-2500]) cube([5000,10,5000]);
module shade(y,dx,dz,n=16,a=.030,s=2.6) for(i=[0:n-1]) color([.10,.10,.14,a]) translate([dx,y-.2-.12*i,dz]) front() linear_extrude(.05) offset(r=s*(n/2-i),$fn=60) children();
module sh_pipe() union(){ translate([-62,0]) square([124,286]); hull(){ translate([-44,260]) square([88,44]); translate([-62,260]) square([124,26]); } circle(r=60,$fn=80); }
module sh_bar() union(){ hull() for(s=[-1,1]) translate([s*188,0]) circle(r=32,$fn=80); circle(r=69,$fn=100); }
module sh_disc() translate([0,10]) circle(r=108,$fn=120);
module sh_draft() union(){ translate([-75,67]) square([150,122]); circle(r=60,$fn=80); }

/* ---- a scene: the look, its wall, its shadow, then the light on the gloss ---- */
module scene(l,g=-20) {
  if(l=="pipe") { rotate([0,0,toward]) pipe(); saddle(); shade(102,34,-26) sh_pipe(); rotate([0,0,toward]) for(i=[0:7]) streak(62.08+.04*i,g-22,30-3.6*i,79,262,[1,1,1,.055]); rotate([0,0,toward]) gleam(g); }
  if(l=="bar") { bar(); shade(90,26,-20) sh_bar(); gleam(g); }
  if(l=="disc") { disc(); shade(92,26,-20) sh_disc(); gleam(g); }
  if(l=="draft") { draft(); shade(60,26,-20) sh_draft(); } }

/* ---- sizes, for the front pictures ---- */
module ink() color(INK) children();
module tx(p,t,s=9,al="center") ink() translate([p[0],-200,p[1]]) front() linear_extrude(.5) text(t,size=s,halign=al,valign="center",font="Segoe UI:style=Semibold",$fn=40);
module ln(a,b,w=.7) ink() translate([0,-200,0]) front() linear_extrude(.5) hull(){ translate(a) circle(d=w,$fn=12); translate(b) circle(d=w,$fn=12); }
module hd(x0,x1,z,t){ ln([x0,z],[x1,z]); for(x=[x0,x1]) ln([x,z-4],[x,z+4]); tx([(x0+x1)/2,z-10],t); }
module vd(z0,z1,x,t){ ln([x,z0],[x,z1]); for(z=[z0,z1]) ln([x-4,z],[x+4,z]); tx([x+6,(z0+z1)/2],t,9,"left"); }
module note(a,b,t,al){ ln(a,b,.5); ink() translate([a[0],-200,a[1]]) front() cylinder(d=2.6,h=.6,$fn=24); tx([b[0]+(al=="left"?3:al=="right"?-3:0),b[1]+(al=="center"?(b[1]>a[1]?7:-7):0)],t,7.5,al); }
module sizes(l) {
  if(l=="pipe"){ hd(-62,62,-76,"124"); vd(-56,304,86,"360"); note([-44,8],[-92,8],"ball, 112","right"); note([-61,74.6],[-92,74.6],"this end turns with the ball","right"); note([-17,138],[-92,138],"speaker","right"); note([-8,206],[-92,206],"PIR","right"); note([-6,238],[-92,238],"radar, behind the plain front","right"); note([-20,298],[-92,298],"cap, the later light goes here","right"); }
  if(l=="bar"){ hd(-220,220,-104,"440"); vd(-32,32,232,"64"); hd(-56,56,-82,"ball 112"); vd(-69.5,69.5,-262,"139"); note([-190,6],[-190,58],"radar, behind the plain front","center"); note([122,10],[122,58],"speaker","center"); note([190,-6],[190,-52],"PIR","center"); }
  if(l=="disc"){ hd(-108,108,-116,"216"); vd(-98,118,126,"216"); note([-44,8],[-126,20],"ball, 112","right"); note([4,96],[-126,96],"radar, behind the plain front","right"); note([-61,-16],[-126,-16],"speaker sounds through this gap","right"); note([-8,-79],[-126,-79],"PIR","right"); } }

if(look=="all") { wall(110); X=[-560,-190,190,460];
  translate([X[0],50,-66]) scene("draft"); translate([X[1],20,0]) scene("bar",-12); translate([X[2],8,-124]) scene("pipe",-12); translate([X[3],18,-10]) scene("disc",-12); }
else { wall(look=="pipe"?102:look=="bar"?90:look=="disc"?92:60); scene(look,pic=="front"?-24:-20); if(pic=="front") sizes(look); }
