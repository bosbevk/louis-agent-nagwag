# Sound for Nagwag film 3. Times are film seconds. Stereo, 44.1 kHz. Peak set to -6 dBFS.
import numpy as np, wave, sys
sr=44100; T=97.5; N=int(T*sr)
L=np.zeros(N); R=np.zeros(N); MUS=np.zeros((2,N)); FX=np.zeros((2,N))
rng=np.random.default_rng(7)
def sh(t): return t if t<10 else t+1.2 if t<14 else t+1.6 if t<18 else t+1.2
def put(buf,t,sig,vol=1.0,pan=0.0):
    if buf is FX: t=sh(t)
    i=int(t*sr); j=min(N,i+len(sig)); 
    if i>=N: return
    buf[0,i:j]+=sig[:j-i]*vol*(1-max(0,pan)); buf[1,i:j]+=sig[:j-i]*vol*(1+min(0,pan))
def env(n,a,r):
    e=np.ones(n); a=int(a*sr); r=int(r*sr)
    e[:a]=np.linspace(0,1,a)**2; e[-r:]*=np.linspace(1,0,r)**2; return e
def lp(x,k):  # simple moving-average low pass
    return np.convolve(x,np.ones(k)/k,'same')
def pad(f,d,bright=1.0):
    t=np.arange(int(d*sr))/sr; s=np.zeros_like(t)
    for det in (-0.004,0,0.004):
        for h,a in ((1,1),(2,.35*bright),(3,.18*bright),(4,.07*bright)):
            s+=a*np.sin(2*np.pi*f*h*(1+det)*t+rng.uniform(0,6.28))
    s*=1+0.12*np.sin(2*np.pi*0.23*t)
    return s*env(len(t),min(1.6,d/3),min(2.0,d/3))/4
def pluck(f,d=1.4):
    t=np.arange(int(d*sr))/sr
    return (np.sin(2*np.pi*f*t)+.4*np.sin(4*np.pi*f*t)*np.exp(-6*t)+.15*np.sin(6*np.pi*f*t)*np.exp(-10*t))*np.exp(-3.2*t)*np.minimum(1,t/0.004)
def bass(f,d):
    t=np.arange(int(d*sr))/sr
    return (np.sin(2*np.pi*f*t)+.25*np.sin(4*np.pi*f*t))*env(len(t),0.05,min(.6,d/2))
def kick():
    t=np.arange(int(.35*sr))/sr
    return np.sin(2*np.pi*(46*t+ (90/22)*(1-np.exp(-22*t))))*np.exp(-9*t)
def hat():
    n=int(.05*sr); x=rng.standard_normal(n); x=x-lp(x,6); return x*np.exp(-np.arange(n)/(0.012*sr))
A=lambda n:440*2**((n)/12)   # semitones from A4
chords=[( -12,[-12,-9,-5,0]),(-16,[-16,-12,-9,-4]),(-9,[-9,-5,-2,3]),(-14,[-14,-10,-7,-2])]  # Am F C G
beat=60/72; bar=4*beat; two=2*bar
t0=15.6
k=0; t=t0
while t<89.2:
    root,notes=chords[k%4]
    sec='quiet' if t<19 else 'lift' if t<27 else 'run' if t<62 else 'build'
    d=two+1.5
    for n in notes: put(MUS,t,pad(A(n),d,bright=.6 if sec=='quiet' else 1.0),.20 if sec=='quiet' else .26,pan=rng.uniform(-.3,.3))
    if sec!='quiet': put(MUS,t,bass(A(root-12),two),.40)
    if sec in('run','build'):
        arp=[notes[0]+12,notes[2]+12,notes[1]+12,notes[3]+12,notes[2]+12,notes[3]+12,notes[1]+12,notes[2]+12]
        for i in range(16):
            tt=t+i*beat/2
            v=.16 if sec=='run' else .22
            p=pluck(A(arp[i%8])); put(MUS,tt,p,v,pan=-.4); put(MUS,tt+beat*.75,p,v*.4,pan=.5); put(MUS,tt+beat*1.5,p,v*.18,pan=-.5)
    if sec=='build':
        for i in range(8):
            put(MUS,t+i*beat,kick(),.55)
            put(MUS,t+i*beat+beat/2,hat(),.10,pan=.3)
    t+=two; k+=1
# lift at the name
for n in (0,4,7,12): put(MUS,19.2,pluck(A(n),3.0),.20,pan=0)
# final chord and one last note
for n in (-12,-5,0,4,7): put(MUS,88.2,pad(A(n),7.5),.30)
put(MUS,88.2,pluck(A(12),4.0),.30); put(MUS,94.2,pluck(A(0),3.0),.25)
# simple reverb on the music
def reverb(x,seed):
    r=np.random.default_rng(seed); n=int(2.2*sr); ir=r.standard_normal(n)*np.exp(-np.arange(n)/(0.55*sr)); ir=lp(ir,8); ir[0]=0
    M=1<<int(np.ceil(np.log2(len(x)+n))); y=np.fft.irfft(np.fft.rfft(x,M)*np.fft.rfft(ir,M),M)[:len(x)]
    return y/np.max(np.abs(y)+1e-9)*np.max(np.abs(x))
MUS=np.vstack([MUS[0]+.45*reverb(MUS[0],1),MUS[1]+.45*reverb(MUS[1],2)])
tt=np.arange(N)/sr
MUS*=np.clip((97.3-tt)/2.5,0,1)

# ---- effects, each tied to something seen
def tone(f,d,dec=6,h=0.0): t=np.arange(int(d*sr))/sr; return (np.sin(2*np.pi*f*t)+h*np.sin(4*np.pi*f*t))*np.minimum(1,t/.004)*np.exp(-dec*t)
def chime(): return np.concatenate([tone(784,.16,9,.2),tone(1047,.16,9,.2),tone(1319,.7,5,.2)])
def tapfx(): n=int(.05*sr); return (rng.standard_normal(n)*.5+np.sin(2*np.pi*190*np.arange(n)/sr))*np.exp(-np.arange(n)/(.008*sr))
def clickfx(): n=int(.06*sr); return (lp(rng.standard_normal(n),3)+np.sin(2*np.pi*1400*np.arange(n)/sr)*.6)*np.exp(-np.arange(n)/(.006*sr))
def thunk(f=110): t=np.arange(int(.3*sr))/sr; return (np.sin(2*np.pi*f*t)*np.exp(-18*t)+.5*lp(rng.standard_normal(len(t)),5)*np.exp(-60*t))
def metal(): t=np.arange(int(1.2*sr))/sr; return sum(np.sin(2*np.pi*f*t)*np.exp(-d*t) for f,d in ((523,5),(1310,7),(2140,9),(3320,12)))/4*np.minimum(1,t/.002)
def whoosh(d=.9): n=int(d*sr); x=lp(rng.standard_normal(n),40); return x*np.sin(np.pi*np.arange(n)/n)**2*4
def knock(): t=np.arange(int(.14*sr))/sr; return np.sin(2*np.pi*150*t)*np.exp(-30*t)+.4*lp(rng.standard_normal(len(t)),8)*np.exp(-70*t)
def voiceblip(d):  # a soft hum where the unit speaks: not speech, only a sign that it talks
    t=np.arange(int(d*sr))/sr; f=170+25*np.sin(2*np.pi*2.7*t)+15*np.sin(2*np.pi*6.1*t)
    ph=2*np.pi*np.cumsum(f)/sr; s=np.sin(ph)+.5*np.sin(2*ph)+.25*np.sin(3*ph)
    syl=(np.sin(2*np.pi*3.4*t)**2)**.6
    return lp(s*syl,12)*env(len(t),.05,.15)
# night air and crickets, 0 to 6 and under scenes 5 and 6
air=lp(rng.standard_normal(N),300)*6
cr=np.sin(2*np.pi*4300*tt)*(np.sin(2*np.pi*38*tt)>0)*(np.sin(2*np.pi*1.3*tt)>0.2)
night=np.clip(tt/1.0,0,1)*np.clip((6.2-tt)/.6,0,1)+np.clip((tt-27.2)/1,0,1)*np.clip((53.2-tt)/.8,0,1)*.6
for c in (0,1): FX[c]+=air*night*.35+cr*night*.030
put(FX,0.1,thunk(60),.9)                       # the clock lands
put(FX,3.6,metal(),.45,pan=.4)                 # the gate
# siren, cut short
ts=np.arange(int(3.3*sr))/sr; sir=np.sign(np.sin(2*np.pi*np.cumsum(700+350*np.sign(np.sin(2*np.pi*2*ts)))/sr))
put(FX,6.5,lp(sir,6)*env(len(ts),.02,.03),.20,pan=-.3)
put(FX,10.0,thunk(90),.6,pan=.3)               # the phone card lands
put(FX,15.2,whoosh(1.2),.5); put(FX,15.6,tone(220,2.2,1.6,.3),.35)   # the eye opens
put(FX,18.0,whoosh(.8),.4)
for x in (27.0,27.55,28.1): put(FX,x,tone(1760,.08,40),.30,pan=-.5)  # sensor ticks
put(FX,28.7,clickfx(),.4,pan=-.5)
put(FX,30.2,tone(660,.5,6,.2),.30)            # a calm "nothing to do"
put(FX,38.6,clickfx(),.9,pan=-.5); put(FX,38.62,thunk(70),.6,pan=-.5)   # the light
put(FX,43.4,whoosh(.7),.4,pan=.5); put(FX,44.1,chime(),.30,pan=.5)
put(FX,47.95,tapfx(),.9,pan=.5); put(FX,48.8,tone(880,.4,7,.2),.25,pan=.5)
put(FX,50.6,clickfx(),.6,pan=-.5)
# day: birds, steps, knock
def bird(f): t=np.arange(int(.18*sr))/sr; return np.sin(2*np.pi*(f+1800*t)*t)*np.sin(np.pi*t/.18)**2
for bt,f in ((52.3,2600),(52.55,3000),(53.9,2400),(54.1,2900),(57.3,3100),(57.5,2700),(60.6,2500),(60.85,3000)): put(FX,bt,bird(f),.10,pan=rng.uniform(-.7,.7))
for x in (53.6,53.85,54.1): put(FX,x,knock(),.8,pan=.2)
put(FX,56.2,whoosh(.7),.35,pan=.5); put(FX,56.9,chime(),.28,pan=.5)
put(FX,58.75,tapfx(),.9,pan=.5)
put(FX,61.0,thunk(80),.6,pan=.2)               # the parcel is put down
# print: a soft printer hum with stepping
tp=np.arange(int(8.4*sr))/sr; hum=(np.sin(2*np.pi*98*tp)+.5*np.sin(2*np.pi*196*tp+np.sin(2*np.pi*7*tp)))*(.6+.4*np.sign(np.sin(2*np.pi*5.5*tp)))
put(FX,62.1,lp(hum,10)*env(len(tp),.4,.6),.10)
# assembly: one click per part, then the body and the shade
for i in range(8): put(FX,71.2+i*1.55+.55,thunk(120+i*12),.7,pan=-.2); put(FX,71.2+i*1.55+.6,clickfx(),.6,pan=-.2); put(FX,71.2+i*1.55,whoosh(.55),.25,pan=.3)
put(FX,83.7,whoosh(.7),.4); put(FX,84.35,thunk(70),1.0); put(FX,84.8,whoosh(.5),.3); put(FX,85.35,thunk(95),.9)
# ---- the voices: a narrator, and the unit's own voice through its small speaker
VO=np.zeros((2,N))
def load(name):
    w=wave.open('voice_af/'+name+'.wav'); n=w.getnframes(); x=np.frombuffer(w.readframes(n),'<i2').astype(float)/32768; r=w.getframerate(); w.close()
    y=np.interp(np.arange(int(len(x)*sr/r))*r/sr,np.arange(len(x)),x); return y/np.max(np.abs(y))
for name,t in (('n1',1.7),('n2',6.5),('n3',11.4),('n4',15.9),('n5',20.0),('n6',27.5),('n7',37.4),('n8',45.6),('n9',53.4),('n10',63.5),('n11',72.0),('n12',89.0)):
    put(VO,t,load(name),.42)
for name,t in (('u1',43.2),('u2',55.9),('u3',60.5)):
    x=load(name); x=x-lp(x,40); x=lp(x,4); x=x/np.max(np.abs(x))      # a small outdoor speaker: no bass, soft top
    e=np.zeros(len(x)+int(.12*sr)); e[:len(x)]=x; e[int(.12*sr):]+=x*.25   # a little echo off the wall
    put(VO,t,e,.30,pan=-.45)
voenv=lp(np.abs(VO).max(0),int(.35*sr)); vduck=1-np.clip(voenv*9,0,.62)
fxenv=lp(np.abs(FX).max(0),int(.25*sr)); duck=1-np.clip(fxenv*2.5,0,.35)
mix=MUS*duck*vduck*.62+FX*.38*(.6+.4*vduck)+VO
mix=np.tanh(mix*1.1)
mix=mix/np.max(np.abs(mix))*10**(-6.2/20)
w=wave.open(sys.argv[1],'wb'); w.setnchannels(2); w.setsampwidth(2); w.setframerate(sr)
w.writeframes((mix.T*32767).astype('<i2').tobytes()); w.close()
print('peak dBFS',20*np.log10(np.max(np.abs(mix))))
