Shader "Hub/BrushSolid"
{
    Properties { _Emit ("Emit", Range(0,1)) = 0.25 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Emit;
            struct appdata { float4 v : POSITION; float3 n : NORMAL; fixed4 c : COLOR; };
            struct v2f { float4 p : SV_POSITION; float3 n : TEXCOORD0; float3 vd : TEXCOORD1; fixed4 c : COLOR; };
            v2f vert (appdata i)
            {
                v2f o;
                o.p = UnityObjectToClipPos(i.v);
                o.n = UnityObjectToWorldNormal(i.n);
                float3 wp = mul(unity_ObjectToWorld, i.v).xyz;
                o.vd = _WorldSpaceCameraPos - wp;
                o.c = i.c;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.n);
                float3 vd = normalize(i.vd);
                float ndl = saturate(dot(n, normalize(float3(0.4, 0.8, -0.5))));
                float rim = pow(1.0 - saturate(abs(dot(n, vd))), 3.0);
                float3 col = i.c.rgb * (0.5 + 0.6 * ndl + _Emit) + rim * 0.2;
                return fixed4(col, 1);
            }
            ENDCG
        }
    }
}
