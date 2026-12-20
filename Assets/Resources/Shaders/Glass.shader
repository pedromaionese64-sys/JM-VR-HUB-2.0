Shader "Hub/Glass"
{
    Properties
    {
        _Tint ("Tint", Color) = (0.05,0.07,0.12,0.6)
        _Accent ("Accent", Color) = (0.25,0.55,1,1)
        _Aspect ("Aspect", Float) = 1.7
        _Radius ("Radius", Float) = 0.07
        _Blur ("Blur", Float) = 7
        _Glow ("Glow", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        GrabPass { "_HubGrab" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _HubGrab; float4 _HubGrab_TexelSize;
            fixed4 _Tint; fixed4 _Accent; float _Aspect; float _Radius; float _Blur; float _Glow;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 grab : TEXCOORD1; };
            v2f vert (appdata v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.grab = ComputeGrabScreenPos(o.pos); return o;
            }
            float sdRoundBox (float2 p, float2 b, float r)
            {
                float2 q = abs(p) - b + r;
                return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - r;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float2 p = (i.uv - 0.5) * float2(_Aspect, 1.0);
                float d = sdRoundBox(p, float2(_Aspect, 1.0) * 0.5, _Radius);
                float fw = fwidth(d) * 1.2;
                float mask = 1.0 - smoothstep(-fw, fw, d);
                if (mask <= 0.001) discard;

                float2 suv = i.grab.xy / i.grab.w;
                float3 c = 0;
                for (int k = 0; k < 16; k++)
                {
                    float ang = k * 2.39996;
                    float rad = sqrt((k + 0.5) / 16.0);
                    float2 o = float2(cos(ang), sin(ang)) * rad * _Blur * _HubGrab_TexelSize.xy;
                    c += tex2D(_HubGrab, suv + o).rgb;
                }
                c /= 16.0;

                float3 col = lerp(c, _Tint.rgb, _Tint.a);
                float grad = saturate(0.5 - (i.uv.y - 0.5) * 0.9 - (i.uv.x - 0.5) * 0.3);
                col += grad * 0.06;

                float edge = smoothstep(-0.02, -0.002, d) * mask;
                col = lerp(col, float3(1,1,1), edge * (0.28 + _Glow * 0.4));
                col = lerp(col, _Accent.rgb, edge * _Glow * 0.5);
                col += _Glow * 0.04;

                return fixed4(col, mask);
            }
            ENDCG
        }
    }
}
