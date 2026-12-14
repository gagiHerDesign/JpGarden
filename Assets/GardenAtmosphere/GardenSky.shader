Shader "Garden/Evening Cloud Sky" {
Properties {
_Zenith("Upper sky",Color)=(0.12,0.21,0.32,1)
_Horizon("Horizon",Color)=(0.76,0.57,0.43,1)
_CloudColor("Clouds",Color)=(0.58,0.57,0.57,1)
}
SubShader {Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"}
Cull Off ZWrite Off
Pass {
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
float4 _Zenith,_Horizon,_CloudColor;
struct V{float4 position:SV_POSITION;float3 dir:TEXCOORD0;};
V vert(float4 p:POSITION){V o;o.position=UnityObjectToClipPos(p);o.dir=p.xyz;return o;}
float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
float noise(float2 p){float2 a=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(a),hash(a+float2(1,0)),f.x),lerp(hash(a+float2(0,1)),hash(a+1),f.x),f.y);}
float fbm(float2 p){float n=0,w=.5;for(int j=0;j<4;j++){n+=noise(p)*w;p=p*2.03+13.1;w*=.5;}return n;}
float4 frag(V i):SV_Target {
float3 d=normalize(i.dir);float h=saturate(d.y);
float3 col=lerp(_Horizon.rgb,_Zenith.rgb,pow(h,.55));
float2 uv=d.xz/max(.18,d.y+.3)*1.7+float2(_Time.y*.003,0);
float cloud=smoothstep(.47,.72,fbm(uv*2.2))*smoothstep(0,.18,h);
col=lerp(col,_CloudColor.rgb,cloud*.65);
float3 sun=normalize(float3(-.55,.18,.7));float glow=pow(saturate(dot(d,sun)),18);
col+=float3(.24,.12,.045)*glow;
return float4(col,1);
}
ENDHLSL
}}
}
