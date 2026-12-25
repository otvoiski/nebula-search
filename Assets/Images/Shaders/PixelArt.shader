// Redraws the camera with big pixels, few tones and a dark outline around the objects
Shader "Nebula Search/Pixel Art"
{
    Properties
    {
        [HideInInspector] _MainTex ("Image", 2D) = "white" {}
        _Outline ("Outline", Color) = (0.04, 0.035, 0.07, 1)
        _OutlineDepth ("Outline depth", Float) = 0.07
        _OutlineFar ("Outline far", Float) = 24
        _EdgeNormal ("Edge normal", Range(0, 1)) = 0.55
        _EdgeShade ("Edge shade", Range(0, 1)) = 0.55
        _Tones ("Tones", Float) = 10
        _DarkLimit ("Dark limit", Range(0, 1)) = 0.32
        _Saturation ("Saturation", Float) = 1.25
        _Vignette ("Vignette", Range(0, 1)) = 0.45
    }

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            sampler2D_float _CameraDepthTexture;
            sampler2D _CameraDepthNormalsTexture;

            // Set by PixelArtService
            float _PixelSize;
            float4 _DepthRange; // near, far, 1 when the camera is orthographic

            fixed4 _Outline;
            float _OutlineDepth, _OutlineFar, _EdgeNormal, _EdgeShade, _Tones, _DarkLimit, _Saturation, _Vignette;

            // Position on the image of one point inside of the big pixel
            float2 cell_uv(float2 cell)
            {
                return (cell * _PixelSize + floor(_PixelSize * 0.5) + 0.5) / _ScreenParams.xy;
            }

            float2 depth_uv(float2 uv)
            {
                #if UNITY_UV_STARTS_AT_TOP
                if (_MainTex_TexelSize.y < 0) uv.y = 1 - uv.y;
                #endif
                return uv;
            }

            float get_depth(float2 uv)
            {
                float raw = SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture, float4(depth_uv(uv), 0, 0));
                float perspective = LinearEyeDepth(raw);
                #if defined(UNITY_REVERSED_Z)
                raw = 1 - raw;
                #endif
                return lerp(perspective, lerp(_DepthRange.x, _DepthRange.y, raw), _DepthRange.z);
            }

            float3 get_normal(float2 uv)
            {
                return DecodeViewNormalStereo(tex2Dlod(_CameraDepthNormalsTexture, float4(depth_uv(uv), 0, 0)));
            }

            fixed4 frag(v2f_img i) : SV_Target
            {
                float2 cell = floor(i.uv * _ScreenParams.xy / _PixelSize);
                float2 uv = cell_uv(cell);

                float3 color = saturate(tex2Dlod(_MainTex, float4(uv, 0, 0)).rgb);
                float depth = get_depth(uv);
                float3 normal = get_normal(uv);

                // Something closer beside this pixel is an outline, a corner of the same object is only darker.
                // What is very far, as the planet below the ship, has no outline
                float outline = 0;
                float edge = 0;
                const float2 sides[4] = { float2(0, 1), float2(0, -1), float2(1, 0), float2(-1, 0) };
                for (int side = 0; side < 4; side++)
                {
                    float2 other = cell_uv(cell + sides[side]);
                    float other_depth = get_depth(other);
                    outline = max(outline, step(_OutlineDepth, depth - other_depth) * step(other_depth, _OutlineFar));
                    edge = max(edge, step(dot(normal, get_normal(other)), _EdgeNormal) * step(other_depth, depth));
                }

                float value = max(max(color.r, color.g), max(color.b, 0.001));
                float tone = clamp(ceil(value * _Tones - 0.35), 0.5, _Tones) / _Tones;
                // The ground is dark, and its small differences would become noise
                color *= lerp(1, tone / value, step(_DarkLimit, value));
                color = saturate(lerp(Luminance(color).xxx, color, _Saturation));

                color *= lerp(1, _EdgeShade, edge);
                color = lerp(color, _Outline.rgb, outline);

                float border = length((uv - 0.5) * 1.1);
                color *= 1 - clamp((border - 0.42) * 1.3, 0, _Vignette);
                return fixed4(color, 1);
            }
            ENDCG
        }
    }
}
