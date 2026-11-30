Shader "Custom/BurnEffect_URP"
{
    Properties
    {
        [MainTexture] _BaseMap ("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor ("Base Color", Color) = (1, 1, 1, 1)

        [NoScaleOffset] _BurnNoise ("Burn Noise", 2D) = "white" {}
        _NoiseScale ("Noise Scale", Float) = 5.0
        _NoisePan ("Noise Pan Speed (XY)", Vector) = (0, 0, 0, 0)

        _BurnAmount ("Burn Amount", Range(0, 1)) = 0.5

        [HDR] _EdgeColor1 ("Edge Color 1", Color) = (3, 1.5, 0, 1)
        [HDR] _EdgeColor2 ("Edge Color 2", Color) = (5, 2, 0, 1)
        _EdgeWidth ("Edge Width", Range(0.001, 0.3)) = 0.05
        _EdgeIntensity ("Edge Intensity", Range(1, 10)) = 2.0

        _BurnDarkColor ("Burn Dark Color", Color) = (0.1, 0.05, 0.02, 1)
        _BurnDarkRange ("Burn Dark Range", Range(0.0, 0.2)) = 0.02

        [HideInInspector] _AlphaCutoff ("Alpha Cutoff", Float) = 0.5
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "AlphaTest"
            "RenderType" = "TransparentCutout"
        }
        LOD 100

        // ════════════════════════════════════════════
        // Pass 1 — ForwardLit (Unlit-style)
        // ════════════════════════════════════════════
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Cull Off
            ZWrite On
            Blend Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float  fogFactor  : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            TEXTURE2D(_BaseMap);      SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BurnNoise);    SAMPLER(sampler_BurnNoise);

            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float4 _BaseColor;
            float  _NoiseScale;
            float2 _NoisePan;
            float  _BurnAmount;
            float4 _EdgeColor1;
            float4 _EdgeColor2;
            float  _EdgeWidth;
            float  _EdgeIntensity;
            float4 _BurnDarkColor;
            float  _BurnDarkRange;
            CBUFFER_END

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);

                // 噪声 UV（不使用 TRANSFORM_TEX，因为 _BurnNoise 标记了 NoScaleOffset）
                float2 noiseUV = i.uv * _NoiseScale + _NoisePan * _Time.y;
                float noise = SAMPLE_TEXTURE2D(_BurnNoise, sampler_BurnNoise, noiseUV).r;

                clip(noise - _BurnAmount);

                half4 baseCol = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                baseCol *= _BaseColor;

                clip(baseCol.a - 0.01);

                float diff = noise - _BurnAmount;

                // 烧焦区
                float darkFactor = 1.0 - saturate(diff / max(_BurnDarkRange, 0.001));
                half3 burnt = lerp(baseCol.rgb, _BurnDarkColor.rgb, darkFactor);

                // 发光边缘
                float edgeFactor = 1.0 - saturate(diff / _EdgeWidth);
                half3 edgeGlow = lerp(_EdgeColor1.rgb, _EdgeColor2.rgb, edgeFactor);
                edgeGlow *= _EdgeIntensity;

                // 混合
                half3 finalColor = lerp(burnt, baseCol.rgb, saturate(diff / (_EdgeWidth + _BurnDarkRange + 0.001)));
                finalColor = lerp(edgeGlow, finalColor, edgeFactor);

                finalColor = MixFog(finalColor, i.fogFactor);

                return half4(finalColor, baseCol.a);
            }
            ENDHLSL
        }

        // ════════════════════════════════════════════
        // Pass 2 — ShadowCaster
        // ════════════════════════════════════════════
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_shadowcaster

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // Shadows.hlsl 内部依赖 LerpWhiteTo，但它在 URP 14 中可能未自动包含
            #ifndef LerpWhiteTo
            half3 LerpWhiteTo(half3 b, half t)
            {
                half oneMinusT = 1.0h - t;
                return half3(oneMinusT, oneMinusT, oneMinusT) + b * t;
            }
            #endif

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            TEXTURE2D(_BurnNoise);    SAMPLER(sampler_BurnNoise);

            CBUFFER_START(UnityPerMaterial)
            float  _NoiseScale;
            float2 _NoisePan;
            float  _BurnAmount;
            CBUFFER_END

            float3 _LightDirection;

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);

                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
                float3 normalWS   = TransformObjectToWorldNormal(v.normalOS);
                o.positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, _LightDirection));
                o.uv = v.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);

                float2 noiseUV = i.uv * _NoiseScale + _NoisePan * _Time.y;
                float noise = SAMPLE_TEXTURE2D(_BurnNoise, sampler_BurnNoise, noiseUV).r;
                clip(noise - _BurnAmount);
                return 0;
            }
            ENDHLSL
        }

        // ════════════════════════════════════════════
        // Pass 3 — DepthOnly
        // ════════════════════════════════════════════
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask 0
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            TEXTURE2D(_BurnNoise);    SAMPLER(sampler_BurnNoise);

            CBUFFER_START(UnityPerMaterial)
            float  _NoiseScale;
            float2 _NoisePan;
            float  _BurnAmount;
            CBUFFER_END

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);

                float2 noiseUV = i.uv * _NoiseScale + _NoisePan * _Time.y;
                float noise = SAMPLE_TEXTURE2D(_BurnNoise, sampler_BurnNoise, noiseUV).r;
                clip(noise - _BurnAmount);
                return 0;
            }
            ENDHLSL
        }

        // ════════════════════════════════════════════
        // Pass 4 — DepthNormals (SSAO 等)
        // ════════════════════════════════════════════
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            ZWrite On
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            TEXTURE2D(_BurnNoise);    SAMPLER(sampler_BurnNoise);

            CBUFFER_START(UnityPerMaterial)
            float  _NoiseScale;
            float2 _NoisePan;
            float  _BurnAmount;
            CBUFFER_END

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);

                float2 noiseUV = i.uv * _NoiseScale + _NoisePan * _Time.y;
                float noise = SAMPLE_TEXTURE2D(_BurnNoise, sampler_BurnNoise, noiseUV).r;
                clip(noise - _BurnAmount);

                // 手动计算视空间法线（NormalizeNormalToView 在 URP 14 中不可用）
                float3 normalVS = normalize(TransformWorldToViewDir(i.normalWS));
                return half4(normalVS * 0.5 + 0.5, 0);
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
