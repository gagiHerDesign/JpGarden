Shader "Garden/Ripple Water" {
Properties {
_BaseColor("Water tint", Color)=(0.055,0.24,0.22,1)
_ReflectionColor("Sky sheen", Color)=(0.55,0.64,0.62,1)
_RippleScale("Ripple density",Float)=3.5
_RippleStrength("Ripple strength",Range(0,1))=0.28
_WaveHeight("Wave height",Range(0,.2))=.045
}
SubShader { Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
Pass { Tags {"LightMode"="UniversalForward"}
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma multi_compile_fog
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
CBUFFER_START(UnityPerMaterial)
float4 _BaseColor,_ReflectionColor;float _RippleScale,_RippleStrength,_WaveHeight;
CBUFFER_END
struct A {float4 positionOS:POSITION;};
struct V {float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;float fog:TEXCOORD1;};
V vert(A v){V o;o.world=TransformObjectToWorld(v.positionOS.xyz);o.world.y+=_WaveHeight*(sin(o.world.x*1.3+o.world.z*.8+_Time.y*1.2)+.45*sin(o.world.z*2.1-o.world.x*.7-_Time.y*.9));o.positionCS=TransformWorldToHClip(o.world);o.fog=ComputeFogFactor(o.positionCS.z);return o;}
half4 frag(V i):SV_Target {
float2 p=i.world.xz*_RippleScale;float t=_Time.y;
float x=cos(p.x*1.7+p.y*.8+t*.65)*.5+cos(p.x*3.1-p.y*1.9-t*.43)*.22;
float z=sin(p.y*2.3-p.x*.6+t*.48)*.5+sin(p.y*4.1+p.x*2.2+t*.7)*.18;
float3 n=normalize(float3(x*_RippleStrength,1,z*_RippleStrength));
float3 view=GetWorldSpaceNormalizeViewDir(i.world);Light light=GetMainLight();
float fresnel=pow(1-saturate(dot(n,view)),3);
float glint=pow(saturate(dot(n,normalize(light.direction+view))),160);
float streak=pow(saturate(sin(p.x*.6+p.y*2.8+t*.5)*.5+.5),18)*.035;
float3 base=_BaseColor.rgb*(.8+.2*saturate(dot(n,light.direction)));
// Keep reflections tinted when the pond changes to red.
float3 sheen=lerp(_ReflectionColor.rgb,_BaseColor.rgb*1.5,.45);
float3 col=lerp(base,sheen,fresnel*.55)+light.color*glint*.55+_BaseColor.rgb*streak;
return half4(MixFog(col,i.fog),1);
}
ENDHLSL
}}
}
