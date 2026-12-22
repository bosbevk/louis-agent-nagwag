// The clip on the motor at its real size, in three views with its sizes, for a sheet of A4: export.sh writes it to
// drawings/ as SVG, whose millimetres are real when it is printed at 100 per cent. Every line comes from motor-probe-clip.scad.
include <motor-probe-clip.scad>
part="none"; sheet=true;
W=0.18;                                                             // the lines' width
module line2(c="black") color(c) difference(){ children(); offset(delta=-W) children(); }
module side() projection() multmatrix([[-1,0,0,0],[0,0,1,0],[0,1,0,0],[0,0,0,1]]) children();            // seen from the clip's side: the shaft is on the right
module top() projection() multmatrix([[-1,0,0,0],[0,-1,0,0],[0,0,1,0],[0,0,0,1]]) children();            // seen from above, the clip below the motor
module section(x) projection(cut=true) multmatrix([[0,1,0,0],[0,0,1,0],[1,0,0,-x],[0,0,0,1]]) children();   // cut across at x, the clip on the right
module t(s,p,h="center",z=2.4) color("black") translate(p) text(s,size=z,halign=h,valign="center",font="Liberation Sans");
module bar(a,b) color("black") hull(){ translate(a) circle(d=W,$fn=8); translate(b) circle(d=W,$fn=8); }
module dimh(x0,x1,y,s,from=0) { bar([x0,y],[x1,y]); for(x=[x0,x1]) { bar([x,y-1],[x,y+1]); bar([x,y],[x,from]); } t(s,[(x0+x1)/2,y+(y<from?-2.2:2.2)]); }
module dimv(y0,y1,x,s,from=0) { bar([x,y0],[x,y1]); for(y=[y0,y1]) { bar([x-1,y],[x+1,y]); bar([x,y],[from,y]); } t(s,[x+(x<from?-1.4:1.4),(y0+y1)/2],x<from?"right":"left"); }
module point(a,b,s,h="left") { bar(a,b); t(s,b+[h=="left"?1:-1,0],h); }
module motor2() { motor(); }

// the side view
translate([30,62]) {
  line2("steelblue") side() motor2(); line2("darkorange") side() clip(); line2("dimgray") side() ties(); line2("firebrick") side() wires(); line2("gray") side() sensor(); line2("gray") side() lead();
  line2("silver") translate([-CAN_X-CAN_D/2,CAN_Z[0]]) square([CAN_D,CAN_Z[1]-CAN_Z[0]]);
  dimh(-XB,-TONGUE,-7,str(XB-TONGUE),-2); dimv(ZP-HH,ZP+HH,-26,str(2*HH),-XB); dimv(ZP+HH,EAR_Z,29,str(EAR_Z-ZP-HH," free under the ears"),22);
  point([-CAN_X,15],[-24,24],"motor's metal can","right"); point([-TIP,ZP],[-24,33],"probe's tip and its stop","right"); point([-MARK,ZP+5],[24,28],"mark: the steel tube ends here"); }
t("Seen from the clip's side, the side without the label",[34,102],"center",3);
// from above
translate([30,34]) {
  line2("steelblue") top() motor2(); line2("darkorange") top() clip(); line2("gray") top() sensor(); line2("gray") top() lead();
  dimv(-YF-BK,-YF+CKD,-26,str(BK+CKD),-XB); dimh(-X1-GX,-X0+GX,11,str(SV[0]+2*GX," between the cheeks"),-3);
  point([4,-YF-PAD/2],[33,-4],str("pad ",PAD,", face ",FG," off the case")); }
t("Seen from above",[34,12],"center",3);
// the cut across the can and the probe
translate([112,62]) {
  line2("steelblue") section(CAN_X) motor2(); line2("darkorange") section(CAN_X-4) clip(); line2("gray") section(CAN_X) sensor(); line2("deepskyblue") section(CAN_X) pad(); line2("dimgray") section(CAN_X) ties();
  dimh(YF,YF+BK,-6,str(BK),ZP-HH); dimh(YF+PAD,YF+PAD+D,24,str("probe ",D),ZP+D/2); }
t("Cut across the can and the probe",[118,102],"center",3);
translate([100,16]) { bar([0,0],[50,0]); for(i=[0:10:50]) { bar([i,-1.2],[i,1.2]); t(str(i),[i,-3.2],"center",2); } t("printed at 100 per cent, this line is 50 mm",[25,4],"center",2.4); }
t(str("Motor probe clip, draft 0.2, for the ",probe," probe. A drawing of the model; nothing here has been printed or measured."),[75,108],"center",2.6);
