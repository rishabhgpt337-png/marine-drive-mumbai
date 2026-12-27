from geo import *
from direct.gui.OnscreenText import OnscreenText
from direct.gui.DirectGui import DirectButton,DirectSlider
from direct.gui import DirectGuiGlobals as DGG
white=(.98,.97,.92,1);gold=(1,.77,.4,1)
class UI:
 def __init__(self,b):
  self.b=b;self.root=node(b.aspect2d);self.widgets=[]
  self.hud=self.text('',0,-.84,.051,white,b.aspect2d,TextNode.ACenter)
  self.top=self.text('',-1.64,.88,.041,white,b.aspect2d)
  self.perf=self.text('',1.62,.88,.04,gold,b.aspect2d,TextNode.ARight)
  self.sheet=0
  self.mini=node(b.aspect2d,(1.46,0,-.62))
  plate=CardMaker('route');plate.setFrame(-.23,.23,-.28,.28)
  card=self.mini.attachNewNode(plate.generate());card.setTransparency(True);card.setColor(.02,.06,.08,.73)
  self.loc=self.text('•',0,0,.081,gold,self.mini,TextNode.ACenter)
  self.goal=self.text('•',0,0,.075,(.2,1,.9,1),self.mini,TextNode.ACenter)
  self.guidance=self.text('',0,-.238,.038,white,self.mini,TextNode.ACenter)
  lines=LineSegs();lines.setThickness(2);lines.setColor(.89,.9,.91,1)
  for i,p in enumerate(pts):(lines.drawTo if i else lines.moveTo)(p.x*.000115,0,-.162+p.y*.000115)
  self.mini.attachNewNode(lines.create())
 def text(self,t,x,y,size,c=white,root=None,align=TextNode.ALeft):
  return OnscreenText(text=t,parent=root or self.root,pos=(x,y),scale=size,fg=c,shadow=(0,0,0,.6),shadowOffset=(.03,.04),align=align,mayChange=True)
 def act(self,f):
  self.pending=f
 def menu(self,m):
  b=self.b;self.pending=None
  for w in self.widgets:w.destroy()
  self.widgets=[];self.root.removeNode();self.root=node(b.aspect2d);self.sheet=m
  p=WindowProperties();p.setCursorHidden(not m);b.win.requestProperties(p)
  if not m:b.center();return
  cm=CardMaker('glass');cm.setFrame(-2,-.39,-1,1)
  g=self.root.attachNewNode(cm.generate());g.setTransparency(True);g.setColor(.023,.057,.081,.91)
  x=-1.59;self.text('M A R I N E   D R I V E',x,.74,.093)
  self.text('M  U  M  B  A  I     /     1 8 . 9 3   N',x,.63,.037,gold)
  self.y=.415
  def btn(t,f):
   w=DirectButton(parent=self.root,text=t,pos=(x+.04,0,self.y),scale=.055,text_align=TextNode.ALeft,text_fg=white,frameColor=((.1,.17,.2,.65),(.32,.21,.1,1),(.48,.32,.15,1),(.1,.1,.1,1)),frameSize=(-.7,18.8,-.61,1.34),relief=DGG.FLAT,command=self.act,extraArgs=[f],clickSound=None,rolloverSound=None)
   self.widgets.append(w);self.y-=.14
  def slider(t,lo,hi,v,f):
   self.text(t,x,self.y,.044,gold);self.y-=.085
   w=DirectSlider(parent=self.root,pos=(x+.52,0,self.y),scale=.49,range=(lo,hi),value=v,pageSize=(hi-lo)*.05,frameColor=(.42,.48,.52,1),thumb_frameColor=gold)
   w['command']=lambda:f(w['value']);self.widgets.append(w);self.y-=.135
  if m==1:
   btn('Continue' if b.started else 'Free roam',lambda:self.menu(0));btn('Choose vehicle',lambda:self.menu(3));btn('Time and weather',lambda:self.menu(2));btn('Coastal map',lambda:self.menu(4));btn('Settings',lambda:self.menu(5));btn('Exit',b.userExit)
  if m==2:
   slider('Local time',0,23.99,b.clock,lambda v:setattr(b,'clock',v))
   slider('Rain and surface wetness',0,1,b.rain,lambda v:setattr(b,'rain',v))
   for name,t in [('Dawn',6.6),('Afternoon',13),('Sunset',18.4),("Queen's Necklace",21)]:
    btn(name,lambda t=t:b.skytime(t))
  if m==3:
   btn('01    Kestrel GT    /    Coupe',lambda:b.mount(b.rides[0]));btn('02    Krait 1000    /    Sport',lambda:b.mount(b.rides[1]));btn('Walk from here',lambda:b.mount(None))
  if m==4:
   for title,s in [('Nariman Point',60),('South promenade',780),('Marine Lines',1980),('North promenade',2760),('Girgaon Chowpatty',3540)]:btn(title,lambda s=s:b.travel(s))
   lines=LineSegs();lines.setColor(*gold);lines.setThickness(4)
   for i,v in enumerate(pts):(lines.drawTo if i else lines.moveTo)(.77+v.x*.00048,0,-.8+v.y*.00048)
   self.root.attachNewNode(lines.create());v=center(b.s);self.text('YOU',.8+v.x*.00048,-.8+v.y*.00048,.052)
  if m==5:
   slider('Field of view',55,110,b.fov,lambda v:setattr(b,'fov',v))
   slider('Mouse sensitivity',.03,.3,b.sens,lambda v:setattr(b,'sens',v))
   slider('Sound',0,1,b.volume,lambda v:setattr(b,'volume',v))
   for label,h in [('Low    /    720p',720),('Medium    /    900p',900),('High    /    1080p',1080)]:btn(label,lambda h=h:b.resize(h))
  if m!=1:btn('Back',lambda:self.menu(1))
  self.text('© OpenStreetMap contributors   /   openstreetmap.org/copyright',x,-.93,.031,(.72,.78,.78,1))
 def tick(self):
  b=self.b
  if self.pending:
   f=self.pending;self.pending=None;f()
  r=b.ride
  self.perf.setText(('%.0f FPS   /   %.2f km'%(b.fps,b.s/1000)) if b.stats else '')
  self.top.setText('' if b.photo or self.sheet==1 or not b.hud else ('%02d:%02d     %s'%(int(b.clock),int(b.clock%1*60),'MONSOON' if b.rain>.4 else 'MARINE DRIVE')))
  msg=''
  if not self.sheet and not b.photo and b.hud:
   if r:msg=('%03d  km/h      %s %s      %04d rpm     %s'%(abs(r.speed),'M' if r.manual else 'A',r.gear if r.gear>0 else 'R',r.rpm,'I   Start' if not r.on else ''))
   elif b.sit:msg='E    Stand up'
   elif b.nearRide():msg='F    Enter '+b.nearRide().r.getName()
   elif b.nearSeat():msg='E    Sit facing the sea'
   else:msg='Tab    Vehicles       T    Time       M    Map       Esc    Menu'
  if self.sheet or b.photo or not b.hud or not b.mapvisible or not (r or b.target):self.mini.hide()
  else:
   self.mini.show();p=center(b.s);self.loc.setPos(p.x*.000115,-.187+p.y*.000115)
   self.goal.hide();text='G    Route'
   if b.target:
    p=center(b.target);self.goal.show();self.goal.setPos(p.x*.000115,-.185+p.y*.000115)
    diff=b.target-b.s
    text=('N' if diff>0 else 'S')+'   %.2f km'%(abs(diff)/1000) if abs(diff)>15 else 'Arrived'
   self.guidance.setText(text)
  self.hud.setText(msg)
