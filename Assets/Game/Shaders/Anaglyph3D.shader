Shader "FPSGame/Anaglyph3D"
{
    Properties
    {
        _LeftTex ("Left Eye", 2D) = "white" {}
        _RightTex ("Right Eye", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Pass
        {
            ZTest Always
            Cull Off
            ZWrite Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _LeftTex;
            sampler2D _RightTex;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // Red-cyan anaglyph (works with red/cyan and red/blue glasses).
                fixed4 left = tex2D(_LeftTex, i.uv);
                fixed4 right = tex2D(_RightTex, i.uv);
                return fixed4(left.r, right.g, right.b, 1);
            }
            ENDCG
        }
    }
    FallBack Off
}
