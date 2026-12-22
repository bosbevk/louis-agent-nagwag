// A small path tracer: rays march through the shapes, light comes from soft panels, glossy paint reflects by Fresnel and GGX, a filter smooths what noise is left.
using System.Numerics; using static System.MathF; using V = System.Numerics.Vector3;
public record struct Inst(Device D, V Pos);
public record struct Block(V Lo, V Hi, M Mat);
public struct Hit { public float T; public V P,N; public M Mat; public bool Ok; }
public class Scene {
  public List<Inst> Items=new(); public List<Block> Blocks=new(); public List<Panel> Lights=new(); public float WallY=0, Exposure=1; public V WallCol=new(.55f,.52f,.48f), EnvTop=new(.42f,.46f,.54f), EnvLow=new(.20f,.18f,.17f);
  public Hit Trace(V o, V d, float max, bool noGlass, bool any) {
    Hit h=new(){T=max};
    if(d.Y>1e-5f){ float t=(WallY-o.Y)/d.Y; if(t>1e-3f&&t<h.T){ h.T=t; h.Ok=true; h.Mat=M.Wall; h.N=-V.UnitY; if(any) return h; } }
    foreach(var b in Blocks){ V i=V.One/d, a0=(b.Lo-o)*i, a1=(b.Hi-o)*i, mi=V.Min(a0,a1), ma=V.Max(a0,a1); float t0=Max(mi.X,Max(mi.Y,mi.Z)), t1=Min(ma.X,Min(ma.Y,ma.Z)); if(t0<1e-3f||t0>t1||t0>=h.T) continue; h.T=t0; h.Ok=true; h.Mat=b.Mat; if(any) return h; h.N=t0==mi.X?new(-Sign(d.X),0,0):t0==mi.Y?new(0,-Sign(d.Y),0):new(0,0,-Sign(d.Z)); }
    for(int i=0;i<Items.Count;i++) { var it=Items[i]; V lo=o-it.Pos, oc=lo-it.D.BC; float b=V.Dot(oc,d), c=V.Dot(oc,oc)-it.D.BR*it.D.BR, q=b*b-c; if(q<=0) continue;
      q=Sqrt(q); float t0=Max(-b-q,0), t1=Min(-b+q,h.T); if(t1<=t0) continue; float t=t0, eps=any?.04f:.015f; var D=it.D;
      for(int k=0;k<200&&t<t1;k++) { V p=lo+d*t; float s=D.Map(p,noGlass,out M m); if(s<eps) { h.T=t; h.Ok=true; h.Mat=m; if(any) return h; h.N=Norm(D,p,noGlass); break; } t+=Max(s*.95f,.015f); } }
    h.P=o+d*h.T; return h; }
  static V Norm(Device D, V p, bool g){ const float e=.035f; V a=new(1,-1,-1),b=new(-1,-1,1),c=new(-1,1,-1),f=new(1,1,1); return V.Normalize(a*D.Map(p+a*e,g,out _)+b*D.Map(p+b*e,g,out _)+c*D.Map(p+c*e,g,out _)+f*D.Map(p+f*e,g,out _)); }
  int LightHit(V o, V d, float tmax){ int r=-1; for(int i=0;i<Lights.Count;i++){ var L=Lights[i]; float dn=V.Dot(d,L.N); if(dn>-1e-4f) continue; float t=V.Dot(L.C-o,L.N)/dn; if(t<1e-2f||t>tmax) continue; V q=o+d*t-L.C; if(Abs(V.Dot(q,L.U))<=L.U.LengthSquared()&&Abs(V.Dot(q,L.W))<=L.W.LengthSquared()){ tmax=t; r=i; } } return r; }
  static (V alb,float rough,float f0,V metal) Mat(M m)=>m switch {
    M.Body=>(new(.40f,.415f,.435f),.34f,.045f,default), M.Black=>(new(.006f,.006f,.007f),.11f,.05f,default), M.Gloss=>(new(.003f,.003f,.004f),.03f,.05f,default),
    M.White=>(new(.80f,.79f,.75f),.32f,.045f,default), M.Alu=>(default,.28f,0,new(.86f,.87f,.89f)), M.Steel=>(default,.22f,0,new(.55f,.55f,.56f)), M.Thermal=>(default,.12f,0,new(.42f,.33f,.20f)), M.Lens=>(new(.50f,.50f,.46f),.12f,.05f,default),
    M.CamLens=>(new(.01f,.012f,.03f),.03f,.10f,default), M.Dark=>(new(.012f,.012f,.013f),.6f,.03f,default), M.Draft=>(new(.43f,.53f,.68f),.55f,.04f,default), M.DraftDark=>(new(.15f,.20f,.25f),.55f,.04f,default),
    M.Frame=>(new(.52f,.49f,.44f),.42f,.04f,default), M.Door=>(new(.055f,.085f,.080f),.33f,.045f,default), _=>(new(.5f),1f,0,default) };
  static V Local(V n, float x, float y, float z){ V t=Abs(n.X)>.8f?V.UnitY:V.UnitX; t=V.Normalize(V.Cross(t,n)); return t*x+V.Cross(n,t)*y+n*z; }
  static float Lum(V c)=>c.X*.3f+c.Y*.6f+c.Z*.1f;
  public V Radiance(V o, V d, ref Rng g, out V gn, out float gid) { V thr=V.One, L=V.Zero; bool spec=true, noGlass=false; gn=V.Zero; gid=-1;
    for(int b=0;b<6;b++) { var h=Trace(o,d,20000,noGlass,false); int li=b==0?-1:LightHit(o,d,h.Ok?h.T:20000);
      if(li>=0){ if(spec) L+=thr*Lights[li].E; break; }
      if(!h.Ok){ float u=.5f+.5f*d.Z; L+=thr*V.Lerp(EnvLow,EnvTop,u*u*(3-2*u)); break; }
      if(b==0){ gn=h.N; gid=(int)h.Mat; }
      if(h.Mat==M.Ring){ L+=thr*(b==0?new V(1.9f,1.75f,1.45f):new V(3.6f,3.0f,2.1f)); break; }
      V n=h.N; float nv=-V.Dot(n,d); if(nv<0){ n=-n; nv=-nv; } nv=Max(nv,1e-3f);
      if(h.Mat==M.Glass){ float F=.045f+.955f*Pow(1-nv,5); F=Min(1,2*F/(1+F)); if(g.F()<F){ d=V.Reflect(d,n); o=h.P+n*.06f; spec=true; } else { noGlass=true; o=h.P+d*.05f; } continue; }
      var (alb,rough,f0,metal)=Mat(h.Mat); bool wall=h.Mat==M.Wall; if(wall) alb=WallCol*(1+.04f*(Noise(h.P*.02f)-.5f)+.06f*(Noise(h.P*.33f)-.5f)); o=h.P+n*.05f; bool isMetal=metal!=default;
      if(wall&&b==0){ float e=.8f, q0=Noise(h.P*.33f)+.5f*Noise(h.P*.9f); n=V.Normalize(n+new V(q0-Noise((h.P+new V(e,0,0))*.33f)-.5f*Noise((h.P+new V(e,0,0))*.9f),0,q0-Noise((h.P+new V(0,0,e))*.33f)-.5f*Noise((h.P+new V(0,0,e))*.9f))*.045f); }
      float Fv=wall?0:f0+(1-f0)*Pow(1-nv,5)*(1-rough*.7f); float ps=isMetal?1:wall?0:Math.Clamp(Fv/(Fv+Lum(alb)*(1-Fv)),.1f,.9f); float a=rough*rough; bool wide=rough>.3f&&!wall&&!isMetal;
      bool all=b==0; int n0=all?0:Math.Min((int)(g.F()*Lights.Count),Lights.Count-1), n1=all?Lights.Count:n0+1; float wl=all?1:Lights.Count;
      if(!isMetal) for(int k=n0;k<n1;k++){ var A=Lights[k]; V l=A.C+A.U*(2*g.F()-1)+A.W*(2*g.F()-1)-o; float r2=l.LengthSquared(), r1=Sqrt(r2); l/=r1; float nl=V.Dot(n,l), ln=-V.Dot(l,A.N); if(nl<=0||ln<=0) continue;
        V f=alb*((1-Fv)/PI); if(wide){ V hv=V.Normalize(l-d); float nh=V.Dot(n,hv), vh=-V.Dot(d,hv), a2=a*a, dd=nh*nh*(a2-1)+1; f+=new V(a2/(PI*dd*dd)*(f0+(1-f0)*Pow(1-vh,5))*G1(nl,a)*G1(nv,a)/(4*nl*nv)); }
        V c=thr*f*A.E*(nl*ln*A.Area/r2*wl); if(Lum(c)<1e-4f) continue; if(Trace(o,l,r1-.1f,noGlass,true).Ok) continue; L+=V.Min(c,new V(8)); }
      if(g.F()<ps) { float u1=g.F(), u2=g.F()*2*PI, ct=Sqrt((1-u1)/(1+(a*a-1)*u1)), st=Sqrt(Max(0,1-ct*ct)); V hv=Local(n,st*Cos(u2),st*Sin(u2),ct); float vh=-V.Dot(d,hv); if(vh<=0) break; V r=d+hv*(2*vh); float nl=V.Dot(n,r); if(nl<=0) break;
        float w=G1(nl,a)*G1(nv,a)*vh/(nv*ct); V F=isMetal?metal+(V.One-metal)*Pow(1-vh,5):new V((f0+(1-f0)*Pow(1-vh,5))/ps); thr*=F*Min(w,3); d=V.Normalize(r); spec=!wide; }
      else { thr*=alb*((1-Fv)/(1-ps)); float u1=g.F(), u2=g.F()*2*PI, sr=Sqrt(u1); d=V.Normalize(Local(n,sr*Cos(u2),sr*Sin(u2),Sqrt(1-u1))); spec=false; }
      float mx=Max(thr.X,Max(thr.Y,thr.Z)); if(b>0||mx<.02f){ float pr=Math.Clamp(mx*1.4f,.03f,1); if(g.F()>pr) break; thr/=pr; } }
    return V.Min(L,new V(10)); }
  static float G1(float c,float a)=>2*c/(c+Sqrt(a*a+(1-a*a)*c*c));
  static float H(int x,int y,int z){ uint n=(uint)(x*73856093^y*19349663^z*83492791); n=(n^(n>>13))*1274126177; return (n^(n>>16))/4294967295f; }
  static float Noise(V p){ int x=(int)Floor(p.X),y=(int)Floor(p.Y),z=(int)Floor(p.Z); float a=p.X-x,b=p.Y-y,c=p.Z-z; a=a*a*(3-2*a); b=b*b*(3-2*b); c=c*c*(3-2*c); float L(float u,float v,float t)=>u+(v-u)*t; return L(L(L(H(x,y,z),H(x+1,y,z),a),L(H(x,y+1,z),H(x+1,y+1,z),a),b),L(L(H(x,y,z+1),H(x+1,y,z+1),a),L(H(x,y+1,z+1),H(x+1,y+1,z+1),a),b),c); }
  static V Tone(V c){ float f(float x){ x=Max(0,x); x=x*(2.51f*x+.03f)/(x*(2.43f*x+.59f)+.14f); return Pow(Math.Clamp(x,0,1),1/2.2f); } return new(f(c.X),f(c.Y),f(c.Z)); }
  public byte[] Render(Camera cam, int w, int hgt, int spp) { foreach(var i in Items) i.D.Prepare(); int s=(int)Ceiling(Sqrt(spp)), N=s*s, sz=w*hgt; var col=new V[sz]; var gn=new V[sz]; var id=new float[sz]; var mixed=new bool[sz]; var va=new float[sz]; var po=new ParallelOptions{MaxDegreeOfParallelism=Math.Max(1,Environment.ProcessorCount/2)};
    Parallel.For(0,hgt,po,y=>{ var g=new Rng((ulong)y*7919+17); for(int x=0;x<w;x++){ V c=V.Zero, nn=V.Zero; float f0=-2, l1=0,l2=0; bool mix=false; for(int i=0;i<N;i++){ float u=(x+(i%s+g.F())/s-w*.5f)/hgt, v=(hgt*.5f-y-(i/s+g.F())/s)/hgt; cam.Ray(u,v,out V o,out V d); V r=Radiance(o,d,ref g,out V n1,out float m1); if(!float.IsFinite(r.X+r.Y+r.Z)) r=V.Zero; c+=r; nn+=n1; if(f0==-2) f0=m1; else if(m1!=f0) mix=true; float l=Lum(r); l1+=l; l2+=l*l; }
      int k=y*w+x; col[k]=c/N; gn[k]=nn/N; id[k]=f0; mixed[k]=mix; l1/=N; va[k]=Max(0,l2/N-l1*l1)/N; } });
    for(int it=0;it<5;it++){ int st=1<<it; var o=new V[sz]; var nv=new float[sz]; float[] kr=[.375f,.25f,.0625f]; Parallel.For(0,hgt,po,y=>{ for(int x=0;x<w;x++){ int k=y*w+x; if(mixed[k]){ o[k]=col[k]; nv[k]=va[k]; continue; } float lc=Lum(col[k]), sd=0; int cnt=0; for(int j=-1;j<=1;j++) for(int i=-1;i<=1;i++){ int xx=x+i,yy=y+j; if((uint)xx<(uint)w&&(uint)yy<(uint)hgt){ sd+=va[yy*w+xx]; cnt++; } } sd=Sqrt(sd/cnt)*3f+1e-4f; V a=V.Zero; float ws=0,vs=0; // blur only along one material and one direction of surface
        for(int j=-2;j<=2;j++) for(int i=-2;i<=2;i++){ int xx=x+i*st,yy=y+j*st; if((uint)xx>=(uint)w||(uint)yy>=(uint)hgt) continue; int q=yy*w+xx; if(id[q]!=id[k]||mixed[q]) continue; float dn=V.Dot(gn[q],gn[k]); if(dn<.9f) continue; float we=kr[Math.Abs(i)]*kr[Math.Abs(j)]*Pow(dn,96)*Exp(-Abs(Lum(col[q])-lc)/sd); a+=col[q]*we; ws+=we; vs+=va[q]*we*we; } o[k]=ws>0?a/ws:col[k]; nv[k]=ws>0?vs/(ws*ws):va[k]; } }); col=o; va=nv; }
    var px=new byte[sz*4]; for(int k=0;k<sz;k++){ V c=Tone(col[k]*Exposure); px[k*4]=(byte)(c.Z*255+.5f); px[k*4+1]=(byte)(c.Y*255+.5f); px[k*4+2]=(byte)(c.X*255+.5f); px[k*4+3]=255; } return px; }
}
public class Panel { public V C,U,W,N,E; public float Area; public Panel(V c, V at, float w, float h, V e){ C=c; N=V.Normalize(at-c); V r=V.Normalize(V.Cross(N,V.UnitZ)); U=r*(w/2); W=V.Cross(r,N)*(h/2); E=e; Area=w*h; } }
public class Camera { V o,f,r,u; float k; bool ortho; public Camera(V from, V at, float height, bool ortho){ o=from; f=V.Normalize(at-from); r=V.Normalize(V.Cross(f,V.UnitZ)); u=V.Cross(r,f); this.ortho=ortho; k=ortho?height:height/(at-from).Length(); }   // height: mm shown at the target
  public void Ray(float x, float y, out V p, out V d){ if(ortho){ p=o+r*(x*k)+u*(y*k); d=f; } else { p=o; d=V.Normalize(f+r*(x*k)+u*(y*k)); } } }
public struct Rng { ulong s; public Rng(ulong a){ s=a*0x9E3779B97F4A7C15UL+0x1234567UL; F(); F(); } public float F(){ s^=s>>12; s^=s<<25; s^=s>>27; return ((s*0x2545F4914F6CDD1DUL)>>40)/16777216f; } }
