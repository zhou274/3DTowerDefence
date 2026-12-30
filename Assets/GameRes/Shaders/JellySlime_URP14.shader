Shader "MagicTerritory/JellySlime_URP14"
{
    Properties
    {
        _BaseColor("果冻主色", Color) = (1.0, 0.30, 0.44, 0.90)
        _CoreColor("内部柔光色", Color) = (1.0, 0.64, 0.72, 1.0)
        _RimColor("边缘高光色", Color) = (1.0, 0.94, 0.97, 1.0)
        _RimPower("边缘光锐度", Range(1.0, 8.0)) = 2.8
        _RimIntensity("边缘光强度", Range(0.0, 3.0)) = 1.15
        _SpecSize("果冻高光大小", Range(0.90, 0.996)) = 0.982
        [HDR] _EmissionColor("自发光", Color) = (0.14, 0.04, 0.08, 1)
        _OutlineColor("二次元描边色", Color) = (0.45, 0.16, 0.28, 1.0)
        _OutlineWidth("描边宽度", Range(0.0, 0.08)) = 0.026
        _FlashAmount("受击闪白", Range(0.0, 1.0)) = 0.0
        _FreezeAmount("冰冻 tint", Range(0.0, 1.0)) = 0.0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
        }

        // Pass 1: 彩色二次元动漫描边（让 3D 史莱姆和 Kipfel 完美统一画风！）
        Pass
        {
            Name "AnimeOutline"
            Cull Front
            ZWrite On
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex OutlineVert
            #pragma fragment OutlineFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _CoreColor;
                half4 _RimColor;
                half  _RimPower;
                half  _RimIntensity;
                half  _SpecSize;
                half4 _EmissionColor;
                half4 _OutlineColor;
                half  _OutlineWidth;
                half  _FlashAmount;
                half  _FreezeAmount;
            CBUFFER_END

            Varyings OutlineVert(Attributes IN)
            {
                Varyings OUT;
                float3 expanded = IN.positionOS.xyz + normalize(IN.normalOS) * _OutlineWidth;
                OUT.positionCS = TransformObjectToHClip(expanded);
                return OUT;
            }

            half4 OutlineFrag(Varyings IN) : SV_Target
            {
                half3 col = lerp(_OutlineColor.rgb, half3(0.45, 0.85, 1.0), _FreezeAmount * 0.6);
                col = lerp(col, half3(1.0, 1.0, 1.0), _FlashAmount);
                return half4(col, 0.92);
            }
            ENDHLSL
        }

        // Pass 2: 晶莹果冻本体
        Pass
        {
            Name "JellyForward"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _CoreColor;
                half4 _RimColor;
                half  _RimPower;
                half  _RimIntensity;
                half  _SpecSize;
                half4 _EmissionColor;
                half4 _OutlineColor;
                half  _OutlineWidth;
                half  _FlashAmount;
                half  _FreezeAmount;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = NormalizeNormalPerVertex(normInputs.normalWS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 n = normalize(IN.normalWS);
                float3 v = normalize(GetWorldSpaceViewDir(IN.positionWS));
                Light mainLight = GetMainLight();
                float3 l = normalize(mainLight.direction);
                float3 h = normalize(l + v);

                // 二次元糖果果冻明暗（高饱和通透，下部略深、顶面透亮）
                half ndotl = dot(n, l) * 0.5 + 0.5;
                half ramp = smoothstep(0.32, 0.70, ndotl);
                half3 bodyCol = lerp(_BaseColor.rgb * 0.85, _CoreColor.rgb, ramp);

                // 精致小巧糖果高光点
                half spec = smoothstep(_SpecSize - 0.008, _SpecSize + 0.006, saturate(dot(n, h)));

                // 晶莹玻璃感边缘高光
                half fresnel = pow(1.0 - saturate(dot(n, v)), _RimPower);
                half3 rim = _RimColor.rgb * fresnel * _RimIntensity;

                half3 col = bodyCol + rim + spec * 0.92 + _EmissionColor.rgb;

                // 冰冻效果
                half3 iceCol = half3(0.45, 0.90, 1.05) + fresnel * 1.1;
                col = lerp(col, iceCol, _FreezeAmount * 0.75);

                // 受击纯白高光闪烁
                col = lerp(col, half3(1.85, 1.9, 2.1), _FlashAmount);

                half alpha = saturate(_BaseColor.a + fresnel * 0.18 + spec * 0.25 + _FlashAmount * 0.2);
                return half4(col, alpha);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings ShadowVert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 normWS = TransformObjectToWorldNormal(IN.normalOS);
                float4 posCS = TransformWorldToHClip(ApplyShadowBias(posWS, normWS, _LightDirection));
                #if UNITY_REVERSED_Z
                    posCS.z = min(posCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    posCS.z = max(posCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                OUT.positionCS = posCS;
                return OUT;
            }
            half4 ShadowFrag(Varyings IN) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
