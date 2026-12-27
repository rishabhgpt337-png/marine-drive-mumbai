#version 130
in vec2 uv;
out vec4 frag;
uniform vec3 forward,rightv,upv,eye,sun,zen,horizon;
uniform vec4 coast;
uniform float beach;
uniform float tm,night,rain;
float hash(vec2 p){vec3 q=fract(p.xyx*vec3(.1031,.103,.0973));q+=dot(q,q.yzx+33.33);return fract((q.x+q.y)*q.z);}
float n(vec2 p){vec2 a=floor(p),f=fract(p);f=f*f*(3.-2.*f);return mix(mix(hash(a),hash(a+vec2(1,0)),f.x),mix(hash(a+vec2(0,1)),hash(a+1.),f.x),f.y);}
float fb(vec2 p){return .53*n(p)+.27*n(p*2.2)+.13*n(p*4.8)+.07*n(p*10.);}
void main(){
vec3 d=normalize(forward+uv.x*rightv+uv.y*upv);
float h=abs(d.z),t=tm;
vec3 warm=mix(vec3(1.,.62,.31),vec3(.67,.77,1.),night);
float a=max(dot(vec3(d.xy,h),sun),0.);
vec3 sky=mix(horizon,zen,pow(min(1.,h*1.7),.52));
float glow=pow(a,18.)*.42+pow(a,260.)*.5;
sky+=warm*glow*(1.-rain);
if(d.z>=0.){
vec2 q=d.xy/(h+.06);
float c=fb(q*vec2(1.2,2.2)+vec2(t*.009,0.));
sky=mix(sky,mix(horizon,vec3(.41,.44,.52),.38)*(.65+c*.48),smoothstep(.45-rain*.27,.74,c)*.58);
sky+=night*step(.9984,hash(floor(q*240.)))*smoothstep(.1,.4,h);
sky+=mix(vec3(1.,.91,.65),vec3(.83,.9,1.),night)*smoothstep(.99989,.99994,a)*(1.-rain);
frag=vec4(sky,1.);return;}
float dist=(eye.z+1.)/h;
vec2 p=eye.xy+dist*d.xy;
float chop=1.+rain*1.3;
vec2 v=p*vec2(.62,.25);
float swell=sin(dot(p,vec2(1.2,.42))-t*1.65+2.*n(v*.4));
float rip=fb(v*3.+vec2(-t*.58,t*.19))-.5;
float rip2=fb(v.yx*4.+vec2(t*.31,-t*.93))-.5;
vec3 norm=normalize(vec3((rip*.55+swell*.06)*chop,rip2*.39*chop,1.));
float fres=pow(1.-max(0.,dot(norm,-d)),4.);
vec3 ref=reflect(d,norm);
float glint=max(0.,dot(ref,sun));
vec3 water=mix(vec3(.055,.19,.215)*(1.-night*.78),sky,.14+fres*.54+rip*.29);
water+=warm*(pow(glint,230.)*.6+pow(glint,1400.)*1.5)*(1.-rain);
float off=-dot(p-coast.xy,coast.zw);
float run=sin(t*1.52+n(p*.17)*3.)*1.6;
float depth=off-mix(28.,76.,beach)-run;
float foam=(1.-smoothstep(.4,4.,abs(depth+rip*3.)))*smoothstep(-.12,.16,rip2+.1*swell);
water=mix(water,vec3(.85,.88,.87)*(1.-.7*night),foam*.8*(1.-smoothstep(35.,90.,dist)));
water+=smoothstep(.31,.49,rip+.16*swell)*.45*(1.-night*.8);
frag=vec4(mix(water,horizon,smoothstep(170.,1750.,dist)),1.);
}
