Shader "SeeNone/WaterWake"
{
    Properties { _Color ("Wake color", Color) = (0.55, 0.83, 0.84, 0) }
    SubShader
    {
        Tags { "Queue"="Transparent+2" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            fixed4 _Color;
            Varyings vert(appdata_base input)
            {
                Varyings result;
                result.position = UnityObjectToClipPos(input.vertex);
                result.uv = input.texcoord.xy;
                return result;
            }
            fixed4 frag(Varyings input) : SV_Target
            {
                float2 p = input.uv - 0.5;
                float r = length(p);
                float ripples = saturate(1.0 - abs(sin(r * 122.0 - _Time.y * 5.2)) * 4.0);
                float envelope = smoothstep(0.08, 0.22, r) * (1.0 - smoothstep(0.25, 0.5, r));
                return fixed4(_Color.rgb, ripples * envelope * _Color.a);
            }
            ENDCG
        }
    }
}
