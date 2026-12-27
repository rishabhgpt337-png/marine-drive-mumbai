"""OSM-aligned waterfront. Path data © OpenStreetMap contributors, ODbL."""
from panda3d.core import (Geom,GeomNode,GeomVertexData,GeomVertexFormat,
    GeomVertexWriter,GeomTriangles,Point3,Vec3,Quat)
from geo import node,batch,at,heading,length,color,tangent
from random import Random
from math import cos,sin,pi

U=Vec3(0,0,1)
X=Vec3(1,0,0)
Y=Vec3(0,1,0)

class Mesh:
    def __init__(self,name):
        self.name=name
        fmt=GeomVertexFormat.getV3n3c4t2() if name=='road' else GeomVertexFormat.getV3n3c4()
        self.data=GeomVertexData(name,fmt,Geom.UHStatic)
        self.uv=GeomVertexWriter(self.data,'texcoord') if name=='road' else None
        self.v,self.n,self.c=(GeomVertexWriter(self.data,k) for k in ('vertex','normal','color'))
        self.tr=GeomTriangles(Geom.UHStatic)
    def face(self,c,a,b,d,e=None):
        i=self.v.getWriteRow()
        normal=(b-a).cross(d-a).normalized()
        tint=color(c)
        for v in (a,b,d,e) if e is not None else (a,b,d):
            self.v.addData3(v)
            self.n.addData3(normal)
            self.c.addData4(*tint)
        self.tr.addVertices(i,i+1,i+2)
        if e is not None:self.tr.addVertices(i,i+2,i+3)
    def box(self,c,o,w,l,h,forward=Y):
        a,b,k=forward.cross(U)*(.5*w),forward*(.5*l),U*(.5*h)
        for _ in range(3):
            self.face(c,o-a-b+k,o+a-b+k,o+a+b+k,o-a+b+k)
            self.face(c,o-a+b-k,o+a+b-k,o+a-b-k,o-a-b-k)
            a,b,k=b,k,a
    def beam(self,c,a,b,base,end,sides=6):
        axis=(b-a).normalized()
        x=axis.cross(Y if abs(axis.z)>.9 else U).normalized()
        y=axis.cross(x)
        prev=x
        for i in range(1,sides+1):
            u=2*pi*i/sides
            f=x*cos(u)+y*sin(u)
            self.face(c,a+prev*base,a+f*base,b+f*end,b+prev*end)
            self.face(c,b,b+prev*end,b+f*end)
            prev=f
    def strip(self,c,s,t,l,r,z=0,h=None):
        if h is None:h=z
        if self.uv is not None:
            for x,y in [(l,s),(r,s),(r,t),(l,t)]:self.uv.addData2(x,y)
        self.face(c,at(s,l,z),at(s,r,h),at(t,r,h),at(t,l,z))
    def finish(self,parent):
        g=Geom(self.data)
        g.addPrimitive(self.tr)
        m=GeomNode(self.name)
        m.addGeom(g)
        return parent.attachNewNode(m)

def pods():
    # Small interchangeable modules shared by the entire revetment.
    models=[]
    for c in ('888479','625F5A','484845','746F66'):
        mesh=Mesh('tetrapod')
        for arm in (Vec3(1,1,1),Vec3(-1,-1,1),Vec3(1,-1,-1),Vec3(-1,1,-1)):
            mesh.beam(c,Vec3(0),arm*.69,.52,.3,6)
        from panda3d.core import NodePath
        models.append(mesh.finish(NodePath('forms')))
    return models

def bench(m,s):
    o=at(s,-19)
    f=tangent(s)
    r=f.cross(U)
    for j in [-1,1]:
        m.box('93877C',o+f*(.83*j)+U*.21,.55,.14,.42,f)
        m.box('3D3833',o+f*(.83*j)+U*.64+r*.34,.06,.07,.53,f)
    for j in range(-2,3):
        m.box('925234',o+r*(j*.118)+U*.45,.104,2.2,.06,f)
    for j in range(3):
        m.box('804526',o+U*(.57+j*.12)+r*.282,.064,2.2,.105,f)

def palm(m,s,x,rng):
    root=at(s,x)
    top=root+Vec3(rng.uniform(-1,1),rng.uniform(-1,1),rng.uniform(6.4,10))
    bend=root*.45+top*.55+X*.24
    m.beam('74573D',root,bend,.24,.16)
    m.beam('896951',bend,top,.16,.14)
    for j in range(15):
        a=s+j*2.4
        f=Vec3(sin(a),cos(a),0)
        right=f.cross(U)
        lift=rng.uniform(1,3.7)
        span=rng.uniform(2.2,3.7)
        prev=top
        c=('667F42','476334','374C26')[j%3]
        for k in range(1,8):
            t=k/7.
            nxt=top+f*(span*t)+U*(lift*t-3*t*t)
            width=.46*sin(t*2.95)
            for sign in (-1,1):
                flap=right*(width*sign)+f*.34-U*.18
                a,b=prev+flap,nxt+flap*.86
                m.face(c,prev,a,b,nxt)
                m.face(c,nxt,b,a,prev)
            prev=nxt

def lamp(m,glow,s):
    base=at(s,-10.7)
    top=base+U*8.2
    f=tangent(s)
    r=f.cross(U)
    m.beam('44494C',base,top,.099,.047)
    m.beam('33383B',base,base+U*.8,.175,.12)
    for sign in [-1,1]:
        tip=top+U*.8+r*sign*1.85
        m.beam('43474A',top,tip,.05,.04)
        m.box('42474C',tip,1.16,.5,.12,f)
        glow.box('FFF1CB',tip-U*.17,1.04,.46,.225,f)

def disc(mesh,c,o,x,y,n=12):
    last=o+x
    for i in range(1,n+1):
        a=2*pi*i/n
        p=o+x*cos(a)+y*sin(a)
        mesh.face(c,o,last,p)
        last=p

def road_details(m,s):
    # Drain grilles, surface repairs and arrows aligned to the local road axes.
    f=tangent(s+2)
    r=f.cross(U)
    if s%32==0:
        m.strip('353639',s+.45,s+1.18,-9.5,-9.02,.013)
        for i in range(7):
            t=s+.49+i*.1
            m.strip('60605D',t,t+.045,-9.47,-9.05,.018)
    if s%96==36:
        o=at(s+1,5.68,.013)
        disc(m,'303033',o,r*.4,f*.4,16)
        disc(m,'565451',o+U*.004,r*.36,f*.36,16)
        disc(m,'3B3B3B',o+U*.007,r*.32,f*.32,16)
        for j in range(-2,3):
            m.box('65635D',o+U*.009+r*(j*.109),.03,.53-abs(j)*.057,.005,f)
    if s%48==20:
        x=-7.12 if s%96==20 else 3.5
        m.strip('404043',s+.19,s+2.39,x-.86,x+.69,.009)
    if s%144 in (20,120):
        side=-1 if s%144==120 else 1
        for lane in (1.92,5.06,8.21):
            a=at(s+2,lane*side,.017)
            d=f*(-side)
            across=r*(-side)
            m.box('D6D2C6',a-d*.7,.18,2.37,.004,f)
            m.face('D6D2C6',a+d*.47-across*.57,a+d*.47+across*.57,a+d*1.87)
    if s%60==0 and s:
        disc(m,'8D8173',at(s,-19,.01),r*.55,f*1.41)
    if s%24==0:
        disc(m,'837769',at(s+3,-10.7,.011),r*.32,f*.32)
    if s%32==0:
        disc(m,'887B68',at(s+10,-11.58,.009),r*.55,f*.55)
        disc(m,'62523A',at(s+10,-11.58,.014),r*.43,f*.43)

def build(parent):
    rng=Random(231)
    models=pods()
    surfaces=node(parent)
    surfaces.setName('paved-surfaces')
    bulbs=[]
    for block in range(0,int(length),128):
        m=Mesh('promenade')
        road=Mesh('road')
        glow=Mesh('lamp glass')
        rocks=node(parent)
        for s in range(block,min(block+128,int(length)),4):
            road_details(m,s)
            road.strip('48484A',s,s+4,-10,80)
            road.strip('B7AA99',s,s+4,-22,-10)
            for k in range(-21,-10,2):
                m.strip('948677',s,s+4,k,k+.025,.004)
            for k in range(4):
                m.strip('958777',s+k,s+k+.023,-22,-10,.004)
            m.strip('B36D52',s,s+4,-11,-10.45,.006)
            m.strip('B36D52',s,s+4,-21.6,-21.05,.006)
            m.strip('D9AC48',s,s+4,-10,-9.84,.01)
            for side in (-1,1):
                for lane in (1,2):
                    x=side*(lane*3.15+.35)
                    if s%8==0 and 8<s%144<132:
                        m.strip('DEDACB',s,s+3,x-.067,x+.067,.016)
                if 4<s%144<136:
                    m.strip('DBD9CA',s,s+4,side*9.56-.06,side*9.56+.06,.018)
            f=tangent(s+2)
            if 12<=s%144<132:
                for i in (1,3):
                    m.box('D59834' if i==1 else '302F2E',at(s+i,0,.135),.54,2.015,.27,f)
                m.box('EFEBDD',at(s+2,0,.282),.32,.1,.026,f)
            if s%144==8:
                for j in range(-9,10):
                    m.strip('D8D5C8',s,s+2.8,j-.24,j+.24,.022)
            if s%24==0:lamp(m,glow,s+3)
            if s%32==0:palm(m,s+10,-11.58,rng)
            if s%60==0 and s:bench(m,s)
            if s<3104:
                m.box('756D66',at(s+2,-22,-.87),.53,4.09,2.5,f)
                m.box('AE9F8C',at(s+2,-22,.406),.61,4.08,.115,f)
                for x in (-23,-24.75,-26.5,-28.25):
                    for i in (0,2):
                        p=rng.choice(models[:2] if x>-26 else models[2:]).copyTo(rocks)
                        p.setPos(at(s+i+rng.random(),x+rng.uniform(-.43,.43),rng.uniform(-.72,-.25)+(x+23)*.155))
                        p.setHpr(rng.random()*360,rng.random()*360,rng.random()*360)
                        p.setScale(rng.uniform(.8,1.17))
            else:
                m.strip('CCAE7F',s,s+4,-70,-22,-.72,0)
                m.strip('A18A6D',s,s+4,-97,-70,-2.15,-.72)
                if s%48==0:palm(m,s+10,-29,rng)
        if block==0 or block+128>=length:
            s=.7 if block==0 else length-.7
            for i in range(-20,80,4):
                m.box('D19D40' if i%8==0 else '303132',at(s,i,.51),4.01,.75,1.02,tangent(s))
        m.finish(parent)
        road.finish(surfaces).setTag('surface','road')
        bulbs.append(glow.finish(parent))
        if rocks.getNumChildren():batch(rocks)
    return bulbs


