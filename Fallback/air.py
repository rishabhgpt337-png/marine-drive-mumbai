from geo import *
vert="""#version 130
in vec4 p3d_Vertex;
out vec2 uv;
void main(){uv=p3d_Vertex.xz;gl_Position=vec4(uv,.999999,1.);}
"""
def setup(b):
 cm=CardMaker('Arabian Sea');cm.setFrameFullscreenQuad()
 b.sky=b.render.attachNewNode(cm.generate());b.sky.node().setBounds(OmniBoundingVolume());b.sky.node().setFinal(True)
 b.sky.setBin('background',0);b.sky.setDepthWrite(False);b.sky.setDepthTest(False)
 b.sky.setShader(Shader.make(Shader.SL_GLSL,vert,(here/'sky.frag').read_text()))
 b.fog=Fog('sea haze');b.render.setFog(b.fog)
 b.fill=AmbientLight('bounce');b.sun=DirectionalLight('sun')
 b.render.setLight(b.render.attachNewNode(b.fill));b.render.setLight(b.render.attachNewNode(b.sun))
def blend(a,b,t):return Vec3(*a)*(1-t)+Vec3(*b)*t
def update(b,dt):
 s=b.sky.setShaderInput
 q=b.cam.getQuat(b.render);f=b.camLens.getFov()
 s('eye',b.cam.getPos(b.render));s('rightv',q.getRight()*tan(radians(f.x/2)));s('upv',q.getUp()*tan(radians(f.y/2)));s('forward',q.getForward())
 t=b.clock;h=sin((t-6.65)*pi/12);n=b.night=min(1,max(0,(.055-h)*6));r=b.rain;d=min(1,max(0,h*2.7))
 sun=Vec3(cos((t-6.65)*pi/12),.18,max(.023,h) if n<.6 else .32).normalized()
 z=blend(blend((.22,.32,.51),(.16,.45,.76),d),(.012,.022,.062),n)
 a=blend(blend((1,.58,.33),(.82,.88,.93),d),(.121,.153,.259),n)
 z=blend(z,(.22,.26,.31),r*.72);a=blend(a,(.45,.51,.55),r*.8)
 for key,value in dict(tm=b.elapsed,night=n,rain=r,sun=sun,zen=z,horizon=a).items():s(key,value)
 b.fog.setColor(*a);b.fog.setExpDensity(.0018+r*.005)
 b.fill.setColor(Vec4(*blend((.63,.62,.65),(.22,.26,.39),n),1))
 b.sun.setDirection(-sun);b.sun.setColor(Vec4(*blend((.59,.39+.16*d,.2+.32*d),(.07,.1,.17),n)*(1-r*.7),1))
 for lamp in b.lamps:
  lamp.setLightOff();lamp.setColorScale(1+n,1+n*.6,1+n*.18,1)

