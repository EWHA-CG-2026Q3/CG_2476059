Shader "Final/BlinnRim" {
Properties {
_BaseMap("Base Map",2D)="white"{} _BaseColor("Base Color",Color)=(.6,.5,.3,1)
_BumpMap("Normal Map",2D)="bump"{} _OcclusionMap("Occlusion Map",2D)="white"{}
_Shininess("Shininess",Range(4,128))=40 _RimColor("Rim Color",Color)=(.2,.45,.5,1)
_Steps("Toon Steps",Range(2,6))=3
}
SubShader { Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" } Cull Off
Pass { Name "Forward" Tags {"LightMode"="UniversalForward"}
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma multi_compile _ _ADDITIONAL_LIGHTS
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
TEXTURE2D(_BumpMap);SAMPLER(sampler_BumpMap);
TEXTURE2D(_OcclusionMap);SAMPLER(sampler_OcclusionMap);
CBUFFER_START(UnityPerMaterial)
float4 _BaseMap_ST;float4 _BaseColor;float4 _RimColor;float _Shininess;float _Steps;
CBUFFER_END
struct A{float4 positionOS:POSITION;float3 normalOS:NORMAL;float4 tangentOS:TANGENT;float2 uv:TEXCOORD0;};
struct V{float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;float3 normalWS:TEXCOORD1;float4 tangentWS:TEXCOORD2;float2 uv:TEXCOORD3;};
V vert(A a){V o;o.positionWS=TransformObjectToWorld(a.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.positionWS);o.normalWS=TransformObjectToWorldNormal(a.normalOS);o.tangentWS=float4(TransformObjectToWorldDir(a.tangentOS.xyz),a.tangentOS.w*GetOddNegativeScale());o.uv=TRANSFORM_TEX(a.uv,_BaseMap);return o;}
half4 frag(V i):SV_Target{
float3 n0=normalize(i.normalWS),t=normalize(i.tangentWS.xyz);float3 b=normalize(cross(n0,t)*i.tangentWS.w);
float3 normalTS=UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,i.uv));
normalTS.xy*=.30; // Restrained brushed metal instead of large corrugated-looking ridges.
float3 N=normalize(t*normalTS.x+b*normalTS.y+n0*normalTS.z);
float3 V=normalize(GetCameraPositionWS()-i.positionWS);Light light=GetMainLight();float3 L=normalize(light.direction);
float3 base=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb*_BaseColor.rgb;
float ao=SAMPLE_TEXTURE2D(_OcclusionMap,sampler_OcclusionMap,i.uv).r;
// New combination: Blinn-Phong half-vector highlight plus view-dependent rim.
float diffuse=saturate(dot(N,L));float3 H=normalize(L+V);
float spec=pow(saturate(dot(N,H)),_Shininess)*step(.001,diffuse);
float rim=pow(1-saturate(dot(N,V)),3);
float3 color=base*(.20*ao+diffuse*light.color)+light.color*spec*.55+_RimColor.rgb*rim*.30;
// The desk lamp contributes through its real position and distance attenuation.
// This keeps the observation instruments in the same light as the pavilion.
#if defined(_ADDITIONAL_LIGHTS)
for(uint index=0u;index<GetAdditionalLightsCount();index++){
Light lamp=GetAdditionalLight(index,i.positionWS);
float d=saturate(dot(N,lamp.direction));
float s=pow(saturate(dot(N,normalize(lamp.direction+V))),_Shininess)*step(.001,d);
color+=(base*d+s*.55)*lamp.color*lamp.distanceAttenuation*lamp.shadowAttenuation;
}
#endif
return half4(color,1);}
ENDHLSL
}
UsePass "Universal Render Pipeline/Lit/ShadowCaster"
}}
