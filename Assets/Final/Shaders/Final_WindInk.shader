Shader "Final/WindInk"
{
    Properties { _BaseColor("Wind tint",Color)=(.72,.91,.89,.8) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor;
            CBUFFER_END
            struct A {float4 positionOS:POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
            struct V {float4 positionCS:SV_POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
            V vert(A i){V o;o.positionCS=TransformObjectToHClip(i.positionOS.xyz);o.color=i.color;o.uv=i.uv;return o;}
            half4 frag(V i):SV_Target{
                half4 color=i.color*_BaseColor;
                float across=(i.uv.y-.5)*2;
                float softEdge=saturate(1-across*across);
                float ends=smoothstep(0,.18,i.uv.x)*(1-smoothstep(.72,1,i.uv.x));
                color.a*=softEdge*softEdge*ends;
                return color;
            }
            ENDHLSL
        }
    }
}
