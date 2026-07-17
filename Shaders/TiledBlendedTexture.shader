Shader "Custom/TiledBlendedTexture" {
    Properties {
        _MainTex ("Texture", 2D) = "white" {}
        _EdgeFade ("Edge Fade", Range(0,1)) = 0.5
        _Overlap ("Overlap", Range(0,1)) = 0.1
    }
    SubShader {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        LOD 100

        Pass {
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct appdata {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _MainTex_ST;

            float _EdgeFade;
            float _Overlap;

            v2f vert (appdata v) {
                v2f o;
                o.vertex = TransformObjectToHClip(v.vertex.xyz);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            float4 frag (v2f i) : SV_Target {
                float2 uv = i.uv;
                float2 tileCenter = floor(uv) + 0.5;
                float2 tileUV = (uv - tileCenter) / (1 - _Overlap) + tileCenter;

                float4 col = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, tileUV);

                float2 fracUV = frac(uv);
                float edgeMask = smoothstep(0, _EdgeFade, min(fracUV.x, min(fracUV.y, min(1 - fracUV.x, 1 - fracUV.y))));
                col.a *= edgeMask;

                return col;
            }
            ENDHLSL
        }
    }
    FallBack "Diffuse"
}