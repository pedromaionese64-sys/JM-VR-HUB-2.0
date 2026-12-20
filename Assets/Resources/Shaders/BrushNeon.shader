Shader "Hub/BrushNeon"
{
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+1" "IgnoreProjector"="True" }
        Cull Off ZWrite Off Blend One One

        // núcleo brilhante
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 v : POSITION; float3 n : NORMAL; fixed4 c : COLOR; };
            struct v2f { float4 p : SV_POSITION; float3 n : TEXCOORD0; float3 vd : TEXCOORD1; fixed4 c : COLOR; };
            v2f vert (appdata i)
            {
                v2f o;
                o.p = UnityObjectToClipPos(i.v);
                o.n = UnityObjectToWorldNormal(i.n);
                o.vd = _WorldSpaceCameraPos - mul(unity_ObjectToWorld, i.v).xyz;
                o.c = i.c;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float f = abs(dot(normalize(i.n), normalize(i.vd)));
                float3 col = i.c.rgb * (0.35 + 1.6 * f * f);
                col = lerp(col, float3(1,1,1), pow(f, 6.0) * 0.45);
                return fixed4(col * 0.8, 1);
            }
            ENDCG
        }

        // halo (casca maior e suave)
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 v : POSITION; float3 n : NORMAL; fixed4 c : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 p : SV_POSITION; float3 n : TEXCOORD0; float3 vd : TEXCOORD1; fixed4 c : COLOR; };
            v2f vert (appdata i)
            {
                v2f o;
                float4 v = i.v;
                v.xyz += i.n * i.uv.x * 1.7;
                o.p = UnityObjectToClipPos(v);
                o.n = UnityObjectToWorldNormal(i.n);
                o.vd = _WorldSpaceCameraPos - mul(unity_ObjectToWorld, v).xyz;
                o.c = i.c;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float f = abs(dot(normalize(i.n), normalize(i.vd)));
                return fixed4(i.c.rgb * 0.22 * pow(f, 1.3), 1);
            }
            ENDCG
        }
    }
}
