Shader "MyPractice/GlowTrail"
{
    Properties
    {
        [HDR] _CoreColor("中心炽白核心色", Color) = (2.4, 2.8, 3.2, 1.0)
        [HDR] _GlowColor("外缘霓虹光晕色", Color) = (0.25, 1.85, 2.8, 1.0)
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
            Blend SrcAlpha One   // 加法混合：只提亮不遮挡，光带重叠处会更亮
            ZWrite Off           // 半透明特效不写深度，防止挡住后面的画面
            Cull Off             // 双面可见，避免转视角时消失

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
                // 1. 算像素离光带中轴线的距离（正中心=0，上下边缘=1）
                float distFromCenter = abs(IN.uv.y * 2.0 - 1.0);

                // 2. 外圈光晕：越靠近上下边缘越淡
                float halo = pow(saturate(1.0 - distFromCenter), 1.8);

                // 3. 中心白热核：只在中轴线附近拉满亮度
                float core = smoothstep(_CoreWidth, _CoreWidth * 0.15, distFromCenter);

                // 4. 光晕 + 白核叠加，再乘以 TrailRenderer 传进来的头尾渐变色 (IN.color)
                half3 col = (_GlowColor.rgb * halo + _CoreColor.rgb * core) * IN.color.rgb;
                half a = saturate(halo * 0.95 + core * 0.5) * IN.color.a * _Alpha;
                return half4(col, a);
            }
            ENDHLSL
        }
    }
}