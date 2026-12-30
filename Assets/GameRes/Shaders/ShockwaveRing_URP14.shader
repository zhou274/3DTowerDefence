Shader "MagicTerritory/ShockwaveRing_URP14"
{
    Properties
    {
        [HDR] _Color("光环颜色", Color) = (0.45, 1.75, 2.4, 1.0)
        _RingRadius("主环半径", Range(0.05, 0.95)) = 0.78
        _RingThickness("主环宽度", Range(0.02, 0.4)) = 0.14
        _InnerGlow("内圈微光", Range(0.0, 1.0)) = 0.28
        _Alpha("整体透明度", Range(0.0, 1.0)) = 1.0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent+10"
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
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half  _RingRadius;
                half  _RingThickness;
                half  _InnerGlow;
                half  _Alpha;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 p = IN.uv * 2.0 - 1.0;
                float d = length(p);
                if (d > 1.0) discard;

                // 主锐利二次元光环
                float ringDist = abs(d - _RingRadius);
                float mainRing = smoothstep(_RingThickness, _RingThickness * 0.18, ringDist);

                // 二重细环装饰
                float innerRing = smoothstep(0.04, 0.008, abs(d - _RingRadius * 0.72)) * 0.65;

                // 内侧能量波纹
                float fill = smoothstep(_RingRadius, 0.0, d) * _InnerGlow;

                // 轻微八芒星芒纹理
                float angle = atan2(p.y, p.x);
                float rays = pow(abs(cos(angle * 4.0)), 6.0) * smoothstep(0.98, 0.4, d) * mainRing * 0.45;

                half intensity = saturate(mainRing + innerRing + fill + rays);
                half3 col = _Color.rgb * (0.85 + mainRing * 0.65);
                return half4(col, intensity * _Alpha);
            }
            ENDHLSL
        }
    }
}
