import ctypes as c,json
from geo import *
class Pad:
 def __init__(self):
  self.last=set();self.poll=0
  try:self.get=c.windll.xinput1_4.XInputGetState
  except Exception:self.get=None
 def tick(self,b,dt):
  self.poll-=dt
  if not self.get or self.poll>0:return
  raw=(c.c_ubyte*16)()
  if self.get(0,c.byref(raw)):
   self.poll=1.5;b.keys.difference_update(self.last);self.last=set();return
  btn=raw[4]+256*raw[5];x,y,rx,ry=(c.c_short.from_buffer(raw,i).value/32768 for i in (8,10,12,14))
  held={k for m,k in [(16,'escape'),(32,'m'),(4096,'space'),(8192,'e'),(16384,'f'),(32768,'r'),(256,'shift'),(512,'tab')] if btn&m}
  if x<-.21:held.add('a')
  if x>.21:held.add('d')
  if y>.21 or raw[7]>45:held.add('w')
  if y<-.21 or raw[6]>45:held.add('s')
  if b.ui.sheet and 'space' in held:held.remove('space');held.add('enter')
  if b.ui.sheet==3:
   if x<-.5:held.add('1')
   if x>.5:held.add('2')
  for key in held-self.last:b.key(key)
  b.keys.difference_update(self.last-held);b.keys.update(held);self.last=held
  if not b.ui.sheet:
   if abs(rx)>.17:b.yaw-=rx*dt*130
   if abs(ry)>.17:b.pitch+=ry*dt*100
def save(b,path):
 p=b.ride.root.getPos() if b.ride else b.pos
 d=dict(player=list(p),heading=b.yaw,clock=b.clock,rain=b.rain,fov=b.fov,sens=b.sens,volume=b.volume,vehicles=[(list(r.root.getPos()),r.root.getH(),r==b.ride) for r in b.rides])
 tmp=path.with_suffix('.tmp');tmp.write_text(json.dumps(d));tmp.replace(path)
def restore(b,path):
 if not path.exists():return
 try:
  d=json.loads(path.read_text());pos=Point3(*d['player']);s,x=nearest(pos)
  if not 1<s<length-1 or abs(x)>80:return
  b.spawn(s);b.pos=pos
  for k in ('clock','rain','fov','sens','volume'):setattr(b,k,float(d[k]))
  for r,(xyz,h,on) in zip(b.rides,d['vehicles']):
   r.root.setPos(*xyz);r.root.setH(h)
   if on:b.mount(r)
  b.yaw=d['heading'];b.started=True
 except (ValueError,KeyError,TypeError,IndexError):b.spawn(60)
