Shader "Hub/CamOrient"
{
    Properties
    {
        _MainTex ("Tex", 2D) = "white" {}
        _Rot ("Rot", Float) = 0
        _MirrorX ("MirrorX", Float) = 0
        _MirrorY ("MirrorY", Float) = 0
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Rot; float _MirrorX; float _MirrorY;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert (appdata_img v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord; return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                float2 uv = i.uv;
                if (_MirrorX > 0.5) uv.x = 1 - uv.x;
                if (_MirrorY > 0.5) uv.y = 1 - uv.y;
                float2 c = uv - 0.5;
                float a = radians(_Rot);
                float s = sin(a); float co = cos(a);
                c = float2(co * c.x - s * c.y, s * c.x + co * c.y);
                return tex2D(_MainTex, c + 0.5);
            }
            ENDCG
        }
    }
}
