Shader "Marine Drive/MumbaiSky" {
 Properties {
 _Haze ("Horizon",Color) = (1,.53,.31,1)
 _Sun ("Sun", Vector) = (-1,.03,.15,0)
 _Night ("Night", Float) = 0
 _Rain ("Rain", Float) = 0
 }
 SubShader {
 Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
 Cull Off ZWrite Off
 Pass {
 HLSLPROGRAM
 #pragma vertex Vert
 #pragma fragment Frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 float4 _Haze,_Sun; float _Night,_Rain;
 struct V {float4 position:SV_POSITION;float3 d:TEXCOORD0;};
 V Vert(float3 pos:POSITION){V o;o.position=TransformObjectToHClip(pos);o.d=pos;return o;}
 float hash(float2 p){float3 q=frac(p.xyx*float3(.1031,.103,.0973));q+=dot(q,q.yzx+33.33);return frac((q.x+q.y)*q.z);}
 float n(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);
 return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);}
 half4 Frag(V i):SV_Target{
 float3 d=normalize(i.d);float h=max(d.y,0);
 float3 sun=normalize(lerp(_Sun.xyz,float3(-.4,.6,.35),_Night));
 float a=saturate(dot(d,sun));
 float2 q=d.xz/(h+.07)+_Time.y*.009;
 float c=.52*n(q)+.27*n(q*2.3)+.14*n(q*4.9)+.07*n(q*10);
 float3 col=lerp(_Haze.rgb,lerp(float3(.052,.18,.42),float3(.002,.005,.024),_Night),sqrt(saturate(h*1.6)));
 col+=float3(1,.52,.19)*pow(a,24)*.48*(1-_Night);
 col=lerp(col,lerp(_Haze.rgb,float3(.29,.31,.34),.4)*(.5+.68*c),smoothstep(.46-.3*_Rain,.76,c)*.61);
 col+=_Night*step(.9985,hash(floor(d.xz/(h+.07)*280)))*smoothstep(.05,.45,h);
 col+=lerp(float3(1,.82,.55),float3(.55,.7,1),_Night)*(smoothstep(.99985,.99993,a)*2+pow(a,260)*.48)*(1-_Rain);
 return half4(col,1);}
 ENDHLSL
 }
 }
}
