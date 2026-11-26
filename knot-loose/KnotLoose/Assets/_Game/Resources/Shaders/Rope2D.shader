// Knot Loose board shader (URP, unlit, transparent): everything on the deck is drawn with it.
//  - Colour comes from the vertex colours (Direction A's flat cel colours, no lighting).
//  - uv.y runs 0..1 across every shape with the edges at 0 or 1: edges fade over one pixel, so ropes, posts and
//    arrowheads are smooth without needing MSAA.
//  - uv2.x picks a rope's twist pattern (0..5, -1 for none); uv.x runs along the rope in cells, so the pattern moves
//    with the rope as it slides. Every colour has its own pattern, so the board works without colour vision.
Shader "KnotLoose/Rope2D"
{
    Properties { }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        ZTest Always
        Cull Off
        Pass
        {
            Name "Rope2D"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 uv2 : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 uv2 : TEXCOORD1;
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.color = i.color;
                o.uv = i.uv;
                o.uv2 = i.uv2;
                return o;
            }

            // 1 inside [0, width) of a repeating 0..1 value t, with a one-pixel soft edge.
            float Band(float t, float width)
            {
                float aa = max(fwidth(t), 1e-4);
                return smoothstep(0, aa, t) * (1 - smoothstep(width - aa, width + aa, t));
            }

            float Pattern(int k, float u, float v)
            {
                float across = abs(v - 0.5);   // 0 on the rope's centre line, 0.5 at its edges
                if (k == 0) return Band(frac(u * 4.2 + v * 1.1), 0.42);                       // red: twist
                if (k == 1)                                                                    // yellow: dots
                {
                    float2 q = float2((frac(u * 3.4) - 0.5) / 3.4, (v - 0.5) * 0.30);
                    float d = length(q), aa = max(fwidth(d), 1e-4);
                    return 1 - smoothstep(0.055 - aa, 0.055 + aa, d);
                }
                if (k == 2) return Band(frac(u * 2.6), 0.5) * (1 - smoothstep(0.17, 0.2, across));   // cream: dashes
                if (k == 3) return Band(frac(u * 1.15), 0.68) * (1 - smoothstep(0.15, 0.18, across)); // blue: long dashes
                if (k == 4) { float t = frac(u * 4.2 - v * 1.1); return Band(t, 0.16) + Band(frac(t + 0.5), 0.16); } // green: double twist
                return Band(frac(u * 3.0 + across * 1.6), 0.4);                                 // indigo: chevrons
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 c = i.color;
                float v = i.uv.y;
                float fw = max(fwidth(v), 1e-4);
                float edge = saturate(v / fw) * saturate((1 - v) / fw);

                float p = i.uv2.x;
                if (p > -0.5)
                {
                    float m = Pattern((int)round(p), i.uv.x, v);
                    float lum = dot(c.rgb, float3(0.299, 0.587, 0.114));
                    half3 shade = lum < 0.45 ? lerp(c.rgb, half3(1, 1, 1), 0.3) : c.rgb * 0.76;
                    c.rgb = lerp(c.rgb, shade, m * 0.85);
                    // A soft highlight along the upper side, for a round, cel-shaded rope.
                    c.rgb = lerp(c.rgb, half3(1, 1, 1), 0.2 * smoothstep(0.6, 0.7, v) * (1 - smoothstep(0.82, 0.92, v)));
                }
                c.a *= edge;
                return c;
            }
            ENDHLSL
        }
    }
    Fallback Off
}
