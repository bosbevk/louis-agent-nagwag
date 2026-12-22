// Two A4 sheets at their real size, written by export.sh to drawings/ as SVG, whose millimetres are real when printed at
// 100 per cent. sheet "views": the holder from the front and from the side, with its sizes. sheet "faces": two paper
// scales to cut out, one for each holder. Every line comes from motor-bench-holder.scad.
include <motor-bench-holder.scad>
part="none"; sheet="views";
WL=0.2;                                                             // the lines' width
module line2(c="black") color(c) difference(){ children(); offset(delta=-WL) children(); }
module front() projection() children();                             // straight at the plate, so the scale is its true size
module side() projection() multmatrix([[0,1,0,0],[0,0,1,0],[1,0,0,0],[0,0,0,1]]) table_inverse() children();      // from the side, the table level, the front on the left
module t(s,p,h="center",z=2.6) color("black") translate(p) text(s,size=z,halign=h,valign="center",font="Liberation Sans");
module bar(a,b) color("black") hull(){ translate(a) circle(d=WL,$fn=8); translate(b) circle(d=WL,$fn=8); }
module dimh(x0,x1,y,s,from) { bar([x0,y],[x1,y]); for(x=[x0,x1]) { bar([x,y-1],[x,y+1]); bar([x,y],[x,from]); } t(s,[(x0+x1)/2,y+(y<from?-2.6:2.6)]); }
module dimv(y0,y1,x,s,from) { bar([x,y0],[x,y1]); for(y=[y0,y1]) { bar([x-1,y],[x+1,y]); bar([x,y],[from,y]); } t(s,[x+(x<from?-1.4:1.4),(y0+y1)/2],x<from?"right":"left"); }
module check_line() { bar([0,0],[50,0]); for(i=[0:10:50]) { bar([i,-1.2],[i,1.2]); t(str(i),[i,-3.4],"center",2.2); } t("printed at 100 per cent, this line is 50 mm",[25,4],"center"); }
if(sheet=="views") {
  translate([70,55]) { line2("steelblue") front() holder(); color("black") marks(); line2("crimson") front() pointer(); line2("gray") front() servo();
    dimh(-W/2,W/2,-50,str(W," wide"),-43); dimv(yz(0,0)[0],RO,58,str(round((RO-yz(0,0)[0])*10)/10," along the plate"),52); }
  t("Straight at the scale",[70,113],"center",3.4);
  translate([165,16]) { line2("steelblue") side() holder(); line2("gray") side() servo(); line2("darkorange") side() clip(); line2("crimson") side() { pointer(); tie_heads(); } line2("dimgray") side() horn();
    dimh(0,FOOT[0],-6,str("foot ",FOOT[0]),0); dimh(60,FOOT[0],30,str(FOOT[0]-60," clear for a clamp"),5); dimv(0,ZF*S+C0,-16,str("shaft ",round((ZF*S+C0)*10)/10),0); }
  t("From the side: the front is on the left",[205,113],"center",3.4);
  translate([200,128]) check_line();
  t("Motor bench holder, draft 0.1. A drawing of the model; nothing here has been printed or measured.",[95,128]); }
if(sheet=="faces") { for(x=[62,175]) translate([x,30]) paper();
  translate([93,5]) check_line(); t("Cut along the thin line. One for each motor.",[118,88],"center",3); }
