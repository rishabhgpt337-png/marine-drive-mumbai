Shader "Marine Drive/Arabian Sea"
{
    Properties
    {
        _Sky("Horizon",Color)=(0.55,0.72,0.85,1)
        _Sun("Solar direction",Vector)=(-1,0.1,0,0)
        _Wet("Monsoon",Range(0,1))=0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+20" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Sky;
            float4 _Sun;
            float _Wet;
            CBUFFER_END
            struct Varyings
            {
                float4 clipPos : SV_POSITION;
                float3 pos : TEXCOORD0;
            };
            Varyings Vert(float3 p : POSITION)
            {
                Varyings v;
                v.pos=TransformObjectToWorld(p);
                v.clipPos=TransformWorldToHClip(v.pos);
                return v;
            }
            float Hash(float2 p)
            {
                float3 q=frac(float3(p.xyx)*float3(.1031,.1030,.0973));
                q+=dot(q,q.yzx+33.33);
                return frac((q.x+q.y)*q.z);
            }
            float Noise(float2 p)
            {
                float2 i=floor(p),f=frac(p);
                f=f*f*(3.-2.*f);
                return lerp(lerp(Hash(i),Hash(i+float2(1,0)),f.x),
                    lerp(Hash(i+float2(0,1)),Hash(i+1),f.x),f.y);
            }
            half4 Frag(Varyings v) : SV_Target
            {
                float3 view=_WorldSpaceCameraPos.xyz-v.pos;
                float dist=max(.01,length(view));
                view/=dist;
                float t=_Time.y*(.84+_Wet*.43);
                float2 p=v.pos.xz;
                float2 swell=float2(dot(p,float2(.82,.28))-1.36*t,
                                  dot(p,float2(-.67,.83))-1.16*t);
                float2 jitter=float2(Noise(p*.49+float2(-.45,.25)*t),Noise(p.yx*.92-t*.43))-.5;
                float detail=1.-smoothstep(32.,145.,dist);
                float2 fine=detail*(float2(Noise(p*float2(5.,2.7)-t*1.1),Noise(p.yx*4.+t*1.36))-.5);
                float2 slope=.085*cos(swell+jitter)+.043*sin(swell.yx*2.15+jitter*2.)+.21*jitter+.16*fine;
                slope*=1.+_Wet*.85;
                float3 n=normalize(float3(slope.x,1.,slope.y));
                float fresnel=.035+.965*pow(1.-saturate(dot(n,view)),4.);
                float3 sun=normalize(_Sun.xyz+float3(1e-6,0,0));
                float light=smoothstep(-.04,.12,sun.y);
                float3 water=lerp(float3(.002,.007,.014),float3(.018,.081,.108),light);
                water*=.81+.33*sin(swell.x+jitter.y);
                float3 sky=_Sky.rgb;
                float3 result=lerp(water,sky*(.52+.38*saturate(view.y)),fresnel);
                float glint=saturate(dot(reflect(-view,n),sun));
                float3 tint=lerp(float3(1.,.44,.12),float3(1.,.93,.74),saturate(sun.y*3.));
                result+=tint*light*(1.-_Wet*.85)*(.35*pow(glint,45.)+1.95*pow(glint,510.));
                float crest=sin(swell.x+jitter.x)+.55*sin(swell.y+jitter.y)+fine.y;
                float foam=smoothstep(1.44-_Wet*.2,1.7,crest)*detail;
                result=lerp(result,.69*sky,foam);
                float haze=1.-exp(-dist*(.0019+.004*_Wet));
                return half4(lerp(result,sky,haze),1.);
            }
            ENDHLSL
        }
    }
}
