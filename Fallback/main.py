from geo import *
import sys,os,time,json,random
loadPrcFileData('', 'plugin-path '+Filename.fromOsSpecific(str(here/'panda3d')).getFullpath()) if getattr(sys,'frozen',False) else None
loadPrcFileData('','''load-display pandagl
window-title Marine Drive  /  Mumbai
win-size 1280 720
sync-video true
show-frame-rate-meter false
audio-library-name p3openal_audio
notify-level warning
textures-power-2 none
framebuffer-multisample 0
multisamples 0
''')
from direct.showbase.ShowBase import ShowBase
from panda3d.bullet import BulletWorld
import bay,pavement,session,air,city,coast,drive,interface
try:from sound import Sound
except ImportError:Sound=None
qa='--test' in sys.argv
out=Path(sys.argv[sys.argv.index('--test')+1]) if qa else Path(os.getenv('LOCALAPPDATA','.'))/'MarineDriveMumbai'
out.mkdir(parents=True,exist_ok=True)
if getattr(sys,'frozen',False) or qa:sys.stdout=sys.stderr=open(out/'run.log','w',buffering=1)
class Marine(ShowBase):
 def __init__(self):
  super().__init__();self.disableMouse();self.setBackgroundColor(.1,.16,.22)
  print('GPU',self.win.getGsg().getDriverRenderer())
  self.camLens.setNearFar(.032,850);self.quality=720;self.fov=85;self.sens=.12;self.volume=.6
  self.keys=set();self.ride=None;self.sit=self.stats=self.photo=self.started=False;self.hud=True
  self.clock=18.42;self.elapsed=self.rain=self.night=self.fps=self.step=0.;self.s=60;self.target=None;self.mapvisible=True
  self.physics=BulletWorld();self.lamps=coast.build(self.render);self.city=city.build(self.render);air.setup(self);pavement.setup(self);bay.setup(self)
  self.rides=[drive.Ride(self,False,61),drive.Ride(self,True,53)]
  self.spawn(60);self.yaw=99;self.ui=interface.UI(self);self.pad=session.Pad()
  self.file=out/'state.json'
  if not qa:session.restore(self,self.file)
  self.ui.menu(1);self.exitFunc=self.persist;self.nextsave=15
  self.audio=Sound(self) if Sound else None
  self.accept('wheel_up',self.zoom,[-3]);self.accept('wheel_down',self.zoom,[3])
  for k in 'w a s d r t y h l i n v e q m p f u space shift control escape tab f3 f11 f12 g b enter 1 2 3 arrow_up arrow_down arrow_left arrow_right'.split():
   self.accept(k,self.key,[k]);self.accept(k+'-up',self.keys.discard,[k])
  self.rainfall=node(self.camera,(0,0,0));lines=LineSegs();lines.setColor(.8,.87,1,.45)
  for i in range(1500):
   p=Point3(random.uniform(-8,8),random.uniform(.3,12),random.uniform(-9,12));lines.moveTo(p);lines.drawTo(p+Vec3(.02,0,-.22))
  self.rainfall.attachNewNode(lines.create());self.rainfall.setTransparency(True);self.rainfall.setLightOff()
  self.frame=0;self.samples=[];self.start=time.perf_counter()
  self.taskMgr.add(self.tick,'Marine')
 def persist(self):
  if self.started and not qa:session.save(self,self.file)
 def zoom(self,x):self.fov=max(36,min(110,self.fov+x))
 def resize(self,h):
  self.quality=h;self.camLens.setFar({720:850,900:1100,1080:1500}.get(h,1800))
  p=WindowProperties();p.setSize(h*16//9,h);self.win.requestProperties(p);self.ui.menu(0)
 def center(self):self.win.movePointer(0,self.win.getXSize()//2,self.win.getYSize()//2)
 def skytime(self,t):self.clock=t;self.ui.menu(0)
 def spawn(self,s):
  self.s=s;self.pos=at(s,-16);self.velocity=Vec3(0);self.vz=0;self.height=1.67;self.yaw=heading(s)+46;self.pitch=-5;self.sit=False
 def travel(self,s):
  self.mount(None);self.spawn(s)
 def mount(self,r):
  if self.ride and not r:
   self.pos=self.ride.root.getPos()-self.ride.root.getQuat().getRight()*1.6;self.yaw=self.ride.root.getH();self.pitch=-4
  self.ride=r;self.sit=self.photo=False;self.velocity=Vec3(0);self.vz=0
  if r:self.yaw=0;self.pitch=-11 if r.bike else -7
  self.ui.menu(0);self.started=True
 def nearRide(self):
  return next((r for r in self.rides if (r.root.getPos()-self.pos).length()<3.5),None)
 def nearSeat(self):return (at(round(self.s/60)*60,-19)-self.pos).length()<3.65
 def key(self,k):
  self.keys.add(k);m=self.ui.sheet;r=self.ride
  if k in ['escape','tab','m','y','t','enter']:
   j=dict(escape=1,tab=3,m=4,y=2,t=2,enter=0)[k]
   self.ui.menu(0 if j==m or (m and k=='escape') else j);return
  if k=='f11':
   p=WindowProperties();full=not self.win.getProperties().getFullscreen();p.setFullscreen(full);p.setSize(1920 if full else 1280,1080 if full else 720);self.win.requestProperties(p)
  if k=='f3':self.stats=not self.stats
  if k=='f12':self.snap(time.strftime('%Y%m%d-%H%M%S'))
  if m==3 and k in '123':self.mount((self.rides+[None])[int(k)-1]);return
  if m:return
  if k=='b':self.mapvisible=not self.mapvisible
  if k=='g':self.target=None if self.target else (3540 if self.s<1800 else 60)
  if k=='u':self.hud=not self.hud
  if k=='p':
   self.photo=not self.photo;self.free=self.camera.getPos();self.angle=self.camera.getHpr()
  if self.photo:return
  if k=='f':
   if r and abs(r.speed)<7:self.mount(None)
   elif not r and self.nearRide():self.mount(self.nearRide())
  if k=='r':
   if r:r.reset(self.s);self.yaw=0
   else:self.spawn(min(length-6,max(6,self.s)))
  if r:
   if k=='i':r.on=not r.on
   if k=='l':r.lights=not r.lights
   if k=='n':r.manual=not r.manual
   if k=='v':r.wipe=not r.wipe
   if k in ['q','e']:
    side=1 if k=='e' else -1;r.ind=side if r.ind!=side else 0
   if r.manual and k in ['shift','control']:r.gear=max(1,min(6,r.gear+(1 if k=='shift' else -1)))
  elif k=='e':
   if self.sit:self.spawn(round(self.s/60)*60)
   elif self.nearSeat():
    self.sit=True;self.s=round(self.s/60)*60;self.pos=at(self.s,-19.2);self.yaw=heading(self.s)+90;self.pitch=-3
  elif k=='space' and not self.sit and abs(self.vz)<.01:self.vz=4.6
 def blocked(self,s,x,r,vehicle):
  if s<2 or s>length-2 or x<(-9.97+r if vehicle else (-70 if s>=3104 else -21.55)):return True
  if vehicle and abs(x)<.47+r and abs((s+72)%144-72)>7:return True
  return city.blocked(s,x,r)
 def look(self,dt):
  k=self.keys;dx=dy=0
  if not qa and self.win.getProperties().getForeground():
   p=self.win.getPointer(0);dx=p.getX()-self.win.getXSize()//2;dy=p.getY()-self.win.getYSize()//2;self.center()
  if self.photo:
   self.angle.x-=dx*self.sens;self.angle.y=max(-89,min(89,self.angle.y-dy*self.sens));self.angle.z+=(('q'in k)-('e'in k))*dt*28
   self.camera.setHpr(self.angle);self.free+=self.camera.getQuat().xform(Vec3(('d'in k)-('a'in k),('w'in k)-('s'in k),('space'in k)-('control'in k)))*dt*13
   self.camera.setPos(self.free);return
  self.yaw-=dx*self.sens;self.pitch=max(-85,min(85,self.pitch-dy*self.sens))
  r=self.ride
  if r:
   self.camera.setPos(r.eye.getPos(self.render));self.camera.setHpr(r.root.getH()+self.yaw,self.pitch,r.lean*.63);return
  self.camera.setHpr(self.yaw,self.pitch,0)
  if not self.sit:
   q=Quat();q.setHpr(Vec3(self.yaw,0,0));v=q.xform(Vec3(('d'in k)-('a'in k),('w'in k)-('s'in k),0));v.normalize()
   self.velocity+=(v*(6 if 'shift'in k else 1.3 if 'control'in k else 3)-self.velocity)*min(1,dt*10)
   p=self.pos+self.velocity*dt;s,x=nearest(p)
   if not self.blocked(s,x,.31,False) and all((p-j.root.getPos()).length()>1.1 for j in self.rides):self.pos=p
   ground=min(0,.015*(x+22)) if s>=3104 else 0
   self.vz-=12*dt;self.pos.z+=self.vz*dt
   if self.pos.z<=ground:self.pos.z=ground;self.vz=0
   self.step+=self.velocity.length()*dt*3
  self.height+=((1.22 if self.sit else 1.04 if 'control'in k else 1.67)-self.height)*min(1,dt*10)
  self.camera.setPos(self.pos+Vec3(0,0,self.height+.021*sin(self.step)))
 def snap(self,name):self.win.saveScreenshot(Filename.fromOsSpecific(str(out/(name+'.png'))))
 def tick(self,task):
  raw=globalClock.getDt();dt=min(.05,raw);self.frame+=1;self.fps+=((1/max(.001,raw))-self.fps)*.08
  if qa:self.test(raw)
  elif self.win.getProperties().getForeground():
   self.pad.tick(self,dt)
   if self.elapsed>self.nextsave:self.persist();self.nextsave=self.elapsed+15
  if not qa and self.started and not self.ui.sheet and not self.win.getProperties().getForeground():self.ui.menu(1)
  self.ui.tick();pause=self.ui.sheet!=0
  if pause:self.keys.clear()
  else:self.started=True
  self.elapsed+=dt
  if not pause and not self.photo:
   for r in self.rides:r.step(dt,r==self.ride)
   self.physics.doPhysics(dt,6,1/120)
   for r in self.rides:r.check()
  if not pause or self.frame==1:self.look(dt)
  self.s,x=nearest(self.camera.getPos());self.camLens.setFov(self.fov)
  air.update(self,dt);pavement.update(self);bay.update(self);self.city(0 if pause or self.photo else dt,self.s,self.night)
  if self.rain>.03:self.rainfall.show();self.rainfall.setZ(3-(self.elapsed*16)%6);self.rainfall.setColorScale(1,1,1,self.rain)
  else:self.rainfall.hide()
  if self.audio:
   r=self.ride;self.sfxManagerList[0].setVolume(self.volume)
   self.audio.update(dt,abs(r.speed) if r else 0,r.rpm if r else 0,bool(r and r.bike),bool(r),'h'in self.keys,self.rain,not pause and not r and not self.sit and self.velocity.length()>1,x+22)
  return task.cont
 def test(self,raw):
  i=self.frame
  if i>12:self.samples.append(raw)
  if i in [5,22,42,70,135,162,220,250,268,283,300]:
   name=['Menu','Promenade','Sunset','Cockpit','Road','Motorcycle','Ride','Night','Rain','Chowpatty','Nariman'][[5,22,42,70,135,162,220,250,268,283,300].index(i)]
   self.snap(name);print(i,name,self.camera.getPos(),self.s,'km/h',self.ride.speed if self.ride else 0,flush=True)
  if i==6:self.key('enter');self.yaw=heading(60)-70;self.keys.add('w')
  if i==23:self.keys.clear();self.travel(60);self.key('e');assert self.sit;self.yaw=80
  if i==44:self.key('e');self.pos=at(61,-10.6);self.key('f')
  if i==70:assert self.ride==self.rides[0]
  if i==162:assert self.ride==self.rides[1]
  if i==71:self.keys.add('w')
  if i==136:assert self.ride.speed>0;self.keys.clear();self.key('r')
  if i==140:self.key('f');assert not self.ride;self.pos=at(53,-3.7);self.key('f')
  if i==163:self.keys.add('w')
  if i==221:assert self.ride.speed>0;self.keys.clear();self.travel(2040);self.clock=21;self.yaw=heading(2040)-12
  if i==238:self.snap('Streetlights')
  if i==240:self.travel(480);self.clock=21;self.photo=True;self.free=at(480,-82,22);self.angle=Vec3(-4,-5,0)
  if i==251:self.photo=False;self.travel(2040);self.yaw=heading(2040)-12;self.clock=14;self.rain=.93
  if i==269:self.rain=0;self.travel(3540);self.yaw=heading(self.s)+50
  if i==284:self.travel(60);self.yaw=heading(60)-8
  if i==301:
   print('walkthrough including captures',len(self.samples)/sum(self.samples),'fps')
   self.key('escape');assert self.ui.sheet==1;self.key('escape');assert self.ui.sheet==0
   self.key('t');assert self.ui.sheet==2;self.key('escape');self.key('m');assert self.ui.sheet==4;self.key('escape');self.key('tab');self.key('2');assert self.ride.bike
   session.save(self,self.file);self.travel(3540);session.restore(self,self.file);assert self.ride.bike
   self.key('r');self.keys.clear();self.keys.add('w');self.samples=[];self.key('g')
  if i==370:self.keys.add('a');self.preTurn=self.ride.root.getH()
  if i==383:self.keys.discard('a')
  if i==400:assert abs(self.ride.root.getH()-self.preTurn)>.5;self.preBrake=self.ride.speed;print('steer',self.ride.root.getH(),self.ride.speed);self.keys.clear();self.keys.add('s')
  if i==450:assert self.ride.speed<self.preBrake;print('brake',self.ride.speed);self.keys.clear()
  if i in [490,600,710]:
   print('sample',self.win.getXSize(),self.win.getYSize(),'mean fps',len(self.samples)/sum(self.samples),'p95 ms',sorted(self.samples)[int(.95*len(self.samples))]*1000,'frames',len(self.samples))
   if i==710:print('PASS');self.userExit()
   else:self.resize(900 if i==490 else 1080)
  if i in [510,620]:self.samples=[]
Marine().run()


