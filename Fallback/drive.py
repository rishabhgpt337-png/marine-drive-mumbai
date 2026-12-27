from geo import *
from panda3d.bullet import BulletRigidBodyNode,BulletBoxShape
import garage
class Ride:
 def __init__(self,b,bike,s):
  self.b=b;self.bike=bike
  r=self.r=BulletRigidBodyNode('Krait' if bike else 'Kestrel')
  r.addShape(BulletBoxShape(Vec3(.35 if bike else .92,1.11 if bike else 2.2,.55)),TransformState.makePos(Vec3(0,0,.55)))
  r.setMass(254 if bike else 1420);r.setLinearFactor(Vec3(1,1,0));r.setAngularFactor(Vec3(0,0,1));r.setDeactivationEnabled(False)
  self.root=b.render.attachNewNode(r);b.physics.attachRigidBody(r)
  self.model=node(self.root);self.eye,self.wheel=garage.make(self.model,bike)
  self.speed=self.steer=self.rpm=self.lean=0.;self.gear=1;self.manual=False
  self.on=True;self.lights=False;self.ind=0;self.wipe=False
  self.reset(s)
 def reset(self,s):
  s=min(length-6,max(6,s))
  self.root.setPos(at(s,-2 if self.bike else -8));self.root.setH(heading(s));self.r.setLinearVelocity(Vec3(0));self.r.setAngularVelocity(Vec3(0));self.steer=self.lean=self.speed=0
 def step(self,dt,active):
  b=self.b;k=b.keys if active else set();r=self.r;bike=self.bike
  v=r.getLinearVelocity();q=self.root.getQuat();front=q.getForward();right=q.getRight();speed=front.dot(v);self.speed=speed*3.6
  gas=(('w'in k)-('s'in k)) if self.on else 0
  brake=gas*speed<-.4 or 'space'in k or not active
  grip=1-.37*b.rain
  if not self.manual:self.gear=-1 if speed<-.28 else min(6,1+int(abs(speed)/10))
  self.rpm=(min(13500 if bike else 8100,(1450 if bike else 850)+abs(speed)*((1030 if bike else 590)/max(1,self.gear))+abs(gas)*720) if self.on else 0)
  target=(('a'in k)-('d'in k))
  self.steer+=(target-self.steer)*min(1,dt*(5 if target else 9))
  turn=self.steer*speed*(.39 if bike else .235)/(1+speed*speed/(32 if bike else 52))*grip
  if 'space'in k:turn*=1.35
  self.lean+=((degrees(atan2(-speed*turn,9.81)) if bike else speed*turn*.28)-self.lean)*min(1,dt*5)
  self.model.setR(self.lean);self.wheel.setH(self.steer*20) if bike else self.wheel.setR(-self.steer*65)
  r.setAngularVelocity(Vec3(0,0,turn))
  acc=gas*(9.1 if bike else 6.9)*grip*max(0,1-abs(speed)/(61 if gas>0 else 9))
  if self.manual and not brake:acc*=min(1,1.9/self.gear) if abs(speed)<3 else float(abs(speed)<self.gear*13)
  if brake:acc=-max(-10*grip,min(10*grip,speed/max(.001,dt)))
  elif not gas:acc=-max(-1.3,min(1.3,speed*6))
  drag=.0018*speed*abs(speed)
  r.applyCentralForce((front*(acc-drag)-right*v.dot(right)*min(1/max(dt,.001),grip*(5 if 'space'in k else 19)))*r.getMass())
  garage.update(self.wheel,active,abs(self.speed),self.rpm,self.gear,dt,brake,self.lights or b.night>.5,self.ind,self.wipe or b.rain>.3)
  self.old=self.root.getPos()
 def check(self):
  p=self.root.getPos();s,x=nearest(p)
  if self.b.blocked(s,x,.48 if self.bike else 1.02,True):
   self.root.setPos(self.old);self.r.setLinearVelocity(-self.r.getLinearVelocity()*.16);self.r.setAngularVelocity(Vec3(0))
  if s<1 or s>length-1 or abs(x)>82:self.reset(s)

