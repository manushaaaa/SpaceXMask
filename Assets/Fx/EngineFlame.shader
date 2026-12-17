Shader "SpaceXMask/EngineFlame"
{
    Properties
    {
        _MainTex ("Glow texture", 2D) = "white" {}
        _TintColor ("Tint", Color) = (1, 0.72, 0.42, 1)
        _Intensity ("Intensity", Float) = 1.6
    }

    SubShader
    {
        Tags { "Queue" = "Transparent+20" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend One One
        ZWrite Off
        ZTest Always
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _TintColor;
            float _Intensity;

            struct appdata
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color * _TintColor;
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed3 glow = tex2D(_MainTex, i.uv).rgb;
                fixed3 rgb = glow * i.color.rgb * i.color.a * _Intensity;
                return fixed4(rgb, 1);
            }
            ENDCG
        }
    }
}
