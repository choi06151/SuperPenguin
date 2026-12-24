// 손으로 여러 장 그린 것처럼 선이 살아 움직이는 스프라이트. 1초에 _Fps번 그림을 조금씩 다르게 일그러뜨린다.
// URP의 Sprite-Unlit-Default에 일그러뜨리는 줄만 더했다.
Shader "SkyCastle/Doodle"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        _Amount ("어긋나는 정도(px)", Float) = 1.3
        _Wave ("물결 크기(px)", Float) = 34
        _Fps ("1초에 다시 그리는 횟수", Float) = 6
        _Outline ("흰 테두리 두께(px). 0이면 없다", Float) = 0
    }

    SubShader
    {
        Tags {"Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex Vertex
            #pragma fragment Fragment

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
                UNITY_SKINNED_VERTEX_INPUTS
            };

            struct Varyings
            {
                COMMON_2D_OUTPUTS
                half4 color : COLOR;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"

            #pragma multi_compile_instancing
            #pragma multi_compile _ DEBUG_DISPLAY SKINNED_SPRITE

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Amount;
                float _Wave;
                float _Fps;
                float _Outline;
            CBUFFER_END

            Varyings Vertex(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                Varyings o = CommonUnlitVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;
                return o;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float width, height;
                _MainTex.GetDimensions(width, height);
                float2 size = float2(width, height);
                float2 at = input.uv * size / _Wave;
                float2 turn = floor(fmod(_Time.y, 100) * _Fps) * float2(2.4, 4.1);
                float2 shift = sin(at.yx + turn) + 0.6 * sin(at.yx * 1.9 + at.xy * 0.7 - turn.yx);
                input.uv += shift * _Amount / size;
                half4 color = CommonUnlitFragment(input, input.color);
                if (_Outline > 0)
                {
                    half edge = 0;
                    for (int i = 0; i < 12; i++) // 둘레 열두 곳 가운데 하나라도 그림 안이면 테두리다
                    {
                        float angle = i * 0.5236;
                        float2 side = input.uv + float2(cos(angle), sin(angle)) * _Outline / size;
                        edge = max(edge, SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, side, 0).a);
                    }

                    color.rgb = lerp(half3(1, 1, 1), color.rgb, color.a);
                    color.a = max(color.a, edge * input.color.a);
                }

                return color;
            }
            ENDHLSL
        }
    }
}
