Shader "Marine Drive/Arabian Sea"
{
 Properties {
  _Sky("Horizon",Color)=(.55,.72,.85,1)
  _Sun("Solar direction",Vector)=(-1,.1,0,0)
  _Wet("Monsoon",Range(0,1))=0
  _Shore("Tangent origin and inward normal",Vector)=(0,0,1,0)
  _Edge("Shorebreak offset",Float)=27
  _Impact("Splash origin and clock",Vector)=(0,0,-9,0)
  _Chop("Surface ripple normal",2D)="gray"{}
  _PlanarTex("Planar reflection",2D)="black"{}
  _HasPlanar("Use planar reflection",Float)=0
 }
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+20" }
  Pass {
   Tags { "LightMode"="UniversalForward" }
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
   float4 _Sky,_Sun,_Shore,_Impact;
   float _Wet,_Edge,_HasPlanar;
   CBUFFER_END
   TEXTURE2D(_Chop);
   SAMPLER(sampler_Chop);
   TEXTURE2D(_PlanarTex);
   SAMPLER(sampler_PlanarTex);
   struct Varyings {
    float4 clipPos:SV_POSITION;
    float3 pos:TEXCOORD0;
    float3 field:TEXCOORD1;
    float4 screenPos:TEXCOORD2;
   };
   void Swell(float2 d,float k,float amp,float2 origin,float t,float lod,inout float3 p,inout float3 f){
     float angle=dot(d,origin)*k-t*sqrt(9.81*k);
     float h=sin(angle)*amp,q=cos(angle)*amp;
     p.xz+=d*q*.57*lod;p.y+=h*lod;
     f.xy+=d*(q*k);f.z+=h;
   }
   Varyings Vert(float3 local:POSITION){
     Varyings o;
     float3 p=TransformObjectToWorld(local);
     float2 origin=p.xz;
     float t=_Time.y*(1.+_Wet*.085);
     float distanceXZ=length(local.xz);
     float lod=1.-smoothstep(28.,136.,distanceXZ);
     float wind=1.+_Wet*.82;
     float3 f=0;
     Swell(float2(.943,.333),.49,.155*wind,origin,t,lod,p,f);
     Swell(float2(.65,-.76),.87,.077*wind,origin,t,lod,p,f);
     Swell(float2(.79,.613),1.43,.039*wind,origin,t,lod,p,f);
     Swell(float2(-.29,.957),2.1,.019*wind,origin,t,lod,p,f);
     o.field=f;o.pos=p;o.clipPos=TransformWorldToHClip(p);
     o.screenPos=ComputeScreenPos(o.clipPos);
     return o;
   }
   half4 Frag(Varyings v):SV_Target{
     float3 sight=_WorldSpaceCameraPos.xyz-v.pos;
     float dist=max(.01,length(sight));sight/=dist;
     float2 p=v.pos.xz;float t=_Time.y;
     float3 n0=SAMPLE_TEXTURE2D(_Chop,sampler_Chop,p*float2(.027,.018)+t*float2(-.022,.005)).rgb;
     float3 n1=SAMPLE_TEXTURE2D(_Chop,sampler_Chop,p.yx*float2(.078,.104)+t*float2(.026,-.041)).rgb;
     float3 n2=SAMPLE_TEXTURE2D(_Chop,sampler_Chop,p*float2(.0043,.0032)+t*float2(-.003,-.002)).rgb;
     float noise=.53*n2.z+.31*n0.z+.16*n1.z;
     float2 ripple=(n0.xy-.5)*.16+(n1.xy-.5)*.12+(n2.xy-.5)*.23;
     if(_Wet>.02){
       float rFade=1.-smoothstep(18.,65.,dist);
       float3 nr=SAMPLE_TEXTURE2D(_Chop,sampler_Chop,p*.31+float2(t*.17,-t*.13)).rgb;
       float ring=sin(nr.z*26.-t*11.)*smoothstep(.58,.92,nr.z);
       ripple+=float2(nr.x-.5,nr.y-.5)*(.28*_Wet*rFade)+ring*.09*_Wet*rFade;
     }
     float2 slope=v.field.xy+ripple*(1.+_Wet*.89);
     float3 normalWS=normalize(float3(-slope.x,1.,-slope.y));
     float f=.028+.972*pow(1.-saturate(dot(normalWS,sight)),5.);
     float3 reflection=reflect(-sight,normalWS);
     float3 sun=normalize(_Sun.xyz+float3(1e-6,0,0));
     float day=smoothstep(-.065,.15,sun.y);
     float offshore=-dot(p-_Shore.xy,_Shore.zw);
     // Local bathymetry approximation, steeper below the revetment than on the sand.
     float depth=max(0.,(offshore-_Edge+6.)*lerp(.49,.083,saturate((_Edge-27.)/49.)));
     float3 deep=float3(.009,.040,.063);
     float3 shallow=float3(.077,.144,.136);
     float3 through=lerp(deep,shallow,exp(-depth*.29))*(.085+.915*day)*(.84+.29*noise+.53*v.field.z);
     // Shallow water caustics near seawall base & Girgaon Chowpatty beach.
     float shoreFade=saturate(1.-depth/3.8)*(1.-smoothstep(45.,140.,dist));
     if(shoreFade>.01){
       float cA=SAMPLE_TEXTURE2D(_Chop,sampler_Chop,p*.19+t*float2(.031,.019)).z;
       float cB=SAMPLE_TEXTURE2D(_Chop,sampler_Chop,p.yx*.23-t*float2(.024,.037)).z;
       float caustic=pow(saturate(1.-abs(cA-cB)*4.2),3.0);
       through+=float3(.14,.27,.24)*caustic*shoreFade*day*(1.-_Wet*.65)*.55;
     }
     // Subsurface wave-crest forward scattering toward solar vector.
     float sss=pow(saturate(dot(-sight,sun)),4.0)*saturate(v.field.z*2.6+.32)*(1.-_Wet*.75);
     through+=float3(.05,.32,.27)*sss*day*.85;
     float3 skyRef=lerp(_Sky.rgb,_Sky.rgb*float3(.34,.57,.87),smoothstep(.03,.63,reflection.y));
     float3 reflected=skyRef;
     if(_HasPlanar>.5){
       float2 suv=v.screenPos.xy/max(.0001,v.screenPos.w);
       suv+=slope*float2(.055,.042);
       suv=clamp(suv,float2(.003,.003),float2(.997,.997));
       float3 planar=SAMPLE_TEXTURE2D(_PlanarTex,sampler_PlanarTex,suv).rgb;
       reflected=lerp(skyRef,planar,.72);
     }
     float3 water=lerp(through,reflected*.85,f);
     float sunDot=saturate(dot(reflection,sun));
     float3 gold=lerp(float3(1.,.43,.12),float3(1.,.92,.71),saturate(sun.y*3.));
     water+=gold*day*(1.-_Wet*.9)*(.27*pow(sunDot,50.)+2.65*pow(sunDot,650.));
     float breaks=1.-smoothstep(.25,4.2,abs(offshore-_Edge+v.field.z*8.+(noise-.5)*3.8));
     float dt=max(0.,t-_Impact.z);
     float hit=1.-smoothstep(.2,3.2,abs(length(p-_Impact.xy)-dt*2.1));
     float wash=hit*exp(-dt*1.3)*_Impact.w;
     float crest=smoothstep(.2,.305,v.field.z+.08*(noise-.5));
     float bubbles=smoothstep(.32,.64,noise+.19*v.field.z+.17*wash);
     float foam=saturate((breaks*.95+wash+crest*.62)*bubbles)*(1.-smoothstep(60.,195.,dist));
     water=lerp(water,float3(.74,.81,.805)*(.052+.948*day),foam);
     float haze=1.-exp(-dist*(.00195+_Wet*.0045));
     return half4(lerp(water,_Sky.rgb,haze),1.);
   }
   ENDHLSL
  }
 }
}
