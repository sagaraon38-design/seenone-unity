Shader "SeeNone/HearthFlame"
{
    SubShader
    {
        Tags { "Queue"="Transparent+5" "RenderType"="Transparent" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct Varyings
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(appdata_base v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float x = i.uv.x - 0.5;
                float y = i.uv.y;
                float t = _Time.y;
                float wave = (sin(t * 10.9 - y * 15.5) * 0.077 + sin(t * 7.9 - y * 23.0) * 0.031) * y;
                float contour = (0.46 - y * 0.42) * (0.77 + sin(y * 17.4 - t * 11.0) * y * 0.21);
                float body = smoothstep(0.0, 0.10, contour - abs(x - wave));
                float tip = 1.0 - smoothstep(0.58, 0.96, y + sin(x * 21.4 + t * 13.5) * 0.15);
                float heat = (1 - y) * (1 - abs(x - wave) * 1.7);
                half3 color = lerp(half3(0.94h, 0.21h, 0.045h), half3(1.0h, 0.96h, 0.58h),
                    smoothstep(0.31, 0.88, heat));
                return half4(color, body * tip * smoothstep(0.0, 0.11, y) * 0.77);
            }
            ENDCG
        }
    }
}
