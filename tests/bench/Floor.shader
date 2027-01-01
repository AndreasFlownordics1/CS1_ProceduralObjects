// Ground for the tests. As the game's ground and roads it marks its place in the picture with a 1, and decals are only painted there.
Shader "Bench/Floor"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
        _MainTex ("Picture", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Stencil { Ref 1 WriteMask 1 Comp Always Pass Replace }
        CGPROGRAM
        #pragma surface surf Lambert
        sampler2D _MainTex;
        fixed4 _Color;
        struct Input { float2 uv_MainTex; };
        void surf(Input i, inout SurfaceOutput o) { o.Albedo = tex2D(_MainTex, i.uv_MainTex).rgb * _Color.rgb; }
        ENDCG
    }
}
