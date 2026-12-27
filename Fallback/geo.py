from panda3d.core import *
from math import *
from pathlib import Path
from functools import lru_cache
here=Path(__file__).resolve().parent
path=here/'centerline.csv'
if not path.exists():path=here.parent/'GIS'/'centerline.csv'
pts=[Point3(*map(float,line.split(',')[1:]),0) for line in path.read_text().splitlines()[1:]]
length=(len(pts)-1)*16.
def center(s):
 i=max(0,min(len(pts)-2,int(s/16)))
 return pts[i]+(pts[i+1]-pts[i])*(s/16-i)
def tangent(s):return (center(s+10)-center(s-10)).normalized()
def heading(s):
 d=tangent(s);return degrees(atan2(-d.x,d.y))
def at(s,x=0,z=0):
 d=tangent(s);return center(s)+Vec3(d.y*x,-d.x*x,z)
def nearest(p):
 i=min(range(len(pts)),key=lambda i:(pts[i]-p).lengthSquared())
 s=min(length,max(0,i*16+(p-pts[i]).dot(tangent(i*16))))
 t=tangent(s);return s,(p-center(s)).dot(Vec3(t.y,-t.x,0))
def node(parent,pos=(0,0,0)):
 n=parent.attachNewNode('part');n.setPos(*pos);return n
@lru_cache(None)
def color(c):
 if isinstance(c,str):return tuple(v/255 for v in bytes.fromhex(c.strip('#')))+(1,)
 return c
def shape(n):
 v=GeomVertexData('mesh',GeomVertexFormat.getV3n3(),Geom.UHStatic)
 w=GeomVertexWriter(v,'vertex');k=GeomVertexWriter(v,'normal');tr=GeomTriangles(Geom.UHStatic)
 def face(*a):
  i=w.getWriteRow();normal=(a[1]-a[0]).cross(a[2]-a[0]).normalized()
  for p in a:w.addData3(p);k.addData3(normal)
  for j in range(1,len(a)-1):tr.addVertices(i,i+j,i+j+1)
 r=sqrt(.5) if n==4 else .5
 b=[Vec3(r*cos((2*i+1)*pi/n),r*sin((2*i+1)*pi/n),-.5) for i in range(n)]
 t=[p+Vec3(0,0,1) for p in b]
 face(*t);face(*reversed(b))
 for i in range(n):face(b[i-1],b[i],t[i],t[i-1])
 g=Geom(v);g.addPrimitive(tr);m=GeomNode('mesh');m.addGeom(g);return m
cube=shape(4);tube=shape(16)
def box(parent,pos,size,c,mesh=cube):
 a=parent.attachNewNode(mesh.makeCopy());a.setPos(*pos);a.setScale(*size);a.setColor(*color(c));return a
def cyl(parent,pos,size,c):return box(parent,pos,size,c,tube)
def batch(root):
 root.clearModelNodes();root.flattenStrong();return root
