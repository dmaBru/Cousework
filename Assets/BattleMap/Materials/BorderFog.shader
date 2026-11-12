Shader "Custom/BorderFog"
{
    Properties
    {
        _FogColor ("Основной цвет дыма (темный)", Color) = (0.08, 0.10, 0.13, 1.0)
        _HighlightColor ("Клубы дыма (светлый)", Color) = (0.24, 0.30, 0.38, 1.0)
        _NoiseSpeed ("Скорость клубов", Float) = 0.05
        _NoiseScale ("Масштаб клубов", Float) = 0.07
        _Density ("Плотность дыма", Range(1.0, 5.0)) = 3.0
    }
    SubShader
    {
        Tags 
        { 
            "RenderType"="Transparent" 
            "Queue"="Transparent+100" 
            "RenderPipeline"="UniversalPipeline" 
        }

        Pass
        {
            Name "BorderFogPass"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS   : POSITION;
                float4 color        : COLOR;
            };

            struct Varyings
            {
                float4 positionCS   : SV_POSITION;
                float4 color        : COLOR;
                float3 positionWS   : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _FogColor;
                float4 _HighlightColor;
                float _NoiseSpeed;
                float _NoiseScale;
                float _Density;
            CBUFFER_END

            float hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453123);
            }

            float noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hash(i + float2(0.0,0.0)), hash(i + float2(1.0,0.0)), u.x),
                            lerp(hash(i + float2(0.0,1.0)), hash(i + float2(1.0,1.0)), u.x), u.y);
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.color = input.color;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // Двухслойный движущийся шум клубов
                float2 uv1 = input.positionWS.xz * _NoiseScale + float2(_Time.y * _NoiseSpeed, _Time.y * _NoiseSpeed * 0.6);
                float2 uv2 = input.positionWS.xz * _NoiseScale * 1.6 - float2(_Time.y * _NoiseSpeed * 0.4, _Time.y * _NoiseSpeed * 0.8);
                
                float n = noise(uv1) * 0.6 + noise(uv2) * 0.4;

                // Фактор удаления: 0 у земли острова, 1 на вершине стены
                float edgeFactor = saturate(input.color.a);

                // Быстрое нарастание плотности: плавно стартует у земли,
                // но уже на 35% подъема становится на 100% НЕПРОБИВАЕМОЙ стеной
                float fadeFactor = saturate(edgeFactor * _Density);
                float alpha = smoothstep(0.0, 1.0, fadeFactor);
                if (edgeFactor > 0.35)
                {
                    alpha = 1.0;
                }

                // Клубы дыма модулируют ЦВЕТ (светлые гребни и темные клубы), НЕ создавая прозрачных дыр
                float highlightPuff = saturate((n - 0.32) * 2.2) * saturate(edgeFactor * 2.0);
                half3 finalColor = lerp(_FogColor.rgb, _HighlightColor.rgb, highlightPuff * _HighlightColor.a);

                return half4(finalColor, alpha * _FogColor.a);
            }
            ENDHLSL
        }
    }
}