Shader "Hub/SimpleLit"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Tex", 2D) = "white" {}
        _Emission ("Emission", Color) = (0,0,0,0)
        _Glow ("Glow", Range(0,2)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Lambert
        sampler2D _MainTex; fixed4 _Color; fixed4 _Emission; float _Glow;
        struct Input { float2 uv_MainTex; };
        void surf (Input IN, inout SurfaceOutput o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = c.rgb;
            o.Emission = _Emission.rgb + c.rgb * _Glow;
            o.Alpha = 1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
