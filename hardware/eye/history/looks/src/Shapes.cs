// The shapes, in mm. Axes as in draft 0.6: x right seen from the front, y back, z up. The ball's middle is the origin.
using System.Numerics; using static System.MathF; using V = System.Numerics.Vector3;
public enum M { Body, Black, Gloss, Glass, White, Alu, Ring, Thermal, Steel, Lens, CamLens, Wall, Dark, Draft, DraftDark, Frame, Door }
public static class S {
  [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)] public static float Len(float a, float b) => Sqrt(a*a+b*b);
  [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)] public static float Smax(float a, float b, float k) { float h = Max(k-Abs(a-b),0)/k; return Max(a,b)+h*h*k*0.25f; }
  [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)] public static float Smin(float a, float b, float k) => -Smax(-a,-b,k);
  [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)] public static float Box(V p, V c, V h, float r) { var q = V.Abs(p-c)-h+new V(r); return V.Max(q,V.Zero).Length()+Min(Max(q.X,Max(q.Y,q.Z)),0)-r; }
  [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)] public static float RRect(float x, float z, float hx, float hz, float r) { float a=Abs(x)-hx+r, b=Abs(z)-hz+r; return Len(Max(a,0),Max(b,0))+Min(Max(a,b),0)-r; }
  // a flat outline pushed from y0 (front) to y1 (back) with its own rounding at each end
  [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)] public static float Ext(float d2, float y, float y0, float y1, float rf, float rb) { float r = y<(y0+y1)*0.5f?rf:rb, a=d2+r, b=Max(y0-y,y-y1)+r; return Min(Max(a,b),0)+Len(Max(a,0),Max(b,0))-r; }
  [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)] public static float Seg(V p, V a, V b, float r) { var pa=p-a; var ba=b-a; float h=Math.Clamp(V.Dot(pa,ba)/V.Dot(ba,ba),0,1); return (pa-ba*h).Length()-r; }
  [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)] public static float Cyl(V p, V a, V dir, float h, float r, float e) { var q=p-a; float t=V.Dot(q,dir); float rad=(q-dir*t).Length(); return Ext(rad-r,t,0,h,e,e); }
}
public abstract class Device {
  public float Pan, Tilt; public bool Mount, Light; public V BC; public float BR;   // the sphere everything lies in
  public float WallY;                                                                // the wall's face, behind the device
  V bx=V.UnitX,by=V.UnitZ,bz=-V.UnitY; float ca=1,sa=0;
  public void Prepare() { float a=Pan*PI/180, t=Tilt*PI/180; ca=Cos(a); sa=Sin(a);       // pan > 0 looks right as seen from the front, tilt > 0 looks up
    bz=new(sa*Cos(t),-ca*Cos(t),Sin(t)); bx=new(ca,sa,0); by=V.Cross(bx,-bz); by=by.Z<0?-by:by; }
  public V ToBall(V p)=>new(V.Dot(p,bx),V.Dot(p,by),V.Dot(p,bz)); public V FromBall(V q)=>bx*q.X+by*q.Y+bz*q.Z;
  public V ToYoke(V p)=>new(p.X*ca+p.Y*sa,-p.X*sa+p.Y*ca,p.Z);
  protected static void U(ref float d, ref M m, float e, M n) { if(e<d){ d=e; m=n; } }
  public float Map(V p, bool noGlass, out M m) { float d=1e9f; m=M.Body; Body(p,ref d,ref m); Ball(p,noGlass,ref d,ref m); Yoke(ToYoke(p),ref d,ref m); return d; }
  public float Fixed(V p){ float d=1e9f; M m=M.Body; Body(p,ref d,ref m); return d; }
  public float YokeOnly(V p){ float d=1e9f; M m=M.Body; Yoke(ToYoke(p),ref d,ref m); return d; }
  public float BallOnly(V p){ float d=1e9f; M m=M.Body; Ball(p,false,ref d,ref m); return d; }
  public abstract void Body(V p, ref float d, ref M m);
  public abstract void Yoke(V p, ref float d, ref M m);
  public virtual float Outer(V p)=>0; public virtual (string,V,V)[] Parts=>[];        // the outer skin, and the parts as boxes: name, low corner, high corner
  protected virtual M FaceMat => M.Gloss;
  public void Ball(V p, bool noGlass, ref float d, ref M m) {
    float r=p.Length(); if(r>61){ U(ref d,ref m,r-56.6f,M.Black); return; }
    V q=ToBall(p); float sp=r-56, rr=S.Len(q.X,q.Y);
    float b=S.Smax(sp,q.Z-32,2.6f); b=Max(b,-(q.Z+18.4f));
    b=Max(b,-Max(Abs(q.Z)-0.25f,-(sp+0.5f)));                                          // the ball's own seam
    M bm=q.Z>31.0f&&rr<44.4f?FaceMat:M.Black;
    float cx=S.Len(q.X+31,q.Y), lx=S.Len(q.X-31,q.Y);
    b=Max(b,-Max(Min(cx,lx)-12.25f,29.95f-q.Z));                                       // two window seats
    float cav=Max(cx-10.8f,Max(16.5f-q.Z,q.Z-40)); if(-cav>b){ b=-cav; bm=M.Dark; } cav=Max(lx-11.4f,Max(12.6f-q.Z,q.Z-40)); if(-cav>b){ b=-cav; bm=M.Dark; }
    float th=S.Len(q.X-4.5f,q.Y-24), tc=Max((th-5.7f-Max(0,q.Z-30)*0.75f)*0.8f,24-q.Z); if(-tc>b){ b=-tc; bm=M.Dark; }
    U(ref d,ref m,b,bm);
    if(!noGlass) U(ref d,ref m,S.Ext(Min(cx,lx)-12f,q.Z,30,31.95f,.15f,.2f),M.Glass);
    U(ref d,ref m,S.Ext(cx-2.9f,q.Z,14,23.6f,.3f,.3f),M.Steel); U(ref d,ref m,S.Box(q,new V(-31,0,18),new V(5.4f,5.4f,4.4f),.6f),M.Dark); U(ref d,ref m,(q-new V(-31,0,21.2f)).Length()-2.75f,M.CamLens);
    float lens=S.Ext(lx-11f,q.Z,12.7f,27.1f,.5f,.8f); lens=Max(lens,-((q-new V(31,0,33)).Length()-9.5f)); U(ref d,ref m,lens,M.Lens);
    U(ref d,ref m,S.Ext(th-3.8f,q.Z,20,30,.2f,.4f),M.Thermal);
    float disc=Max(sp,Min(S.Ext(-1,q.Z,-20.5f,-18.4f,.1f,.1f),S.Ext(-1,q.Z,-29,-27,.1f,.1f))); U(ref d,ref m,disc,M.Alu);
    U(ref d,ref m,S.Ext(S.Len(Abs(q.X)-20,q.Y)-4,q.Z,-28,-18,.1f,.1f),M.Alu);
  }
  protected static float Side(V p, float t0, float t1) { // a black band round the ball's back at its equator, with a round pad on each pole
    float r=p.Length(); if(r>66) return r-t1-.5f; float reg=S.Smin(S.Len(p.Y,p.Z)-14.5f, Max(Abs(p.Z)-10.5f,-p.Y), 8); if(Abs(p.X)<20&&p.Y<0) reg=20;
    return S.Smax(Abs(r-(t0+t1)*.5f)-(t1-t0)*.5f,reg,1.6f)*.9f; }
  protected static void Dome(V p, V c, ref float d, ref M m) { var q=p-c; if(q.LengthSquared()>400){ U(ref d,ref m,q.Length()-14,M.White); return; }
    var e=new V(q.X,q.Y*1.18f,q.Z); U(ref d,ref m,Max((e.Length()-11.5f)*.84f,q.Y-2),M.White); U(ref d,ref m,new Vector2(S.Len(q.X,q.Z)-12.3f,q.Y+0.1f).Length()-.7f,M.Black); }
}
public class Bar : Device { // look 1: a slim bar, the ball in its middle
  public bool Up;
  public const float HL=220, HH=32, Y0=-10, Y1=78;
  public Bar(){ BC=new(0,20,0); BR=230; }
  V T(V p)=>Up?new(p.Z,p.Y,-p.X):p;
  static float Out2(V p)=>S.Len(p.X-Math.Clamp(p.X,-HL+HH,HL-HH),p.Z)-HH;
  public override float Outer(V p)=>Min(S.Ext(Out2(p),p.Y,Y0,Y1,8,5),S.Ext(S.Len(p.X,p.Z)-69.5f,p.Y,-14,Y1,6,8));
  public override void Body(V w, ref float d, ref M m) { V p=T(w); float d2=Out2(p), r=S.Len(p.X,p.Z);
    float hole=new V(p.X,Max(p.Y,0),p.Z).Length()-63;
    float f=S.Ext(d2,p.Y,Y0,Y1-9,8,1); f=Max(f,-(r-70.3f)); M fm=M.Body;               // the wings stop a hair short of the hub
    if(p.X>60){ float k=Math.Clamp(Round((r-82)/8),0,10), a=Abs(r-(82+k*8))-1.3f, s=Max(S.Smax(a,Abs(p.Z)-17.5f,1.6f),p.Y+4.5f); if(-s>f){ f=-s; fm=M.Dark; } }
    U(ref d,ref m,f,fm); U(ref d,ref m,S.Ext(d2+1.2f,p.Y,Y1-11,Y1,1,4),M.Black);
    float h=S.Smax(S.Ext(r-69.5f,p.Y,-14,Y1,6,8),-hole,5); U(ref d,ref m,h,M.Black);
    if(Light) U(ref d,ref m,new Vector2(r-66.3f,p.Y+13.8f).Length()-1.2f,M.Ring);
    Dome(p,new V(190,Y0+.4f,0),ref d,ref m); }
  public override void Yoke(V p, ref float d, ref M m)=>U(ref d,ref m,Side(p,57.2f,60.6f),M.Black);
  public override (string,V,V)[] Parts=>[
    ("speaker 105 x 50 x 23",new(67,-6,-25),new(172,17,25)),("Pi and its two boards 70 x 56 x 36",new(68,17.1f,-18),new(138,73,18)),("PIR in its holder",new(173.5f,-6,-14.3f),new(205,14,14.3f)),
    ("radar in its holder, upright",new(-200,-6,-24.1f),new(-180.5f,8.8f,24.1f)),("turning motor",new(-87,16,-17.5f),new(-70,52,17.5f)),
    ("light board 90 x 74 x 24.6",new(-179,0,-24.6f),new(-89,74,0)),("power board 80 x 60 x 21.6",new(-174,2,.4f),new(-94,62,22)),("mute switch",new(176,30,-11.6f),new(199,53,11.6f)),("power clamp",new(142,20,-15),new(172,58,15))];
}
public class Pipe : Device { // look 2: an upright pipe, the ball in its open lower end
  public const float R=62, Z0=75.5f, Top=304;
  public Pipe(){ BC=new(0,0,124); BR=190; }
  public override float Outer(V p)=>S.Ext(S.Len(p.X,p.Y)-R,p.Z,Z0,Top,1,18);
  public override void Body(V p, ref float d, ref M m) { float rr=S.Len(p.X,p.Y), f=S.Ext(rr-R,p.Z,Z0,Top,.8f,18); M fm=M.Body;
    if(p.Y<0){ float k=Math.Clamp(Round((p.Z-96)/7),0,11), a=Abs(p.Z-(96+k*7))-1.2f, s=Max(S.Smax(a,Abs(p.X)-21,1.6f),-(rr-56.5f)); if(-s>f){ f=-s; fm=M.Dark; } }
    U(ref d,ref m,f,fm); U(ref d,ref m,S.Ext(rr-59.5f,p.Z,72,78,.3f,.3f),M.Dark);
    if(Light) U(ref d,ref m,S.Ext(rr-61.6f,p.Z,73.9f,75.6f,.3f,.3f),M.Ring);
    Dome(p,new V(0,-60.9f,206),ref d,ref m); if(Mount) Saddle(p,ref d,ref m); }
  void Saddle(V p, ref float d, ref M m) { // one collar round the pipe, a short arm and a round foot on the wall; loosen the collar and the pipe turns to any side
    float rr=S.Len(p.X,p.Y), c=S.Ext(rr-65.5f,p.Z,270,286,2,2), a=S.Seg(p,new V(0,58,274),new V(0,WallY,274),17); a=S.Smin(c,a,14); a=S.Smin(a,S.Cyl(p,new V(0,WallY,274),-V.UnitY,9,46,4),14); U(ref d,ref m,a,M.Black); }
  public override void Yoke(V p, ref float d, ref M m) { float rr=S.Len(p.X,p.Y); if(p.Z>80||p.Z<-22){ U(ref d,ref m,p.Z>0?p.Z-73.8f:Max(-15-p.Z,.5f),M.Body); return; }
    float t=Math.Clamp(p.Z/60f,0,1), w=15+47.5f*(1-Sqrt(1-t*t*.9999f))+Max(0,p.Z-57)*4; float reg=S.Smin(S.Len(p.Y,p.Z)-15,Max((Abs(p.Y)-w)*.62f,-p.Z),4); if(Abs(p.X)<20&&p.Z<0) reg=20;
    float f=S.Ext(rr-R,p.Z,-60,73.8f,1,.8f); f=Max(f,-(p.Length()-57.4f)); f=S.Smax(f,reg,2.2f); U(ref d,ref m,f*.8f,M.Body); }
  public override (string,V,V)[] Parts=>[
    ("speaker 105 x 50 x 23",new(-25,-51,85),new(25,-28,190)),("light board 90 x 74 x 24.6",new(-37,17,85),new(37,41.6f,175)),("power board 80 x 60 x 21.6",new(-30,-6,85),new(30,15.6f,165)),
    ("turning motor",new(37,-18,85),new(54,16,120)),("PIR in its holder",new(-18.3f,-54,192),new(18.3f,-34,220.6f)),("radar in its holder, upright",new(-9.6f,-54,222),new(9.6f,-39.2f,270.2f)),
    ("Pi and its two boards 70 x 56 x 36",new(-18,-28,192),new(18,28,262)),("mute switch",new(-52,-11.6f,130),new(-37,11.6f,153.2f)),("power clamp",new(-19,30,195),new(19,45,225))];
}
public class Disc : Device { // look 3: the ball in front of a round body
  public Disc(){ BC=new(0,20,6); BR=132; }
  public override float Outer(V p)=>S.Ext(S.Len(p.X,p.Z-10)-108,p.Y,-14,80,9,8);
  public override void Body(V p, ref float d, ref M m) { float d2=S.Len(p.X,p.Z-10)-108, r=S.Len(p.X,p.Z);
    float hole=new V(p.X,Max(p.Y,0),p.Z).Length()-63, f=S.Ext(d2,p.Y,-14,34,9,1.2f); f=S.Smax(f,-hole,7); U(ref d,ref m,f,hole<0.6f&&p.Y>-11.2f?M.Black:M.Body);
    U(ref d,ref m,Max(S.Ext(d2,p.Y,37,80,1.2f,8),-hole),M.Black); U(ref d,ref m,Max(S.Ext(d2+5,p.Y,30,45,1,1),-hole),M.Dark);
    if(Light) U(ref d,ref m,new Vector2(r-70.5f,p.Y+14f).Length()-1.5f,M.Ring);
    Dome(p,new V(0,-13.6f,-79),ref d,ref m); }
  public override void Yoke(V p, ref float d, ref M m)=>U(ref d,ref m,Side(p,57.2f,60.6f),M.Black);
  public override (string,V,V)[] Parts=>[
    ("radar in its holder, upright",new(-9.6f,-10,62.2f),new(9.6f,7.4f,110.4f)),("speaker 105 x 50 x 23",new(-52.5f,22,60),new(52.5f,72,83)),("PIR in its holder",new(-18.3f,-8,-91.5f),new(18.3f,12,-62.9f)),
    ("power board 80 x 60 x 21.6",new(-40,14,-83),new(40,74,-61.4f)),("light board 90 x 74 x 24.6",new(-87.2f,0,-37),new(-62.6f,74,53)),("Pi and its two boards 70 x 56 x 36",new(62.4f,8,-27),new(96,64,43)),
    ("turning motor",new(46,27,-68),new(63,63,-33)),("mute switch",new(-66,30,-64),new(-46,53,-41))];
}
public class Draft06 : Device { // what Louis saw, for the comparison only
  public Draft06(){ BC=new(0,4,66); BR=158; }
  protected override M FaceMat=>M.Black;
  public override void Body(V p, ref float d, ref M m) { float f=S.Ext(S.RRect(p.X,p.Z-127,75,60,12),p.Y,-42,47,.4f,.4f);
    float s=1e9f; for(int i=0;i<4;i++) s=Min(s,S.Box(p,new V(0,-42,67+17+9*i),new V(40,8,1.4f),.1f)); M fm=M.Draft; if(-s>f){ f=-s; fm=M.Dark; }
    U(ref d,ref m,f,fm); U(ref d,ref m,S.Ext(S.RRect(p.X,p.Z-127,75,60,12),p.Y,47.2f,50,.4f,.4f),M.DraftDark);
    U(ref d,ref m,S.Box(p,new V(0,3,189),new V(60,37,2),1),M.DraftDark); U(ref d,ref m,S.Box(p,new V(0,0,65.5f),new V(43,31,1.5f),.3f),M.DraftDark);
    var c=p-new V(-45,-41.6f,158); U(ref d,ref m,(new V(c.X,c.Y*1.18f,c.Z).Length()-11.5f)*.84f,M.White);
    var t=new V(75,-24,141); U(ref d,ref m,S.Cyl(p,t,V.UnitX,3,4.7f,.2f),M.Steel); U(ref d,ref m,S.Cyl(p,t,V.UnitX,6,3,.2f),M.Steel); U(ref d,ref m,S.Cyl(p,t,V.UnitX,15,1.4f,.8f),M.Steel); }
  public override void Yoke(V p, ref float d, ref M m) { float rr=S.Len(p.X,p.Y); float a=S.Ext(rr-29,p.Z,60,63.8f,.2f,.2f); a=Min(a,S.Ext(rr-24,p.Z,52,60,.2f,.2f)); a=Min(a,S.Box(p,new V(0,0,54.3f),new V(62.8f,11,2.4f),.2f));
    float ax=Abs(p.X); var q=new V(ax,p.Y,p.Z); float fl=Min(S.Len(p.Y,p.Z)-14,Max(Abs(p.Y)-(14-3*p.Z/56),Max(-p.Z,p.Z-56.7f))); a=Min(a,Max(Abs(ax-60.3f)-2.5f,fl)); a=Min(a,S.Cyl(q,new V(50,0,0),V.UnitX,10,12,.2f));
    a=Max(a,-(p.Length()-56.6f)); U(ref d,ref m,a,M.DraftDark); if(p.X>0) U(ref d,ref m,Max(Abs(p.X-66.6f)-3.8f,fl),M.DraftDark); }
}
public class Pipe7 : Device { // draft 0.7: the pipe worked out, from looks/pipe/pipe.scad; with Eight, draft 0.8 (looks/pipe8): the speaker 6 higher, the wall plate down to a lower pad
  const float R=62, Z0=76, Top=304, YF=53.4f; public bool Eight;
  public Pipe7(){ BC=new(0,0,124); BR=190; }
  public override float Outer(V p)=>S.Ext(S.Len(p.X,p.Y)-R,p.Z,Z0,Top,1,10);
  public override void Body(V p, ref float d, ref M m) { float rr=S.Len(p.X,p.Y), f=S.Ext(rr-R,p.Z,Z0,Top,.8f,10); M fm=M.Body;
    float yf=p.Z<262?YF:YF+(p.Z-262)*(R-YF)/8f; if(p.Z<271) f=S.Smax(f,-yf-p.Y,1.2f);                    // the flat front, ending in a short slope
    float s0=Eight?199.2f:193.2f; int sn=Eight?9:10; if(p.Y<-40&&p.Z>s0-7&&p.Z<260){ float k=Math.Clamp(Round((p.Z-s0)/6),0,sn), a=Abs(p.Z+0.577f*(p.Y+49.5f)-(s0+k*6))-1.2f, s=Max(S.Smax(a,Abs(p.X)-20,1.0f),-(-p.Y-49.6f)); if(-s>f){ f=-s; fm=M.Dark; } }   // the speaker's slots, falling outward
    if(p.Y>0) U(ref d,ref m,S.Cyl(p,new V(-26.2f,56.2f,256),new V(-0.4226f,0.9063f,0),2,8.5f,.5f),M.Dark);   // the lead's split plug
    U(ref d,ref m,f,fm); U(ref d,ref m,S.Ext(rr-60.6f,p.Z,73.5f,77,.3f,.3f),M.Dark);                       // the felt in the turning gap
    if(Light) U(ref d,ref m,S.Ext(rr-61.6f,p.Z,74.2f,75.6f,.3f,.3f),M.Ring);
    Dome(p,new V(0,-52.3f,100),ref d,ref m); if(Mount) Collar(p,ref d,ref m); }
  void Collar(V p, ref float d, ref M m) { // the collar in the pipe's groove, its arm and the wall plate; loosen two screws and the pipe turns
    float rr=S.Len(p.X,p.Y), c=S.Ext(Abs(rr-64.6f)-2.4f,p.Z,268,284,1.2f,1.2f);
    float a=S.Box(p,new V(0,74,276),new V(17,12,8),2), pl=S.Box(p,new V(0,WallY-3,264),new V(30,3,30),2.5f); if(Eight){ pl=S.Box(p,new V(0,WallY-4,222),new V(30,4,72),2.5f); pl=S.Smin(pl,S.Box(p,new V(0,(63+WallY-8)/2f,187),new V(12,(WallY-8-63)/2f+1,11),2),6); } a=S.Smin(a,pl,10); a=S.Smin(c,a,6);
    for(int k=-1;k<=1;k+=2) a=Min(a,S.Box(p,new V(k*69.5f,0,276),new V(4,6,8),1.5f));
    U(ref d,ref m,a,M.Black); }
  public override void Yoke(V p, ref float d, ref M m) { float rr=S.Len(p.X,p.Y);
    if(p.Z>82||p.Z<-26){ U(ref d,ref m,p.Z>0?p.Z-74f:Max(-19-p.Z,.5f),M.Body); return; }
    float t=Math.Clamp(p.Z/60f,0,1), w=19+47.5f*(1-Sqrt(1-t*t*.9999f))+Max(0,p.Z-57)*4; float reg=S.Smin(S.Len(p.Y,p.Z)-19,Max((Abs(p.Y)-w)*.62f,-p.Z),4); if(Abs(p.X)<20&&p.Z<0) reg=20;
    float f=S.Ext(rr-R,p.Z,-60,74f,1,.8f); f=Max(f,-(p.Length()-57.4f)); f=S.Smax(f,reg,2.2f); U(ref d,ref m,f*.8f,M.Body);
    float ax=Abs(p.X); float tt=Math.Clamp(p.Z/34f,0,1), cap=S.Len(p.Y,p.Z-34*tt)-(19.5f-10.5f*tt); U(ref d,ref m,S.Ext(cap,ax,61.5f,68,.6f,2.2f),M.Body); }   // the two side caps over the pins
}
