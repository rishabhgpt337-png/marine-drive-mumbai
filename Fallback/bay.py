"""Background blocks, distant lamps and seaward foam."""
from geo import *
from coast import Mesh
import random
vert="""#version 130
uniform mat4 p3d_ModelViewProjectionMatrix;
uniform vec3 eye;
in vec4 p3d_Vertex;
in vec4 p3d_Color;
out vec4 tint;
out float dist;
void main(){
 tint=p3d_Color; dist=length(eye-p3d_Vertex.xyz);
 gl_Position=p3d_ModelViewProjectionMatrix*p3d_Vertex;
 gl_Position.z=min(gl_Position.z,.999997*gl_Position.w);
}
"""
frag="""#version 130
in vec4 tint;
in float dist;
uniform vec3 haze;
uniform float night,rain;
out vec4 outColor;
void main(){
 if(dist<580.)discard;
 float mist=exp(-dist*(.00088+rain*.004));
 vec3 col=mix(haze,tint.rgb*(1.-.85*night),mist);
 if(tint.r>.9)col=mix(col,vec3(1.,.69,.34),night*min(1.,mist*8.));
 outColor=vec4(col,1.);
}
"""
def setup(b):
 m=Mesh('Back Bay')
 rng=random.Random(391)
 for s in range(0,int(length),24):
  t=tangent(s)
  h=rng.uniform(18,42)+(rng.uniform(18,70) if rng.random()<.21 else 0)
  m.box(rng.choice(['515b69','736863','6b7177']),at(s,48,h/2-1),44,24,h,t)
  m.box('42485a',at(s,0,-2),62,26,4,t)
  m.box('ffbe68',at(s,-10,9),3,5.8,3,t)
  if h>50:
   for j in range(3):m.box('ffbc60',at(s+j*5,25,rng.uniform(10,h-4)),2,6,2,t)
 b.distant=m.finish(b.render);b.distant.node().setBounds(OmniBoundingVolume());b.distant.node().setFinal(True)
 b.distant.setShader(Shader.make(Shader.SL_GLSL,vert,frag))
def update(b):
 a=b.distant.setShaderInput
 a('eye',b.camera.getPos());a('haze',b.fog.getColor().getXyz());a('night',float(b.night));a('rain',float(b.rain))
 p=center(b.s);t=tangent(b.s)
 b.sky.setShaderInput('coast',Vec4(p.x,p.y,t.y,-t.x))
 b.sky.setShaderInput('beach',float(b.s>=3104))

