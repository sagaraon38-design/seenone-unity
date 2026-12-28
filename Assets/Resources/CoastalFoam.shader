Shader "SeeNone/CoastalFoam"
{
    Properties { _Color ("Color", Color) = (0.8, 0.9, 0.85, 0.5) }
    SubShader
    {
        Tags { "Queue"="Transparent+1" "RenderType"="Transparent" }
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
                fixed4 color = _Color;
                float edge = saturate(1.0 - abs(input.uv.y * 2.0 - 1.0));
                float ends = sin(saturate(input.uv.x) * UNITY_PI);
                color.a *= edge * ends * (0.61 + 0.39 * sin(input.uv.x * 47.0 + _Time.y));
                return color;
            }
            ENDCG
        }
    }
}
