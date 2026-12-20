Shader "Hub/HandOutline"
{
    Properties
    {
        _Mask ("Mask", 2D) = "black" {}
        _Color ("Color", Color) = (1,1,1,1)
        _Width ("Width", Float) = 0.004
        _Aspect ("Aspect", Float) = 1.09
        _Rainbow ("Rainbow", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _Mask; fixed4 _Color; float _Width; float _Aspect; float _Rainbow;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert (appdata v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; return o;
            }
            float dilate (float2 uv, float r)
            {
                float mx = 0;
                for (int k = 0; k < 12; k++)
                {
                    float a = k * 0.5235988;
                    float2 o = float2(cos(a) / _Aspect, sin(a)) * r;
                    mx = max(mx, tex2D(_Mask, uv + o).r);
                }
                return mx;
            }
            float3 hsv2rgb (float3 c)
            {
                float4 K = float4(1.0, 2.0/3.0, 1.0/3.0, 3.0);
                float3 p = abs(frac(c.xxx + K.xyz) * 6.0 - K.www);
                return c.z * lerp(K.xxx, saturate(p - K.xxx), c.y);
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float m = tex2D(_Mask, i.uv).r;
                float line1 = saturate(dilate(i.uv, _Width) - m);
                float line2 = saturate(dilate(i.uv, _Width * 3.0) - m);
                float a = saturate(line1 + line2 * 0.3);
                float3 col = _Color.rgb;
                if (_Rainbow > 0.5)
                    col = hsv2rgb(float3(frac(i.uv.x * 1.3 + i.uv.y * 0.8 + _Time.y * 0.35), 0.85, 1.0));
                return fixed4(col, a * _Color.a);
            }
            ENDCG
        }
    }
}
