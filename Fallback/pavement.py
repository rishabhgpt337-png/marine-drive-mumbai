"""Shared material for road surfaces plus one batched draw for streetlight halos."""
from panda3d.core import (Geom,GeomVertexData,GeomVertexFormat,GeomVertexWriter,GeomTriangles,
                         GeomNode,Shader,Texture,ColorBlendAttrib,Vec3,Vec4)
from geo import at,length
from random import Random
vert="""#version 130
uniform mat4 p3d_ModelViewProjectionMatrix;
in vec4 p3d_Vertex;
in vec4 p3d_Color;
in vec2 p3d_MultiTexCoord0;
out vec3 pos,tint;
out vec2 road;
void main(){
 pos=p3d_Vertex.xyz;
 tint=p3d_Color.rgb;
 road=p3d_MultiTexCoord0;
 gl_Position=p3d_ModelViewProjectionMatrix*p3d_Vertex;
}
"""
frag="""#version 130
in vec3 pos,tint;
in vec2 road;
uniform sampler2D grain;
uniform vec3 viewPos,lightCol,hazeCol;
uniform vec4 car,bike;
uniform float dark,water;
uniform vec2 beams;
float cone(vec4 pose){vec2 off=pos.xy-pose.xy;float front=dot(off,pose.zw);float lateral=abs(dot(off,vec2(-pose.w,pose.z)));return smoothstep(.6,3.,front)*(1.-smoothstep(9.,39.,front))*(1.-smoothstep(.16,.48,lateral/max(1.,front)));}
out vec4 result;
float shadow(vec4 pose,vec2 radius){
 vec2 d=pos.xy-pose.xy;
 vec2 q=vec2(dot(d,pose.zw),dot(d,vec2(-pose.w,pose.z)))/radius;
 q*=q;
 return 1.-smoothstep(.15,2.1,dot(q,q));
}
void main(){
 float dist=length(viewPos-pos);
 vec3 eye=(viewPos-pos)/max(.01,dist);
 bool tile=road.x< -9.999;
 float fine=texture(grain,pos.xy*.31).r-.5;
 float mid=texture(grain,pos.xy*.031).r-.5;
 float broad=texture(grain,pos.xy*.0026).r-.5;
 float slope=texture(grain,pos.xy*.00071).r-.5;
 vec3 base=tint*(1.+fine*.38+mid*.13+broad*.055+slope*.08);
 if(tile){
    float slab=texture(grain,(floor(road*vec2(.5,1.))+.5)/256.).r;
    base*=.92+slab*.095;
    base*=.72+.28*smoothstep(.2,1.,road.x+22.);
 } else {
    float track=abs(mod(abs(road.x)-.36,3.15)-1.575);
    base*=.91+.09*smoothstep(.05,.42,abs(track-.76));
 }
 vec2 lamp=vec2(road.x+10.7,mod(road.y+9.,24.)-12.);
 lamp.x*=.87;
 float pool=exp(-.022*dot(lamp,lamp));
 vec3 illum=lightCol+dark*pool*vec3(.88,.57,.265);
 illum+=vec3(.72,.81,.9)*(beams.x*cone(car)+beams.y*cone(bike));
 vec3 col=base*illum;
 float wetness=water*clamp(.6+broad*.65+slope*.55,.08,1.);
 float grazing=pow(1.-clamp(eye.z,0.,1.),3.);
 vec3 reflected=hazeCol*(.49+.24*grazing)+dark*pool*vec3(.85,.49,.16);
 col=mix(col,reflected,wetness*(.2+.53*grazing));
 col*=1.-.74*max(shadow(car,vec2(2.27,1.025)),shadow(bike,vec2(1.13,.56)));
 float haze=exp(-dist*(.0018+water*.005));
 result=vec4(mix(hazeCol,col,haze),1.);
}
"""
halovert="""#version 130
uniform mat4 p3d_ModelViewMatrix,p3d_ProjectionMatrix;
in vec4 p3d_Vertex;
in vec2 p3d_MultiTexCoord0;
out vec2 coord;
out float falloff;
void main(){
 vec4 eye=p3d_ModelViewMatrix*p3d_Vertex;
 coord=p3d_MultiTexCoord0;
 eye.xy+=coord*clamp(-eye.z*.042,2.1,6.);
 eye.z+=.35;
 falloff=1.-smoothstep(120.,850.,-eye.z);
 gl_Position=p3d_ProjectionMatrix*eye;
}
"""
halofrag="""#version 130
uniform float dark;
in float falloff;
in vec2 coord;
out vec4 result;
void main(){
 float d=length(coord);
 float core=exp(-d*11.)*.91+exp(-d*d*4.8)*.135;
 result=vec4(vec3(1.,.64,.265)*dark*core*falloff,1.);
}
"""
def setup(b):
    b.paving=b.render.find('**/paved-surfaces')
    b.paving.setShader(Shader.make(Shader.SL_GLSL,vert,frag))
    tex=Texture('asphalt')
    tex.setup2dTexture(256,256,Texture.T_unsigned_byte,Texture.F_red)
    tex.setRamImage(Random(484).getrandbits(256*256*8).to_bytes(256*256,'little'))
    tex.setMinfilter(Texture.FT_linear_mipmap_linear)
    tex.setAnisotropicDegree(2)
    b.paving.setShaderInput('grain',tex)
    data=GeomVertexData('halos',GeomVertexFormat.getV3t2(),Geom.UHStatic)
    v=GeomVertexWriter(data,'vertex')
    uv=GeomVertexWriter(data,'texcoord')
    tr=GeomTriangles(Geom.UHStatic)
    for s in range(3,int(length),24):
        for x in (-12.55,-8.85):
            p=at(s,x,8.82)
            i=v.getWriteRow()
            for a in [(-1,-1),(1,-1),(1,1),(-1,1)]:
                v.addData3(p)
                uv.addData2(*a)
            tr.addVertices(i,i+1,i+2)
            tr.addVertices(i,i+2,i+3)
    g=Geom(data)
    g.addPrimitive(tr)
    n=GeomNode('streetlight halos')
    n.addGeom(g)
    b.halos=b.render.attachNewNode(n)
    b.halos.setAttrib(ColorBlendAttrib.make(ColorBlendAttrib.M_add,ColorBlendAttrib.O_one,ColorBlendAttrib.O_one))
    b.halos.setDepthWrite(False)
    b.halos.setBin('transparent',29)
    b.halos.setShader(Shader.make(Shader.SL_GLSL,halovert,halofrag))

def update(b):
    s=b.paving.setShaderInput
    s('viewPos',b.cam.getPos(b.render))
    s('hazeCol',b.fog.getColor().getXyz())
    s('lightCol',b.fill.getColor().getXyz()+b.sun.getColor().getXyz()*max(0,-b.sun.getDirection().z))
    s('dark',float(b.night))
    s('water',float(b.rain))
    s('beams',float(b.rides[0].lights or b.night>.5),float(b.rides[1].lights or b.night>.5))
    for key,r in zip(('car','bike'),b.rides):
        p=r.root.getPos()
        d=r.root.getQuat().getForward()
        s(key,Vec4(p.x,p.y,d.x,d.y))
    if b.night>.001:
        b.halos.show()
        b.halos.setShaderInput('dark',float(b.night))
    else:b.halos.hide()
