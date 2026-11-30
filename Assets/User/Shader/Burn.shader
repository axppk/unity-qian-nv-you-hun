Shader "Custom/Dissolve_URP"
{
    Properties
    {
        // 主贴图（物体原始外观）
        _BaseMap ("Base Map", 2D) = "white" {}
        // 主颜色叠乘
        _BaseColor ("Base Color", Color) = (1,1,1,1)

        // 噪声纹理（灰度，决定溶解形状；推荐 Perlin / Simplex / Voronoi）
        _NoiseTex ("Noise Texture", 2D) = "white" {}
        // 噪声 UV 缩放（值越大，溶解碎片越细小）
        _NoiseScale ("Noise Scale", Float) = 1.0

        // 溶解进度（0 = 完整，1 = 完全消失）
        _DissolveAmount ("Dissolve Amount", Range(0, 1)) = 0.0

        // 边缘发光颜色（建议用 HDR 颜色，配合 Bloom 后处理更好看）
        [HDR] _EdgeColor ("Edge Color", Color) = (3, 0.5, 0, 1)
        // 边缘发光带宽度（占噪声值的比例，越大发光带越宽）
        _EdgeWidth ("Edge Width", Range(0.01, 0.2)) = 0.05
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalRenderPipeline"
            "Queue" = "AlphaTest"       // 用 AlphaTest 队列，clip 不需要排序
            "RenderType" = "TransparentCutout"
        }

        Pass
        {
            Name "DissolvePass"
            Tags { "LightMode" = "UniversalForward" }

            Cull Off        // 双面渲染：溶解时能看到模型内侧
            ZWrite On       // 写深度：不透明裁剪不需要关深度
            Blend Off       // 不透明混合

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            // GPU Instancing（可选，多实例时有用）
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // =========================================================
            // 贴图声明
            // =========================================================
            TEXTURE2D(_BaseMap);    SAMPLER(sampler_BaseMap);
            TEXTURE2D(_NoiseTex);   SAMPLER(sampler_NoiseTex);

            // =========================================================
            // 材质属性（与 Properties 一一对应）
            // =========================================================
            float4 _BaseMap_ST;
            float4 _BaseColor;
            float  _NoiseScale;
            float  _DissolveAmount;
            float4 _EdgeColor;
            float  _EdgeWidth;

            struct Attributes
            {
                float4 positionOS : POSITION;   // 模型空间顶点
                float2 uv         : TEXCOORD0;  // UV 坐标
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;  // 裁剪空间位置
                float2 uv          : TEXCOORD0;    // 传递 UV
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // =========================================================
            // 顶点着色器：标准变换，无特殊操作
            // =========================================================
            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                o.positionHCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }

            // =========================================================
            // 片元着色器：核心溶解逻辑
            // =========================================================
            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);

                // 1) 采样噪声纹理（用缩放后的 UV）
                float2 noiseUV = i.uv * _NoiseScale;
                float noise = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, noiseUV).r;

                // 2) clip：噪声值低于溶解阈值的像素直接丢弃
                //    noise - _DissolveAmount < 0 → 像素被裁剪
                clip(noise - _DissolveAmount);

                // 3) 采样主贴图
                half4 baseCol = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                baseCol *= (half4)_BaseColor;

                // 3.5) 裁掉原始贴图中透明的像素（sprite 透明区域 alpha ≈ 0）
                clip(baseCol.a - 0.01);

                // 4) 计算边缘发光：噪声值刚好在阈值附近的窄带
                //    diff = 当前噪声值距离裁剪线的距离
                float diff = noise - _DissolveAmount;

                //    edgeFactor：0 = 正好在裁剪线上（最亮），1 = 远离裁剪线（无发光）
                float edgeFactor = saturate(diff / _EdgeWidth);

                //    在边缘带内，用 lerp 混合边缘发光色和原始颜色
                half3 finalColor = lerp(_EdgeColor.rgb, baseCol.rgb, edgeFactor);

                return half4(finalColor, baseCol.a);
            }
            ENDHLSL
        }
    }
}