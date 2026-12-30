Shader "MagicTerritory/GlowTrail_URP14"
{
    Properties
    {
        [HDR] _CoreColor("中心炽白核心色", Color) = (2.4, 2.6, 3.0, 1.0)
        [HDR] _GlowColor("外缘霓虹光晕色", Color) = (0.35, 1.65, 2.6, 1.0)
        _CoreWidth("中心核宽度", Range(0.05, 0.8)) = 0.32
        _Alpha("整体透明度", Range(0.0, 1.0)) = 1.0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent+15"
        }

        Pass
        {
            Blend SrcAlpha One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                half4  color      : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                half4  color      : COLOR;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _CoreColor;
                half4 _GlowColor;
                half  _CoreWidth;
                half  _Alpha;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                OUT.color = IN.color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // 沿线宽中心向两侧柔和衰减：白热内核 + 霓虹光晕
                float distFromCenter = abs(IN.uv.y * 2.0 - 1.0);
                float halo = pow(saturate(1.0 - distFromCenter), 1.8);
                float core = smoothstep(_CoreWidth, _CoreWidth * 0.15, distFromCenter);

                half3 col = (_GlowColor.rgb * halo + _CoreColor.rgb * core) * IN.color.rgb;
                half a = saturate(halo * 0.95 + core * 0.5) * IN.color.a * _Alpha;
                return half4(col, a);
            }
            ENDHLSL
        }
    }
}
